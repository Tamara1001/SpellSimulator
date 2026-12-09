using SpellSimulator.Learning;
using SpellSimulator.Player;
using UnityEngine;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Laboratorio 20 (L20d): atril del grimorio, a la izquierda del arco. Su botón «Grimorio» (<see cref="LabBenchAction.OpenGrimoire"/>)
    /// acopla el MISMO grimorio del jugador abierto en el índice de Glifos (<see cref="Grimoire.OpenDocked"/>). Mientras el jugador
    /// está en el puesto, la página de cada glifo tiene «Probar» (<see cref="Grimoire.GlyphTryAvailable"/>), que elige ese glifo en
    /// el sello del banco (<see cref="LabLecternMath.Trial"/>). Sin trabajo por frame.
    /// </summary>
    public class LabGrimoireLectern : MonoBehaviour
    {
        /// <summary>Distancia horizontal (m) de la cámara al puesto para que aparezca «Probar».</summary>
        public const float TryRadius = 3f;

        [SerializeField, Tooltip("Pose del libro abierto sobre el atril (+Z alejándose del jugador).")]
        private Transform dock;
        [SerializeField, Tooltip("Puesto del jugador (origen del banco).")]
        private Transform standPoint;
        [SerializeField, Tooltip("Banco de sellos (vacío = LabSealBench.Current).")]
        private LabSealBench bench;

        private System.Func<string, bool> available;

        /// <summary>Atril activo (lo usa el botón del banco).</summary>
        public static LabGrimoireLectern Current { get; private set; }

        /// <summary>Pose del libro acoplado (para el harness).</summary>
        public Transform Dock => dock;

        /// <summary>Lo llama el generador de escena (Editor) después de AddComponent.</summary>
        public void Configure(Transform dock, Transform standPoint, LabSealBench bench)
        {
            this.dock = dock;
            this.standPoint = standPoint;
            this.bench = bench;
        }

        private void OnEnable()
        {
            Current = this;
            available ??= CanTry;
            Grimoire.GlyphTryAvailable = available;
            Grimoire.GlyphTryRequested += OnTry;
        }

        private void OnDisable()
        {
            Grimoire.GlyphTryRequested -= OnTry;
            if (Grimoire.GlyphTryAvailable == available) Grimoire.GlyphTryAvailable = null;
            if (Current == this) Current = null;
        }

        /// <summary>Acopla el grimorio del jugador abierto en el índice de Glifos.</summary>
        public void OpenBook()
        {
            Grimoire book = Grimoire.Instance;
            if (book == null || dock == null) return;
            book.OpenDocked(dock.position, dock.rotation, GrimoireScreen.GlyphIndex);
        }

        private bool CanTry(string glyphId)
        {
            LabSealBench b = Bench();
            if (b == null || !LabLecternMath.Trial(glyphId, b.SigilIds, b.SignIds, 0, out _, out _, out _)) return false;
            Camera cam = Camera.main;
            if (cam == null || standPoint == null) return false;
            Vector3 d = cam.transform.position - standPoint.position;
            d.y = 0f;
            return d.sqrMagnitude <= TryRadius * TryRadius;
        }

        private void OnTry(string glyphId) => TryGlyph(glyphId);

        /// <summary>Elige el glifo en el sello del banco y avisa. False si el banco no lo tiene.</summary>
        public bool TryGlyph(string glyphId)
        {
            LabSealBench b = Bench();
            if (b == null) return false;
            int count = Mathf.RoundToInt(b.GetVar(LabSealVarId.SignCount));
            if (!LabLecternMath.Trial(glyphId, b.SigilIds, b.SignIds, count, out LabSealVarId variable, out int index, out int signCount)) return false;
            b.SetVar(variable, index);
            if (signCount >= 0) b.SetVar(LabSealVarId.SignCount, signCount);
            string name = b.GlyphDisplayName(glyphId);
            Hud.Notify("lab", b.UsesDrawing
                ? $"«{name}» quedó en el sello. El atril tiene un dibujo: borralo para lanzar el sello."
                : $"«{name}» quedó en el sello. Tocá LANZAR.", 3f);
            return true;
        }

        private LabSealBench Bench() => bench != null ? bench : LabSealBench.Current;
    }
}
