using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Altura de la cabeza del personaje. Se fija UNA sola vez al empezar a jugar (KI-171, pedido de Tamara 2026-12-07):
    /// en ese instante los ojos quedan a la altura de personaje (<see cref="StandEye"/>) este el jugador sentado o parado, y
    /// desde ahi el movimiento vertical real del visor pasa entero (agacharse de verdad para dibujar en un atril bajo funciona).
    /// Antes (2026-12-02) la altura se corregia todo el tiempo y no dejaba agacharse. Agacharse con el boton sigue siendo un
    /// estado del personaje que baja la altura fija. Mantener el clic del stick izq. 2,5 s vuelve a fijarla.
    /// Logica pura: la usa <see cref="PlayerMovement"/>.
    /// </summary>
    public static class VrHeadHeight
    {
        /// <summary>Altura de ojos sobre los pies (m): de pie (1,75 m, decision de Tamara 2026-12-02), agachado y tumbado (la capsula agachada mide 1,1 m).</summary>
        public const float StandEye = 1.75f, CrouchEye = 1.05f, ProneEye = 0.45f;

        /// <summary>Altura de cabeza (m, relativa al pivote del visor) por debajo de la cual se considera que el tracking aun no llego.</summary>
        public const float MinTrackedHead = 0.05f;
        /// <summary>Segundos de juego tras los cuales se fija igual (origen Dispositivo: la cabeza real ronda 0 m).</summary>
        public const float FixTimeout = 1f;

        /// <summary>
        /// KI-188: suavizado vertical de la vista. Rapidez (1/s) con que la altura suavizada alcanza la del cuerpo, maximo retraso (m)
        /// y salto (m) a partir del cual se copia sin suavizar (teletransporte, aparicion).
        /// </summary>
        public const float SmoothRate = 14f, MaxLag = 0.35f, SmoothReset = 1.2f;

        /// <summary>
        /// Altura suavizada del cuerpo para la vista: escalones, umbrales y bordes del terreno se ven como una subida o bajada corta
        /// en vez de un salto de un cuadro (en VR marea). Nunca queda a mas de <see cref="MaxLag"/> del cuerpo real.
        /// </summary>
        public static float SmoothBodyY(float smoothed, float bodyY, float dt)
        {
            if (float.IsNaN(smoothed) || Mathf.Abs(bodyY - smoothed) > SmoothReset) return bodyY;
            float s = smoothed + (bodyY - smoothed) * (1f - Mathf.Exp(-SmoothRate * dt));
            return Mathf.Clamp(s, bodyY - MaxLag, bodyY + MaxLag);
        }

        /// <summary>
        /// KI-188: velocidad vertical (m/s) mientras se sube un escalon en VR. Se acerca a la cima sin pasarse (antes subia a
        /// velocidad fija y al llegar seguia de largo ~16 cm, un saltito) y al llegar no queda empuje hacia arriba.
        /// </summary>
        public static float StepClimbSpeed(float feetY, float targetFeetY, float currentVy, float climbSpeed, float dt)
        {
            float remaining = targetFeetY - feetY;
            if (remaining <= 0.02f) return Mathf.Min(currentVy, 0f);
            return Mathf.Min(climbSpeed, remaining / Mathf.Max(dt, 1e-4f));
        }

        /// <summary>Altura de ojos para la postura t (0 de pie, 1 agachado, 2 tumbado), interpolada por tramos.</summary>
        public static float EyeTarget(float stanceT)
        {
            if (stanceT <= 0f) return StandEye;
            if (stanceT <= 1f) return Mathf.Lerp(StandEye, CrouchEye, stanceT);
            return Mathf.Lerp(CrouchEye, ProneEye, Mathf.Clamp01(stanceT - 1f));
        }

        /// <summary>
        /// Referencia de la cabeza real (headY del visor): si ya hay una, queda fija; si no (NaN), se toma la cabeza actual
        /// siempre que el tracking ya de altura o que hayan pasado <see cref="FixTimeout"/> s de juego (<paramref name="playingFor"/>).
        /// Si todavia no, devuelve NaN y <see cref="RigOffset"/> usa la cabeza actual.
        /// </summary>
        public static float Fix(float baseline, float headY, float playingFor)
        {
            if (!float.IsNaN(baseline)) return baseline;
            return Tracked(headY) || playingFor >= FixTimeout ? headY : float.NaN;
        }

        /// <summary>True si la altura del visor parece rastreada (en origen Suelo la cabeza nunca esta a 0).</summary>
        public static bool Tracked(float headY) => Mathf.Abs(headY) >= MinTrackedHead;

        /// <summary>
        /// Altura local del pivote del visor (sobre los pies) para que, con la cabeza en la referencia, los ojos queden en
        /// eyeTarget; todo movimiento vertical real respecto de esa referencia se suma tal cual: ojos = pivote + headLocalY.
        /// </summary>
        public static float RigOffset(float headLocalY, float baseline, float eyeTarget)
            => eyeTarget - (float.IsNaN(baseline) ? headLocalY : baseline);
    }
}
