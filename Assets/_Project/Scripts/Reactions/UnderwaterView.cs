using SpellSimulator.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Efecto al meter la cabeza en el agua (Docs/AGUA_BAJO_AGUA_PROPUESTA.md, aprobada por Tamara el 2026-12-07), en PC y Quest:
    /// niebla azul por profundidad (la niebla lineal de la escena, sin pase extra), burbujas alrededor de la cabeza, sonido apagado
    /// (pasa-bajos en el AudioListener) y la superficie vista desde abajo, celeste y brillante (cara de atras de cada superficie de agua).
    /// Las causticas y el vaiven de luz son solo de PC y van en el tinte (<c>UnderwaterTint.shader</c>). Se arma solo al cargar la escena;
    /// sin agua cerca no hace nada. Sin allocations por frame.
    /// </summary>
    public sealed class UnderwaterView : MonoBehaviour
    {
        public const string UndersideMaterialPath = "VFX/WaterUnderside";

        public static UnderwaterView Current { get; private set; }
        /// <summary>Solo pruebas (smoke): si tiene valor, se usa en vez de la posicion de la camara.</summary>
        public static Vector3? ForceEye;

        /// <summary>Fundido actual (0 = afuera, 1 = adentro). Lo lee el smoke.</summary>
        public float Blend { get; private set; }
        /// <summary>Profundidad de la cámara bajo la superficie (m), 0 afuera.</summary>
        public float Depth { get; private set; }
        public bool Submerged => Blend > 0f;
        public int UndersideCount => undersideCount;
        public bool UndersideVisible => undersideCount > 0 && undersides[0] != null && undersides[0].enabled;
        public ParticleSystem Bubbles => bubbles;
        public AudioLowPassFilter LowPass => lowPass;

        private const int MaxUndersides = 8;
        private readonly MeshRenderer[] undersides = new MeshRenderer[MaxUndersides];
        private int undersideCount;
        private int lastWaterCount = -1;
        private Material undersideMaterial;

        private ParticleSystem bubbles;
        private float bubbleDebt;
        private AudioLowPassFilter lowPass;

        private bool saved;
        private bool savedFog;
        private FogMode savedMode;
        private Color savedColor;
        private float savedStart, savedEnd;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Current != null) return;
            var go = new GameObject("UnderwaterView");
            DontDestroyOnLoad(go);
            Current = go.AddComponent<UnderwaterView>();
        }

        private void OnDestroy()
        {
            Restore();
            if (Current == this) Current = null;
        }

        private void LateUpdate()
        {
            Camera cam = Camera.main;
            float target = 0f, depth = 0f;
            if (cam != null)
            {
                Vector3 eye = ForceEye ?? cam.transform.position;
                var bodies = WaterVolume.All;
                for (int i = 0; i < bodies.Count; i++)
                {
                    WaterVolume w = bodies[i];
                    if (w == null || !w.isActiveAndEnabled || !w.Contains(eye)) continue;
                    float d = UnderwaterMath.Depth(eye.y, w.SurfaceY);
                    if (d > depth) depth = d;
                }
                if (depth > 0f) target = 1f;
            }
            Blend = UnderwaterMath.Step(Blend, target, Time.unscaledDeltaTime);
            if (depth > 0f) Depth = depth;
            else if (Blend <= 0f) Depth = 0f;

            if (Blend > 0f) Apply(cam);
            else if (saved) Restore();
        }

        private void Apply(Camera cam)
        {
            bool vr = PlatformDetector.IsVR;
            if (!saved)
            {
                saved = true;
                savedFog = RenderSettings.fog;
                savedMode = RenderSettings.fogMode;
                savedColor = RenderSettings.fogColor;
                savedStart = RenderSettings.fogStartDistance;
                savedEnd = RenderSettings.fogEndDistance;
                EnsureUndersides();
                SetUndersides(true);
            }
            // Niebla lineal (el modo de la escena: las builds solo traen las variantes de niebla que usa la escena).
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            float b = Blend;
            RenderSettings.fogColor = Color.Lerp(savedColor, UnderwaterMath.FogColor(Depth), b);
            RenderSettings.fogStartDistance = UnderwaterMath.Mix(savedFog ? savedStart : 0f, 0f, b);
            RenderSettings.fogEndDistance = UnderwaterMath.Mix(savedFog ? savedEnd : 500f, UnderwaterMath.FogEnd(Depth, vr), b);

            if (cam != null)
            {
                EnsureBubbles(cam, vr);
                EmitBubbles(cam.transform, vr);
                EnsureLowPass();
            }
            if (lowPass != null)
            {
                lowPass.enabled = true;
                lowPass.cutoffFrequency = UnderwaterMath.Cutoff(b);
            }
        }

        private void Restore()
        {
            if (!saved) return;
            saved = false;
            RenderSettings.fog = savedFog;
            RenderSettings.fogMode = savedMode;
            RenderSettings.fogColor = savedColor;
            RenderSettings.fogStartDistance = savedStart;
            RenderSettings.fogEndDistance = savedEnd;
            SetUndersides(false);
            if (lowPass != null) lowPass.enabled = false;
            bubbleDebt = 0f;
        }

        // ------------------------------------------------------------ superficie vista desde abajo

        private void EnsureUndersides()
        {
            if (lastWaterCount == WaterVolume.All.Count && undersideCount > 0) return;
            lastWaterCount = WaterVolume.All.Count;
            if (undersideMaterial == null) undersideMaterial = Resources.Load<Material>(UndersideMaterialPath);
            if (undersideMaterial == null) return;
            for (int i = 0; i < undersideCount; i++) if (undersides[i] != null) Destroy(undersides[i].gameObject);
            undersideCount = 0;
            var bodies = WaterVolume.All;
            for (int i = 0; i < bodies.Count && undersideCount < MaxUndersides; i++)
            {
                Renderer surface = bodies[i] != null ? bodies[i].SurfaceRenderer : null;
                if (surface == null || !surface.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
                var go = new GameObject("Underside");
                go.transform.SetParent(surface.transform, false);
                go.layer = surface.gameObject.layer;
                go.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = undersideMaterial;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.enabled = false;
                undersides[undersideCount++] = r;
            }
        }

        private void SetUndersides(bool on)
        {
            for (int i = 0; i < undersideCount; i++) if (undersides[i] != null) undersides[i].enabled = on;
        }

        // ------------------------------------------------------------ burbujas

        private void EnsureBubbles(Camera cam, bool vr)
        {
            if (bubbles != null) return;
            var output = FindFirstObjectByType<Output.SpellOutputController>();
            Output.ElementLook look = output != null ? output.LookFor(Compiler.ElementType.Water, null) : null;
            if (look == null || look.material == null) return;
            bubbles = WaterEffects.Create("UnderwaterBubbles", transform, look, 2.2f, -0.08f);
            var main = bubbles.main;
            main.maxParticles = UnderwaterMath.MaxBubbles(vr);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.035f);
            var col = bubbles.colorOverLifetime;
            col.color = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.97f, 1f, 0.85f));
        }

        private void EmitBubbles(Transform head, bool vr)
        {
            if (bubbles == null) return;
            bubbleDebt += UnderwaterMath.BubbleRate(vr) * Blend * Time.deltaTime;
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            while (bubbleDebt >= 1f)
            {
                bubbleDebt -= 1f;
                Vector3 offset = head.forward * Random.Range(0.25f, 0.9f) + Random.insideUnitSphere * 0.45f + Vector3.down * 0.35f;
                p.position = head.position + offset;
                p.velocity = new Vector3(Random.Range(-0.05f, 0.05f), Random.Range(0.25f, 0.5f), Random.Range(-0.05f, 0.05f));
                bubbles.Emit(p, 1);
            }
        }

        // ------------------------------------------------------------ sonido

        private void EnsureLowPass()
        {
            if (lowPass != null) return;
            var listener = FindFirstObjectByType<AudioListener>();
            if (listener == null) return;
            if (!listener.TryGetComponent(out lowPass)) lowPass = listener.gameObject.AddComponent<AudioLowPassFilter>();
            lowPass.enabled = false;
        }
    }
}
