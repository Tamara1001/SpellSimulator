using SpellSimulator.Net;
using TMPro;
using UnityEngine;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Laboratorio 20 (L20b): hace que LANZAR llame la atención. El aro dorado alrededor del botón late suave cuando se puede lanzar
    /// (y queda tenue si no), y la leyenda de su tarjeta (<see cref="LabCaptionCard"/>) dice qué se va a lanzar o por qué no se puede (<see cref="LabLaunchCueMath"/>).
    /// El color del aro va por MaterialPropertyBlock (sin instanciar materiales). El texto se reescribe solo cuando cambia el estado.
    /// Sin allocations por frame.
    /// </summary>
    public class LabLaunchCue : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField, Tooltip("Banco de sellos (vacío = LabSealBench.Current).")]
        private LabSealBench bench;
        [SerializeField, Tooltip("Botón LANZAR (para saber si está recargando).")]
        private LabBenchButton button;
        [SerializeField, Tooltip("Aro que late.")]
        private Renderer halo;
        [SerializeField, Tooltip("Leyenda bajo el botón.")]
        private TMP_Text caption;

        private MaterialPropertyBlock block;
        private int propertyId = BaseColorId;
        private Color baseColor = Color.white;
        private int shownState = -1;
        private bool shownDrawing;

        /// <summary>Estado que muestra (para el harness).</summary>
        public LabLaunchState State { get; private set; }

        /// <summary>Lo llama el generador de escena (Editor) después de AddComponent.</summary>
        public void Configure(LabSealBench bench, LabBenchButton button, Renderer halo, TMP_Text caption)
        {
            this.bench = bench;
            this.button = button;
            this.halo = halo;
            this.caption = caption;
        }

        private float shownGlow = float.NaN;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            LabCaptionCard.Build(caption);
            Material m = halo != null ? halo.sharedMaterial : null;
            if (m != null)
            {
                if (m.HasProperty(BaseColorId)) baseColor = m.GetColor(BaseColorId);
                else if (m.HasProperty(ColorId)) { propertyId = ColorId; baseColor = m.GetColor(ColorId); }
            }
        }

        private void Update()
        {
            LabSealBench b = bench != null ? bench : LabSealBench.Current;
            float cooldown = button != null ? button.CooldownLeft : 0f;
            State = LabLaunchCueMath.State(false, cooldown); // labred25: LANZAR también anda en red (lo lanza el anfitrión)
            bool drawing = b != null && b.UsesDrawing;
            if (caption != null && ((int)State != shownState || drawing != shownDrawing))
            {
                shownState = (int)State;
                shownDrawing = drawing;
                caption.SetText(LabLaunchCueMath.Caption(State, drawing));
                SpellSimulator.World.WorldTextFit.Fit(caption);
            }
            if (halo != null)
            {
                // auditoria-quickwins (#9): apagado o quieto no se vuelve a escribir el bloque cada cuadro.
                float glow = LabLaunchCueMath.Glow(State, Time.unscaledTime);
                if (glow == shownGlow) return;
                shownGlow = glow;
                block.SetColor(propertyId, baseColor * glow);
                halo.SetPropertyBlock(block);
            }
        }
    }
}
