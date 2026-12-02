using UnityEngine;

namespace SpellSimulator.Core
{
    /// <summary>
    /// Historial corto de la pose de una mano (VR) para arrojar: la velocidad lineal y angular al soltar sale de las ultimas
    /// muestras (ventana de ~0,1 s), no de un solo cuadro (ruidoso y ya frenado cuando se abre el grip). Buffer circular
    /// preasignado: sin allocations por cuadro. Logica pura (se prueba en EditMode con tiempos falsos).
    /// </summary>
    public sealed class HandMotion
    {
        private const int Capacity = 24;
        /// <summary>Ventana (s) sobre la que se promedia la velocidad al soltar.</summary>
        public const float Window = 0.12f;

        private readonly Vector3[] pos = new Vector3[Capacity];
        private readonly Quaternion[] rot = new Quaternion[Capacity];
        private readonly float[] time = new float[Capacity];
        private int head, count;

        public void Clear() { head = 0; count = 0; }

        public void Record(Vector3 position, Quaternion rotation, float now)
        {
            // Un salto atras en el tiempo (reinicio) invalida lo guardado.
            if (count > 0 && now < time[(head - 1 + Capacity) % Capacity]) Clear();
            pos[head] = position;
            rot[head] = rotation;
            time[head] = now;
            head = (head + 1) % Capacity;
            if (count < Capacity) count++;
        }

        /// <summary>Muestra mas vieja dentro de la ventana (indice en el buffer), o -1 si no hay dos muestras utiles.</summary>
        private int OldestInWindow(float window)
        {
            if (count < 2) return -1;
            int newest = (head - 1 + Capacity) % Capacity;
            int best = -1;
            for (int i = 1; i < count; i++)
            {
                int idx = (head - 1 - i + Capacity * 2) % Capacity;
                if (time[newest] - time[idx] > window) break;
                best = idx;
            }
            return best;
        }

        /// <summary>Velocidad lineal (m/s): la mayor entre la ventana completa y la mitad reciente (si la mano ya freno, no se pierde el pico).</summary>
        public Vector3 Velocity()
        {
            Vector3 full = VelocityOver(Window);
            Vector3 recent = VelocityOver(Window * 0.5f);
            return recent.sqrMagnitude > full.sqrMagnitude ? recent : full;
        }

        private Vector3 VelocityOver(float window)
        {
            int o = OldestInWindow(window);
            if (o < 0) return Vector3.zero;
            int n = (head - 1 + Capacity) % Capacity;
            float dt = time[n] - time[o];
            return dt > 1e-4f ? (pos[n] - pos[o]) / dt : Vector3.zero;
        }

        /// <summary>Velocidad angular (rad/s, ejes del mundo) sobre la ventana.</summary>
        public Vector3 AngularVelocity()
        {
            int o = OldestInWindow(Window);
            if (o < 0) return Vector3.zero;
            int n = (head - 1 + Capacity) % Capacity;
            float dt = time[n] - time[o];
            if (dt <= 1e-4f) return Vector3.zero;
            Quaternion delta = rot[n] * Quaternion.Inverse(rot[o]);
            delta.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            if (float.IsNaN(axis.x) || float.IsInfinity(axis.x)) return Vector3.zero;
            return axis * (angle * Mathf.Deg2Rad / dt);
        }
    }

    /// <summary>Decision al soltar un objeto con la mano en VR (logica pura).</summary>
    public static class ThrowMath
    {
        public enum Outcome { Drop, Pin, Throw }

        /// <summary>Rapida = arroja; casi inmovil = queda flotando (si se puede fijar); en el medio cae heredando la velocidad.</summary>
        public static Outcome Decide(float handSpeed, float throwMin, float pinMax) =>
            handSpeed >= throwMin ? Outcome.Throw : handSpeed <= pinMax ? Outcome.Pin : Outcome.Drop;
    }
}
