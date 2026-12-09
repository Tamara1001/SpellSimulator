using UnityEngine;
using SpellSimulator.Output;
using SpellSimulator.Rendering;

namespace SpellSimulator.World
{
    /// <summary>
    /// Hojas que de vez en cuando cruzan el mapa con el viento (solo ambiente, sin fisica ni gameplay). Cada
    /// <see cref="minInterval"/>-<see cref="maxInterval"/> s suelta una rafaga de hojas del lado del que viene el viento,
    /// a unos metros del jugador; viajan con el viento, giran y caen despacio con ruido (aleteo). Un solo ParticleSystem
    /// en espacio mundo y Emit con EmitParams: sin allocations por frame. En VR (y calidad baja) la rafaga escala con
    /// <see cref="ParticleBudget.Scale"/>.
    /// </summary>
    public class AmbientLeaves : MonoBehaviour
    {
        [SerializeField] private Material leafMaterial;
        [SerializeField, Tooltip("Direccion del viento dominante (XZ).")] private Vector3 windDirection = new Vector3(1f, 0f, 0.35f);
        [SerializeField] private float windSpeed = 2.6f;
        [SerializeField] private float minInterval = 5f, maxInterval = 12f;
        [SerializeField] private int minLeaves = 3, maxLeaves = 8;
        [SerializeField, Tooltip("Distancia (m) viento arriba desde el jugador donde nace la rafaga.")] private float upwindDistance = 9f;
        [SerializeField, Tooltip("Colores de las hojas (la textura es gris: el color sale de aca).")]
        private Color[] palette =
        {
            new Color(0.5f, 0.78f, 0.32f), new Color(0.68f, 0.84f, 0.3f), new Color(0.93f, 0.8f, 0.32f), new Color(0.95f, 0.6f, 0.28f)
        };

        private ParticleSystem system;
        private float nextGust;
        private Transform viewer;

        /// <summary>La instancia viva (una por mapa); null si el mapa no la tiene.</summary>
        public static AmbientLeaves Current { get; private set; }

        /// <summary>Material de las hojas (lo reusan los petalos y plumas de Ambient/AmbientMotes).</summary>
        public Material LeafMaterial => leafMaterial;

        private void OnEnable() => Current = this;
        private void OnDisable() { if (Current == this) Current = null; }

        private void Awake()
        {
            system = BuildSystem();
            nextGust = Time.time + Random.Range(1f, 3f);
        }

        private void Update()
        {
            if (system == null || Time.time < nextGust) return;
            nextGust = Time.time + Random.Range(minInterval, maxInterval);
            if (viewer == null)
            {
                var cam = Camera.main;
                if (cam == null) return;
                viewer = cam.transform;
            }
            // torre17: dentro de la torre (o pegado a ella) no hay rafaga: las hojas cruzaban paredes y pisos y se veian como
            // pastitos flotando en el tutorial (no tienen colision).
            if (AmbientLeavesMath.NearTower(viewer.position)) return;
            Gust(viewer.position);
        }

        /// <summary>Suelta una rafaga ahora (la usa tambien el harness para capturas).</summary>
        public void Gust(Vector3 around)
        {
            // Con el viento natural (Ambient/AmbientWind) las hojas siguen su direccion y su fuerza actuales.
            var natural = Ambient.AmbientWind.Current;
            Vector3 wind = AmbientLeavesMath.Flat(natural != null ? natural.Direction : windDirection);
            float speed = natural != null ? Mathf.Max(windSpeed, natural.Speed) : windSpeed;
            Vector3 origin = AmbientLeavesMath.GustOrigin(around, wind, upwindDistance, Random.Range(-6f, 6f), Random.Range(1.5f, 4f));
            int count = Mathf.Max(1, Mathf.RoundToInt(Random.Range(minLeaves, maxLeaves + 1) * ParticleBudget.Scale));
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                p.position = origin + Random.insideUnitSphere * 1.5f;
                p.velocity = wind * speed * Random.Range(0.75f, 1.25f) + Vector3.up * Random.Range(-0.1f, 0.4f);
                p.startSize = Random.Range(0.14f, 0.24f);
                p.startColor = palette.Length > 0 ? palette[Random.Range(0, palette.Length)] : Color.white;
                p.startLifetime = Random.Range(6f, 9f);
                p.rotation = Random.Range(0f, 360f);
                p.angularVelocity = Random.Range(-160f, 160f);
                system.Emit(p, 1);
            }
        }

        /// <summary>
        /// Hojas que suelta un arbol golpeado por el viento: salen de <paramref name="at"/> y viajan hacia <paramref name="direction"/>.
        /// Reusa el mismo ParticleSystem (Emit, tope de 64): sin objetos nuevos.
        /// </summary>
        public void Shed(Vector3 at, Vector3 direction, int count, float radius)
        {
            if (system == null || count <= 0) return;
            Vector3 wind = AmbientLeavesMath.Flat(direction);
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                p.position = at + Random.insideUnitSphere * radius;
                p.velocity = wind * windSpeed * Random.Range(1.2f, 2f) + Vector3.up * Random.Range(0.2f, 1.2f);
                p.startSize = Random.Range(0.14f, 0.24f);
                p.startColor = palette.Length > 0 ? palette[Random.Range(0, palette.Length)] : Color.white;
                p.startLifetime = Random.Range(3f, 6f);
                p.rotation = Random.Range(0f, 360f);
                p.angularVelocity = Random.Range(-200f, 200f);
                system.Emit(p, 1);
            }
        }

        private ParticleSystem BuildSystem()
        {
            if (leafMaterial == null) return null;
            var go = new GameObject("Leaves");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.maxParticles = 64;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.03f;
            main.startColor = Color.white;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;
            // Aleteo: ruido que empuja de costado y hacia arriba/abajo.
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 1.1f;
            noise.frequency = 0.35f;
            noise.scrollSpeed = 0.4f;
            noise.octaveCount = 2;
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            color.color = new ParticleSystem.MinMaxGradient(g);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = leafMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ElementVfx.ConfigureFlipbook(ps, leafMaterial);
            ps.Play();
            return ps;
        }
    }

    /// <summary>Cuentas puras de las rafagas de hojas (testeadas en EditMode).</summary>
    public static class AmbientLeavesMath
    {
        /// <summary>Radio (m) alrededor del centro de la torre sin rafagas de hojas: la base llega a 8,2 m y la rafaga nace a ~9 m.</summary>
        public const float TowerClearRadius = 12f;

        /// <summary>True si el punto (mundo) esta dentro de la torre o pegado a ella, a cualquier altura (torre17).</summary>
        public static bool NearTower(Vector3 position) =>
            Vector2.Distance(new Vector2(position.x, position.z), Map.ValleyShape.TowerCenter) < TowerClearRadius;

        /// <summary>Direccion horizontal normalizada (si es nula, +X).</summary>
        public static Vector3 Flat(Vector3 direction)
        {
            direction.y = 0f;
            return direction.sqrMagnitude > 1e-6f ? direction.normalized : Vector3.right;
        }

        /// <summary>Punto donde nace la rafaga: viento arriba del jugador, corrido de costado y a cierta altura.</summary>
        public static Vector3 GustOrigin(Vector3 player, Vector3 windFlat, float upwind, float side, float height)
        {
            Vector3 lateral = new Vector3(-windFlat.z, 0f, windFlat.x);
            return player - windFlat * upwind + lateral * side + Vector3.up * height;
        }
    }
}
