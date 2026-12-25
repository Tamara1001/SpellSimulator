using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>Cuentas puras de las manos de PC (primera persona): retroceso ante paredes, suavizado y balanceo al caminar.</summary>
    public static class PcArmsMath
    {
        /// <summary>
        /// 0 = brazos libres, 1 = brazos pegados al cuerpo. Crece cuando la primera superficie esta a menos de
        /// <paramref name="castLength"/> de la camara; por debajo de <paramref name="margin"/> ya vale 1.
        /// </summary>
        public static float Retraction(float hitDistance, float castLength, float margin)
        {
            if (castLength <= margin) return 0f;
            return Mathf.Clamp01(Mathf.InverseLerp(castLength, margin, hitDistance));
        }

        /// <summary>Factor de interpolacion independiente de los fps: 1 - e^(-rate*dt).</summary>
        public static float Smoothing(float rate, float deltaTime) => 1f - Mathf.Exp(-Mathf.Max(0f, rate) * Mathf.Max(0f, deltaTime));

        /// <summary>Desplazamiento (x lateral, y vertical) del balanceo: <paramref name="phase"/> en radianes, <paramref name="speed01"/> de 0 a 1.</summary>
        public static Vector2 Bob(float phase, float speed01, float amplitude)
        {
            float s = Mathf.Clamp01(speed01) * amplitude;
            return new Vector2(Mathf.Sin(phase) * s * 0.5f, Mathf.Cos(phase * 2f) * s);
        }

        /// <summary>Segundos en subir la mano al agarrar algo y en guardarla al soltarlo (manos31).</summary>
        public const float ShowSeconds = 0.14f, HideSeconds = 0.2f;

        /// <summary>Cuánto está a la vista la mano (0..1), un paso después. Con <paramref name="dt"/> 0 (armado, harness) va directo.</summary>
        public static float StepShown(float shown, bool wanted, float dt)
        {
            if (dt <= 0f) return wanted ? 1f : 0f;
            return Mathf.MoveTowards(shown, wanted ? 1f : 0f, dt / (wanted ? ShowSeconds : HideSeconds));
        }

        /// <summary>Recorta la muneca a lo que alcanza el brazo (una fraccion del largo total) desde el hombro.</summary>
        public static Vector3 ClampReach(Vector3 shoulder, Vector3 target, float armLength, float fraction)
        {
            return shoulder + Vector3.ClampMagnitude(target - shoulder, Mathf.Max(0f, armLength * fraction));
        }

        /// <summary>
        /// Cuanto (m) hay que adelantar el hombro para que la muneca llegue al objetivo (0 si ya alcanza, tope <paramref name="max"/>).
        /// Se usa con lo agarrado: los puntos de agarre de la camara quedan mas lejos que el brazo del modelo. <paramref name="current"/>
        /// = lo que ya esta adelantado el hombro medido (si sobra alcance, el resultado baja).
        /// </summary>
        public static float ReachShift(Vector3 shoulder, Vector3 target, float armLength, float fraction, float max, float current = 0f)
        {
            return Mathf.Clamp(current + Vector3.Distance(shoulder, target) - armLength * fraction, 0f, Mathf.Max(0f, max));
        }
    }
}
