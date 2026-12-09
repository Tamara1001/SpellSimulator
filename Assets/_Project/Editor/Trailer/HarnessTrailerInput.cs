using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SpellSimulator.EditorTools.Trailer
{
    /// <summary>
    /// Prueba de la entrada grabada (Docs/TRAILER_PLAN.md, parte 4): graba la entrada de la toma «03-pc-prueba» con un teclado y un mouse
    /// virtuales que caminan hacia adelante 90 cuadros y después giran, y la reproduce. En <c>Logs/trailer.txt</c> la pose final de
    /// «ENTRADA» y la de «OK» tienen que coincidir. Menú SpellSimulator → Trailer → Prueba: entrada de PC (grabar) y luego «Grabar toma…».
    /// </summary>
    [InitializeOnLoad]
    public static class HarnessTrailerInput
    {
        public const string ShotId = "03-pc-prueba";
        private const string Flag = "Trailer.TestDriver";
        private static Keyboard keyboard;
        private static Mouse mouse;

        static HarnessTrailerInput() => TrailerRecorder.RecordingFrame += OnFrame;

        [MenuItem("SpellSimulator/Trailer/Prueba: entrada de PC (grabar con teclado virtual)")]
        public static void RecordWithVirtualDevices()
        {
            SessionState.SetBool(Flag, true);
            TrailerRecorder.RecordInput(ShotId);
        }

        private static void OnFrame(int frame)
        {
            if (!SessionState.GetBool(Flag, false)) return;
            if (keyboard == null || !keyboard.added)
            {
                var s = InputSystem.settings;
                s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                keyboard = InputSystem.AddDevice<Keyboard>("TrailerTestKeyboard");
                mouse = InputSystem.AddDevice<Mouse>("TrailerTestMouse");
            }
            if (frame == 0) InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            else if (frame == 90) InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            else if (frame > 100 && frame <= 130) InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(6f, 0f) });
            else if (frame == 131) InputSystem.QueueStateEvent(mouse, new MouseState());
            else if (frame >= 140)
            {
                SessionState.SetBool(Flag, false);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                keyboard = null;
                mouse = null;
            }
        }
    }
}
