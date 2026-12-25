using System;
using TMPro;
using UnityEngine;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Variable del laboratorio v7 que se ajusta con flechas ◀ ▶ (<see cref="LabPokeButton"/>) y muestra el valor en una ventanita
    /// (<see cref="readout"/>): el panel avanzado y lo que tiene muchas opciones. Un toque = un paso del catálogo
    /// (<see cref="LabSealCatalog"/>); las listas dan la vuelta. El texto se reescribe solo cuando cambia el valor.
    /// Con <see cref="control"/> las flechas mueven un <see cref="LabControl"/> (enlazado por <see cref="LabControlBinding"/> a una
    /// variable del sello, del objeto elegido o del entorno) un paso por toque, y la lectura la escribe el control.
    /// Laboratorio 20 (L20b): <see cref="fill"/> es una barra que se llena según el valor (escala X 0..1, pivote a la izquierda).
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
        [SerializeField, Tooltip("Control al que se le pasan los pasos (opcional: si está, no se usa el banco).")]
        private LabControl control;
        [SerializeField, Tooltip("L20b: barra que se llena con el valor (escala X 0..1, pivote a la izquierda; opcional).")]
        private Transform fill;

        private Action<LabPokeButton> onMinus, onPlus;
        private Action<LabSealVarId, float, float> onChanged;
        private LabSealBench bound;
        private float shown = float.NaN;
        private float shownFill = -1f;
        private bool hooked;

        /// <summary>Variable de la fila.</summary>
        public LabSealVarId Variable => variable;
        /// <summary>Control enlazado (modo control) o null (modo banco).</summary>
        public LabControl Control => control;

        /// <summary>Lo llama el generador de escena (Editor) o una escena de prueba después de AddComponent.</summary>
        public void Configure(LabSealBench bench, LabSealVarId variable, LabPokeButton minus, LabPokeButton plus, TMP_Text readout)
        {
            this.bench = bench;
            this.variable = variable;
            this.minus = minus;
            this.plus = plus;
            this.readout = readout;
        }

        /// <summary>Modo control: las flechas mueven <paramref name="control"/> (su lectura la escribe el control).</summary>
        public void Configure(LabControl control, LabPokeButton minus, LabPokeButton plus)
        {
            this.control = control;
            this.minus = minus;
            this.plus = plus;
            readout = null;
        }

        /// <summary>L20b: barra que se llena con el valor (la pone el generador de escena).</summary>
        public void SetFill(Transform fill)
        {
            this.fill = fill;
            shownFill = -1f;
        }

        /// <summary>Lo que muestra la barra (0..1; -1 si no hay barra o todavía no se dibujó).</summary>
        public float ShownFill => shownFill;

        private void Start() => Bind();

        private void Update()
        {
            // Modo control: el valor también cambia arrastrando, con la rueda o al elegir otro objeto: se sigue al control.
            if (control != null && fill != null) SetFillValue(control.Value01);
        }

        private void SetFillValue(float f)
        {
            if (Mathf.Abs(f - shownFill) < 1e-4f) return;
            shownFill = f;
            Vector3 s = fill.localScale;
            fill.localScale = new Vector3(Mathf.Max(0.001f, f), s.y, s.z);
        }

        private void OnDestroy() => Unbind();

        /// <summary>Enlaza las flechas con el banco. Devuelve false si no hay banco.</summary>
        public bool Bind()
        {
            Unbind();
            onMinus ??= _ => Step(-1);
            onPlus ??= _ => Step(1);
            if (control != null)
            {
                if (minus != null) minus.Pressed += onMinus;
                if (plus != null) plus.Pressed += onPlus;
                hooked = true;
                return true;
            }
            bound = bench != null ? bench : LabSealBench.Current;
            if (bound == null) return false;
            onChanged ??= OnChanged;
            if (minus != null) minus.Pressed += onMinus;
            if (plus != null) plus.Pressed += onPlus;
            hooked = true;
            bound.VarChanged += onChanged;
            Refresh();
            return true;
        }

        private void Unbind()
        {
            if (hooked)
            {
                if (minus != null && onMinus != null) minus.Pressed -= onMinus;
                if (plus != null && onPlus != null) plus.Pressed -= onPlus;
                hooked = false;
            }
            if (bound != null && onChanged != null) bound.VarChanged -= onChanged;
            bound = null;
        }

        /// <summary>Sube (+1) o baja (−1) un paso.</summary>
        public void Step(int dir)
        {
            if (control != null)
            {
                control.Nudge(dir);
                return;
            }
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
            if (bound == null) return;
            float value = bound.GetVar(variable);
            if (value == shown) return;
            shown = value;
            if (readout != null)
            {
                readout.SetText(bound.FormatVar(variable, value));
                SpellSimulator.World.WorldTextFit.Fit(readout);
            }
            if (fill != null)
            {
                LabSealVarDef def = LabSealCatalog.Get(variable);
                float max = def.Kind == LabSealVarKind.List && def.Max <= 0f ? ListMax() : def.Max;
                SetFillValue(LabPokeMath.Fill01(value, def.Min, max));
            }
        }
    }
}
