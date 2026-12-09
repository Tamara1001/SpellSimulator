using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Paneles flotantes delante de la cabeza (menú, grimorio, controles): que no queden detrás de una pared (tanda paneles24, bug de
    /// Tamara en interiores). Puro, sin escena: <see cref="PanelWallGuard"/> mide el espacio libre con la física y esto decide.
    /// Regla: si hay pared antes del punto, el panel se acerca hasta delante de ella (mínimo <see cref="MinDistance"/>) y se achica en la
    /// misma proporción, así se ve del mismo tamaño; si ni así entra, se gira hacia el lado más libre.
    /// </summary>
    public static class PanelPlacementMath
    {
        /// <summary>Lo más cerca que se pone un panel de los ojos (m).</summary>
        public const float MinDistance = 0.35f;
        /// <summary>Separación del panel a la pared (m): no se mete en ella ni parpadea contra su cara.</summary>
        public const float WallMargin = 0.08f;
        /// <summary>No se achica por debajo de esto (a <see cref="MinDistance"/> de un panel pensado a 2 m queda en ~0,18).</summary>
        public const float MinScale = 0.15f;

        /// <summary>Giros (grados) a probar si al frente no entra, del más chico al más grande: el primero que entra gana.</summary>
        public static readonly float[] YawOffsets = { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 135f, -135f, 180f };

        /// <summary>Lugar libre delante de la pared en esa dirección. <paramref name="clearance"/>: distancia a la pared (infinito si no hay).</summary>
        public static float Room(float clearance, float margin) => clearance - margin;

        /// <summary>
        /// Distancia a la que va el panel (la deseada o delante de la pared) y su escala para conservar el tamaño angular.
        /// <paramref name="fits"/> es false si ni a la distancia mínima entra: ahí conviene girarlo (<see cref="BestDirection"/>).
        /// </summary>
        public static float Fit(float desired, float clearance, float minDistance, float margin, out float scale, out bool fits)
        {
            float room = Room(clearance, margin);
            if (room >= desired) { scale = 1f; fits = true; return desired; }
            fits = room >= minDistance;
            float d = Mathf.Max(room, minDistance);
            scale = ScaleFor(d, desired);
            return d;
        }

        /// <summary>Escala que conserva el tamaño angular de un panel pensado a <paramref name="desired"/> puesto a <paramref name="distance"/>.</summary>
        public static float ScaleFor(float distance, float desired) =>
            desired <= 0f ? 1f : Mathf.Clamp(distance / desired, MinScale, 1f);

        /// <summary>
        /// Qué giro de <see cref="YawOffsets"/> usar con el espacio libre medido en cada uno (<paramref name="clearances"/>, mismo orden).
        /// Al frente si entra acercándolo; si no, el primero en el que entra entero; si no, el primero en el que entra acercado; si
        /// no hay ninguno, el más libre.
        /// </summary>
        public static int BestDirection(float[] clearances, int count, float desired, float minDistance, float margin)
        {
            if (clearances == null || count <= 0) return 0;
            if (Room(clearances[0], margin) >= minDistance) return 0;
            for (int i = 1; i < count; i++) if (Room(clearances[i], margin) >= desired) return i;
            for (int i = 1; i < count; i++) if (Room(clearances[i], margin) >= minDistance) return i;
            int best = 0;
            for (int i = 1; i < count; i++) if (clearances[i] > clearances[best]) best = i;
            return best;
        }

        /// <summary>Dirección horizontal de un yaw en grados (0 = +Z).</summary>
        public static Vector3 Direction(float yaw)
        {
            float r = yaw * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(r), 0f, Mathf.Cos(r));
        }

        /// <summary>Yaw (grados) de una dirección; la vertical se ignora. Mirando recto arriba o abajo devuelve 0.</summary>
        public static float YawOf(Vector3 forward)
        {
            forward.y = 0f;
            return forward.sqrMagnitude < 0.0001f ? 0f : Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
        }
    }
}
