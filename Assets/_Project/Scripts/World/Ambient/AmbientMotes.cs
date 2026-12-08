using UnityEngine;
using SpellSimulator.Output;
using SpellSimulator.Player;
using SpellSimulator.Rendering;
using SpellSimulator.World.Map;

namespace SpellSimulator.World.Ambient
{
    /// <summary>
    /// Particulas de ambiente (pedido de Tamara 2026-12-07, intensidad media): polen y motas doradas al sol alrededor del
    /// jugador en la pradera, petalos y alguna plumita que trae cada rafaga de <see cref="AmbientWind"/>, polvo en la luz bajo
    /// la pergola del Archivo y en la puerta de la torre, y luciernagas tenues en la orilla del lago. Un ParticleSystem
    /// por capa en espacio mundo; el polen sigue al jugador y se apaga fuera de la pradera y dentro de la torre. El tope de
    /// particulas de todas las capas sale de <see cref="AmbientWindMath.ParticleCap"/> (Alta 300, Media 150, Baja 100,
    /// VR 90) y se reaplica si cambia la calidad. Sin allocations por frame.
    /// </summary>
    public class AmbientMotes : MonoBehaviour
    {
        public enum Layer { Pollen, Petals, Feathers, Dust, Fireflies }

        /// <summary>Pradera: centro y radios (m) donde las capas valen 1 y donde ya se apagaron.</summary>
        public static readonly Vector2 MeadowCenter = new Vector2(8f, -8f);
        public const float MeadowInner = 40f, MeadowOuter = 55f, TowerInside = 6.5f;
        private const string PollenMaterialPath = "VFX/LightOrb";

        private static readonly float[] Weights = { 0.47f, 0.22f, 0.06f, 0.14f, 0.11f };
        /// <summary>Luciernagas: se ven a menos de FireflyInner m de la orilla del lago y se apagan a FireflyOuter m.</summary>
        public const float FireflyInner = 14f, FireflyOuter = 26f, ShoreMargin = 1.08f;
        private static readonly Color FireflyColor = new Color(0.78f, 1f, 0.42f, 0.8f);
        /// <summary>Polvo en la luz: bajo la pergola del Archivo y en la puerta de la torre (radios donde vale 1 y donde se apaga).</summary>
        public const float ArchiveDustInner = 18f, ArchiveDustOuter = 30f, DoorDustInner = 10f, DoorDustOuter = 20f;
        private static readonly Color DustColor = new Color(1f, 0.95f, 0.82f, 0.55f);
        private static readonly Color PollenColor = new Color(1f, 0.85f, 0.45f, 0.75f);
        private static readonly Color[] PetalColors =
        {
            new Color(1f, 0.97f, 0.92f), new Color(1f, 0.78f, 0.84f), new Color(1f, 0.9f, 0.55f), new Color(0.85f, 0.8f, 1f)
        };
        private static readonly Color FeatherColor = new Color(0.98f, 0.96f, 0.9f);

        private readonly ParticleSystem[] systems = new ParticleSystem[5];
        private readonly int[] caps = new int[5];
        private float fireflyZone;
        private Vector3 archiveDust, doorDust;
        private float dustZone;
        private Material pollenMaterial;
        private int lastGust = -1, petalsPending, feathersPending;
        private float nextBudgetCheck, nextEmit;
        private GraphicsQualityLevel budgetLevel;
        private bool budgetVr, built;
        private float zone;

        /// <summary>La instancia viva; null si la escena no tiene ambiente.</summary>
        public static AmbientMotes Current { get; private set; }

        /// <summary>Peso actual de la pradera (0..1) en la posicion del jugador.</summary>
        public float MeadowWeight => zone;
        /// <summary>Peso actual del polvo (Archivo o puerta de la torre, el mas cercano).</summary>
        public float DustWeight => dustZone;
        /// <summary>Peso actual de las luciernagas (cerca de la orilla del lago).</summary>
        public float FireflyWeight => fireflyZone;
        /// <summary>Cantidad de capas armadas (las que tienen material).</summary>
        public int BuiltLayers { get; private set; }

