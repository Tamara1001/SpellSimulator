using System;
using UnityEngine;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Fila de opciones a la vista del laboratorio v7 (p. ej. «0 1 2 3 4» signos, las tintas o las fichas de glifos): cada
    /// <see cref="LabPokeButton"/> fija un valor de una variable del banco (<see cref="LabSealVarId"/>) y la marca
    /// (<see cref="marks"/>, p. ej. un marco dorado) muestra cuál está elegido. Un toque = un cambio. Enlace en runtime (Start),
    /// porque los delegados no se serializan; sin allocations por frame.
    /// </summary>
    public class LabOptionRow : MonoBehaviour
    {
        [SerializeField, Tooltip("Banco de sellos (vacío = LabSealBench.Current).")]
        private LabSealBench bench;
        [SerializeField, Tooltip("Variable que fija la fila.")]
        private LabSealVarId variable;
        [SerializeField, Tooltip("Un botón por opción.")]
        private LabPokeButton[] buttons = Array.Empty<LabPokeButton>();
        [SerializeField, Tooltip("Valor que fija cada botón (listas: índice).")]
        private float[] values = Array.Empty<float>();
        [SerializeField, Tooltip("Marca de elegido de cada botón (opcional).")]
        private GameObject[] marks = Array.Empty<GameObject>();
        [SerializeField, Tooltip("Marca única de la fila: se muda al botón elegido (opcional; reemplaza a una marca por botón).")]
        private Transform sharedMark;
        [SerializeField, Tooltip("Lugar de la marca única respecto del botón (m).")]
        private Vector3 sharedMarkOffset;

        private Action<LabPokeButton> onPressed;
        private Action<LabSealVarId, float, float> onChanged;
        private LabSealBench bound;

        /// <summary>Variable de la fila.</summary>
        public LabSealVarId Variable => variable;
        /// <summary>Índice del botón elegido (-1 si el valor actual no está en la fila).</summary>
        public int Selected { get; private set; } = -1;
        /// <summary>Se dispara al elegir con un toque (índice del botón), p. ej. para mostrar la tarjeta del glifo.</summary>
        public event Action<LabOptionRow, int> Chosen;

        /// <summary>Lo llama el generador de escena (Editor) o una escena de prueba después de AddComponent.</summary>
        public void Configure(LabSealBench bench, LabSealVarId variable, LabPokeButton[] buttons, float[] values, GameObject[] marks)
        {
            this.bench = bench;
            this.variable = variable;
            this.buttons = buttons ?? Array.Empty<LabPokeButton>();
            this.values = values ?? Array.Empty<float>();
            this.marks = marks ?? Array.Empty<GameObject>();
        }

        /// <summary>Una sola marca para toda la fila, a <paramref name="offset"/> del botón elegido. Lo llama el generador de escena.</summary>
        public void SetSharedMark(Transform mark, Vector3 offset)
        {
            sharedMark = mark;
            sharedMarkOffset = offset;
        }

        private void Start() => Bind();

        private void OnDestroy() => Unbind();

        /// <summary>Enlaza los botones con el banco. Devuelve false si no hay banco.</summary>
        public bool Bind()
        {
            Unbind();
            bound = bench != null ? bench : LabSealBench.Current;
            if (bound == null) return false;
            onPressed ??= OnPressed;
            onChanged ??= OnChanged;
            for (int i = 0; i < buttons.Length; i++) if (buttons[i] != null) buttons[i].Pressed += onPressed;
            bound.VarChanged += onChanged;
            Refresh();
            return true;
        }

        private void Unbind()
        {
            if (onPressed != null) for (int i = 0; i < buttons.Length; i++) if (buttons[i] != null) buttons[i].Pressed -= onPressed;
            if (bound != null && onChanged != null) bound.VarChanged -= onChanged;
            bound = null;
        }

        private void OnPressed(LabPokeButton button)
        {
            if (bound == null) return;
            int index = Array.IndexOf(buttons, button);
            if (index < 0 || index >= values.Length) return;
            bound.SetVar(variable, values[index]);
            Refresh();
            Chosen?.Invoke(this, index);
        }

        private void OnChanged(LabSealVarId id, float before, float after)
        {
            if (id == variable) Refresh();
        }

        /// <summary>Vuelve a leer el valor del banco y mueve la marca.</summary>
        public void Refresh()
        {
            if (bound == null) return;
            float value = bound.GetVar(variable);
            Selected = -1;
            for (int i = 0; i < values.Length; i++)
                if (Mathf.Abs(values[i] - value) < 1e-3f) { Selected = i; break; }
            for (int i = 0; i < marks.Length; i++) if (marks[i] != null) marks[i].SetActive(i == Selected);
            if (sharedMark != null)
            {
                LabPokeButton chosen = Selected >= 0 && Selected < buttons.Length ? buttons[Selected] : null;
                if (chosen != null) sharedMark.position = chosen.transform.TransformPoint(sharedMarkOffset);
                sharedMark.gameObject.SetActive(chosen != null);
            }
            // L20b: la tecla elegida queda hundida.
            for (int i = 0; i < buttons.Length; i++) if (buttons[i] != null) buttons[i].Latched = i == Selected;
        }
    }
}
