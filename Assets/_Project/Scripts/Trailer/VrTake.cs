using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using SpellSimulator.Player;

namespace SpellSimulator.Trailer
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
        /// <summary>Dónde estaba el espacio de rastreo en el mundo (posición y rumbo): al repetir corrige lo que se vaya corriendo.</summary>
        public bool hasSpace;
        public Vector3 spacePos;
        public float spaceYaw;
    }

    /// <summary>Un objeto que se agarró: dónde estaba, para dejarlo ahí mismo un instante antes al repetir la toma.</summary>
    [Serializable]
    public struct VrTakeGrab
    {
        public float t;
        public string path;
        public Vector3 position;
        public Quaternion rotation;
    }

    [Serializable]
    public sealed class VrInputRecording
    {
        public int version = 1;
        public List<VrInputFrame> frames = new List<VrInputFrame>();
        public List<VrTakeGrab> grabs = new List<VrTakeGrab>();
        /// <summary>Momentos marcados jugando (clic de los dos sticks a la vez), en segundos.</summary>
        public List<float> marks = new List<float>();
        public int[] look = new int[0];
    }

    /// <summary>
    /// Lee la entrada de VR de este cuadro y la guarda en un archivo binario compacto (<c>.vrtake</c>, ~1,5 MB por minuto con mandos). Lo usan
    /// el grabador del Editor (por Link) y el del propio visor (<see cref="VrTakeRecorder"/>). Si el archivo quedó cortado (se cerró el
    /// juego), <see cref="Load"/> devuelve todo lo que llegó a guardarse.
    /// </summary>
    public static class VrTake
    {
        public const string Extension = ".vrtake";
        private const int Magic = 0x4B545353; // "SSTK"
        private const byte TagFrame = 1, TagGrab = 2, TagMark = 3;

        // ================================================================ leer el visor

        public static VrInputFrame Sample(float t, VrHandInput hands, Camera head)
        {
            var frame = new VrInputFrame { t = t, headRot = Quaternion.identity };
            if (head != null)
            {
                frame.headPos = head.transform.localPosition;
                frame.headRot = head.transform.localRotation;
                Transform space = head.transform.parent;
                if (space != null) { frame.hasSpace = true; frame.spacePos = space.position; frame.spaceYaw = space.eulerAngles.y; }
            }
            frame.left = ReadController(false, hands != null ? hands.Controller(0) : null);
            frame.right = ReadController(true, hands != null ? hands.Controller(1) : null);
            if (hands != null)
            {
                frame.anyHand = hands.AnyHandSeen;
                frame.anyController = hands.AnyControllerSeen;
                frame.leftHand = ReadHand(hands, false);
                frame.rightHand = ReadHand(hands, true);
            }
            return frame;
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
            if (!PlatformDetector.HandsActive || !hand.Tracked) return new VrHandFrame { joints = Array.Empty<Vector3>() };
            var joints = new Vector3[VrHandInput.JointCount];
            Array.Copy(hand.Joints, joints, joints.Length);
            return new VrHandFrame { tracked = true, joints = joints };
        }

        // ================================================================ escribir

        public static void WriteHeader(BinaryWriter w, int[] look)
        {
            w.Write(Magic);
            w.Write(1);
            w.Write((byte)(look != null ? look.Length : 0));
            if (look != null) foreach (int v in look) w.Write(v);
        }

        public static void WriteFrame(BinaryWriter w, in VrInputFrame f)
        {
            w.Write(TagFrame);
            w.Write(f.t);
            Write(w, f.headPos); Write(w, f.headRot);
            w.Write((byte)((f.anyHand ? 1 : 0) | (f.anyController ? 2 : 0) | (f.hasSpace ? 4 : 0)));
            Write(w, f.spacePos); w.Write(f.spaceYaw);
            Write(w, f.left); Write(w, f.right);
            Write(w, f.leftHand); Write(w, f.rightHand);
        }

        public static void WriteGrab(BinaryWriter w, in VrTakeGrab g)
        {
            w.Write(TagGrab);
            w.Write(g.t); w.Write(g.path ?? ""); Write(w, g.position); Write(w, g.rotation);
        }

        public static void WriteMark(BinaryWriter w, float t) { w.Write(TagMark); w.Write(t); }

        private static void Write(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
        private static void Write(BinaryWriter w, Quaternion q) { w.Write(q.x); w.Write(q.y); w.Write(q.z); w.Write(q.w); }

        private static void Write(BinaryWriter w, in VrControllerFrame c)
        {
            w.Write(c.grip); w.Write(c.trigger); w.Write(c.stickX); w.Write(c.stickY); w.Write(c.buttons);
            Write(w, c.devicePos); Write(w, c.pointerPos); Write(w, c.localPos);
            Write(w, c.deviceRot); Write(w, c.pointerRot); Write(w, c.localRot);
        }

        private static void Write(BinaryWriter w, in VrHandFrame h)
        {
            int n = h.tracked && h.joints != null ? h.joints.Length : 0;
            w.Write((byte)n);
            for (int i = 0; i < n; i++) Write(w, h.joints[i]);
        }

        // ================================================================ cargar

        public static VrInputRecording Load(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) return Load(stream);
        }

        public static VrInputRecording Load(Stream stream)
        {
            var take = new VrInputRecording();
            var r = new BinaryReader(stream);
            try
            {
                if (r.ReadInt32() != Magic) return null;
                take.version = r.ReadInt32();
                take.look = new int[r.ReadByte()];
                for (int i = 0; i < take.look.Length; i++) take.look[i] = r.ReadInt32();
                while (true)
                {
                    switch (r.ReadByte())
                    {
                        case TagFrame: take.frames.Add(ReadFrame(r)); break;
                        case TagGrab: take.grabs.Add(new VrTakeGrab { t = r.ReadSingle(), path = r.ReadString(), position = V(r), rotation = Q(r) }); break;
                        case TagMark: take.marks.Add(r.ReadSingle()); break;
                        default: return take;
                    }
                }
            }
            catch (EndOfStreamException) { } // fin normal, o cortado a mitad de un cuadro
            return take;
        }

        private static Vector3 V(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        private static Quaternion Q(BinaryReader r) => new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

        private static VrInputFrame ReadFrame(BinaryReader r)
        {
            var f = new VrInputFrame { t = r.ReadSingle(), headPos = V(r), headRot = Q(r) };
            byte flags = r.ReadByte();
            f.anyHand = (flags & 1) != 0; f.anyController = (flags & 2) != 0; f.hasSpace = (flags & 4) != 0;
            f.spacePos = V(r); f.spaceYaw = r.ReadSingle();
            f.left = C(r); f.right = C(r);
            f.leftHand = H(r); f.rightHand = H(r);
            return f;
        }

        private static VrControllerFrame C(BinaryReader r) => new VrControllerFrame
        {
            grip = r.ReadSingle(), trigger = r.ReadSingle(), stickX = r.ReadSingle(), stickY = r.ReadSingle(), buttons = r.ReadInt32(),
            devicePos = V(r), pointerPos = V(r), localPos = V(r), deviceRot = Q(r), pointerRot = Q(r), localRot = Q(r),
        };

        private static VrHandFrame H(BinaryReader r)
        {
            var joints = new Vector3[r.ReadByte()];
            for (int i = 0; i < joints.Length; i++) joints[i] = V(r);
            return new VrHandFrame { tracked = joints.Length > 0, joints = joints };
        }

        // ================================================================ cuentas

        /// <summary>
        /// El tramo de <paramref name="seconds"/> segundos desde <paramref name="from"/> como una toma propia que empieza en 0 (los agarres y las
        /// marcas también). <paramref name="seconds"/> 0 = hasta el final.
        /// </summary>
        public static VrInputRecording Slice(VrInputRecording take, float from, float seconds)
        {
            if (take == null || (from <= 0f && seconds <= 0f)) return take;
            float to = seconds > 0f ? from + seconds : float.MaxValue;
            var cut = new VrInputRecording { version = take.version, look = take.look };
            foreach (VrInputFrame frame in take.frames)
            {
                if (frame.t < from || frame.t > to) continue;
                VrInputFrame f = frame;
                f.t -= from;
                cut.frames.Add(f);
            }
            foreach (VrTakeGrab grab in take.grabs)
            {
                if (grab.t < from || grab.t > to) continue;
                VrTakeGrab g = grab;
                g.t -= from;
                cut.grabs.Add(g);
            }
            foreach (float m in take.marks) if (m >= from && m <= to) cut.marks.Add(m - from);
            return cut;
        }

        /// <summary>Cuánto mover y girar el cuerpo para que el espacio de rastreo quede donde estaba al grabar (giro alrededor del propio espacio).</summary>
        public static void Correction(Vector3 bodyPos, float bodyYaw, Vector3 spacePos, float spaceYaw, Vector3 wantPos, float wantYaw,
            out Vector3 newBodyPos, out float newBodyYaw)
        {
            float turn = Mathf.DeltaAngle(spaceYaw, wantYaw);
            newBodyYaw = bodyYaw + turn;
            newBodyPos = wantPos + Quaternion.Euler(0f, turn, 0f) * (bodyPos - spacePos);
        }
    }
}
