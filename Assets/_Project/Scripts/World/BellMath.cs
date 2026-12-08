using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>Cuentas puras de la campana colgada (KI-205): cuando suena y que tan fuerte.</summary>
    public static class BellMath
    {
        /// <summary>Suena si el golpe pasa la velocidad minima y paso el respiro desde el ultimo toque.</summary>
        public static bool ShouldRing(float impactSpeed, float minSpeed, float now, float lastRing, float cooldown)
            => impactSpeed >= minSpeed && now - lastRing >= cooldown;

        /// <summary>Volumen (0..1) segun la velocidad del golpe.</summary>
        public static float Volume(float impactSpeed, float minSpeed, float fullSpeed)
            => Mathf.Clamp01(Mathf.InverseLerp(minSpeed * 0.5f, Mathf.Max(fullSpeed, minSpeed + 0.01f), impactSpeed));
    }
}
