namespace SpellSimulator.Core
{
    /// <summary>
    /// Soltar con el boton de soltar (E en PC, Agarre sobre un agarre pegado en VR): un toque suelta (cae) y mantenerlo
    /// <see cref="HoldToFloatSeconds"/> deja el objeto flotando donde esta (decision de Tamara, 2026-12-07). Logica pura.
    /// </summary>
    public static class ReleaseHoldMath
    {
        public enum Outcome { Pending, Drop, Float }

        /// <summary>Segundos que hay que mantener el boton para dejar flotando.</summary>
        public const float HoldToFloatSeconds = 0.4f;

        /// <summary>
        /// Con el boton apretado hace <paramref name="heldSeconds"/>: llego al umbral = flotar (aunque se suelte en ese cuadro);
        /// soltado antes = soltar; si no, todavia no se decide.
        /// </summary>
        public static Outcome Evaluate(float heldSeconds, bool stillHeld, float threshold = HoldToFloatSeconds)
        {
            if (heldSeconds >= threshold) return Outcome.Float;
            return stillHeld ? Outcome.Pending : Outcome.Drop;
        }

        /// <summary>
        /// Como <see cref="Evaluate(float, bool, float)"/>, pero si la mano ya se movio rapido mientras apretaba (VR: el gesto de
        /// tirar) nunca flota: mantener el boton durante el envion se comia el tiro (agarre-vr4). Soltar = arrojar con la mano.
        /// </summary>
        public static Outcome Evaluate(float heldSeconds, bool stillHeld, bool movedFast, float threshold = HoldToFloatSeconds)
        {
            if (movedFast) return stillHeld ? Outcome.Pending : Outcome.Drop;
            return Evaluate(heldSeconds, stillHeld, threshold);
        }

        /// <summary>La mano va lo bastante rapido como para que soltar sea un tiro (no un «dejar pegado» ni un «dejar flotando»).</summary>
        public static bool IsThrowMotion(float handSpeed, float throwMinSpeed) => handSpeed >= throwMinSpeed;

        /// <summary>Cuanto se lleno la carga (0 a 1) para el anillo que se va completando.</summary>
        public static float Charge(float heldSeconds, float threshold = HoldToFloatSeconds) =>
            threshold <= 0f ? 1f : UnityEngine.Mathf.Clamp01(heldSeconds / threshold);
    }
}
