using TMPro;
using UnityEngine;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Laboratorio 20 (L20c): guía de 3 pasos en el tablero central (<see cref="LabStepGuideMath"/>): ① Elegí los glifos,
    /// ② Dibujá o ajustá, ③ Tocá LANZAR. El paso actual tiene el número encendido y el texto oscuro y en negrita; los otros quedan
    /// apagados. Cuenta desde el último lanzamiento. Solo reescribe al cambiar de paso; sin allocations por frame.
    /// </summary>
    public class LabStepGuide : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly Color TextOn = new Color(0.14f, 0.08f, 0.04f), TextOff = new Color(0.45f, 0.4f, 0.34f);
        private const float DiskOff = 0.3f;

        [SerializeField, Tooltip("Banco de sellos (vacío = LabSealBench.Current).")]
        private LabSealBench bench;
        [SerializeField, Tooltip("Disco con el número de cada paso (1..3).")]
        private Renderer[] disks = new Renderer[LabStepGuideMath.StepCount];
        [SerializeField, Tooltip("Texto de cada paso.")]
        private TMP_Text[] labels = new TMP_Text[LabStepGuideMath.StepCount];

        private MaterialPropertyBlock block;
        private LabSealBench bound;
        private LabSketchPad pad;
        private LabParameters parameters;
        private System.Action<LabSealVarId, float, float> onSeal;
        private System.Action<LabVariableId, float, float> onEnv;
        private System.Action<SpellSimulator.Compiler.SpellIR> onLaunched;
        private System.Action onDrawing;
        private bool glyphChosen, adjusted;
        private int shown = -1;

        /// <summary>Paso encendido (1..3), para el harness.</summary>
        public int Current { get; private set; } = 1;

        /// <summary>Lo llama el generador de escena (Editor) después de AddComponent.</summary>
        public void Configure(LabSealBench bench, Renderer[] disks, TMP_Text[] labels)
        {
            this.bench = bench;
            this.disks = disks;
            this.labels = labels;
        }

        private void Awake() => block = new MaterialPropertyBlock();

        private void Start()
        {
            bound = bench != null ? bench : LabSealBench.Current;
            if (bound != null)
            {
                onSeal ??= OnSeal;
                onLaunched ??= OnLaunched;
                bound.VarChanged += onSeal;
                bound.Launched += onLaunched;
                pad = bound.SketchPad;
                if (pad != null)
                {
                    onDrawing ??= OnDrawing;
                    pad.Changed += onDrawing;
                }
            }
            Show();
        }

        private void Update()
        {
            // Las variables del entorno (LabParameters) pueden aparecer después que el banco.
            if (parameters == null && LabParameters.Current != null)
            {
                parameters = LabParameters.Current;
                onEnv ??= OnEnv;
                parameters.ValueChanged += onEnv;
            }
        }

        private void OnDestroy()
        {
            if (bound != null)
            {
                if (onSeal != null) bound.VarChanged -= onSeal;
                if (onLaunched != null) bound.Launched -= onLaunched;
            }
            if (pad != null && onDrawing != null) pad.Changed -= onDrawing;
            if (parameters != null && onEnv != null) parameters.ValueChanged -= onEnv;
        }

        private void OnSeal(LabSealVarId id, float before, float after)
        {
            if (LabStepGuideMath.IsGlyph(id)) glyphChosen = true;
            else adjusted = true;
            Show();
        }

        private void OnEnv(LabVariableId id, float before, float after)
        {
            adjusted = true;
            Show();
        }

        private void OnDrawing()
        {
            adjusted = true;
            Show();
        }

        private void OnLaunched(SpellSimulator.Compiler.SpellIR spell)
        {
            glyphChosen = false;
            adjusted = false;
            Show();
        }

        private void Show()
        {
            Current = LabStepGuideMath.Current(glyphChosen, adjusted);
            if (Current == shown) return;
            shown = Current;
            for (int i = 0; i < LabStepGuideMath.StepCount; i++)
            {
                bool on = i + 1 == Current;
                if (labels != null && i < labels.Length && labels[i] != null)
                {
                    labels[i].color = on ? TextOn : TextOff;
                    labels[i].fontStyle = on ? FontStyles.Bold : FontStyles.Normal;
                }
                if (disks != null && i < disks.Length && disks[i] != null)
                {
                    float g = on ? 1f : DiskOff;
                    block.SetColor(BaseColorId, new Color(g, g, g, 1f));
                    disks[i].SetPropertyBlock(block);
                }
            }
        }
    }
}
