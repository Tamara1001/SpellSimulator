using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

namespace SpellSimulator.EditorTools.Trailer
{
    /// <summary>Un cuadro de entrada de PC: teclas apretadas, movimiento y botones del mouse.</summary>
    [Serializable]
    public struct PcInputFrame
    {
        public int[] keys;
        public float dx, dy, x, y, scroll;
        /// <summary>Botones del mouse: 1 izquierdo, 2 derecho, 4 medio.</summary>
        public int buttons;
    }

    [Serializable]
    public sealed class PcInputRecording
    {
        public int version = 1;
        public int frameRate = 60;
        public List<PcInputFrame> frames = new List<PcInputFrame>();
    }

    /// <summary>
    /// Entrada de PC grabada para el trailer (Docs/TRAILER_PLAN.md, parte 4): el estado del teclado y del mouse en CADA actualización de
    /// entrada del juego (también las que no traen eventos), a tiempo fijo de 60 fps al grabar y al reproducir. Al reproducir, cada
    /// cuadro se reinyecta en la misma actualización sobre un teclado y un mouse nuevos (como HarnessRealInput) y los reales se apagan:
    /// lo que haga la persona frente a la PC no se mezcla. Archivos: <c>Data/Trailer/Input/&lt;nombre&gt;.pcinput.json</c> (se commitean).
    /// (InputEventTrace no sirve: no guarda los cuadros vacíos y al reproducir «cuadro a cuadro» junta los eventos.)
    /// </summary>
    public static class TrailerInput
    {
        public const string InputDir = "Assets/_Project/Data/Trailer/Input";
        private static readonly string ProjectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        private static PcInputRecording recording;
        private static bool recordingOn;
        private static PcInputRecording playing;
        private static int playIndex;
        private static Keyboard playKeyboard;
        private static Mouse playMouse;
        private static readonly List<InputDevice> disabled = new List<InputDevice>();
        private static InputSettings.BackgroundBehavior oldBackground;
        private static InputSettings.EditorInputBehaviorInPlayMode oldEditor;
        private static bool settingsChanged;
        private static readonly List<Key> pressed = new List<Key>(16);

        public static bool Recording => recordingOn;
        public static bool Replaying => playing != null && playIndex < playing.frames.Count;
        public static int Frames => recording != null ? recording.frames.Count : playing != null ? playIndex : 0;

        public static string PathOf(string name) => Path.Combine(ProjectRoot, InputDir, SpellSimulator.Trailer.TrailerMath.SafeName(name) + ".pcinput.json");
        public static bool Exists(string name) => !string.IsNullOrEmpty(name) && File.Exists(PathOf(name));

        // ================================================================ grabar

        /// <summary>Empieza a grabar todos los teclados y mouses.</summary>
        public static void BeginRecording()
        {
            Stop();
            recording = new PcInputRecording();
            recordingOn = true;
            InputSystem.onAfterUpdate += Capture;
        }

        private static void Capture()
        {
            if (!recordingOn || InputState.currentUpdateType != InputUpdateType.Dynamic) return;
            var frame = new PcInputFrame();
            pressed.Clear();
            Vector2 delta = Vector2.zero, pos = Vector2.zero;
            float scroll = 0f;
            int buttons = 0;
            foreach (InputDevice d in InputSystem.devices)
            {
                if (!d.enabled) continue;
                if (d is Keyboard kb)
                {
                    foreach (KeyControl k in kb.allKeys)
                        if (k != null && k.isPressed && !pressed.Contains(k.keyCode)) pressed.Add(k.keyCode);
                }
                else if (d is Mouse m)
                {
                    delta += m.delta.ReadValue();
                    scroll += m.scroll.ReadValue().y;
                    if (m.leftButton.isPressed) buttons |= 1;
                    if (m.rightButton.isPressed) buttons |= 2;
                    if (m.middleButton.isPressed) buttons |= 4;
                    if (m == Mouse.current) pos = m.position.ReadValue();
                }
            }
            frame.keys = new int[pressed.Count];
            for (int i = 0; i < pressed.Count; i++) frame.keys[i] = (int)pressed[i];
            frame.dx = delta.x; frame.dy = delta.y; frame.x = pos.x; frame.y = pos.y; frame.scroll = scroll; frame.buttons = buttons;
            recording.frames.Add(frame);
        }

