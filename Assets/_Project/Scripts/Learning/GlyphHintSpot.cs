using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Interfaces;
using SpellSimulator.Player;

namespace SpellSimulator.Learning
{
    /// <summary>
    /// bolos21b: pista de primeras veces junto a un ejercicio que pide un glifo que quizas no se sabe (el Orbe en los bolos). Al acercarse
    /// el jugador local, si todavia no conoce <see cref="Glyph"/>, sale una vez por llegada con <see cref="Hints.Show"/> (aviso de la HUD en
    /// PC, cartelito junto a la mano en VR: no tapa nada del mundo). Se apaga sola al aprender el glifo (leyendo o dibujandolo) o despues de
    /// <see cref="Hints.DefaultMaxShows"/> llegadas, y vuelve con «Volver a mostrar ayudas». Mira la distancia cada
    /// <see cref="GlyphHintMath.CheckEvery"/> s, sin allocations.
    /// </summary>
    public sealed class GlyphHintSpot : MonoBehaviour
    {
        [SerializeField, Tooltip("Glifo que enseña la pista (id del diccionario).")] private string glyph = "orb";
        [SerializeField, TextArea, Tooltip("Texto de la pista.")] private string text = "";
        [SerializeField, Min(0.5f), Tooltip("Radio horizontal (m) alrededor de este objeto.")] private float radius = GlyphHintMath.DefaultRadius;
        [SerializeField, Min(1f), Tooltip("Segundos que queda la pista.")] private float seconds = GlyphHintMath.DefaultSeconds;

        private string topic;
        private bool inside;
        private float nextCheck;

        public string Glyph => glyph;
        public string Text => text;
        public string Topic => topic ??= GlyphHintMath.Topic(glyph);

        /// <summary>La arma el constructor del mapa (MapToys).</summary>
        public void Configure(string glyphId, string hint, float range)
        {
            glyph = glyphId;
            text = hint;
            radius = range;
            topic = null;
        }

        private void OnEnable() => Discovery.Discovered += OnDiscovered;
        private void OnDisable() => Discovery.Discovered -= OnDiscovered;

        private void OnDiscovered(string g, string source)
        {
            if (g == glyph) Hints.Done(Topic);
        }

        private void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + GlyphHintMath.CheckEvery;
            IPlayerContext player = PlayerRegistry.Local;
            if (player == null) return;
            Transform head = player.Head != null ? player.Head : player.Root;
            if (head == null) return;
            bool now = GlyphHintMath.Inside(head.position, transform.position, radius);
            Discovery discovery = Discovery.Instance;
            bool known = discovery == null || discovery.State == null || discovery.State.Knows(glyph);
            if (GlyphHintMath.ShouldShow(now, inside, known)) Hints.Show(Topic, text, seconds, HandType.Left);
            inside = now;
        }
    }

    /// <summary>bolos21b: logica pura de <see cref="GlyphHintSpot"/> (test EditMode).</summary>
    public static class GlyphHintMath
    {
        public const float CheckEvery = 0.5f, DefaultRadius = 3.5f, DefaultSeconds = 9f;
        /// <summary>Diferencia de altura maxima (m): la pista de la plataforma no sale desde abajo de otra cosa muy alta o muy baja.</summary>
        public const float MaxHeight = 3f;

        /// <summary>Tema de <see cref="Hints"/> de la pista de un glifo.</summary>
        public static string Topic(string glyph) => "glifo." + glyph;

        /// <summary>True si <paramref name="head"/> esta a menos de <paramref name="radius"/> en el plano y a menos de <see cref="MaxHeight"/> de alto.</summary>
        public static bool Inside(Vector3 head, Vector3 spot, float radius)
        {
            float dx = head.x - spot.x, dz = head.z - spot.z;
            return dx * dx + dz * dz <= radius * radius && Mathf.Abs(head.y - spot.y) <= MaxHeight;
        }

        /// <summary>Sale al llegar (no estaba y ahora esta) y solo si todavia no sabe el glifo.</summary>
        public static bool ShouldShow(bool insideNow, bool insideBefore, bool knowsGlyph) => insideNow && !insideBefore && !knowsGlyph;
    }
}
