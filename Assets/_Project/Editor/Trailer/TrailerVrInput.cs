using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;
using SpellSimulator.Player;
using SpellSimulator.Trailer;

namespace SpellSimulator.EditorTools.Trailer
{
    /// <summary>Un mando en un cuadro: botones, ejes, poses de Input System y la pose local de su transform en el rig.</summary>
    [Serializable]
    public struct VrControllerFrame
    {
        public float grip, trigger, stickX, stickY;
        /// <summary>1 primario (A/X), 2 secundario (B/Y), 4 menú, 8 clic del stick, 16 rastreado.</summary>
        public int buttons;
        public Vector3 devicePos, pointerPos, localPos;
        public Quaternion deviceRot, pointerRot, localRot;
    }

    /// <summary>Una mano rastreada en un cuadro: juntas en espacio de rastreo (vacío si no se leyó).</summary>
    [Serializable]
    public struct VrHandFrame
    {
        public bool tracked;
        public Vector3[] joints;
    }

    [Serializable]
    public struct VrInputFrame
    {
        /// <summary>Segundos desde que empezó la grabación (reales: el visor no corre a 60 fps).</summary>
        public float t;
        public Vector3 headPos;
        public Quaternion headRot;
        public bool anyHand, anyController;
        public VrControllerFrame left, right;
        public VrHandFrame leftHand, rightHand;
    }

    [Serializable]
    public sealed class VrInputRecording
    {
        public int version = 1;
        public List<VrInputFrame> frames = new List<VrInputFrame>();
    }

    /// <summary>
    /// Entrada de VR del trailer (Docs/TRAILER_PLAN.md, parte 5). Graba, con el visor por Link, la cabeza, los dos mandos (botones,
    /// ejes y poses) y las manos rastreadas (juntas), cuadro a cuadro con su tiempo. Al reproducir sin visor (rig de VR simulado) los
    /// mandos son dos dispositivos <c>XRController</c> virtuales con los mismos controles (los bindings del juego no cambian), la
    /// cabeza y los transforms de los mandos se escriben a mano y las manos entran por <see cref="VrHandInput.ReplayOn"/>. El visor
    /// corre a 72-120 Hz y el video a 60: se reproduce por tiempo (poses interpoladas, botones del cuadro anterior), no bit a bit.
    /// Archivos: <c>Data/Trailer/Input/&lt;nombre&gt;.vrinput.json</c>.
    /// </summary>
    public static class TrailerVrInput
    {
        public const string Layout = "TrailerXRController";
        private const string LayoutJson = @"{
  ""name"": ""TrailerXRController"",
  ""extend"": ""XRController"",
  ""controls"": [
    { ""name"": ""grip"", ""layout"": ""Axis"" },
    { ""name"": ""trigger"", ""layout"": ""Axis"" },
    { ""name"": ""primaryButton"", ""layout"": ""Button"" },
    { ""name"": ""secondaryButton"", ""layout"": ""Button"" },
    { ""name"": ""menu"", ""layout"": ""Button"", ""usage"": ""MenuButton"" },
    { ""name"": ""thumbstick"", ""layout"": ""Stick"" },
    { ""name"": ""thumbstickClicked"", ""layout"": ""Button"" },
    { ""name"": ""pointerPosition"", ""layout"": ""Vector3"" },
    { ""name"": ""pointerRotation"", ""layout"": ""Quaternion"" }
  ]
}";
        private static readonly string ProjectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        private static VrInputRecording recording;
        private static bool recordingOn;
        private static float recordStart;
        private static VrInputRecording playing;
        private static float[] playTimes;
        private static float playStart = -1f;
        private static int playFrames;
        private static readonly InputDevice[] playDevices = new InputDevice[2];

        public static bool Recording => recordingOn;
        public static bool Replaying => playing != null;
        /// <summary>Cuadros grabados (grabando) o cuadros de juego reproducidos (reproduciendo).</summary>
        public static int Frames => recording != null ? recording.frames.Count : playFrames;

