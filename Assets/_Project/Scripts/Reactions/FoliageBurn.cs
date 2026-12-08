using UnityEngine;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Follaje de tarjetas que arde (arbustos y copas de hojas): ennegrece TODAS sus partes de hojas con el quemado (el
    /// ElementReactive solo pinta un renderer) y, si el reactivo se rompe al consumirse, explota en hojitas negras
    /// (<see cref="LeafBurst"/>) en vez de partirse en cubos. Sin allocations por frame: solo repinta cuando cambia el quemado.
    /// </summary>
    [RequireComponent(typeof(ElementReactive))]
    public class FoliageBurn : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField, Tooltip("Partes de hojas a ennegrecer (cuerpo, tarjetas, hojas sueltas, flores).")]
        private Renderer[] foliage = new Renderer[0];
        [SerializeField, Tooltip("Material de las hojitas que salen volando (atlas de hojas sueltas, recorte de alfa).")]
        private Material leafBurstMaterial;
        [SerializeField, Tooltip("Al romperse (consumido por el fuego) explota en hojitas negras. Apagado en las copas de los arboles.")]
        private bool burstOnBreak = true;

        private ElementReactive reactive;
        private MaterialPropertyBlock block;
        private Color[] baseColors;
        private float shown = -1f;

        /// <summary>Este follaje reemplaza la rotura en cubos por la explosion de hojas.</summary>
        public bool ReplacesShatter => burstOnBreak;

        /// <summary>Color de una parte de hojas segun el quemado: se oscurece rapido al principio y termina casi en carbon.</summary>
        public static Color CharTint(Color baseColor, Color charColor, float burnProgress)
        {
            float t = Mathf.Clamp01(burnProgress);
            t = 1f - (1f - t) * (1f - t); // ease-out: se nota apenas agarra fuego
            Color c = Color.Lerp(baseColor, charColor, t * 0.95f);
            c.a = baseColor.a;
            return c;
        }

        /// <summary>Lo arma el editor (FoliagePrototype / FlammableSetup).</summary>
        public void Configure(Renderer[] parts, Material burstMaterial, bool burst)
        {
            foliage = parts;
            leafBurstMaterial = burstMaterial;
            burstOnBreak = burst;
        }

        private void Awake()
        {
            reactive = GetComponent<ElementReactive>();
            block = new MaterialPropertyBlock();
            baseColors = new Color[foliage.Length];
            for (int i = 0; i < foliage.Length; i++)
            {
                var m = foliage[i] != null ? foliage[i].sharedMaterial : null;
                baseColors[i] = m != null && m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : Color.white;
            }
            reactive.Reacted += OnReacted;
            if (burstOnBreak) LeafBurst.Ensure(leafBurstMaterial);
        }

        private void OnDestroy()
        {
            if (reactive != null) reactive.Reacted -= OnReacted;
        }

        // Al reiniciar el mundo el reactivo se reactiva: volver a pintar desde cero.
        private void OnEnable() => shown = -1f;

        private void Update()
        {
            float p = reactive.State.BurnProgress;
            if (Mathf.Abs(p - shown) < 0.01f) return;
            shown = p;
            Color charColor = reactive.Profile != null ? reactive.Profile.charColor : new Color(0.08f, 0.07f, 0.06f);
            for (int i = 0; i < foliage.Length; i++)
            {
                var r = foliage[i];
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, CharTint(baseColors[i], charColor, p));
                r.SetPropertyBlock(block);
            }
        }

        private void OnReacted(ElementReactive source, ReactionEvents events)
        {
            if (!burstOnBreak || (events & ReactionEvents.Broken) == 0) return;
            Bounds b = Bounds();
            LeafBurst.Emit(b.center, b.extents, Mathf.Clamp(Mathf.RoundToInt(b.extents.sqrMagnitude * 14f), 10, 36));
            Puffs.Emit(Puffs.Kind.Ash, b.center, Mathf.Clamp(b.extents.magnitude * 0.7f, 0.3f, 1.2f), 3);
        }

        private Bounds Bounds()
        {
            Bounds b = reactive.WorldBounds;
            for (int i = 0; i < foliage.Length; i++) if (foliage[i] != null) b.Encapsulate(foliage[i].bounds);
            return b;
        }
    }
}
