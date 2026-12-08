using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Marcha del cuerpo de un jugador REMOTO (<see cref="RemoteAvatarPose"/>). No llega nada extra por red: la velocidad sale de cuánto se
    /// mueve la raíz del avatar entre cuadros y los pies siguen un ciclo (fase) que avanza con la distancia recorrida. Sin rayos al piso:
    /// el remoto pisa a la altura de sus propios pies (barato para el Quest). Puro, con tests.
    /// </summary>
    internal static class RemoteGaitMath
    {
        /// <summary>Velocidad (m/s) desde la que empieza a caminar; por debajo, parado.</summary>
        internal const float WalkStart = 0.2f;
        /// <summary>Velocidad (m/s) con la marcha completa.</summary>
        internal const float WalkFull = 1.2f;
        /// <summary>Un salto de la raíz mayor que esto (m) en un cuadro es una teletransportación (portal, reaparición): no se camina.</summary>
        internal const float TeleportJump = 1f;

        /// <summary>Peso de la marcha (0 parado, 1 caminando) según la velocidad horizontal.</summary>
        internal static float GaitWeight(float speed) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(WalkStart, WalkFull, speed));

        /// <summary>Largo del paso (m, de un pie al otro) para esa velocidad: más largo al correr, con tope.</summary>
        internal static float Stride(float speed, float scale) => Mathf.Lerp(0.42f, 0.95f, Mathf.InverseLerp(WalkStart, 4.5f, speed)) * scale;

        /// <summary>Nueva fase del ciclo (radianes, en [0, 2π)): un ciclo completo son dos pasos.</summary>
        internal static float AdvancePhase(float phase, float speed, float dt, float stride)
        {
            if (stride <= 0.0001f || dt <= 0f) return phase;
            float next = phase + Mathf.PI * speed * dt / stride;
            return Mathf.Repeat(next, 2f * Mathf.PI);
        }

        /// <summary>
        /// Desplazamiento de un pie respecto de su lugar de reposo: <paramref name="along"/> en la dirección de la marcha (m) y
        /// <paramref name="lift"/> hacia arriba (m). <paramref name="side"/> 0 = izquierdo, 1 = derecho (medio ciclo de diferencia).
        /// El pie se levanta solo mientras avanza (la mitad del ciclo en que va hacia adelante).
        /// </summary>
        internal static void FootOffset(float phase, int side, float weight, float stride, float liftHeight, out float along, out float lift)
        {
            float p = phase + (side == 0 ? 0f : Mathf.PI);
            along = Mathf.Sin(p) * stride * 0.5f * weight;
            lift = Mathf.Max(0f, Mathf.Cos(p)) * liftHeight * weight;
        }

        /// <summary>Balanceo de la pelvis (m hacia abajo): baja dos veces por ciclo, cuando los pies se cruzan.</summary>
        internal static float PelvisBob(float phase, float weight, float amount) => Mathf.Abs(Mathf.Cos(phase)) * amount * weight;

        /// <summary>
        /// En PC llegan la mano principal y la secundaria, no cuál es la derecha (depende del ajuste del otro jugador). Se asignan por su
        /// lado respecto del cuerpo: la que está más a la derecha (x local mayor) va al brazo derecho. Empate: la principal es la derecha.
        /// </summary>
        internal static bool MainIsRight(Vector3 mainLocal, Vector3 secondaryLocal) => mainLocal.x >= secondaryLocal.x;

        /// <summary>Velocidad horizontal suavizada desde el desplazamiento de la raíz (cero si fue un salto o no pasó tiempo).</summary>
        internal static Vector3 SmoothVelocity(Vector3 current, Vector3 displacement, float dt, float rate)
        {
            if (dt <= 0f) return current;
            Vector3 planar = new Vector3(displacement.x, 0f, displacement.z);
            if (planar.sqrMagnitude > TeleportJump * TeleportJump) return Vector3.zero;
            return Vector3.Lerp(current, planar / dt, 1f - Mathf.Exp(-rate * dt));
        }

        /// <summary>Giro máximo (grados) de la cabeza respecto del cuerpo antes de que el cuerpo la siga sí o sí.</summary>
        internal const float MaxTwist = 50f;
        /// <summary>Qué tan rápido el cuerpo se alinea con la cabeza: parado (lento) y caminando (rápido), por segundo.</summary>
        internal const float AlignStill = 1.2f, AlignWalking = 6f;
        /// <summary>Fracción del giro cabeza-cuerpo que hace el pecho (el resto lo hace el cuello).</summary>
        internal const float ChestShare = 0.35f;

        /// <summary>
        /// Giro (grados, en Y, relativo a la raíz de red) hacia el que mira el cuerpo de un jugador remoto en VR sin pose de cuerpo: la cabeza gira
        /// libre hasta <see cref="MaxTwist"/> y el cuerpo la va siguiendo, despacio parado y rápido al caminar. En PC la cabeza mira al frente de la
        /// raíz (giro 0) y el cuerpo también. Devuelve un ángulo en (-180, 180].
        /// </summary>
        internal static float FollowYaw(float bodyYaw, float headYaw, float gaitWeight, float dt)
        {
            float delta = Mathf.DeltaAngle(bodyYaw, headYaw);
            if (delta > MaxTwist) { bodyYaw = headYaw - MaxTwist; delta = MaxTwist; }
            else if (delta < -MaxTwist) { bodyYaw = headYaw + MaxTwist; delta = -MaxTwist; }
            if (dt > 0f)
            {
                float rate = Mathf.Lerp(AlignStill, AlignWalking, Mathf.Clamp01(gaitWeight));
                bodyYaw += delta * (1f - Mathf.Exp(-rate * dt));
            }
            return Wrap(bodyYaw);
        }

        /// <summary>Giro en Y (grados) de una rotación: hacia dónde apunta su frente proyectado al piso. Mirando recto arriba o abajo: <paramref name="fallback"/>.</summary>
        internal static float Yaw(Quaternion rotation, float fallback)
        {
            Vector3 f = rotation * Vector3.forward;
            if (f.x * f.x + f.z * f.z < 0.0025f) return fallback;
            return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        }

        /// <summary>Cabeceo (grados, positivo hacia abajo como en Unity) de una rotación.</summary>
        internal static float Pitch(Quaternion rotation)
        {
            Vector3 f = rotation * Vector3.forward;
            return -Mathf.Asin(Mathf.Clamp(f.y, -1f, 1f)) * Mathf.Rad2Deg;
        }

        internal static float Wrap(float degrees)
        {
            float a = Mathf.Repeat(degrees + 180f, 360f) - 180f;
            return a <= -180f ? 180f : a;
        }
    }
}
