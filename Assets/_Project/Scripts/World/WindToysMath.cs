using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Cuentas puras de los juguetes del campo de viento (KI-204, Tamara 2026-12-07: «aro y molino», sin premio): el molino que el
    /// viento hace girar y sube un balde, y el aro que cuenta lo que pasa por adentro.
    /// </summary>
    public static class WindToysMath
    {
        /// <summary>Par de giro del molino: proporcional a cuanto el viento corre el rotor sobre su eje (el resorte de la junta lo mide).</summary>
        public static float RotorTorque(float axialPush, float torquePerMeter, float deadZone)
        {
            float push = Mathf.Abs(axialPush) - deadZone;
            return push > 0f ? push * torquePerMeter : 0f;
        }

        /// <summary>Altura del balde: sube con el giro del tambor (radio <paramref name="drumRadius"/>) y, quieto, baja despacio.</summary>
        public static float BucketHeight(float height, float rotorSpeedRad, float drumRadius, float fallSpeed, float maxHeight, float dt)
        {
            float wind = Mathf.Abs(rotorSpeedRad) * drumRadius;
            float rate = wind > fallSpeed * 0.5f ? wind : -fallSpeed;
            return Mathf.Clamp(height + rate * dt, 0f, maxHeight);
        }

        /// <summary>¿Paso de un lado al otro del aro? (lado al entrar y al salir del trigger, por el signo sobre su normal).</summary>
        public static bool PassedThrough(float sideOnEnter, float sideOnExit) => sideOnEnter * sideOnExit < 0f;

        /// <summary>Cuentas encendidas en el aro: una por pasada, de 0 a <paramref name="beads"/> y vuelve a empezar.</summary>
        public static int LitBeads(int passes, int beads) => beads <= 0 ? 0 : passes % (beads + 1);
    }
}
