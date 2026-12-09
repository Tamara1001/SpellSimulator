using UnityEngine;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// opt-romper (auditoria de fisica, punto 3): cuantos bloques saca <see cref="Shatter"/> y cuantos activa por frame. Antes salian hasta 4³ = 64
    /// bloques en un solo frame; en Quest eso era el pool entero (64) y reciclaba piezas que todavia volaban.
    /// </summary>
    public static class ShatterMath
    {
        /// <summary>Tope de bloques por eje (PC).</summary>
        public const int MaxPerAxis = 4;
        /// <summary>Tope de bloques por eje en VR: 3³ = 27 piezas.</summary>
        public const int MaxPerAxisVR = 3;
        /// <summary>Bloques que se activan por frame: 64 → 3 frames, 27 → 2 frames, 8 → 1.</summary>
        public const int PiecesPerFrame = 24;

        /// <summary>Bloques por eje: los del perfil del material (1 a 4) o 2 si no tiene perfil; en VR, como mucho 3.</summary>
        public static int PerAxis(bool hasProfile, int fragmentsPerAxis, bool vr)
        {
            int n = hasProfile ? Mathf.Clamp(fragmentsPerAxis, 1, MaxPerAxis) : 2;
            return vr ? Mathf.Min(n, MaxPerAxisVR) : n;
        }

        /// <summary>Frames que tarda en salir una rotura de <paramref name="pieces"/> bloques (si no hay otra en cola).</summary>
        public static int Frames(int pieces) => pieces <= 0 ? 0 : (pieces + PiecesPerFrame - 1) / PiecesPerFrame;
    }
}
