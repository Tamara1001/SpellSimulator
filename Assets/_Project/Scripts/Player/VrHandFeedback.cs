using TMPro;
using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR manos] Lo que se ve de los gestos (manos18: «los gestos cuestan aprenderlos y usarlos»):
    /// <list type="bullet">
    /// <item>un anillo en la pinza que se cierra a medida que el pulgar y el índice se acercan, y se llena del color del uso al pellizcar
    /// (así se ve antes cuándo va a «hacer clic»);</item>
    /// <item>caminando con el pellizco, un aro horizontal donde empezó (afuera del aro chico no camina; el grande es «a fondo», más allá
    /// corre) y una flecha hasta la mano;</item>
    /// <item>un cartelito con el gesto que entendió el juego, medio segundo al lado de la muñeca, cada vez que cambia.</item>
    /// </list>
    /// Solo lee <see cref="VrHandInput"/>; no cambia ningún gesto. Sin allocations por cuadro.
    /// </summary>
    [DefaultExecutionOrder(-70)]
    public class VrHandFeedback : MonoBehaviour
    {
        private const int Segments = 20;
        /// <summary>El anillo de la pinza aparece con los dedos a menos de esto (m) y su radio va de Min (pellizco) a Max.</summary>
        public const float RingShowGap = 0.07f, RingMinRadius = 0.006f, RingMaxRadius = 0.02f;
        /// <summary>Segundos que se ve el cartel del gesto (los últimos 0,2 se desvanece).</summary>
        public const float LabelSeconds = 0.6f;
        private const float LabelFont = VrTextMath.GestureFont, LineWidth = 0.003f, WalkLineWidth = 0.004f;

        private static readonly Color Approach = new Color(1f, 1f, 1f, 0.55f);
        private static readonly Color UseColor = new Color(1f, 0.85f, 0.35f, 0.95f);
        private static readonly Color WalkColor = new Color(0.45f, 0.95f, 0.6f, 0.9f);
        private static readonly Color RunColor = new Color(1f, 0.65f, 0.3f, 0.9f);
        private static readonly Color IdleWalk = new Color(1f, 1f, 1f, 0.4f);
        private static readonly Color MenuColor = new Color(0.55f, 0.75f, 1f, 0.95f);
        private static readonly Color GrabColor = new Color(1f, 0.6f, 0.35f, 0.95f);

        private sealed class HandView
        {
            public LineRenderer Ring;
            public VrWorldLabel Label;
            public string Shown;
            public float ShownAt = -10f;
            public string LastGesture;
        }

        private VrHandInput hands;
        private Material material;
        private readonly HandView[] views = new HandView[2];
        private LineRenderer walkOuter, walkInner, walkArrow;
        private readonly Vector3[] circle = new Vector3[Segments];
        private readonly Vector3[] arrow = new Vector3[2];

        public void Init(VrHandInput source) => hands = source;

        private void OnDestroy()
        {
            for (int i = 0; i < views.Length; i++)
            {
                if (views[i] == null) continue;
                if (views[i].Ring != null) Destroy(views[i].Ring.gameObject);
                views[i].Label?.Destroy();
            }
            if (walkOuter != null) Destroy(walkOuter.gameObject);
            if (walkInner != null) Destroy(walkInner.gameObject);
            if (walkArrow != null) Destroy(walkArrow.gameObject);
            if (material != null) Destroy(material);
        }

        private void LateUpdate()
        {
            Camera head = Camera.main;
            bool on = hands != null && hands.Rig != null && head != null && PlatformDetector.HandsActive;
            if (views[0] == null) { if (!on) return; Build(); }
            Vector3 eye = on ? head.transform.position : Vector3.zero;
            bool walking = false;
            for (int i = 0; i < 2; i++)
            {
                VrHandInput.Hand hand = on ? hands.Get(i == 1) : null;
                bool live = hand != null && hand.Tracked;
                UpdateRing(views[i], hand, live, eye);
                UpdateLabel(views[i], hand, live, i == 1, eye, head);
                if (live && hand.Walking) { UpdateWalk(hand); walking = true; }
            }
            if (!walking) ShowWalk(false);
        }

        private void UpdateRing(HandView view, VrHandInput.Hand hand, bool live, Vector3 eye)
        {
            float gap = live ? Vector3.Distance(hand.Sample.ThumbTip, hand.Sample.IndexTip) : 1f;
            bool pinching = live && hand.Pinch != VrHandInput.PinchUse.None;
            bool show = live && !hand.Gesture.Fist && !hand.Gesture.Point && !hand.Walking && (pinching || gap < RingShowGap);
            if (view.Ring.enabled != show) view.Ring.enabled = show;
            if (!show) return;
            float radius = pinching ? RingMinRadius
                : Mathf.Lerp(RingMinRadius, RingMaxRadius, Mathf.InverseLerp(HandGestureMath.PinchOn, RingShowGap, gap));
            Vector3 center = hand.PinchPoint;
            Vector3 normal = center - eye;
            FillCircle(center, normal.sqrMagnitude > 1e-6f ? normal.normalized : Vector3.forward, radius);
            view.Ring.SetPositions(circle);
            Color color = pinching ? PinchColor(hand.Pinch) : Approach;
            view.Ring.startColor = color;
            view.Ring.endColor = color;
            view.Ring.widthMultiplier = pinching ? LineWidth * 2.5f : LineWidth;
        }

        private static Color PinchColor(VrHandInput.PinchUse use)
        {
            switch (use)
            {
                case VrHandInput.PinchUse.Walk: return WalkColor;
                case VrHandInput.PinchUse.Menu: return MenuColor;
                case VrHandInput.PinchUse.Grab: return GrabColor;
                case VrHandInput.PinchUse.Teleport: return WalkColor;
                case VrHandInput.PinchUse.Reach: return MenuColor;
                default: return UseColor;
            }
        }

        private void UpdateLabel(HandView view, VrHandInput.Hand hand, bool live, bool right, Vector3 eye, Camera head)
        {
            string gesture = live ? GestureLabel(hand.Gesture.Fist, hand.ThumbUp, hand.Gesture.Point, hand.Pinch, right == hands.MainRight) : null;
            if (!ReferenceEquals(gesture, view.LastGesture))
            {
                view.LastGesture = gesture;
                if (gesture != null) { view.Shown = gesture; view.ShownAt = Time.unscaledTime; view.Label.SetText(gesture); }
            }
            float age = Time.unscaledTime - view.ShownAt;
            bool show = live && view.Shown != null && age < LabelSeconds;
            view.Label.SetVisible(show);
            if (!show) return;
            view.Label.SetAlpha(Mathf.Clamp01((LabelSeconds - age) / 0.2f));
            Vector3 wrist = hands.Rig.TransformPoint(hand.Sample.Wrist);
            Vector3 side = Vector3.Cross(Vector3.up, head.transform.forward).normalized * (right ? 0.05f : -0.05f);
            view.Label.Place(wrist + Vector3.up * 0.07f + side, eye, head.transform.forward, 1f);
        }

        /// <summary>
        /// Texto del gesto reconocido (null = ninguno). Constantes, sin allocations. Pulgar arriba antes que puño (el puño con el pulgar
        /// arriba gira, no agarra); el pellizco dice para qué se usó.
        /// </summary>
        internal static string GestureLabel(bool fist, bool thumbUp, bool point, VrHandInput.PinchUse pinch, bool main)
        {
            if (thumbUp) return "Pulgar arriba: girar";
            if (fist) return "Puño: agarrar";
            switch (pinch)
            {
                case VrHandInput.PinchUse.Walk: return "Pellizco: caminar";
                case VrHandInput.PinchUse.Trigger: return "Pellizco: usar";
                case VrHandInput.PinchUse.Menu: return "Pellizco: menú";
                case VrHandInput.PinchUse.Grab: return "Pellizco: agarrar";
                case VrHandInput.PinchUse.Teleport: return "Pellizco: teletransporte";
                case VrHandInput.PinchUse.Reach: return "Pellizco: acercar / alejar";
            }
            if (point) return main ? "Índice: pintar" : "Señalar: teletransporte";
            return null;
        }

        private void UpdateWalk(VrHandInput.Hand hand)
        {
            Transform rig = hands.Rig;
            Vector3 anchor = rig.TransformPoint(hand.StickAnchor);
            Vector3 palm = rig.TransformPoint(HandGestureMath.Palm(hand.Sample));
            ShowWalk(true);
            FillCircle(anchor, Vector3.up, HandGestureMath.WalkRange);
            walkOuter.SetPositions(circle);
            FillCircle(anchor, Vector3.up, HandGestureMath.WalkDeadZone);
            walkInner.SetPositions(circle);
            arrow[0] = anchor;
            arrow[1] = new Vector3(palm.x, anchor.y, palm.z);
            walkArrow.SetPositions(arrow);
            Color color = hand.Run ? RunColor : hand.Stick.sqrMagnitude > 0f ? WalkColor : IdleWalk;
            walkOuter.startColor = walkOuter.endColor = color;
            walkArrow.startColor = walkArrow.endColor = color;
        }

        private void ShowWalk(bool on)
        {
            if (walkOuter == null || walkOuter.enabled == on) return;
            walkOuter.enabled = on;
            walkInner.enabled = on;
            walkArrow.enabled = on;
        }

        private void FillCircle(Vector3 center, Vector3 normal, float radius)
        {
            Vector3 a = Vector3.Cross(normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
            Vector3 b = Vector3.Cross(normal, a);
            for (int i = 0; i < Segments; i++)
            {
                float t = i * (2f * Mathf.PI / Segments);
                circle[i] = center + (a * Mathf.Cos(t) + b * Mathf.Sin(t)) * radius;
            }
        }

        private void Build()
        {
            material = new Material(Shader.Find("Sprites/Default")) { name = "VrHandFeedback" };
            for (int i = 0; i < 2; i++)
            {
                views[i] = new HandView
                {
                    Ring = Line(i == 1 ? "AnilloPinzaDer" : "AnilloPinzaIzq", Segments, true, LineWidth),
                    Label = new VrWorldLabel(i == 1 ? "GestoDer" : "GestoIzq", LabelFont, TextAlignmentOptions.Center, new Vector2(0.5f, 0f)),
                };
            }
            walkOuter = Line("AroCaminar", Segments, true, WalkLineWidth);
            walkInner = Line("AroCaminarQuieto", Segments, true, WalkLineWidth * 0.6f);
            walkInner.startColor = walkInner.endColor = IdleWalk;
            walkArrow = Line("FlechaCaminar", 2, false, WalkLineWidth * 1.5f);
        }

        private LineRenderer Line(string name, int points, bool loop, float width)
        {
            var go = new GameObject(name);
            DontDestroyOnLoad(go);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.loop = loop;
            line.positionCount = points;
            line.sharedMaterial = material;
            line.widthMultiplier = width;
            line.numCapVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }
    }
}
