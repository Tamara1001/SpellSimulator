using System;
using TMPro;
using UnityEngine;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Variable del laboratorio v7 que se ajusta con flechas ◀ ▶ (<see cref="LabPokeButton"/>) y muestra el valor en una ventanita
    /// (<see cref="readout"/>): el panel avanzado y lo que tiene muchas opciones. Un toque = un paso del catálogo
    /// (<see cref="LabSealCatalog"/>); las listas dan la vuelta. El texto se reescribe solo cuando cambia el valor.
    /// </summary>
    public class LabStepperRow : MonoBehaviour
    {
        [SerializeField, Tooltip("Banco de sellos (vacío = LabSealBench.Current).")]
        private LabSealBench bench;
        [SerializeField, Tooltip("Variable que ajusta la fila.")]
        private LabSealVarId variable;
        [SerializeField] private LabPokeButton minus, plus;
        [SerializeField, Tooltip("Lectura del valor.")]
        private TMP_Text readout;

        private Action<LabPokeButton> onMinus, onPlus;
        private Action<LabSealVarId, float, float> onChanged;
        private LabSealBench bound;
        private float shown = float.NaN;

        /// <summary>Variable de la fila.</summary>
        public LabSealVarId Variable => variable;

        /// <summary>Lo llama el generador de escena (Editor) o una escena de prueba después de AddComponent.</summary>
        public void Configure(LabSealBench bench, LabSealVarId variable, LabPokeButton minus, LabPokeButton plus, TMP_Text readout)
        {
            this.bench = bench;
            this.variable = variable;
            this.minus = minus;
            this.plus = plus;
            this.readout = readout;
        }

        private void Start() => Bind();

        private void OnDestroy() => Unbind();

        /// <summary>Enlaza las flechas con el banco. Devuelve false si no hay banco.</summary>
        public bool Bind()
        {
            Unbind();
            bound = bench != null ? bench : LabSealBench.Current;
            if (bound == null) return false;
            onMinus ??= _ => Step(-1);
            onPlus ??= _ => Step(1);
            onChanged ??= OnChanged;
            if (minus != null) minus.Pressed += onMinus;
            if (plus != null) plus.Pressed += onPlus;
            bound.VarChanged += onChanged;
            Refresh();
            return true;
        }

        private void Unbind()
        {
            if (minus != null && onMinus != null) minus.Pressed -= onMinus;
            if (plus != null && onPlus != null) plus.Pressed -= onPlus;
            if (bound != null && onChanged != null) bound.VarChanged -= onChanged;
            bound = null;
        }

        /// <summary>Sube (+1) o baja (−1) un paso.</summary>
        public void Step(int dir)
        {
            if (bound == null) return;
            LabSealVarDef def = LabSealCatalog.Get(variable);
            float min = def.Min, max = def.Max;
            bool list = def.Kind == LabSealVarKind.List;
            if (list && max <= 0f) max = ListMax();
            bound.SetVar(variable, LabPokeMath.StepValue(bound.GetVar(variable), dir, min, max, def.Step, list));
            Refresh();
        }

        private float ListMax()
        {
            switch (variable)
            {
                case LabSealVarId.BaseRecipe: return bound.RecipeIds.Count - 1;
                case LabSealVarId.Sigil: return bound.SigilIds.Count - 1;
                case LabSealVarId.SignType: return bound.SignIds.Count - 1;
                default: return 0f;
            }
        }

        private void OnChanged(LabSealVarId id, float before, float after)
        {
            if (id == variable) Refresh();
        }

        /// <summary>Vuelve a leer el valor y reescribe la lectura si cambió.</summary>
        public void Refresh()
        {
            if (bound == null || readout == null) return;
            float value = bound.GetVar(variable);
            if (value == shown) return;
            shown = value;
            readout.SetText(bound.FormatVar(variable, value));
        }
    }
}