        public static string PathOf(string name) => Path.Combine(ProjectRoot, TrailerInput.InputDir, TrailerMath.SafeName(name) + ".vrinput.json");
        public static bool Exists(string name) => !string.IsNullOrEmpty(name) && File.Exists(PathOf(name));

        // ================================================================ grabar

        public static void BeginRecording()
        {
            Stop();
            recording = new VrInputRecording();
            recordingOn = true;
            recordStart = Time.unscaledTime;
            Application.onBeforeRender += Capture;
        }

        /// <summary>Al final del cuadro (después de los Update y de las manos): lee todo.</summary>
        private static void Capture()
        {
            if (!recordingOn || !Application.isPlaying) return;
            var frame = new VrInputFrame { t = Time.unscaledTime - recordStart, headRot = Quaternion.identity };
            Camera head = Camera.main;
            if (head != null) { frame.headPos = head.transform.localPosition; frame.headRot = head.transform.localRotation; }
            VrHandInput hands = UnityEngine.Object.FindFirstObjectByType<VrHandInput>();
            frame.left = ReadController(false, hands != null ? hands.Controller(0) : null);
            frame.right = ReadController(true, hands != null ? hands.Controller(1) : null);
            if (hands != null)
            {
                frame.anyHand = hands.AnyHandSeen;
                frame.anyController = hands.AnyControllerSeen;
                frame.leftHand = ReadHand(hands, false);
                frame.rightHand = ReadHand(hands, true);
            }
            recording.frames.Add(frame);
        }

        private static VrControllerFrame ReadController(bool right, Transform transform)
        {
            var f = new VrControllerFrame { deviceRot = Quaternion.identity, pointerRot = Quaternion.identity, localRot = Quaternion.identity };
            if (transform != null) { f.localPos = transform.localPosition; f.localRot = transform.localRotation; }
            XRController device = right ? XRController.rightHand : XRController.leftHand;
            if (device == null) return f;
            f.grip = Axis(device, "grip");
            f.trigger = Axis(device, "trigger");
            Vector2 stick = device.TryGetChildControl<Vector2Control>("thumbstick")?.ReadValue() ?? Vector2.zero;
            f.stickX = stick.x; f.stickY = stick.y;
            if (Axis(device, "primaryButton") > 0.5f) f.buttons |= 1;
            if (Axis(device, "secondaryButton") > 0.5f) f.buttons |= 2;
            if (Axis(device, "menu") > 0.5f || Axis(device, "menuButton") > 0.5f) f.buttons |= 4;
            if (Axis(device, "thumbstickClicked") > 0.5f) f.buttons |= 8;
            if (Axis(device, "isTracked") > 0.5f) f.buttons |= 16;
            f.devicePos = device.TryGetChildControl<Vector3Control>("devicePosition")?.ReadValue() ?? Vector3.zero;
            f.deviceRot = device.TryGetChildControl<QuaternionControl>("deviceRotation")?.ReadValue() ?? Quaternion.identity;
            f.pointerPos = device.TryGetChildControl<Vector3Control>("pointerPosition")?.ReadValue() ?? f.devicePos;
            f.pointerRot = device.TryGetChildControl<QuaternionControl>("pointerRotation")?.ReadValue() ?? f.deviceRot;
            return f;
        }

        private static float Axis(InputDevice device, string name) => device.TryGetChildControl<AxisControl>(name)?.ReadValue() ?? 0f;

        private static VrHandFrame ReadHand(VrHandInput hands, bool right)
        {
            VrHandInput.Hand hand = hands.Get(right);
            if (!PlatformDetector.HandsActive || !hand.Tracked) return new VrHandFrame { joints = new Vector3[0] };
            var joints = new Vector3[VrHandInput.JointCount];
            Array.Copy(hand.Joints, joints, joints.Length);
            return new VrHandFrame { tracked = true, joints = joints };
        }

