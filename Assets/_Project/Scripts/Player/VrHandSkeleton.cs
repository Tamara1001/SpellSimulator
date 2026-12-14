using UnityEngine;
using UnityEngine.XR.Hands;
using SpellSimulator.Core;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Ayudas visuales del modo manos. La mano en si es el modelo de brazos (<see cref="VrArmsRig"/>, KI-172); solo si falta
    /// ese modelo se dibujan huesos simples entre las juntas rastreadas. La yema del indice muestra la tinta cargada; con el
    /// joystick de aire se ve donde empezo y hasta donde se movio. No hay vibracion con manos: el color es la respuesta.
    /// </summary>
    public class VrHandSkeleton : MonoBehaviour
    {
        private const float BoneWidth = 0.013f, TipSize = 0.015f, AnchorSize = 0.025f, KnobSize = 0.018f;
        private static readonly Color Skin = new Color(0.93f, 0.74f, 0.6f);
        private static readonly Color Active = new Color(1f, 0.87f, 0.35f);

        private static readonly XRHandJointID[][] Chains =
        {
            new[] { XRHandJointID.Wrist, XRHandJointID.ThumbMetacarpal, XRHandJointID.ThumbProximal, XRHandJointID.ThumbDistal, XRHandJointID.ThumbTip },
            new[] { XRHandJointID.Wrist, XRHandJointID.IndexProximal, XRHandJointID.IndexIntermediate, XRHandJointID.IndexDistal, XRHandJointID.IndexTip },
            new[] { XRHandJointID.Wrist, XRHandJointID.MiddleProximal, XRHandJointID.MiddleIntermediate, XRHandJointID.MiddleDistal, XRHandJointID.MiddleTip },
            new[] { XRHandJointID.Wrist, XRHandJointID.RingProximal, XRHandJointID.RingIntermediate, XRHandJointID.RingDistal, XRHandJointID.RingTip },
            new[] { XRHandJointID.Wrist, XRHandJointID.LittleProximal, XRHandJointID.LittleIntermediate, XRHandJointID.LittleDistal, XRHandJointID.LittleTip },
            new[] { XRHandJointID.IndexProximal, XRHandJointID.MiddleProximal, XRHandJointID.RingProximal, XRHandJointID.LittleProximal },
        };

        private sealed class View
        {
            public GameObject Root, BonesRoot;
            public Transform[] Bones;
            public Renderer Thumb, Index, Middle;
            public Transform Anchor, Knob;
        }

        private readonly View[] views = new View[2];
        private VrHandInput hands;
        private PlayerInputReader input;
        private Material skin;
        private MaterialPropertyBlock block;
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public void Init(VrHandInput source, PlayerInputReader reader)
        {
            hands = source;
            input = reader;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < 2; i++)
            {
                if (views[i] == null) continue;
                if (views[i].Root != null) Destroy(views[i].Root);
                if (views[i].Anchor != null) Destroy(views[i].Anchor.gameObject); // al cerrar el juego ya pueden no estar
                if (views[i].Knob != null) Destroy(views[i].Knob.gameObject);
            }
            if (skin != null) Destroy(skin);
        }

        private void LateUpdate()
        {
            if (hands == null || hands.Rig == null) return;
            for (int i = 0; i < 2; i++)
            {
                bool right = i == 1;
                VrHandInput.Hand hand = hands.Get(right);
                bool show = PlatformDetector.HandsActive && hand.Tracked;
                if (views[i] == null)
                {
                    if (!show) continue;
                    views[i] = Build(right);
                }
                View view = views[i];
                if (view.Root.activeSelf != show) view.Root.SetActive(show);
                bool stick = show && hand.StickActive;
                if (view.Anchor.gameObject.activeSelf != stick)
                {
                    view.Anchor.gameObject.SetActive(stick);
                    view.Knob.gameObject.SetActive(stick);
                }
                if (!show) continue;
                bool simple = !hands.HasArmsModel;
                if (view.BonesRoot.activeSelf != simple) view.BonesRoot.SetActive(simple);
                InkKind kind = default;
                float fraction = 0f;
                bool inked = hands.FingerInk != null && hands.FingerInk.TryGetInk(right, out kind, out fraction);
                if (view.Index.gameObject.activeSelf != (simple || inked)) view.Index.gameObject.SetActive(simple || inked);
                if (simple) Pose(view, hand);
                else view.Index.transform.position = hand.IndexTip;
                Tint(view.Thumb, hand.Gesture.IndexPinch || hand.Gesture.MiddlePinch ? Active : Skin);
                Color index = hand.Gesture.IndexPinch ? Active : Skin;
                if (inked)
                    index = Color.Lerp(Skin, kind == InkKind.Normal ? new Color(0.12f, 0.08f, 0.06f) : InkKindInfo.Color(kind),
                        0.4f + 0.6f * fraction);
                Tint(view.Index, index);
                Tint(view.Middle, hand.Gesture.MiddlePinch ? Active : Skin);
                if (stick)
                {
                    view.Anchor.position = hands.Rig.TransformPoint(hand.StickAnchor);
                    view.Knob.position = hands.Rig.TransformPoint(HandGestureMath.Palm(hand.Sample));
                }
            }
        }

        private void Pose(View view, VrHandInput.Hand hand)
        {
            int bone = 0;
            for (int c = 0; c < Chains.Length; c++)
            {
                XRHandJointID[] chain = Chains[c];
                for (int j = 1; j < chain.Length; j++)
                {
                    Vector3 a = hands.Rig.TransformPoint(hand.Joints[chain[j - 1].ToIndex()]);
                    Vector3 b = hands.Rig.TransformPoint(hand.Joints[chain[j].ToIndex()]);
                    Transform t = view.Bones[bone++];
                    Vector3 span = b - a;
                    float length = span.magnitude;
                    if (length < 1e-4f) continue;
                    t.SetPositionAndRotation((a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, span));
                    t.localScale = new Vector3(BoneWidth, length * 0.5f + BoneWidth * 0.25f, BoneWidth);
                }
            }
            view.Thumb.transform.position = hands.Rig.TransformPoint(hand.Sample.ThumbTip);
            view.Index.transform.position = hand.IndexTip;
            view.Middle.transform.position = hands.Rig.TransformPoint(hand.Sample.MiddleTip);
        }

        private View Build(bool right)
        {
            if (skin == null)
            {
                skin = new Material(Shader.Find("Sprites/Default")) { name = "VrHandSkin", color = Skin };
                block = new MaterialPropertyBlock();
            }
            var view = new View { Root = new GameObject(right ? "ManoDerecha" : "ManoIzquierda") };
            view.BonesRoot = new GameObject("Huesos");
            view.BonesRoot.transform.SetParent(view.Root.transform, false);
            Transform bones = view.BonesRoot.transform;
            int count = 0;
            for (int c = 0; c < Chains.Length; c++) count += Chains[c].Length - 1;
            view.Bones = new Transform[count];
            for (int i = 0; i < count; i++) view.Bones[i] = Shape(PrimitiveType.Capsule, bones, BoneWidth).transform;
            view.Thumb = Shape(PrimitiveType.Sphere, bones, TipSize);
            view.Index = Shape(PrimitiveType.Sphere, view.Root.transform, TipSize);
            view.Middle = Shape(PrimitiveType.Sphere, bones, TipSize);
            view.Anchor = Shape(PrimitiveType.Sphere, null, AnchorSize).transform;
            view.Knob = Shape(PrimitiveType.Sphere, null, KnobSize).transform;
            Tint(view.Anchor.GetComponent<Renderer>(), new Color(1f, 1f, 1f, 0.35f));
            Tint(view.Knob.GetComponent<Renderer>(), Active);
            view.Anchor.gameObject.SetActive(false);
            view.Knob.gameObject.SetActive(false);
            return view;
        }

        private Renderer Shape(PrimitiveType type, Transform parent, float size)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Collider collider = go.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * size;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = skin;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private void Tint(Renderer renderer, Color color)
        {
            block.SetColor(ColorId, color);
            renderer.SetPropertyBlock(block);
        }
    }
}
