using UnityEngine;

namespace SpellSimulator.Lab
{
    /// <summary>Estado del botón LANZAR del laboratorio (L20b).</summary>
    public enum LabLaunchState { Ready = 0, Cooldown = 1, Network = 2 }

    /// <summary>
    /// Laboratorio 20 (L20b): lógica pura del aviso de LANZAR (<see cref="LabLaunchCue"/>). Cuando se puede lanzar, el aro del
    /// botón late suave y la leyenda dice qué se va a lanzar (el dibujo del atril o el sello armado). Si no se puede, el aro queda
    /// tenue y la leyenda dice por qué. Textos sin «…» ni flechas (no están en Nunito SDF).
    /// </summary>
    public static class LabLaunchCueMath
    {
        /// <summary>Período del latido (s).</summary>
        public const float PulsePeriod = 1.6f;
        /// <summary>Brillo del aro: mínimo y máximo del latido, y apagado.</summary>
        public const float GlowLow = 0.45f, GlowHigh = 1f, GlowOff = 0.15f;

        public static LabLaunchState State(bool inRoom, float cooldownLeft)
        {
            if (inRoom) return LabLaunchState.Network;
            return cooldownLeft > 0f ? LabLaunchState.Cooldown : LabLaunchState.Ready;
        }

        /// <summary>Leyenda bajo el botón.</summary>
        public static string Caption(LabLaunchState state, bool usesDrawing)
        {
            switch (state)
            {
                case LabLaunchState.Network: return "No funciona en partidas en red";
                case LabLaunchState.Cooldown: return "Esperá un momento";
                default: return usesDrawing ? "Lanza tu dibujo del atril" : "Lanza el sello armado";
            }
        }

        /// <summary>Brillo del aro (multiplica su color) en el instante <paramref name="time"/> (s).</summary>
        public static float Glow(LabLaunchState state, float time)
        {
            if (state != LabLaunchState.Ready) return GlowOff;
            float wave = 0.5f + 0.5f * Mathf.Sin(time * (2f * Mathf.PI / PulsePeriod));
            return Mathf.Lerp(GlowLow, GlowHigh, wave);
        }
    }
}
