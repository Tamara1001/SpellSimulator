namespace SpellSimulator.Player
{
    /// <summary>Estado de un boton del mando con toque y mantener (ver <see cref="GamepadTapHold"/>).</summary>
    public struct TapHoldState
    {
        public bool Armed;
        public float DownAt;
        public bool HoldDone;
    }

    /// <summary>
    /// Toque y mantener en un mismo boton del mando (tanda gamepad21), como la A y la Y de VR: el toque cuenta al soltar antes del
    /// umbral; mantenido, la accion larga sale una vez al cruzarlo y despues dura mientras siga apretado. Puro, sin GC; tests EditMode.
    /// </summary>
    public static class GamepadTapHold
    {
        /// <param name="down">El boton esta apretado este cuadro.</param>
        /// <param name="tap">Se solto antes del umbral (toque).</param>
        /// <param name="holdStart">Cruzo el umbral este cuadro (una vez por apretada).</param>
        /// <param name="holding">Sigue apretado despues del umbral.</param>
        public static void Step(ref TapHoldState s, bool down, float now, float holdSeconds, out bool tap, out bool holdStart, out bool holding)
        {
            tap = holdStart = holding = false;
            if (down)
            {
                if (!s.Armed) { s.Armed = true; s.DownAt = now; s.HoldDone = false; }
                if (!s.HoldDone && now - s.DownAt >= holdSeconds) { s.HoldDone = true; holdStart = true; }
                holding = s.HoldDone;
                return;
            }
            if (s.Armed && !s.HoldDone) tap = true;
            s.Armed = false;
            s.HoldDone = false;
        }
    }
}
