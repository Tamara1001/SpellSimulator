using SpellSimulator.Learning;
using SpellSimulator.Player;
using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Farolito de la mesita de las runas (pedido de Tamara 2026-12-07): se prende cuando una runa dispara cerca. Escucha
    /// <see cref="Rune.WearChanged"/>, que se emite cada vez que una runa gasta un uso, o sea, al lanzar. Como la lampara de la luz, queda
    /// prendido para siempre: marca <see cref="ProgressKey"/> en el progreso, que borra «reiniciar progreso».
    /// </summary>
    public class RuneLessonLamp : MonoBehaviour
    {
        public const string ProgressKey = "runas:leccion";

        [SerializeField, Tooltip("Vidrio encendido del farolito; empieza apagado.")] private GameObject litVisual;

        private bool lit;

        public bool IsLit => lit;

        public void Configure(GameObject glow) => litVisual = glow;

        private void OnEnable()
        {
            Rune.WearChanged += OnWear;
            Discovery.Discovered += OnDiscovered;
            Restore();
        }

        private void OnDisable()
        {
            Rune.WearChanged -= OnWear;
            Discovery.Discovered -= OnDiscovered;
        }

        // Discovery carga el progreso en su Awake: en Start ya esta seguro.
        private void Start() => Restore();

        private void OnWear(Rune rune)
        {
            if (lit || rune == null || !RuneLessonRules.Counts(rune.transform.position, transform.position)) return;
            Show(true);
            LampSound.Play(transform.position);   // audio21
            Discovery.Instance?.Mark(ProgressKey);
            Hud.Notify("rune", RuneLessonRules.DoneText, 5f);
        }

        // «Reiniciar progreso» avisa con glifo null.
        private void OnDiscovered(string glyph, string source)
        {
            if (glyph == null) Restore();
        }

        private void Restore()
        {
            var discovery = Discovery.Instance;
            Show(discovery != null && discovery.HasMark(ProgressKey));
        }

        private void Show(bool on)
        {
            lit = on;
            if (litVisual != null) litVisual.SetActive(on);
        }
    }

    /// <summary>Que runa cuenta para la mesita y que aviso da. Logica pura.</summary>
    public static class RuneLessonRules
    {
        /// <summary>Radio (m) alrededor de la mesita: alcanza para tirar la runa al piso o contra la demo de al lado.</summary>
        public const float Radius = 8f;

        public const string DoneText = "La runa guardó el sello y lo soltó al golpear.";

        public static bool Counts(Vector3 runeAt, Vector3 lessonAt) => (runeAt - lessonAt).sqrMagnitude <= Radius * Radius;
    }
}
