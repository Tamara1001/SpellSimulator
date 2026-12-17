namespace SpellSimulator.Rendering
{
    /// <summary>
    /// spacewarp (KI-253): reglas puras de <see cref="AppSpaceWarp"/> (sin Unity, con test EditMode). Application SpaceWarp corre si el visor
    /// lo soporta, el ajuste lo pide, nadie lo suspendió (menús con texto cerca de la cara, si hiciera falta) y no hubo un corte de cámara en
    /// los últimos cuadros (teletransporte del jugador, reaparición, cambio de escena: un salto de la cámara se leería como un movimiento
    /// enorme y el cuadro inventado se estiraría).
    /// </summary>
    public static class AppSpaceWarpMath
    {
        /// <summary>Cuadros dibujados sin SpaceWarp después de un corte de cámara (el del salto y el siguiente, que todavía lo compara).</summary>
        public const int CutFrames = 2;

        /// <summary>¿Corre SpaceWarp este cuadro?</summary>
        public static bool ShouldRun(bool supported, bool wanted, int suspensions, int cutFramesLeft) =>
            supported && wanted && suspensions <= 0 && cutFramesLeft <= 0;

        /// <summary>Cuadros que quedan del corte al pasar un cuadro.</summary>
        public static int Tick(int cutFramesLeft) => cutFramesLeft > 0 ? cutFramesLeft - 1 : 0;

        /// <summary>Hz de dibujo del juego con SpaceWarp (la mitad de la frecuencia del visor: 72 → 36, 90 → 45); sin SpaceWarp, la frecuencia.</summary>
        public static float RenderRate(float displayHz, bool spaceWarp) => spaceWarp ? displayHz * 0.5f : displayHz;
    }
}