        /// <summary>Suma de los topes (maxParticles) de todas las capas: nunca pasa el tope de la calidad/plataforma.</summary>
        public int TotalMaxParticles
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < systems.Length; i++) if (systems[i] != null) sum += systems[i].main.maxParticles;
                return sum;
            }
        }

        /// <summary>Tope que corresponde ahora (calidad elegida y VR).</summary>
        public static int CapNow => AmbientWindMath.ParticleCap(GraphicsQuality.ParticleLevel, PlatformDetector.IsVR);

        private void OnEnable() => Current = this;
        private void OnDisable() { if (Current == this) Current = null; }

        private void Update()
        {
            if (!built) Build();
            if (Time.time >= nextBudgetCheck)
            {
                nextBudgetCheck = Time.time + 2f;
                if (GraphicsQuality.ParticleLevel != budgetLevel || PlatformDetector.IsVR != budgetVr) ApplyCap(CapNow);
            }
            var wind = AmbientWind.Current;
            Transform viewer = AmbientWind.Viewer();
            if (wind == null || viewer == null) return;

            Vector3 eye = viewer.position;
            float dMeadow = Vector2.Distance(new Vector2(eye.x, eye.z), MeadowCenter);
            float dTower = Vector2.Distance(new Vector2(eye.x, eye.z), ValleyShape.TowerCenter);
            zone = AmbientWindMath.ZoneWeight(dMeadow, MeadowInner, MeadowOuter) * (dTower < TowerInside ? 0f : 1f);

            UpdatePollen(eye, wind);
            UpdateDust(eye);
            UpdateFireflies(eye);
            if (wind.GustCount != lastGust)
            {
                lastGust = wind.GustCount;
                if (zone > 0.05f)
                {
                    petalsPending = Mathf.RoundToInt(Random.Range(6, 12) * zone * ParticleBudget.Scale);
                    feathersPending = Random.value < 0.6f * zone ? 1 : 0;
                }
            }
            // La rafaga suelta sus petalos de a poco (uno cada ~0.15 s), no todos en el mismo frame.
            if ((petalsPending > 0 || feathersPending > 0) && Time.time >= nextEmit)
            {
                nextEmit = Time.time + 0.15f;
                if (petalsPending > 0) { EmitCarried(Layer.Petals, eye, wind); petalsPending--; }
                else { EmitCarried(Layer.Feathers, eye, wind); feathersPending--; }
            }
        }

        private void UpdatePollen(Vector3 eye, AmbientWind wind)
        {
            var ps = systems[(int)Layer.Pollen];
            if (ps == null) return;
            ps.transform.position = eye + Vector3.up * 0.3f;
            var emission = ps.emission;
            // Vivas ~80 % del tope con vida media de 7.5 s.
            emission.rateOverTime = zone > 0.01f ? caps[(int)Layer.Pollen] * 0.8f / 7.5f * zone : 0f;
            var vel = ps.velocityOverLifetime;
            Vector3 drift = wind.Direction * (wind.Speed * 0.3f);
            vel.x = new ParticleSystem.MinMaxCurve(drift.x);
            vel.z = new ParticleSystem.MinMaxCurve(drift.z);
        }

        /// <summary>Polvo dorado que flota en la luz: la caja de emision va a la zona mas cercana (Archivo o puerta de la torre).</summary>
        private void UpdateDust(Vector3 eye)
        {
            var ps = systems[(int)Layer.Dust];
            if (ps == null) return;
            float a = AmbientWindMath.ZoneWeight(Vector2.Distance(new Vector2(eye.x, eye.z), new Vector2(archiveDust.x, archiveDust.z)), ArchiveDustInner, ArchiveDustOuter);
            float d = AmbientWindMath.ZoneWeight(Vector2.Distance(new Vector2(eye.x, eye.z), new Vector2(doorDust.x, doorDust.z)), DoorDustInner, DoorDustOuter);
            bool archive = a >= d;
            dustZone = archive ? a : d;
            ps.transform.position = archive ? archiveDust : doorDust;
            var shape = ps.shape;
            shape.scale = archive ? new Vector3(13f, 2.6f, 13f) : new Vector3(2.6f, 2.2f, 2.2f);
            var emission = ps.emission;
            float alive = caps[(int)Layer.Dust] * (archive ? 0.8f : 0.45f);
            emission.rateOverTime = dustZone > 0.01f ? alive / 6.5f * dustZone : 0f;
        }

        /// <summary>Luciernagas tenues en la orilla del lago: la caja de emision va al punto de la orilla mas cercano al jugador.</summary>
        private void UpdateFireflies(Vector3 eye)
        {
            var ps = systems[(int)Layer.Fireflies];
            if (ps == null) return;
            Vector2 shore = AmbientWindMath.LakeShorePoint(ValleyShape.LakeCenter, ValleyShape.LakeRadii, new Vector2(eye.x, eye.z), ShoreMargin);
            fireflyZone = AmbientWindMath.ZoneWeight(Vector2.Distance(new Vector2(eye.x, eye.z), shore), FireflyInner, FireflyOuter);
            float ground = Mathf.Max(ValleyShape.Height(shore.x, shore.y), ValleyShape.WaterLevel);
            ps.transform.position = new Vector3(shore.x, ground + 1.1f, shore.y);
            var emission = ps.emission;
            emission.rateOverTime = fireflyZone > 0.01f ? caps[(int)Layer.Fireflies] * 0.8f / 7f * fireflyZone : 0f;
        }

        /// <summary>Un petalo o una pluma que nace viento arriba del jugador y cruza llevado por la rafaga.</summary>
        private void EmitCarried(Layer layer, Vector3 eye, AmbientWind wind)
        {
            var ps = systems[(int)layer];
            if (ps == null) return;
            Vector3 dir = wind.Direction;
            Vector3 side = new Vector3(-dir.z, 0f, dir.x);
            bool feather = layer == Layer.Feathers;
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            p.position = eye - dir * Random.Range(6f, 9f) + side * Random.Range(-5f, 5f) + Vector3.up * Random.Range(0.5f, 3f);
            p.velocity = dir * (wind.Speed * Random.Range(0.8f, 1.2f) * (feather ? 0.7f : 1f)) + Vector3.up * Random.Range(0f, 0.5f);
            p.startSize = feather ? Random.Range(0.1f, 0.14f) : Random.Range(0.06f, 0.1f);
            p.startColor = feather ? FeatherColor : PetalColors[Random.Range(0, PetalColors.Length)];
            p.startLifetime = feather ? Random.Range(8f, 11f) : Random.Range(5f, 8f);
            p.rotation = Random.Range(0f, 360f);
            p.angularVelocity = feather ? Random.Range(-40f, 40f) : Random.Range(-220f, 220f);
            ps.Emit(p, 1);
        }

        /// <summary>Reparte <paramref name="cap"/> entre las capas (lo usa tambien el smoke para probar el tope de VR).</summary>
        public void ApplyCap(int cap)
        {
            budgetLevel = GraphicsQuality.ParticleLevel;
            budgetVr = PlatformDetector.IsVR;
            AmbientWindMath.Split(cap, Weights, caps);
            for (int i = 0; i < systems.Length; i++)
            {
                if (systems[i] == null) continue;
                var main = systems[i].main;
                main.maxParticles = caps[i];
            }
        }

        private void Build()
        {
            built = true;
            pollenMaterial = Resources.Load<Material>(PollenMaterialPath);
            var leaves = AmbientLeaves.Current;
            Material leaf = leaves != null ? leaves.LeafMaterial : null;
            AmbientWindMath.Split(CapNow, Weights, caps);
            if (pollenMaterial != null)
            {
                systems[(int)Layer.Pollen] = MakePollen();
                systems[(int)Layer.Dust] = MakeDust();
                systems[(int)Layer.Fireflies] = MakeFireflies();
            }
            Vector2 ac = ValleyShape.ArchiveCenter;
            archiveDust = new Vector3(ac.x, ValleyShape.Height(ac.x, ac.y) + 1.8f, ac.y);
            var door = GameObject.Find("TowerDoor");
            Vector2 tc = ValleyShape.TowerCenter;
            Vector3 towerAxis = new Vector3(tc.x, 0f, tc.y);
            if (door != null)
            {
                Vector3 dp = door.transform.position;
                Vector3 outward = new Vector3(dp.x - towerAxis.x, 0f, dp.z - towerAxis.z).normalized;
                doorDust = dp + outward * 1.2f + Vector3.up * 1.4f;
            }
            else doorDust = new Vector3(tc.x, ValleyShape.Height(tc.x, tc.y) + 2.8f, tc.y - 8f);
            if (leaf != null)
            {
                systems[(int)Layer.Petals] = MakeCarried("Petals", leaf, 0.04f, 0.9f);
                systems[(int)Layer.Feathers] = MakeCarried("Feathers", leaf, 0.008f, 1.4f);
            }
            int n = 0;
            for (int i = 0; i < systems.Length; i++) if (systems[i] != null) n++;
            BuiltLayers = n;
            ApplyCap(CapNow);
        }

        private ParticleSystem NewSystem(string name, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        private ParticleSystem MakePollen()
        {
            var ps = NewSystem("Pollen", pollenMaterial);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.07f);
            main.startColor = PollenColor;
            main.gravityModifier = 0f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(22f, 4f, 22f);
            shape.position = new Vector3(0f, 1.2f, 0f);
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0f);
            vel.y = new ParticleSystem.MinMaxCurve(0.015f);
            vel.z = new ParticleSystem.MinMaxCurve(0f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.25f;
            noise.frequency = 0.3f;
            noise.scrollSpeed = 0.15f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            var color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(FadeInOut(0.2f, 0.75f));
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            // Titila apenas (motas al sol).
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.8f), new Keyframe(0.3f, 1.1f), new Keyframe(0.6f, 0.85f), new Keyframe(1f, 1f)));
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            ElementVfx.ConfigureFlipbook(ps, pollenMaterial);
            ps.Play();
            return ps;
        }

        private ParticleSystem MakeDust()
        {
            var ps = NewSystem("Dust", pollenMaterial);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.04f);
            main.startColor = DustColor;
            main.gravityModifier = 0f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(13f, 2.6f, 13f);
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.12f;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.08f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            var color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(FadeInOut(0.25f, 0.7f));
            ps.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.Billboard;
            ElementVfx.ConfigureFlipbook(ps, pollenMaterial);
            ps.Play();
            return ps;
        }

        private ParticleSystem MakeFireflies()
        {
            var ps = NewSystem("Fireflies", pollenMaterial);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.08f);
            main.startColor = FireflyColor;
            main.gravityModifier = 0f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(12f, 1.6f, 12f);
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.45f;
            noise.frequency = 0.2f;
            noise.scrollSpeed = 0.12f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            var color = ps.colorOverLifetime;
            color.enabled = true;
            // Titilan: se prenden y se apagan tres veces en la vida (8 claves de alfa, el maximo del Gradient).
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.15f, 0.28f), new GradientAlphaKey(1f, 0.42f),
                    new GradientAlphaKey(0.1f, 0.58f), new GradientAlphaKey(0.9f, 0.72f), new GradientAlphaKey(0.15f, 0.88f), new GradientAlphaKey(0f, 1f)
                });
            color.color = new ParticleSystem.MinMaxGradient(g);
            ps.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.Billboard;
            ElementVfx.ConfigureFlipbook(ps, pollenMaterial);
            ps.Play();
            return ps;
        }

        private ParticleSystem MakeCarried(string name, Material leaf, float gravity, float flutter)
        {
            var ps = NewSystem(name, leaf);
            var main = ps.main;
            main.gravityModifier = gravity;
            main.startColor = Color.white;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = flutter;
            noise.frequency = 0.35f;
            noise.scrollSpeed = 0.4f;
            noise.octaveCount = 2;
            noise.quality = ParticleSystemNoiseQuality.Low;
            var color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(FadeInOut(0.08f, 0.8f));
            ElementVfx.ConfigureFlipbook(ps, leaf);
            ps.Play();
            return ps;
        }

        private static Gradient FadeInOut(float inEnd, float outStart)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, inEnd), new GradientAlphaKey(1f, outStart), new GradientAlphaKey(0f, 1f) });
            return g;
        }
    }
}