        public static int EndRecording(string name)
        {
            if (!recordingOn || recording == null) return 0;
            Application.onBeforeRender -= Capture;
            recordingOn = false;
            string path = PathOf(name);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonUtility.ToJson(recording));
            int n = recording.frames.Count;
            recording = null;
            return n;
        }

        // ================================================================ reproducir

        public static bool BeginReplay(string name)
        {
            Stop();
            if (!Exists(name)) return false;
            return BeginReplay(JsonUtility.FromJson<VrInputRecording>(File.ReadAllText(PathOf(name))));
        }

        /// <summary>Reproduce una grabación en memoria (la usa el smoke) desde la próxima actualización de entrada.</summary>
        public static bool BeginReplay(VrInputRecording source)
        {
            Stop();
            if (source?.frames == null || source.frames.Count == 0) return false;
            playing = source;
            playTimes = new float[source.frames.Count];
            for (int i = 0; i < playTimes.Length; i++) playTimes[i] = source.frames[i].t;
            playStart = -1f;
            playFrames = 0;
            InputSystem.RegisterLayout(LayoutJson);
            for (int i = 0; i < 2; i++)
            {
                playDevices[i] = InputSystem.AddDevice(Layout, i == 0 ? "TrailerMandoIzquierdo" : "TrailerMandoDerecho");
                InputSystem.SetDeviceUsage(playDevices[i], i == 0 ? CommonUsages.LeftHand : CommonUsages.RightHand);
            }
            VrHandInput.ReplayOn = true;
            InputSystem.onBeforeUpdate += Feed;
            return true;
        }

        private static void Feed()
        {
            if (playing == null || InputState.currentUpdateType != InputUpdateType.Dynamic || !Application.isPlaying) return;
            if (playStart < 0f) playStart = Time.time;
            playFrames++;
            float t = Time.time - playStart;
            bool ended = t > playTimes[playTimes.Length - 1];
            int i = TrailerMath.FrameAt(playTimes, t, out float u);
            VrInputFrame a = playing.frames[i];
            VrInputFrame b = playing.frames[Mathf.Min(i + 1, playing.frames.Count - 1)];

            VrHandInput hands = UnityEngine.Object.FindFirstObjectByType<VrHandInput>();
            Camera head = Camera.main;
            if (head != null)
            {
                head.transform.localPosition = Vector3.Lerp(a.headPos, b.headPos, u);
                head.transform.localRotation = Quaternion.Slerp(a.headRot, b.headRot, u);
            }
            FeedController(0, a.left, b.left, u, ended, hands != null ? hands.Controller(0) : null);
            FeedController(1, a.right, b.right, u, ended, hands != null ? hands.Controller(1) : null);

            VrHandInput.ReplayAnyHand = a.anyHand;
            VrHandInput.ReplayAnyController = a.anyController;
            FeedHand(0, a.leftHand, b.leftHand, u);
            FeedHand(1, a.rightHand, b.rightHand, u);
        }

        private static void FeedController(int index, VrControllerFrame a, VrControllerFrame b, float u, bool ended, Transform transform)
        {
            if (transform != null)
            {
                DisablePoseDriver(transform);
                transform.localPosition = Vector3.Lerp(a.localPos, b.localPos, u);
                transform.localRotation = Quaternion.Slerp(Norm(a.localRot), Norm(b.localRot), u);
            }
            InputDevice device = playDevices[index];
            if (device == null || !device.added) return;
            if (ended) a.grip = a.trigger = a.stickX = a.stickY = 0f; // al terminar: todo suelto, pero el mando sigue rastreado
            int buttons = ended ? a.buttons & 16 : a.buttons;
            using (StateEvent.From(device, out InputEventPtr ev))
            {
                Write(device, "grip", a.grip, ev);
                Write(device, "trigger", a.trigger, ev);
                Write(device, "primaryButton", (buttons & 1) != 0 ? 1f : 0f, ev);
                Write(device, "secondaryButton", (buttons & 2) != 0 ? 1f : 0f, ev);
                Write(device, "menu", (buttons & 4) != 0 ? 1f : 0f, ev);
                Write(device, "thumbstickClicked", (buttons & 8) != 0 ? 1f : 0f, ev);
                Write(device, "isTracked", (buttons & 16) != 0 ? 1f : 0f, ev);
                device.TryGetChildControl<IntegerControl>("trackingState")?.WriteValueIntoEvent((buttons & 16) != 0 ? 3 : 0, ev);
                device.TryGetChildControl<Vector2Control>("thumbstick")?.WriteValueIntoEvent(new Vector2(a.stickX, a.stickY), ev);
                device.TryGetChildControl<Vector3Control>("devicePosition")?.WriteValueIntoEvent(Vector3.Lerp(a.devicePos, b.devicePos, u), ev);
                device.TryGetChildControl<QuaternionControl>("deviceRotation")?.WriteValueIntoEvent(Quaternion.Slerp(Norm(a.deviceRot), Norm(b.deviceRot), u), ev);
                device.TryGetChildControl<Vector3Control>("pointerPosition")?.WriteValueIntoEvent(Vector3.Lerp(a.pointerPos, b.pointerPos, u), ev);
                device.TryGetChildControl<QuaternionControl>("pointerRotation")?.WriteValueIntoEvent(Quaternion.Slerp(Norm(a.pointerRot), Norm(b.pointerRot), u), ev);
                InputSystem.QueueEvent(ev);
            }
        }

        private static void Write(InputDevice device, string name, float value, InputEventPtr ev) =>
            device.TryGetChildControl<AxisControl>(name)?.WriteValueIntoEvent(value, ev);

        /// <summary>Un cuaternión en cero (JSON viejo o control ausente) es la identidad.</summary>
        private static Quaternion Norm(Quaternion q) => q.x == 0f && q.y == 0f && q.z == 0f && q.w == 0f ? Quaternion.identity : q;

        private static void FeedHand(int index, VrHandFrame a, VrHandFrame b, float u)
        {
            bool ok = a.tracked && a.joints != null && a.joints.Length >= VrHandInput.JointCount;
            VrHandInput.ReplayTracked[index] = ok;
            if (!ok) return;
            bool lerp = b.tracked && b.joints != null && b.joints.Length >= VrHandInput.JointCount;
            Vector3[] target = VrHandInput.ReplayJoints[index];
            for (int j = 0; j < VrHandInput.JointCount; j++) target[j] = lerp ? Vector3.Lerp(a.joints[j], b.joints[j], u) : a.joints[j];
        }

        /// <summary>El driver de pose del mando no escribe sin visor, pero se apaga igual: la pose es la grabada.</summary>
        private static void DisablePoseDriver(Transform transform)
        {
            foreach (Behaviour behaviour in transform.GetComponents<Behaviour>())
                if (behaviour != null && behaviour.enabled && behaviour.GetType().Name == "TrackedPoseDriver") behaviour.enabled = false;
        }

        /// <summary>Corta lo que esté en curso (sin guardar) y saca los mandos virtuales.</summary>
        public static void Stop()
        {
            if (recordingOn) { Application.onBeforeRender -= Capture; recordingOn = false; }
            recording = null;
            if (playing != null) { InputSystem.onBeforeUpdate -= Feed; playing = null; }
            playTimes = null;
            for (int i = 0; i < 2; i++)
            {
                if (playDevices[i] != null && playDevices[i].added) InputSystem.RemoveDevice(playDevices[i]);
                playDevices[i] = null;
            }
            VrHandInput.ReplayOn = false;
            VrHandInput.ReplayAnyHand = VrHandInput.ReplayAnyController = false;
            VrHandInput.ReplayTracked[0] = VrHandInput.ReplayTracked[1] = false;
        }
    }
}
