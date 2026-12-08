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

        /// <summary>
        /// Guarda la pose en el espacio de <paramref name="space"/> (VR: el padre del mando, que camina y gira con el jugador). Asi el
        /// giro por pasos o suave y la caminata no cuentan como movimiento de la mano (agarre-vr4). Sin espacio, en el mundo.
        /// </summary>
        public void RecordIn(Transform space, Vector3 worldPosition, Quaternion worldRotation, float now)
        {
            if (space == null) { Record(worldPosition, worldRotation, now); return; }
            Record(space.InverseTransformPoint(worldPosition), Quaternion.Inverse(space.rotation) * worldRotation, now);
        }

        /// <summary>Velocidad guardada con <see cref="RecordIn"/>, pasada a ejes del mundo con la pose actual del espacio.</summary>
        public Vector3 VelocityIn(Transform space) => space != null ? space.TransformVector(Velocity()) : Velocity();

        /// <summary>Velocidad angular guardada con <see cref="RecordIn"/>, en ejes del mundo.</summary>
        public Vector3 AngularVelocityIn(Transform space) => space != null ? space.TransformDirection(AngularVelocity()) : AngularVelocity();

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

        /// <summary>Cuanto hacia atras (s) se busca el pico del gesto: al abrir el grip la mano ya viene frenando.</summary>
        private const float PeakLookback = 0.2f;
        /// <summary>Ancho (s) de cada tramo sobre el que se mide la velocidad (suficiente para filtrar el temblor).</summary>
        private const float PeakSpan = 0.05f;

        /// <summary>Velocidad lineal (m/s): el tramo mas rapido de los ultimos ~0,2 s.</summary>
        public Vector3 Velocity()
        {
            Vector3 best = Vector3.zero;
            if (count < 2) return best;
            int newest = (head - 1 + Capacity) % Capacity;
            for (int e = 0; e < count; e++)
            {
                int end = (head - 1 - e + Capacity * 2) % Capacity;
                if (time[newest] - time[end] > PeakLookback) break;
                for (int s = e + 1; s < count; s++)
                {
                    int start = (head - 1 - s + Capacity * 2) % Capacity;
                    float dt = time[end] - time[start];
                    if (dt < PeakSpan - 1e-4f) continue;
                    if (dt <= Window)
                    {
                        Vector3 v = (pos[end] - pos[start]) / dt;
                        if (v.sqrMagnitude > best.sqrMagnitude) best = v;
                    }
                    break;
                }
            }
            return best;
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

        /// <summary>Brazo maximo (m) con que el giro de la muñeca suma velocidad al objeto.</summary>
        public const float MaxLever = 1f;
        public const float MaxThrowSpeed = 18f;

        /// <summary>
        /// Velocidad del punto agarrado: la de la mano mas el giro de la muñeca por el brazo hasta el objeto. Sin esto, lo que se
        /// sostiene lejos (cajas, barriles) apenas se movia al hacer el gesto de tirar.
        /// </summary>
        public static Vector3 GrabPointVelocity(Vector3 handVelocity, Vector3 handAngular, Vector3 handToObject) =>
            handVelocity + Vector3.Cross(handAngular, Vector3.ClampMagnitude(handToObject, MaxLever));

        /// <summary>Velocidad de salida: escalada, algo menor para lo pesado (desde 10 kg) y con tope.</summary>
        public static Vector3 Launch(Vector3 grabVelocity, float scale, float mass) =>
            Vector3.ClampMagnitude(grabVelocity * (scale / (1f + Mathf.Max(0f, mass - 10f) / 80f)), MaxThrowSpeed);

        /// <summary>Rapida = arroja; casi inmovil = queda flotando (si se puede fijar); en el medio cae heredando la velocidad.</summary>
        public static Outcome Decide(float handSpeed, float throwMin, float pinMax) =>
            handSpeed >= throwMin ? Outcome.Throw : handSpeed <= pinMax ? Outcome.Pin : Outcome.Drop;
    }
}
