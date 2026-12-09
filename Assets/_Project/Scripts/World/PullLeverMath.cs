using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Matematica pura de las palancas que se bajan con la mano (<see cref="PullLever"/>, tanda palancas17). El estado es el recorrido
    /// <c>t</c>: 0 = arriba (tope de reposo), 1 = abajo (tope que la acciona). En VR la mano empuja la perilla a lo largo de su arco: lo que se
    /// mueve sobre la tangente de bajada, dividido el largo del arco, es recorrido. En PC el mouse hacia abajo baja la palanca. Al llegar al
    /// tope contrario al de partida se acciona (clic). Al soltarla vuelve sola a su tope de reposo.
    /// </summary>
    public static class PullLeverMath
    {
        /// <summary>Margen (fraccion del recorrido) para contar que llego a un tope: el rayo y la mano tiemblan.</summary>
        public const float StopEpsilon = 0.02f;

        /// <summary>Pixeles de mouse hacia abajo que recorren toda la palanca en PC (como el arrastre de las perillas, LabControl: 320).</summary>
        public const float PcFullRangePixels = 240f;

        /// <summary>Recorrido por segundo con que vuelve sola al tope de reposo cuando se suelta.</summary>
        public const float ReturnSpeed = 3.5f;

        /// <summary>Largo (m) del arco que recorre la perilla: radio (eje a perilla) por el barrido en radianes.</summary>
        public static float ArcLength(float radius, float sweepDegrees) => Mathf.Abs(radius * sweepDegrees * Mathf.Deg2Rad);

        /// <summary>
        /// VR: recorrido tras mover la mano <paramref name="travelMeters"/> sobre la tangente de bajada del arco (positivo = hacia abajo,
        /// negativo = hacia arriba). Queda entre los topes.
        /// </summary>
        public static float HandStep(float t, float travelMeters, float arcMeters) =>
            Mathf.Clamp01(t + travelMeters / Mathf.Max(1e-4f, arcMeters));

        /// <summary>PC: recorrido tras mover el mouse <paramref name="mouseDeltaY"/> (positivo = arriba, como el delta del mouse). Abajo baja.</summary>
        public static float PcStep(float t, float mouseDeltaY, float fullRangePixels = PcFullRangePixels) =>
            Mathf.Clamp01(t - mouseDeltaY / Mathf.Max(1f, fullRangePixels));

        /// <summary>
        /// +1 si en este paso llego al tope de abajo, −1 si llego al de arriba y 0 si no. Solo cuenta el tope contrario a
        /// <paramref name="fromT"/>, el de partida, y solo al llegar: si ya estaba ahi, no vuelve a contar.
        /// </summary>
        public static int Thrown(float fromT, float previousT, float t)
        {
            float bottom = 1f - StopEpsilon;
            if (fromT < 0.5f) return previousT < bottom && t >= bottom ? 1 : 0;
            return previousT > StopEpsilon && t <= StopEpsilon ? -1 : 0;
        }

        /// <summary>Tope de partida despues de accionar: el que se acaba de alcanzar (asi un interruptor puede volver en el mismo agarre).</summary>
        public static float StopOf(int thrown) => thrown > 0 ? 1f : 0f;

        /// <summary>Recorrido de reposo: abajo si la palanca queda bajada (interruptor encendido), arriba si no.</summary>
        public static float Rest(bool restsDown) => restsDown ? 1f : 0f;

        /// <summary>Vuelta sola al reposo cuando nadie la sostiene, a <see cref="ReturnSpeed"/>.</summary>
        public static float Return(float t, float rest, float deltaTime) => Mathf.MoveTowards(t, rest, ReturnSpeed * deltaTime);

        /// <summary>Angulo (grados, sobre el eje X local del mango) para un recorrido.</summary>
        public static float Angle(float upAngle, float downAngle, float t) => Mathf.Lerp(upAngle, downAngle, Mathf.Clamp01(t));
    }
}
