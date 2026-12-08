using UnityEngine;
using SpellSimulator.Output;
using SpellSimulator.Player;
using SpellSimulator.Rendering;

namespace SpellSimulator.World.Ambient
{
    /// <summary>
    /// Motitas amarillo clarito que suben de las baldosas brillantes (<see cref="GlowTile"/>), pedido de Tamara 2026-12-07:
    /// tenues siempre y un puñado mas mientras la baldosa brilla porque la pisaron. Un solo ParticleSystem en espacio mundo para
    /// todas las baldosas (Emit por baldosa, sin sistema por baldosa), con tope propio chico (<see cref="AmbientTileMath.Cap"/>,
    /// VR 20) y solo para las baldosas cerca del jugador. El tono sigue al tinte tenue de KI-195. Sin allocations por frame.
    /// </summary>
    public class AmbientTileMotes : MonoBehaviour
    {
        private const string MaterialPath = "VFX/LightOrb";
        /// <summary>Amarillo clarito, el mismo tono que el tinte de GlowTile (1,4; 1,34; 1,1) normalizado, apenas transparente.</summary>
        public static readonly Color MoteColor = new Color(1f, 0.95f, 0.76f, 0.6f);
        private const float RescanSeconds = 1f;

        private GlowTile[] tiles = new GlowTile[0];
        private Vector3[] centers = new Vector3[0];
        private Vector2[] halves = new Vector2[0];
        private float[] accumulators = new float[0];
        private ParticleSystem system;
        private float nextScan, nextBudgetCheck;
        private GraphicsQualityLevel budgetLevel;
        private bool budgetVr;
        private int scans;

        /// <summary>La instancia viva; null si la escena no tiene ambiente.</summary>
        public static AmbientTileMotes Current { get; private set; }

        /// <summary>Baldosas brillantes encontradas en la escena.</summary>
        public int Tiles => tiles.Length;
        /// <summary>True si el sistema de particulas se pudo armar (hay material).</summary>
        public bool Built => system != null;
        /// <summary>Tope actual de motitas vivas.</summary>
        public int MaxParticles => system != null ? system.main.maxParticles : 0;

        /// <summary>Tope que corresponde ahora (calidad elegida y VR).</summary>
        public static int CapNow => AmbientTileMath.Cap(GraphicsQuality.ParticleLevel, PlatformDetector.IsVR);

        private void OnEnable() => Current = this;
        private void OnDisable() { if (Current == this) Current = null; }

        private void Update()
        {
            // Las baldosas son de la escena: se buscan al arrancar y un par de veces mas (por si la escena termina de cargar despues).
            if (scans < 3 && Time.time >= nextScan) Scan();
            if (system == null) return;
            if (Time.time >= nextBudgetCheck)
            {
                nextBudgetCheck = Time.time + 2f;
                if (GraphicsQuality.ParticleLevel != budgetLevel || PlatformDetector.IsVR != budgetVr) ApplyCap(CapNow);
            }
            Transform viewer = AmbientWind.Viewer();
            if (viewer == null || tiles.Length == 0) return;

            Vector3 eye = viewer.position;
            float radius = PlatformDetector.IsVR ? AmbientTileMath.RadiusVr : AmbientTileMath.Radius;
            float r2 = radius * radius;
            float dt = Time.deltaTime;
            float scale = ParticleBudget.Scale;
            for (int i = 0; i < tiles.Length; i++)
            {
                Vector3 c = centers[i];
                float dx = c.x - eye.x, dz = c.z - eye.z;
                if (dx * dx + dz * dz > r2) { accumulators[i] = 0f; continue; }
                float level = tiles[i] != null ? tiles[i].Level : 0f;
                int n = AmbientTileMath.Accumulate(ref accumulators[i], AmbientTileMath.Rate(level, scale), dt, 3);
                for (int k = 0; k < n; k++) Emit(i, level);
            }
        }

        private void Emit(int i, float level)
        {
            Vector3 c = centers[i];
            Vector2 h = halves[i];
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            p.position = new Vector3(c.x + Random.Range(-h.x, h.x), c.y + 0.03f, c.z + Random.Range(-h.y, h.y));
            // Suben despacio y se abren un poco; al pisarla, un poco mas rapido y mas grandes.
            p.velocity = new Vector3(Random.Range(-0.04f, 0.04f), Random.Range(0.12f, 0.22f) * (1f + 0.6f * level), Random.Range(-0.04f, 0.04f));
            p.startSize = Random.Range(0.025f, 0.045f) * (1f + 0.5f * level);
            p.startLifetime = Random.Range(2.2f, 3.6f);
            p.startColor = MoteColor;
            system.Emit(p, 1);
        }

        private void Scan()
        {
            scans++;
            nextScan = Time.time + RescanSeconds;
            var found = Object.FindObjectsByType<GlowTile>(FindObjectsSortMode.None);
            if (found.Length == tiles.Length && system != null) return;
            tiles = found;
            centers = new Vector3[found.Length];
            halves = new Vector2[found.Length];
            accumulators = new float[found.Length];
            for (int i = 0; i < found.Length; i++)
            {
                Bounds b = found[i].TryGetComponent(out Collider col) ? col.bounds : new Bounds(found[i].transform.position, new Vector3(0.5f, 0.1f, 0.5f));
                // El trigger esta encima de la baldosa: la base de la caja es la cara de la piedra.
                centers[i] = new Vector3(b.center.x, b.min.y, b.center.z);
                halves[i] = new Vector2(b.extents.x * 0.8f, b.extents.z * 0.8f);
                accumulators[i] = Random.value;   // que no salgan todas juntas en el primer frame
            }
            if (system == null && found.Length > 0) system = MakeSystem();
        }

        /// <summary>Pone el tope (lo usa tambien el smoke para probar el de VR).</summary>
        public void ApplyCap(int cap)
        {
            budgetLevel = GraphicsQuality.ParticleLevel;
            budgetVr = PlatformDetector.IsVR;
            if (system == null) return;
            var main = system.main;
            main.maxParticles = cap;
        }

        private ParticleSystem MakeSystem()
        {
            var material = Resources.Load<Material>(MaterialPath);
            if (material == null) return null;
            var go = new GameObject("TileMotes");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.gravityModifier = 0f;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = CapNow;
            var emission = ps.emission;
            emission.enabled = false;   // solo Emit()
            var shape = ps.shape;
            shape.enabled = false;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.08f;
            noise.frequency = 0.6f;
            noise.scrollSpeed = 0.2f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            color.color = new ParticleSystem.MinMaxGradient(g);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.5f)));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ElementVfx.ConfigureFlipbook(ps, material);
            budgetLevel = GraphicsQuality.ParticleLevel;
            budgetVr = PlatformDetector.IsVR;
            ps.Play();
            return ps;
        }
    }
}
