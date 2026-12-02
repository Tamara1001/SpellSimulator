using UnityEngine;
using UnityEngine.InputSystem;
using SpellSimulator.Player;

namespace SpellSimulator.UI
{
    /// <summary>
    /// Dispositivo con el que se esta jugando: VR si hay visor; si no, gamepad cuando fue lo ultimo que se uso (con una dead zone
    /// de 2 s para no parpadear) y PC en cualquier otro caso. Se consulta una vez por frame desde la HUD; no aloca.
    /// </summary>
    public static class ControlDeviceTracker
    {
        private static ControlDevice current = ControlDevice.Pc;
        private static int frame = -1;

        public static ControlDevice Current
        {
            get
            {
                if (frame == Time.frameCount) return current;
                frame = Time.frameCount;
                if (PlatformDetector.IsVR) { current = ControlDevice.Vr; return current; }
                Gamepad pad = Gamepad.current;
                if (pad == null) { current = ControlDevice.Pc; return current; }
                double padTime = pad.lastUpdateTime;
                double pcTime = 0d;
                if (Keyboard.current != null && Keyboard.current.lastUpdateTime > pcTime) pcTime = Keyboard.current.lastUpdateTime;
                if (Mouse.current != null && Mouse.current.lastUpdateTime > pcTime) pcTime = Mouse.current.lastUpdateTime;
                if (padTime > pcTime) current = ControlDevice.Gamepad;
                else if (pcTime > padTime) current = ControlDevice.Pc;
                return current;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { current = ControlDevice.Pc; frame = -1; }
    }
}
