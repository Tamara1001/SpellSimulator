using System;
using SpellSimulator.Interfaces;
using SpellSimulator.Player;
using UnityEngine;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Botón del laboratorio v7 que se aprieta tocándolo: en VR con la yema (mano real o punta del mando, ver
    /// <see cref="LabPokeTips"/>), en PC con clic (<see cref="IPressable"/> con <see cref="IPressable.PressWithClick"/>), y en VR
    /// también con el rayo + gatillo como respaldo para lo lejano. La cara mira a +Y local y la huella es ±<see cref="half"/> en X/Z
    /// (el objeto no debe tener escala: las medidas son en metros). La tapa (<see cref="cap"/>) se hunde con el dedo.
    /// Sin allocations por frame; en PC el Update sale enseguida.
    /// </summary>
    public class LabPokeButton : MonoBehaviour, IPressable
    {
        /// <summary>Más lejos que esto (m) de la huella, la yema no se evalúa.</summary>
        private const float NearRange = 0.2f;
        private const float HapticAmplitude = 0.45f, HapticSeconds = 0.04f;
        /// <summary>Laboratorio 20 (L20b): cuánto queda hundida la tapa de la opción elegida (m).</summary>
        public const float LatchDepth = 0.009f;

        [SerializeField, Tooltip("Media huella (m) en X y Z locales.")]
        private Vector2 half = new Vector2(0.04f, 0.04f);
        [SerializeField, Tooltip("Pieza que se hunde al tocar (opcional).")]
        private Transform cap;
        [SerializeField, Tooltip("Texto de ayuda al apuntar.")]
        private string prompt = "Tocar";
        [SerializeField, Tooltip("Otro IPressable al que se le pasa el toque (p. ej. un LabBenchButton existente).")]
        private MonoBehaviour forwardTo;

        private readonly LabPokeState[] states = new LabPokeState[2];
        private Vector3 capRest;
        private bool hasCap;
        private bool latched;

        /// <summary>Se dispara en cada toque o clic.</summary>
        public event Action<LabPokeButton> Pressed;

        /// <summary>Media huella (m).</summary>
        public Vector2 Half => half;
        /// <summary>Cuántas veces se apretó (para el harness).</summary>
        public int PressCount { get; private set; }

        /// <summary>
        /// Laboratorio 20 (L20b): la tecla de la opción elegida queda hundida (<see cref="LatchDepth"/>), así se ve cuál está elegida
        /// también en PC (donde el Update no corre).
        /// </summary>
        public bool Latched
        {
            get => latched;
            set
            {
                if (latched == value) return;
                latched = value;
                ApplyCap(0f);
            }
        }

        /// <summary>Lo llama el generador de escena (Editor) o una escena de prueba después de AddComponent.</summary>
        public void Configure(Vector2 half, Transform cap, string prompt, MonoBehaviour forwardTo = null)
        {
            this.half = half;
            this.cap = cap;
            this.prompt = prompt;
            this.forwardTo = forwardTo;
            CacheCap();
        }

        private void Awake()
        {
            CacheCap();
            for (int i = 0; i < states.Length; i++) states[i].LastPress = -10f;
        }

        private void CacheCap()
        {
            hasCap = cap != null;
            if (hasCap) capRest = cap.localPosition;
            shownDepth = float.NaN;
        }

        public bool PressWithClick => true;

        public string GetPressPrompt() => prompt;

        public void Press()
        {
            PressCount++;
            Pressed?.Invoke(this);
            if (forwardTo is IPressable target && !ReferenceEquals(target, this)) target.Press();
        }

        private void Update()
        {
            if (!PlatformDetector.IsVR) return;
            int n = LabPokeTips.Count;
            float push = 0f;
            float reach = Mathf.Max(half.x, half.y) + NearRange;
            Vector3 center = transform.position;
            for (int i = 0; i < states.Length; i++)
            {
                if (i >= n) { states[i].Armed = false; states[i].Down = false; states[i].Push = 0f; continue; }
                Vector3 tip = LabPokeTips.Tip(i);
                if ((tip - center).sqrMagnitude > reach * reach) { states[i].Armed = false; states[i].Down = false; states[i].Push = 0f; continue; }
                Vector3 local = transform.InverseTransformPoint(tip);
                if (LabPokeMath.Step(ref states[i], local, half, Time.unscaledTime))
                {
                    Haptics.Pulse(LabPokeTips.IsRight(i) ? HandType.Right : HandType.Left, HapticAmplitude, HapticSeconds);
                    Press();
                }
                if (states[i].Push > push) push = states[i].Push;
            }
            ApplyCap(push);
        }

        // auditoria-quickwins (#6): la tapa se escribe solo si cambió su hundimiento. Antes los 77 botones del visor tocaban
        // cap.localPosition cada cuadro (77 transforms sucios: culling, bounds y TransformChangedDispatch) aunque nadie los apretara.
        private float shownDepth = float.NaN;

        private void ApplyCap(float push)
        {
            if (!hasCap) return;
            float depth = Mathf.Max(push, latched ? LatchDepth : 0f);
            if (depth == shownDepth) return;
            shownDepth = depth;
            cap.localPosition = capRest - Vector3.up * depth;
        }

        /// <summary>[Harness] Simula una yema en coordenadas locales (sin VR) y devuelve true si disparó.</summary>
        public bool ProbeLocal(Vector3 local, float time)
        {
            bool fired = LabPokeMath.Step(ref states[0], local, half, time);
            if (fired) Press();
            return fired;
        }
    }
}
