using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Compiler;
using SpellSimulator.Interfaces;
using SpellSimulator.Output;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Cuerpo de agua (lago, estanque). Un BoxCollider trigger define el volumen y la superficie es su cara de arriba.
    /// - Flotacion: empuje segun la parte sumergida y la flotabilidad del material; arrastre del agua.
    /// - Ondas y salpicaduras al caer objetos o al tocarla un hechizo; vapor si es fuego.
    /// - Succion de agua (canon: el pull atrae su mismo elemento): un hechizo de agua con pull cerca tira un chorro desde
    ///   la superficie hacia el sello.
    /// Lo que esta adentro se moja (MagicWorld). Sin GC por frame.
    /// Congelable (agua + cristal, <see cref="IFreezable"/>): placa de hielo solida en la superficie dentro de la esfera.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class WaterVolume : MonoBehaviour, IFreezable
    {
        public static readonly List<WaterVolume> All = new List<WaterVolume>();
        /// <summary>(punto, fuerza 0-1) cuando algo cae al agua.</summary>
        public static event System.Action<Vector3, float> Splashed;

        private const int MaxRipples = 16;
        private const float MinIntakeLifetime = 0.45f;
        private const int MaxBodies = 64;
        // fisica30 (Tamara: «no se ve en lo absoluto que los hechizos de agua afecten al lago»): reaccion visible de la superficie.
        /// <summary>Cuanto sube la superficie (m) como maximo mientras un chorro de agua le cae encima (solo la malla; el volumen no se mueve).</summary>
        private const float LevelRiseMax = 0.16f;
        /// <summary>Velocidad (m/s) a la que sube con exposicion 1 y a la que baja al dejar de caer agua.</summary>
        private const float LevelRiseSpeed = 0.12f, LevelFallSpeed = 0.05f;
        /// <summary>Agitacion (0-1): sube rapido con el chorro y baja despacio. Multiplica olas y anillos.</summary>
        private const float AgitationRise = 4f, AgitationFall = 0.45f;
        /// <summary>Con agitacion 1 la altura de las olas se multiplica por (1 + esto) y los anillos se ensanchan.</summary>
        private const float WaveGain = 3.5f, RippleWidthGain = 2.2f, WaveSpeedGain = 1.2f;
        /// <summary>Aceleracion (m/s2) con que el chorro arrastra lo que flota, en el sentido del chorro, a agitacion 1.</summary>
        private const float SpellCurrentAcceleration = 2.2f;
        /// <summary>Segundos que dura la agitacion despues de la ultima vez que el agua toco la superficie.</summary>
        private const float HitHold = 0.45f;
        private static readonly int WaveHeightId = Shader.PropertyToID("_WaveHeight");
        private static readonly int WaveSpeedId = Shader.PropertyToID("_WaveSpeed");
        private static readonly int RippleWidthId = Shader.PropertyToID("_RippleWidth");
        private static readonly int RipplesId = Shader.PropertyToID("_Ripples");
        private static readonly int RippleCountId = Shader.PropertyToID("_RippleCount");

        [SerializeField, Tooltip("Renderer de la superficie (material StylizedWater).")]
        private Renderer surface;

        /// <summary>Material de la superficie (para las zonas inundadas que un cliente arma sin haber lanzado agua).</summary>
        public Material SurfaceMaterial => surface != null ? surface.sharedMaterial : null;
        /// <summary>Renderer de la superficie (lo usa <see cref="UnderwaterView"/> para dibujarla vista desde abajo).</summary>
        public Renderer SurfaceRenderer => surface;
        [SerializeField, Tooltip("Looks de los elementos (salpicaduras, vapor).")]
        private SpellOutputController output;

        [Header("Fisica")]
        [SerializeField, Tooltip("Flotabilidad de lo que no tiene material (agua/densidad).")]
        private float defaultBuoyancy = 1.2f;
        [SerializeField, Tooltip("Arrastre del agua (1/s) sobre lo sumergido.")]
        private float waterDrag = 2.5f;
        [SerializeField, Tooltip("Velocidad minima de entrada para salpicar (m/s).")]
        private float splashSpeed = 1.2f;

        [Header("Hechizos")]
        [SerializeField, Tooltip("Cada cuanto se revisa si un hechizo toca la superficie (s).")]
        private float spellProbeInterval = 0.15f;
        [SerializeField, Tooltip("Velocidad del agua succionada (m/s).")]
        private float intakeSpeed = 5f;

        private BoxCollider volume;
        private readonly Rigidbody[] bodies = new Rigidbody[MaxBodies];
        private readonly Collider[] bodyColliders = new Collider[MaxBodies];
        private readonly int[] bodyColliderCounts = new int[MaxBodies];
        private int bodyCount;
        private readonly Vector4[] ripples = new Vector4[MaxRipples];
        private int nextRipple;
        private MaterialPropertyBlock block;
        private ParticleSystem splash, steam, stream;
        private float nextProbe;
        private float agitation, hitExposure, lastHitTime = -100f, level, baseSurfaceY;
        private float baseWaveHeight = 0.03f, baseWaveSpeed = 0.6f, baseRippleWidth = 0.12f;
        private Vector3 spellFlow;
        private bool visualDirty;

        /// <summary>Agitacion actual (0-1) de la superficie por hechizos de agua (smoke).</summary>
        public float Agitation => agitation;
        /// <summary>Cuanto subio la malla de la superficie (m) por hechizos de agua (smoke).</summary>
        public float LevelOffset => level;

        public float SurfaceY => volume.bounds.max.y;
        public Bounds Bounds => volume.bounds;

        private void Awake()
        {
            volume = GetComponent<BoxCollider>();
            volume.isTrigger = true;
            block = new MaterialPropertyBlock();
            for (int i = 0; i < MaxRipples; i++) ripples[i] = new Vector4(0f, 0f, -100f, 0f);
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        private void Start()
        {
            if (surface != null)
            {
                baseSurfaceY = surface.transform.position.y;
                var mat = surface.sharedMaterial;
                if (mat != null)
                {
                    if (mat.HasProperty(WaveHeightId)) baseWaveHeight = mat.GetFloat(WaveHeightId);
                    if (mat.HasProperty(WaveSpeedId)) baseWaveSpeed = mat.GetFloat(WaveSpeedId);
                    if (mat.HasProperty(RippleWidthId)) baseRippleWidth = mat.GetFloat(RippleWidthId);
                }
            }
            if (output == null) return;
            var water = output.LookFor(ElementType.Water);
            var wind = output.LookFor(ElementType.Wind);
            if (water != null) splash = WaterEffects.Create("Splash", transform, water, 0.6f, 1.5f);
            if (wind != null) steam = WaterEffects.Create("Steam", transform, wind, 1.2f, -0.3f);
            if (water != null) stream = WaterEffects.Create("Intake", transform, water, 0.8f, 0f);
        }

        /// <summary>True si el punto esta debajo de la superficie, dentro del volumen.</summary>
        public bool Contains(Vector3 point) => volume.bounds.Contains(point);

        /// <summary>Fraccion (0-1) de unos bounds que esta bajo la superficie.</summary>
        public float Submerged(Bounds b)
        {
            Bounds water = volume.bounds;
            if (b.max.x < water.min.x || b.min.x > water.max.x || b.max.z < water.min.z || b.min.z > water.max.z) return 0f;
            return Mathf.Clamp01((SurfaceY - b.min.y) / Mathf.Max(b.size.y, 1e-3f));
        }

        /// <summary>
        /// Congela la superficie dentro de la esfera: una placa de hielo (IceSheet) del tamano del corte de la esfera con el
        /// plano del agua, recortada a la pileta, que sostiene peso <paramref name="seconds"/> s y se derrite.
        /// </summary>
        public bool Freeze(Vector3 center, float radius, float seconds)
        {
            float dy = SurfaceY - center.y;
            if (seconds <= 0f || Mathf.Abs(dy) >= radius) return false;
            float r = Mathf.Sqrt(radius * radius - dy * dy);
            Bounds b = volume.bounds;
            float minX = Mathf.Max(center.x - r, b.min.x), maxX = Mathf.Min(center.x + r, b.max.x);
            float minZ = Mathf.Max(center.z - r, b.min.z), maxZ = Mathf.Min(center.z + r, b.max.z);
            if (maxX - minX < 0.05f || maxZ - minZ < 0.05f) return false;
            var top = new Vector3((minX + maxX) * 0.5f, SurfaceY, (minZ + maxZ) * 0.5f);
            AddRipple(top, 0.5f);
            return IceSheet.Create(top, (maxX - minX) * 0.5f, (maxZ - minZ) * 0.5f, IceSheet.DefaultThickness, seconds) != null;
        }

        public void AddRipple(Vector3 at, float strength)
        {
            ripples[nextRipple] = new Vector4(at.x, at.z, Time.timeSinceLevelLoad, Mathf.Clamp01(strength));
            nextRipple = (nextRipple + 1) % MaxRipples;
            if (surface == null) return;
            surface.GetPropertyBlock(block);
            block.SetVectorArray(RipplesId, ripples);
            block.SetFloat(RippleCountId, MaxRipples);
            surface.SetPropertyBlock(block);
        }

        public void Splash(Vector3 at, float strength)
        {
            at.y = SurfaceY;
            AddRipple(at, strength);
            Splashed?.Invoke(at, strength);
            WaterEffects.Burst(splash, at, Mathf.RoundToInt(12f + 30f * strength), 1.5f + 2f * strength);
        }

        // ---------------------------------------------------------------- cuerpos

        private void OnTriggerEnter(Collider other)
        {
            var rb = other.attachedRigidbody;
            // Los cinemáticos también se anotan (FixedUpdate los saltea): lo que entra en la mano o manejado por la red y se suelta
            // adentro no tiene otro OnTriggerEnter, y antes se quedaba sin flotar ni corriente hasta salir y volver a entrar.
            if (rb == null) return;
            for (int i = 0; i < bodyCount; i++)
            {
                if (bodies[i] != rb) continue;
                bodyColliderCounts[i] = WaterMath.AddBodyCollider(bodyColliderCounts[i]);
                bodyColliders[i] = other;
                return;
            }
            if (bodyCount >= MaxBodies) return;
            bodies[bodyCount] = rb;
            bodyColliders[bodyCount] = other;
            bodyColliderCounts[bodyCount] = 1;
            bodyCount++;
            if (rb.isKinematic) return;
            float speed = -rb.linearVelocity.y;
            if (speed > splashSpeed) Splash(rb.worldCenterOfMass, Mathf.Clamp01(speed / 8f) * Mathf.Clamp(rb.mass, 0.3f, 2f));
        }

        private void OnTriggerExit(Collider other)
        {
            var rb = other.attachedRigidbody;
            for (int i = 0; rb != null && i < bodyCount; i++)
            {
                if (bodies[i] != rb) continue;
                bodyColliderCounts[i] = WaterMath.RemoveBodyCollider(bodyColliderCounts[i]);
                if (bodyColliderCounts[i] > 0) return;
                bodyCount--;
                bodies[i] = bodies[bodyCount];
                bodyColliders[i] = bodyColliders[bodyCount];
                bodyColliderCounts[i] = bodyColliderCounts[bodyCount];
                bodies[bodyCount] = null;
                bodyColliders[bodyCount] = null;
                bodyColliderCounts[bodyCount] = 0;
                return;
            }
        }

        private void FixedUpdate()
        {
            for (int i = bodyCount - 1; i >= 0; i--)
            {
                var rb = bodies[i];
                var col = bodyColliders[i];
                if (rb != null && rb.isKinematic && rb.gameObject.activeInHierarchy) continue; // sigue adentro: vuelve a flotar al soltarlo
                if (rb == null || !rb.gameObject.activeInHierarchy)
                {
                    bodyCount--;
                    bodies[i] = bodies[bodyCount];
                    bodyColliders[i] = bodyColliders[bodyCount];
                    bodyColliderCounts[i] = bodyColliderCounts[bodyCount];
                    bodies[bodyCount] = null;
                    bodyColliders[bodyCount] = null;
                    bodyColliderCounts[bodyCount] = 0;
                    continue;
                }
                if (col == null || !col.enabled) continue;
                float submerged = Submerged(col.bounds);
                if (submerged <= 0f) continue;
                float buoyancy = BuoyancyOf(rb);
                // Empuje de Arquimedes simplificado + arrastre (el agua frena y estabiliza).
                rb.AddForce(-Physics.gravity * buoyancy * submerged, ForceMode.Acceleration);
                rb.AddForce(-rb.linearVelocity * waterDrag * submerged, ForceMode.Acceleration);
                rb.AddTorque(-rb.angularVelocity * waterDrag * 0.5f * submerged, ForceMode.Acceleration);
                // fisica30: corriente del arroyo y del lago (empuja al jugador y a lo que flota hacia el fin del lago) y arrastre del chorro de agua.
                Vector3 flow = WaterCurrentMath.Flow(rb.worldCenterOfMass);
                if (flow.sqrMagnitude > 1e-4f) rb.AddForce(WaterCurrentMath.Acceleration(flow, rb.linearVelocity, submerged), ForceMode.Acceleration);
                if (agitation > 0.05f) rb.AddForce(spellFlow * (SpellCurrentAcceleration * agitation * submerged), ForceMode.Acceleration);
            }
        }

        private float BuoyancyOf(Rigidbody rb)
        {
            var reactive = rb.GetComponent<ElementReactive>();
            bool hasProfile = reactive != null && reactive.Profile != null;
            float profileBuoyancy = hasProfile ? reactive.Profile.buoyancy : 0f;
            return WaterMath.EffectiveBuoyancy(hasProfile, profileBuoyancy, rb.mass, defaultBuoyancy);
        }

        // ---------------------------------------------------------------- hechizos

        private void Update()
        {
            UpdateSurfaceReaction(Time.deltaTime);
            if (Time.time < nextProbe) return;
            nextProbe = Time.time + spellProbeInterval;
            ProbeSpells();
        }

        /// <summary>
        /// fisica30: la superficie reacciona al agua que le cae: olas mas altas y anillos mas anchos (propiedades del bloque, sin tocar el
        /// material), y la malla sube un poco mientras cae el chorro y vuelve a bajar. En reposo no hace nada (costo cero).
        /// </summary>
        private void UpdateSurfaceReaction(float dt)
        {
            bool driven = Time.time - lastHitTime < HitHold;
            float target = driven ? hitExposure : 0f;
            float before = agitation, beforeLevel = level;
            agitation = Mathf.MoveTowards(agitation, target, dt * (target > agitation ? AgitationRise : AgitationFall));
            level = driven ? Mathf.Min(LevelRiseMax, level + LevelRiseSpeed * hitExposure * dt) : Mathf.Max(0f, level - LevelFallSpeed * dt);
            if (!visualDirty && agitation == before && level == beforeLevel) return;
            visualDirty = agitation > 0f || level > 0f;
            if (surface == null) return;
            surface.GetPropertyBlock(block);
            block.SetFloat(WaveHeightId, baseWaveHeight * (1f + WaveGain * agitation));
            block.SetFloat(WaveSpeedId, baseWaveSpeed * (1f + WaveSpeedGain * agitation));
            block.SetFloat(RippleWidthId, baseRippleWidth * (1f + RippleWidthGain * agitation));
            surface.SetPropertyBlock(block);
            // La fuente del duelo usa como superficie el mismo cubo del volumen (DuelArena.BuildFountain): moverla levantaba el agua
            // entera y su trigger. Y un collider estático no se toca si la altura no cambió (PhysX lo reconstruye).
            if (!surface.isPartOfStaticBatch && surface.transform != transform)
            {
                Transform t = surface.transform;
                Vector3 p = t.position;
                float y = baseSurfaceY + level;
                if (p.y != y) { p.y = y; t.position = p; }
            }
        }

        /// <summary>Busca donde los hechizos tocan la superficie: ondas, vapor (fuego) y succion (agua + pull).</summary>
        private void ProbeSpells()
        {
            var fields = MagicField.Active;
            Bounds water = volume.bounds;
            for (int f = 0; f < fields.Count; f++)
            {
                var field = fields[f];
                Vector3 origin = field.Frame.Origin;
                // Punto de la superficie mas cercano al sello.
                Vector3 closest = new Vector3(Mathf.Clamp(origin.x, water.min.x, water.max.x), SurfaceY, Mathf.Clamp(origin.z, water.min.z, water.max.z));
                float distance = Vector3.Distance(origin, closest);
                if (distance > field.ReachRadius) continue;

                if (field.Element == ElementType.Water && field.HasIntake)
                {
                    Intake(field, closest, distance);
                    continue;
                }

                // Un hechizo que toca el agua: buscar el punto de la superficie con mas exposicion.
                Vector3 best = closest;
                float bestExposure = field.ExposureAt(closest);

                // Proyeccion de la direccion principal del hechizo sobre el plano del agua (FIS-07).
                if (WaterMath.RaycastHorizontalPlane(origin, field.MainDirection, SurfaceY, field.ReachRadius, out Vector3 hit)
                    && hit.x >= water.min.x && hit.x <= water.max.x && hit.z >= water.min.z && hit.z <= water.max.z)
                {
                    float hitExp = field.ExposureAt(hit);
                    if (hitExp > bestExposure) { bestExposure = hitExp; best = hit; }
                }
                // agua29: el chorro de agua cae en arco; se prueba donde el arco cruza la superficie.
                if (field.HasWaterArc && field.Arc.CrossHeight(SurfaceY, out Vector3 arcHit)
                    && arcHit.x >= water.min.x && arcHit.x <= water.max.x && arcHit.z >= water.min.z && arcHit.z <= water.max.z)
                {
                    float arcExp = field.ExposureAt(arcHit);
                    if (arcExp > bestExposure) { bestExposure = arcExp; best = arcHit; }
                }

                Vector3 step = water.size / 4f;
                for (int x = 1; x <= 3; x++)
                for (int z = 1; z <= 3; z++)
                {
                    var p = new Vector3(water.min.x + step.x * x, SurfaceY, water.min.z + step.z * z);
                    float e = field.ExposureAt(p);
                    if (e > bestExposure) { bestExposure = e; best = p; }
                }
                if (bestExposure <= 0.05f) continue;

                bool isWater = field.Element == ElementType.Water;
                // El agua se nota mas: el anillo sale mas fuerte, y la agitacion y el nivel de la superficie siguen al chorro (UpdateSurfaceReaction).
                AddRipple(best, isWater ? Mathf.Clamp01(bestExposure * 1.6f) : bestExposure);
                if (isWater)
                {
                    lastHitTime = Time.time;
                    hitExposure = Mathf.Max(hitExposure * 0.5f, Mathf.Clamp01(bestExposure * 1.4f));
                    Vector3 flat = Vector3.ProjectOnPlane(field.MainDirection, Vector3.up);
                    spellFlow = flat.sqrMagnitude > 1e-4f ? flat.normalized : Vector3.zero;
                }
                if (field.Element == ElementType.Fire)
                    WaterEffects.Burst(steam, best, Mathf.RoundToInt(6f + 20f * bestExposure), 1.2f);
                else
                    WaterEffects.Burst(splash, best, Mathf.RoundToInt(isWater ? 10f + 22f * bestExposure : 4f + 10f * bestExposure), 1f + 2f * bestExposure);
            }
        }

        private void Intake(MagicField field, Vector3 from, float distance)
        {
            if (stream == null) return;
            Vector3 to = field.Frame.Origin;
            Vector3 dir = (to - from) / Mathf.Max(distance, 1e-3f);
            // Cerca del agua el viaje es muy corto: duracion minima para que el chorro se vea (y mas lento).
            float lifetime = Mathf.Max(distance / intakeSpeed, MinIntakeLifetime);
            WaterEffects.Stream(stream, from, dir * (distance / lifetime), lifetime, 18);
            AddRipple(from, 0.6f);
        }
    }
}
