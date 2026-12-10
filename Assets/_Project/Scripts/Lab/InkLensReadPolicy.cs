using UnityEngine;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Lentes de tinta (lentes26): cuando leer un lienzo que tiene dibujo pero no se lanzo. Antes la placa solo se llenaba al lanzar
    /// (SealAnalyzed sale de SpellCaster.Cast), asi que un atril, el papel del laboratorio o un lienzo de tutorial con dibujo no
    /// mostraban nada. Logica pura: la placa elige con esto un lienzo por vez, el mas cerca de la mirada, y solo si su dibujo cambio.
    /// </summary>
    public static class InkLensReadPolicy
    {
        /// <summary>Segundos entre lecturas sin lanzar (la lectura pasa por la red: una por vez, no por cuadro).</summary>
        public const float ReadInterval = 0.5f;
        /// <summary>Hasta donde se lee (m): igual que las etiquetas de la mirada.</summary>
        public const float MaxDistance = LabGazeTags.MaxDistance;
        /// <summary>Angulo maximo entre la mirada y el lienzo para leerlo (grados).</summary>
        public const float MaxAngleDeg = 40f;

        /// <summary>True si toca otra lectura (pasaron <see cref="ReadInterval"/> segundos desde la ultima).</summary>
        public static bool ReadDue(float now, float lastReadAt) => now - lastReadAt >= ReadInterval;

        /// <summary>
        /// True si el lienzo hay que leerlo: tiene dibujo y no esta lanzandose, y nunca se leyo o su dibujo cambio desde la ultima lectura.
        /// </summary>
        public static bool NeedsRead(bool empty, bool busy, bool hasReading, bool sameDrawing)
        {
            if (empty || busy) return false;
            return !hasReading || !sameDrawing;
        }

        /// <summary>
        /// Entre los <paramref name="count"/> lienzos marcados en <paramref name="stale"/>, el mas alineado con la mirada dentro de
        /// <see cref="MaxDistance"/> y <see cref="MaxAngleDeg"/>. -1 si ninguno. Sin allocations.
        /// </summary>
        public static int PickNext(Vector3 eye, Vector3 forward, Vector3[] centers, bool[] stale, int count)
        {
            if (centers == null || stale == null) return -1;
            count = Mathf.Min(count, Mathf.Min(centers.Length, stale.Length));
            float minDot = Mathf.Cos(MaxAngleDeg * Mathf.Deg2Rad);
            float best = -2f;
            int pick = -1;
            Vector3 f = forward.sqrMagnitude > 1e-8f ? forward.normalized : Vector3.forward;
            for (int i = 0; i < count; i++)
            {
                if (!stale[i]) continue;
                Vector3 to = centers[i] - eye;
                float distance = to.magnitude;
                if (distance > MaxDistance) continue;
                float dot = distance > 1e-4f ? Vector3.Dot(f, to / distance) : 1f;
                if (dot < minDot || dot <= best) continue;
                best = dot;
                pick = i;
            }
            return pick;
        }
    }
}
