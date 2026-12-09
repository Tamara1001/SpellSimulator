using UnityEngine;
using UnityEngine.InputSystem;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Mando (gamepad) completo y coherente con PC (tanda gamepad21). Lo que es una tecla directa va como binding en
    /// <see cref="PlayerInputReader"/>; aca, lo que comparte boton (toque / mantener) o depende del contexto:
    /// <list type="bullet">
    /// <item>X: toque = recargar (R); mantenido = cambiar la tinta (V), como la A de VR.</item>
    /// <item>Select: toque = vista completa (Tab) o, con el grimorio abierto, fijarlo (B); mantenido 1,5 s = reiniciar el mundo
    /// (Retroceso), como la Y de VR. Antes fijaba y reiniciaba a la vez.</item>
    /// <item>RB: toque = dar vuelta (F); mantenido = zoom (Alt).</item>
    /// <item>Cruceta arriba / abajo = rueda (alejar / acercar lo sostenido, tamaño de la goma); izquierda / derecha = paginas
    /// (Z / X) y, sin nada con paginas, objeto anterior / siguiente de la barra (1-2-3, <see cref="PadSlotStep"/>).</item>
    /// <item>B: toque = deshacer (Ctrl+Z); mantenido = girar lo sostenido con el stick derecho (clic derecho).</item>
    /// </list>
    /// Start = Esc es binding directo. La lista de jugadores (J) se ve en el
    /// grimorio, «Jugadores», igual que en VR.
    /// </summary>
    public partial class PlayerInputReader
    {
        /// <summary>X mantenida: cambiar de tinta (igual que la A de VR).</summary>
        public const float PadInkCycleHoldSeconds = 0.6f;
        /// <summary>RB mantenido: zoom (por debajo es un toque: dar vuelta).</summary>
        public const float PadZoomHoldSeconds = 0.25f;

        /// <summary>[Mando] Cruceta izquierda / derecha sin paginas a mano: objeto anterior (-1) o siguiente (+1) de la barra.</summary>
        public int PadSlotStep { get; private set; }

        private TapHoldState padX, padSelect, padRb, padB;
        private bool padBookFocus;

        private void ReadGamepad()
        {
            PadSlotStep = 0;
            padBookFocus = false;
            Gamepad g = Gamepad.current;
            if (g == null) { padX = padSelect = padRb = padB = default; return; }
            float now = Time.unscaledTime;

            GamepadTapHold.Step(ref padX, g.buttonWest.isPressed, now, PadInkCycleHoldSeconds, out bool xTap, out bool xHold, out _);
            if (xTap) IsReloading = true;
            if (xHold) IsCyclingInk = true;

            GamepadTapHold.Step(ref padSelect, g.selectButton.isPressed, now, VrResetHoldSeconds, out bool selTap, out bool selHold, out _);
            if (selTap)
            {
                Learning.Grimoire book = Learning.Grimoire.Instance;
                if (book != null && book.IsOpen) { padBookFocus = true; IsTogglingBookFocus = true; }
                else IsTogglingFocus = true;
            }
            if (selHold) IsResettingWorld = true;

            // B: toque = deshacer (como Ctrl+Z); mantenido = girar lo sostenido con el stick derecho (como el clic derecho, controles21).
            GamepadTapHold.Step(ref padB, g.buttonEast.isPressed, now, PadZoomHoldSeconds, out bool bTap, out _, out bool bHolding);
            if (bTap) IsSecondaryUsingTool = true;
            if (bHolding) IsRotateHeld = true;

            GamepadTapHold.Step(ref padRb, g.rightShoulder.isPressed, now, PadZoomHoldSeconds, out bool rbTap, out _, out bool rbHolding);
            if (rbTap) IsFlipping = true;
            if (rbHolding) IsZooming = true;

            // Cruceta: arriba / abajo = un paso de rueda (cada consumidor usa el signo, como la rueda del mouse).
            if (Scroll == 0f)
            {
                if (g.dpad.up.wasPressedThisFrame) Scroll = 1f;
                else if (g.dpad.down.wasPressedThisFrame) Scroll = -1f;
            }
            // Izquierda / derecha: paginas (pageNext/Prev ya las leen); el interactor usa el paso de barra si no hay paginas a mano.
            if (g.dpad.right.wasPressedThisFrame) PadSlotStep = 1;
            else if (g.dpad.left.wasPressedThisFrame) PadSlotStep = -1;
        }
    }
}
