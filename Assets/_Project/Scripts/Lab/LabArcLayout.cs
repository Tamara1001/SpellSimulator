using UnityEngine;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Laboratorio 20 (L20a): disposición en arco al frente del jugador, nada detrás. Marco del banco: origen donde se para el
    /// jugador, +Z hacia la pista; un ángulo (rumbo) de 0° es adelante y positivo hacia la derecha. Cada mueble mira al jugador
    /// (su +Z local apunta hacia afuera, su frente hacia el origen).
    /// Los radios y ángulos salen de buscar el arco más cerrado en que las huellas no se pisan (Logs/tanda/laboratorio20/arco.mjs):
    /// vista previa con LANZAR a 0,75 m (se alcanza sin dar un paso), escritorios a ±39° (frente a 1,0 m), sobre cada escritorio su
    /// tablero de variables, y a los costados el atril alto (derecha) y el atril del grimorio (izquierda, L20d).
    /// </summary>
    public static class LabArcLayout
    {
        /// <summary>Vista previa con LANZAR, al frente.</summary>
        public const float PreviewDeg = 0f, PreviewRadius = 0.75f;
        /// <summary>Escritorios (sello a la izquierda, campo a la derecha): centro a ±39°.</summary>
        public const float DeskDeg = 39f, DeskRadius = 1.3f;
        /// <summary>Tablero de variables detrás de cada escritorio (avanzado sobre el del sello, entorno sobre el del campo), alzado.</summary>
        public const float HutchRadius = 1.7f, HutchCenterY = 1.65f;
        /// <summary>Atril alto con el lienzo de dibujo (derecha).</summary>
        public const float EaselDeg = 84.5f, EaselRadius = 1.35f;
        /// <summary>Atril del grimorio (izquierda, L20d).</summary>
        public const float GrimoireDeg = -79.5f, GrimoireRadius = 1.25f;
        /// <summary>Faroles de pie entre los escritorios y los atriles.</summary>
        public const float LampDeg = 62f, LampRadius = 1.95f;
        /// <summary>Ningún mueble más allá de este rumbo (se ve girando la cabeza, nunca a la espalda).</summary>
        public const float MaxDeg = 85f;
        /// <summary>El campo de prueba se ve entre los tableros: ningún tablero entra en ±este rumbo.</summary>
        public const float FieldViewDeg = 20f;

        /// <summary>Huellas en planta (ancho × fondo, m) de los FBX de E2 y del tablero.</summary>
        public static readonly Vector2 PreviewSize = new Vector2(0.66f, 0.42f), DeskSize = new Vector2(0.92f, 0.59f),
            EaselSize = new Vector2(0.68f, 0.62f), GrimoireSize = new Vector2(0.5f, 0.45f), HutchSize = new Vector2(0.98f, 0.2f);

        /// <summary>Punto del banco a <paramref name="deg"/> de rumbo y <paramref name="radius"/> m (en el piso).</summary>
        public static Vector3 Point(float deg, float radius)
        {
            float r = deg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(r) * radius, 0f, Mathf.Cos(r) * radius);
        }

        /// <summary>Rotación de un mueble en ese rumbo: su +Z hacia afuera, su frente hacia el jugador.</summary>
        public static Quaternion Facing(float deg) => Quaternion.Euler(0f, deg, 0f);

        /// <summary>Rumbo (°) de un punto del banco: 0 adelante, + a la derecha.</summary>
        public static float Bearing(Vector3 local) => Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;

        /// <summary>Distancia horizontal del jugador al frente de un mueble (su borde más cercano).</summary>
        public static float FrontDistance(float radius, Vector2 size) => radius - size.y * 0.5f;

        /// <summary>
        /// ¿Se pisan dos huellas (rectángulos que miran al jugador) dejando <paramref name="gap"/> m entre ellas? Ejes separadores.
        /// </summary>
        public static bool Overlap(float degA, float radiusA, Vector2 sizeA, float degB, float radiusB, Vector2 sizeB, float gap)
        {
            Vector2 ca = Flat(Point(degA, radiusA)), cb = Flat(Point(degB, radiusB));
            Vector2 ua = Tangent(degA), ra = Radial(degA), ub = Tangent(degB), rb = Radial(degB);
            Vector2[] axes = { ua, ra, ub, rb };
            foreach (Vector2 axis in axes)
            {
                float a = Vector2.Dot(ca, axis), b = Vector2.Dot(cb, axis);
                float ha = Extent(axis, ua, ra, sizeA), hb = Extent(axis, ub, rb, sizeB);
                if (Mathf.Abs(a - b) >= ha + hb + gap) return false;
            }
            return true;
        }

        /// <summary>Rumbo del borde de un tablero más cercano al centro (su esquina interior, vista desde el jugador).</summary>
        public static float InnerEdgeDeg(float deg, float radius, Vector2 size)
        {
            float sign = Mathf.Sign(deg);
            Vector2 c = Flat(Point(deg, radius)), u = Tangent(deg), r = Radial(deg);
            Vector2 corner = c - u * (sign * size.x * 0.5f) - r * (size.y * 0.5f);
            return Mathf.Abs(Mathf.Atan2(corner.x, corner.y) * Mathf.Rad2Deg);
        }

        private static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
        private static Vector2 Radial(float deg) => Flat(Point(deg, 1f));
        private static Vector2 Tangent(float deg)
        {
            float r = deg * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(r), -Mathf.Sin(r));
        }
        private static float Extent(Vector2 axis, Vector2 u, Vector2 r, Vector2 size)
            => Mathf.Abs(Vector2.Dot(axis, u)) * size.x * 0.5f + Mathf.Abs(Vector2.Dot(axis, r)) * size.y * 0.5f;
    }
}