        /// <summary>Termina y guarda. Devuelve la cantidad de cuadros (0 si no había grabación).</summary>
        public static int EndRecording(string name)
        {
            if (!recordingOn || recording == null) return 0;
            InputSystem.onAfterUpdate -= Capture;
            recordingOn = false;
            string path = PathOf(name);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonUtility.ToJson(recording));
            int n = recording.frames.Count;
            recording = null;
            return n;
        }

        // ================================================================ reproducir

        /// <summary>Empieza a reproducir <paramref name="name"/> desde la próxima actualización de entrada.</summary>
        public static bool BeginReplay(string name)
        {
            Stop();
            if (!Exists(name)) return false;
            return BeginReplay(JsonUtility.FromJson<PcInputRecording>(File.ReadAllText(PathOf(name))));
        }

        /// <summary>Reproduce una grabación en memoria (la usa el smoke).</summary>
        public static bool BeginReplay(PcInputRecording source)
        {
            Stop();
            playing = source;
            if (playing?.frames == null || playing.frames.Count == 0) { playing = null; return false; }
            playIndex = 0;
            var settings = InputSystem.settings;
            oldBackground = settings.backgroundBehavior;
            oldEditor = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settingsChanged = true;
            disabled.Clear();
            foreach (InputDevice d in InputSystem.devices)
                if ((d is Keyboard || d is Mouse) && d.enabled) { InputSystem.DisableDevice(d); disabled.Add(d); }
            playKeyboard = InputSystem.AddDevice<Keyboard>("TrailerReplayKeyboard");
            playMouse = InputSystem.AddDevice<Mouse>("TrailerReplayMouse");
            InputSystem.onBeforeUpdate += Feed;
            return true;
        }

        private static void Feed()
        {
            if (playing == null || InputState.currentUpdateType != InputUpdateType.Dynamic) return;
            if (playIndex >= playing.frames.Count)
            {
                // al terminar: todo suelto
                InputSystem.QueueStateEvent(playKeyboard, new KeyboardState());
                InputSystem.QueueStateEvent(playMouse, new MouseState());
                return;
            }
            PcInputFrame f = playing.frames[playIndex++];
            var keys = new Key[f.keys != null ? f.keys.Length : 0];
            for (int i = 0; i < keys.Length; i++) keys[i] = (Key)f.keys[i];
            InputSystem.QueueStateEvent(playKeyboard, new KeyboardState(keys));
            var mouse = new MouseState { delta = new Vector2(f.dx, f.dy), position = new Vector2(f.x, f.y), scroll = new Vector2(0f, f.scroll) };
            if ((f.buttons & 1) != 0) mouse = mouse.WithButton(MouseButton.Left);
            if ((f.buttons & 2) != 0) mouse = mouse.WithButton(MouseButton.Right);
            if ((f.buttons & 4) != 0) mouse = mouse.WithButton(MouseButton.Middle);
            InputSystem.QueueStateEvent(playMouse, mouse);
        }

        /// <summary>Corta lo que esté en curso (sin guardar) y deja los dispositivos y ajustes como estaban.</summary>
        public static void Stop()
        {
            if (recordingOn) { InputSystem.onAfterUpdate -= Capture; recordingOn = false; }
            recording = null;
            if (playing != null) { InputSystem.onBeforeUpdate -= Feed; playing = null; }
            if (playKeyboard != null && playKeyboard.added) InputSystem.RemoveDevice(playKeyboard);
            if (playMouse != null && playMouse.added) InputSystem.RemoveDevice(playMouse);
            playKeyboard = null; playMouse = null;
            foreach (var d in disabled) if (d != null && d.added) InputSystem.EnableDevice(d);
            disabled.Clear();
            if (settingsChanged)
            {
                InputSystem.settings.backgroundBehavior = oldBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = oldEditor;
                settingsChanged = false;
            }
        }
    }
}
