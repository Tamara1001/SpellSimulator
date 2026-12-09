using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Hojear con la otra mano (hojear18, pedido de Tamara): donde se agarra la hoja y como se dobla mientras se arrastra.
    /// Pura (sin escena), con test EditMode. La usan el libro abierto en la mano (<see cref="VrHeldBook"/>) y los cuadernos
    /// (<see cref="VrPageFlip"/>). El angulo de la hoja va de 0 (apoyada donde empieza) a 180 (pasada); lo decide el punto agarrado
    /// (<see cref="HeldBookMath.LeafAngle"/>) y al soltar pasa si cruzo la mitad (<see cref="HeldBookMath.Completes"/>).
    /// </summary>
    public static class PageFlipMath
    {
        /// <summary>Metros de hoja, desde el borde libre hacia adentro, donde se puede agarrar (toda la altura: borde y esquinas).</summary>
        public const float EdgeInside = 0.05f;
        /// <summary>Metros fuera del borde libre (y de arriba y abajo) que todavia cuentan: la mano agarra el canto desde afuera.</summary>
        public const float EdgeOutside = 0.035f;
        /// <summary>Metros delante o detras del plano de la hoja: con mandos la punta es una estimacion, hace falta margen.</summary>
        public const float GrabDepth = 0.05f;
        /// <summary>Grados que el borde libre adelanta al lomo a mitad de camino (la hoja se curva al arrastrarla).</summary>
        public const float MaxBend = 55f;
        /// <summary>Grados que la altura agarrada adelanta a la otra punta (agarrada de una esquina, la hoja se dobla en diagonal).</summary>
        public const float MaxTwist = 30f;

        /// <summary>
        /// True si el punto (en metros, con la hoja en el plano z = 0) esta sobre el borde libre de la hoja o justo afuera.
        /// <paramref name="outer"/> es la coordenada hacia el borde libre (crece hacia afuera), <paramref name="edge"/> donde esta ese
        /// borde y <paramref name="halfHeight"/> la mitad del alto de la hoja (centrada en y = 0).
        /// </summary>
        public static bool InGrabZone(float outer, float y, float z, float edge, float halfHeight)
        {
            if (Mathf.Abs(z) > GrabDepth) return false;
            if (outer < edge - EdgeInside || outer > edge + EdgeOutside) return false;
            return Mathf.Abs(y) <= halfHeight + EdgeOutside;
        }

        /// <summary>Altura agarrada, de -1 (esquina de abajo) a 1 (esquina de arriba); 0 es el medio del borde.</summary>
        public static float GrabHeight(float y, float halfHeight) => halfHeight <= 0f ? 0f : Mathf.Clamp(y / halfHeight, -1f, 1f);

        /// <summary>
        /// Angulo (0..180) del tramo de hoja a la fraccion <paramref name="u"/> del ancho (0 = lomo, 1 = borde libre) y la altura
        /// <paramref name="v"/> (-1..1), con la hoja llevada a <paramref name="tip"/> grados desde la altura <paramref name="grab"/>.
        /// Apoyada (0) o pasada (180) queda plana; en el medio el borde va adelante del lomo y la altura agarrada adelante de la otra.
        /// <paramref name="forward"/>: true si la hoja va de 0 a 180 (el borde adelanta hacia 180).
        /// </summary>
        public static float SegmentAngle(float tip, float u, float v, float grab, bool forward)
        {
            tip = Mathf.Clamp(tip, 0f, 180f);
            float lift = Mathf.Sin(tip * Mathf.Deg2Rad);
            float dir = forward ? 1f : -1f;
            float bend = MaxBend * lift * (Mathf.Clamp01(u) - 0.5f);
            float twist = MaxTwist * lift * Mathf.Clamp01(u) * (0.5f - 0.5f * Mathf.Abs(v - grab));
            return Mathf.Clamp(tip + dir * (bend + twist), 0f, 180f);
        }

        /// <summary>Angulo en el modelo: la hoja apoyada sigue la inclinacion de la pagina (libro abierto en V, <paramref name="spread"/> grados por lado).</summary>
        public static float DisplayAngle(float angle, float spread) => spread + angle * (180f - 2f * spread) / 180f;
    }
}
