using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Hacia dónde mira el cuerpo respecto de la raíz del jugador (multiplayer6). La cabeza gira libre y el cuerpo la acompaña así:
    /// <list type="bullet">
    /// <item>pasado <see cref="MaxTwist"/> entre cabeza y cuerpo, el cuerpo gira lo que haga falta para no pasarse (stick o cabeza real);</item>
    /// <item>si la cabeza se queda <see cref="DwellSeconds"/> mirando hacia un mismo lado (sin moverse más de <see cref="SteadyBand"/>), el cuerpo se
    /// va girando hacia ahí;</item>
    /// <item>caminando, el cuerpo se alinea enseguida con la cabeza.</item>
    /// </list>
    /// Lo usan el cuerpo local (<see cref="PlayerAvatar"/>, se ve en el espejo y viaja en <see cref="BodyPose.BodyYaw"/>) y el remoto sin pose
    /// (<see cref="RemoteAvatarPose"/>). Lógica pura, cubierta por BodyTurnMathTests. Ángulos en grados, en Y, relativos a la raíz.
    /// </summary>
    public static class BodyTurnMath
    {
        /// <summary>Giro máximo de la cabeza respecto del cuerpo; pasado esto el cuerpo la sigue sí o sí.</summary>
        public const float MaxTwist = 50f;
        /// <summary>Segundos mirando hacia un mismo lado para que el cuerpo se gire hacia ahí.</summary>
        public const float DwellSeconds = 2f;
        /// <summary>Cuánto puede moverse la cabeza (grados) y seguir contando como «mirando al mismo lado».</summary>
        public const float SteadyBand = 15f;
        /// <summary>Por debajo de esta diferencia cabeza-cuerpo no hace falta girar el cuerpo.</summary>
        public const float DeadZone = 8f;
        /// <summary>Velocidad (por segundo) del giro hacia donde mira, parado y caminando.</summary>
        public const float DwellRate = 3f, WalkRate = 6f;
        /// <summary>A partir de este peso del andar (0..1) cuenta como caminando.</summary>
        public const float WalkingWeight = 0.3f;

        public struct State
        {
            public float BodyYaw;
            public float AnchorYaw;
            public float SteadyTime;
            public bool Started;
        }

        /// <summary>Un paso. Devuelve el giro del cuerpo en (-180, 180].</summary>
        public static float Step(ref State s, float headYaw, float gaitWeight, float dt)
        {
            if (!s.Started) { s = new State { BodyYaw = Wrap(headYaw), AnchorYaw = headYaw, Started = true }; return s.BodyYaw; }
            if (dt < 0f) dt = 0f;

            // ¿Sigue mirando hacia el mismo lado?
            if (Mathf.Abs(Mathf.DeltaAngle(s.AnchorYaw, headYaw)) > SteadyBand) { s.AnchorYaw = headYaw; s.SteadyTime = 0f; }
            else s.SteadyTime += dt;

            // Tope: el cuerpo no deja que la cabeza se pase de MaxTwist.
            float delta = Mathf.DeltaAngle(s.BodyYaw, headYaw);
            if (delta > MaxTwist) { s.BodyYaw = headYaw - MaxTwist; delta = MaxTwist; }
            else if (delta < -MaxTwist) { s.BodyYaw = headYaw + MaxTwist; delta = -MaxTwist; }

            float rate = 0f;
            if (gaitWeight >= WalkingWeight) rate = WalkRate;
            else if (s.SteadyTime >= DwellSeconds && Mathf.Abs(delta) > DeadZone) rate = DwellRate;
            if (rate > 0f) s.BodyYaw += delta * (1f - Mathf.Exp(-rate * dt));
            s.BodyYaw = Wrap(s.BodyYaw);
            return s.BodyYaw;
        }

        /// <summary>Giro en Y (grados) de una dirección relativa a la raíz. Casi vertical: <paramref name="fallback"/>.</summary>
        public static float YawOf(Vector3 localDirection, float fallback)
        {
            if (localDirection.x * localDirection.x + localDirection.z * localDirection.z < 0.0025f) return fallback;
            return Mathf.Atan2(localDirection.x, localDirection.z) * Mathf.Rad2Deg;
        }

        public static float Wrap(float degrees)
        {
            float a = Mathf.Repeat(degrees + 180f, 360f) - 180f;
            return a <= -180f ? 180f : a;
        }
    }
}
