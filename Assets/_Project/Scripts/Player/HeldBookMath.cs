using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Cuentas puras del libro abierto en la mano (VR, <see cref="VrHeldBook"/>). Espacio local del libro: X a la derecha, Y arriba,
    /// -Z hacia los ojos (la cara visible, como los quads). El lomo esta en X = 0; la pagina derecha va de 0 a +ancho y la izquierda de
    /// -ancho a 0. La hoja que se pasa gira sobre el lomo: 0 grados = apoyada en la pagina derecha, 180 = en la izquierda.
    /// </summary>
    public static class HeldBookMath
    {
        /// <summary>Segundos de grip por debajo de los cuales soltar no cierra el libro: queda en la mano (como el agarre «pegado»).</summary>
        public const float TapSeconds = 0.35f;
        /// <summary>Duracion (s) de la animacion de pasar la hoja.</summary>
        public const float TurnSeconds = 0.38f;
        /// <summary>Distancia (m) de la hoja a la que el dedo cuenta como apoyado.</summary>
        public const float TouchDepth = 0.03f;
        /// <summary>Lado (m) de la esquina de abajo de cada pagina donde un toque o un pellizco pasa la hoja.</summary>
        public const float CornerWidth = 0.065f, CornerHeight = 0.075f;
        /// <summary>Angulo minimo (grados) que tiene que ocupar la altura de las mayusculas del cuerpo para leerse comodo en el Quest 3.</summary>
        public const float MinCapDegrees = 0.5f;

        /// <summary>Doble pagina destino de un paso (+1 / -1), sin salirse de [0, count).</summary>
        public static int Step(int index, int delta, int count)
        {
            if (count <= 0) return 0;
            int target = index + (delta > 0 ? 1 : delta < 0 ? -1 : 0);
            return Mathf.Clamp(target, 0, count - 1);
        }

        /// <summary>Angulo de la hoja (0..180) que sigue a la yema (en espacio del libro): 0 sobre la derecha, 90 de canto, 180 sobre la izquierda.</summary>
        public static float LeafAngle(Vector3 local)
        {
            // La hoja se levanta hacia los ojos (-Z). Detras del libro (z > 0) se queda pegada a la pagina de ese lado.
            // Sin Mathf.Max: con z = 0 devolveria -0 y Atan2(-0, x<0) da -180 (la hoja izquierda caia a 0 grados).
            float lift = local.z < 0f ? -local.z : 0f;
            if (lift < 1e-5f && Mathf.Abs(local.x) < 1e-5f) return 90f;
            float angle = Mathf.Atan2(lift, local.x) * Mathf.Rad2Deg;
            return Mathf.Clamp(angle, 0f, 180f);
        }

        /// <summary>Al soltar la hoja arrastrada: true si pasa (hacia adelante, mas de 90 grados; hacia atras, menos de 90).</summary>
        public static bool Completes(float angle, bool forward) => forward ? angle > 90f : angle < 90f;

        /// <summary>Angulo de la hoja animada a la fraccion t (0..1), con arranque y llegada suaves.</summary>
        public static float AnimatedAngle(float from, float to, float t) => Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t)));

        /// <summary>
        /// Doble pagina que se ve con la hoja a ese angulo: hasta los 90 grados la de partida; pasado el canto, la de destino.
        /// </summary>
        public static int VisibleSpread(int from, int to, float angle, bool forward)
        {
            if (from == to) return from;
            return forward ? (angle > 90f ? to : from) : (angle < 90f ? to : from);
        }

        /// <summary>
        /// True si el punto (espacio del libro) esta apoyado en la esquina de abajo de afuera de la pagina derecha
        /// (<paramref name="right"/>) o izquierda.
        /// </summary>
        public static bool InCorner(Vector3 local, bool right, float pageWidth, float pageHeight)
        {
            if (Mathf.Abs(local.z) > TouchDepth) return false;
            float outer = right ? local.x : -local.x;
            if (outer < pageWidth - CornerWidth || outer > pageWidth + 0.02f) return false;
            float bottom = -pageHeight / 2f;
            return local.y >= bottom - 0.02f && local.y <= bottom + CornerHeight;
        }

        /// <summary>True si el punto (espacio del libro) esta apoyado sobre un rectangulo de la hoja (centro y tamaño en X/Y).</summary>
        public static bool Touches(Vector3 local, Vector2 center, Vector2 size)
        {
            if (Mathf.Abs(local.z) > TouchDepth) return false;
            return Mathf.Abs(local.x - center.x) <= size.x / 2f && Mathf.Abs(local.y - center.y) <= size.y / 2f;
        }

        /// <summary>
        /// Interseccion de un rayo (espacio del libro) con el plano de las hojas (z = 0). False si va paralelo, hacia atras o
        /// mas lejos que <paramref name="maxDistance"/>.
        /// </summary>
        public static bool RayOnPage(Vector3 origin, Vector3 direction, float maxDistance, out Vector3 hit)
        {
            hit = Vector3.zero;
            if (Mathf.Abs(direction.z) < 1e-5f) return false;
            float t = -origin.z / direction.z;
            if (t < 0f || t * direction.magnitude > maxDistance) return false;
            hit = origin + direction * t;
            hit.z = 0f;
            return true;
        }

        /// <summary>Angulo (grados) que ocupa una altura <paramref name="height"/> (m) vista a <paramref name="distance"/> (m).</summary>
        public static float VisualDegrees(float height, float distance) =>
            distance <= 0f ? 180f : 2f * Mathf.Atan2(height / 2f, distance) * Mathf.Rad2Deg;

        /// <summary>
        /// Se cierra el libro al soltar el grip? Un toque corto (menos de <see cref="TapSeconds"/>) lo deja en la mano; si ya estaba
        /// «pegado» se cierra con el proximo apretón, no al soltar.
        /// </summary>
        public static bool ClosesOnRelease(float heldSeconds, bool sticky) => !sticky && heldSeconds >= TapSeconds;
    }
}
