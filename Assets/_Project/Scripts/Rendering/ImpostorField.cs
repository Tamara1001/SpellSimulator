using UnityEngine;
using UnityEngine.Rendering;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// impostores (KI-253): apaga los árboles y rocas reales lejanos donde ya se ve su impostor (los que proyectan sombra pasan a «solo
    /// sombra»; los demás, <see cref="Renderer.forceRenderingOff"/>; ninguno pisa el <see cref="Renderer.enabled"/> del fuego ni de las
    /// reacciones), y pone los globales del shader
    /// <c>SpellSimulator/Impostor</c> según la calidad. Lo arma el MapBuilder (ImpostorSetup) bajo <c>Map/Impostors</c>; los datos de
    /// cada objeto quedan serializados. Revisa unos cientos de objetos por cuadro (sin allocations).
    /// <para>Sin este componente activo (Editor fuera de Play, escena sin impostores) los globales valen 0: el shader no dibuja ningún
    /// impostor y los reales quedan prendidos, así que nunca falta nada.</para>
    /// </summary>
    public sealed class ImpostorField : MonoBehaviour
    {
        /// <summary>Centro (mundo) y radio (m) de cada objeto con impostor.</summary>
        [SerializeField] private Vector3[] centers = new Vector3[0];
        [SerializeField] private float[] radii = new float[0];
        /// <summary>Renderers reales de cada objeto: <c>renderers[first[i] .. first[i] + count[i]]</c>.</summary>
        [SerializeField] private int[] first = new int[0];
        [SerializeField] private int[] count = new int[0];
        [SerializeField] private Renderer[] renderers = new Renderer[0];

        private const int ChecksPerFrame = 128;

        private static readonly int StartId = Shader.PropertyToID("_ImpostorStart");
        private static readonly int FadeId = Shader.PropertyToID("_ImpostorFade");
        private static readonly int RadiusFactorId = Shader.PropertyToID("_ImpostorRadiusFactor");
        private static readonly int InkFadeId = Shader.PropertyToID("_InkFadeOverride");

        private bool[] hidden = new bool[0];
        private ShadowCastingMode[] originalShadow = new ShadowCastingMode[0];
        private bool[] castsShadow = new bool[0];
        private int cursor;
        private float start, radiusFactor;
        private Camera cam;

        /// <summary>[Harness] Objetos con impostor y cuántos están ahora como impostor.</summary>
        public int Tracked => centers.Length;
        public int HiddenCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < hidden.Length; i++) if (hidden[i]) n++;
                return n;
            }
        }

        /// <summary>Distancia de cambio en uso (m; 0 = impostores apagados).</summary>
        public float StartDistance => start;

#if UNITY_EDITOR
        /// <summary>[Editor, ImpostorSetup] Carga los datos de los objetos.</summary>
        public void SetData(Vector3[] c, float[] r, int[] f, int[] n, Renderer[] list)
        {
            centers = c; radii = r; first = f; count = n; renderers = list;
        }
#endif

        private void OnEnable()
        {
            hidden = new bool[centers.Length];
            originalShadow = new ShadowCastingMode[renderers.Length];
            castsShadow = new bool[renderers.Length];
            for (int r = 0; r < renderers.Length; r++)
            {
                if (renderers[r] == null) continue;
                originalShadow[r] = renderers[r].shadowCastingMode;
                castsShadow[r] = originalShadow[r] == ShadowCastingMode.On || originalShadow[r] == ShadowCastingMode.TwoSided;
            }
            GraphicsQuality.Changed += OnQualityChanged;
            ApplyQuality();
        }

        private void OnDisable()
        {
            GraphicsQuality.Changed -= OnQualityChanged;
            for (int i = 0; i < hidden.Length; i++) if (hidden[i]) SetHidden(i, false);
            Shader.SetGlobalFloat(StartId, 0f);
            Shader.SetGlobalVector(InkFadeId, Vector4.zero);
        }

        private void OnQualityChanged(GraphicsQualityLevel _) => ApplyQuality();

        /// <summary>Lee la distancia del preset actual y la pasa al shader (impostores y fin de la tinta real).</summary>
        public void ApplyQuality()
        {
            GraphicsPlatform platform = GraphicsQuality.Platform;
            SetStart(ImpostorMath.StartDistance(platform, GraphicsQuality.CurrentPreset), ImpostorMath.RadiusFactor(platform));
        }

        /// <summary>[Harness / medición] Fuerza la distancia de cambio (0 = todo real).</summary>
        public void SetStart(float distance, float factor)
        {
            start = distance;
            radiusFactor = factor;
            Shader.SetGlobalFloat(StartId, start);
            Shader.SetGlobalFloat(FadeId, ImpostorMath.FadeWidth);
            Shader.SetGlobalFloat(RadiusFactorId, radiusFactor);
            Vector2 ink = ImpostorMath.InkFade(start);
            Shader.SetGlobalVector(InkFadeId, new Vector4(ink.x, ink.y, 1f, 0f));   // z = 1: el casco de tinta más allá del fin se descarta antes de rasterizar (quest-shader)
            cursor = 0;
        }

        private void Update()
        {
            int total = centers.Length;
            if (total == 0) return;
            if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
            if (cam == null) return;
            Vector3 eye = cam.transform.position;
            int checks = Mathf.Min(ChecksPerFrame, total);
            for (int k = 0; k < checks; k++)
            {
                int i = cursor;
                cursor = (cursor + 1) % total;
                float slot = ImpostorMath.SlotStart(start, radii[i], radiusFactor);
                bool hide = ImpostorMath.HideReal(Vector3.Distance(eye, centers[i]), slot, hidden[i]);
                if (hide != hidden[i]) SetHidden(i, hide);
            }
        }

        private void SetHidden(int i, bool hide)
        {
            hidden[i] = hide;
            int end = first[i] + count[i];
            for (int r = first[i]; r < end; r++)
            {
                var rend = renderers[r];
                if (rend == null) continue;
                // Lo que proyecta sombra queda «solo sombra»: la sombra del árbol lejano no desaparece al cambiar (en el visor, a esa
                // distancia ya está fuera del alcance de las sombras y no cuesta nada). Lo que no proyecta, se apaga del todo.
                if (castsShadow[r]) rend.shadowCastingMode = hide ? ShadowCastingMode.ShadowsOnly : originalShadow[r];
                else rend.forceRenderingOff = hide;
            }
        }
    }
}
