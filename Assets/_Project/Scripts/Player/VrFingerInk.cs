using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Core;
using SpellSimulator.Input.Tools;
using SpellSimulator.Interfaces;
using SpellSimulator.World;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR manos] Pintar con el dedo: el indice tiene siempre tinta comun y pinta al apoyarlo en un lienzo (KI-177: antes empezaba
    /// vacio y habia que mojarlo sin que nada lo dijera). Las tintas de clase se cargan mojandolo en un tintero, en un frasco del
    /// cinturon o tocando una tinta en la muñeca; al gastarse vuelve a la comun. Grosor de pincel; las plumas dan otros grosores. Mismas reglas de
    /// contacto que la pluma (<see cref="TipContactMath"/>); el hechizo se lanza por <see cref="SpellCaster"/> como siempre.
    /// </summary>
    public class VrFingerInk : MonoBehaviour
    {
        /// <summary>Ancho del trazo del dedo (m).</summary>
        public const float FingerWidth = 0.014f;
        private const float Capacity = 100f;
        private const float DipRadius = 0.012f;
        private const float ProbeRadius = 0.12f, SheetEdge = 0.02f;
        private const float Stabilizer = 14f, ContactSpeed = 45f;

        private sealed class Finger
        {
            public InkReservoir Ink = new InkReservoir(Capacity, Capacity);
            public InkKind Kind = InkKind.Normal;
            public readonly PenTool Pen = new PenTool(Stabilizer, FingerWidth);
            public DrawingCanvas Canvas;
            public Vector2 LastUv;
            public float LostAt;
        }

        private readonly Finger[] fingers = { new Finger(), new Finger() };
        private readonly Collider[] hits = new Collider[24];
        private PlayerInteractor interactor;
        private PlayerInputReader input;
        private VrHandInput hands;
        private SpellCaster caster;
        private DrawingCanvas lastCanvas;

        public void Init(PlayerInteractor owner, PlayerInputReader reader, VrHandInput source)
        {
            interactor = owner;
            input = reader;
            hands = source;
        }

        /// <summary>True si el dedo lleva una tinta de clase (la comun no se marca en la yema).</summary>
        public bool TryGetInk(bool right, out InkKind kind, out float fraction)
        {
            Finger finger = fingers[right ? 1 : 0];
            kind = finger.Kind;
            fraction = finger.Ink.Fraction;
            return !finger.Ink.IsEmpty && finger.Kind != InkKind.Normal;
        }

        /// <summary>Vuelve a la tinta comun, llena.</summary>
        private static void Plain(Finger finger)
        {
            finger.Kind = InkKind.Normal;
            finger.Ink = new InkReservoir(Capacity, Capacity);
        }

        /// <summary>Llena el dedo con tinta de esa clase.</summary>
        public void Load(bool right, InkKind kind)
        {
            Finger finger = fingers[right ? 1 : 0];
            finger.Kind = kind;
            finger.Ink = new InkReservoir(Capacity, Capacity);
            Hud.Notify("fingerink", "Dedo con " + InkKindInfo.DisplayName(kind) + ": apoyalo en un lienzo", 3f);
        }

        public void Clean()
        {
            for (int i = 0; i < 2; i++)
            {
                End(fingers[i]);
                Plain(fingers[i]);
            }
        }

        /// <summary>Deshace el ultimo trazo del ultimo lienzo pintado con el dedo.</summary>
        public void Undo()
        {
            if (lastCanvas == null || !lastCanvas.Session.UndoLastStroke()) return;
            lastCanvas.Redraw();
            if (caster != null) caster.OnSealEdited(lastCanvas);
        }

        private void OnDisable()
        {
            End(fingers[0]);
            End(fingers[1]);
        }

        private void Update()
        {
            if (hands == null) return;
            for (int i = 0; i < 2; i++)
            {
                bool right = i == 1;
                Finger finger = fingers[i];
                VrHandInput.Hand hand = hands.Get(right);
                bool usable = PlatformDetector.HandsActive && hand.Tracked && input.Gate == InputGate.Full
                              && !interactor.IsHandOccupied(right) && !hand.Gesture.Fist;
                if (!usable)
                {
                    // Un parpadeo del rastreo no corta el trazo.
                    if (finger.Canvas != null && Time.unscaledTime - finger.LostAt > TipContactMath.Grace) End(finger);
                    continue;
                }
                Dip(right, hand);
                Paint(finger, hand);
            }
        }

        private void Dip(bool right, VrHandInput.Hand hand)
        {
            Finger finger = fingers[right ? 1 : 0];
            // Pellizcando se agarra el frasco; y con el dedo casi lleno no se gasta otro uso.
            bool plain = finger.Kind == InkKind.Normal;
            if (!hand.Gesture.IndexPinch && Vector3.Distance(hand.Sample.ThumbTip, hand.Sample.IndexTip) > 0.05f
                && (plain || finger.Ink.Fraction < 0.9f) && interactor.VrBeltDipFinger(right, hand.IndexTip, out InkKind kind))
            {
                Load(right, kind);
                return;
            }
            if (finger.Ink.Missing <= 1f && !plain) return;
            int count = Physics.OverlapSphereNonAlloc(hand.IndexTip, DipRadius, hits, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var well = hits[i].GetComponentInParent<Inkwell>();
                if (well == null) continue;
                if (plain && well.Kind == InkKind.Normal) break;
                // La comun se descarta al mojar en una tinta de clase.
                if (plain) finger.Ink = new InkReservoir(Capacity, 0f);
                if (well.Refill(finger.Ink) > 0f) finger.Kind = well.Kind;
                else if (plain) Plain(finger);
                break;
            }
        }

        private void Paint(Finger finger, VrHandInput.Hand hand)
        {
            if (finger.Ink.IsEmpty)
            {
                // Gastada la tinta de clase (o la comun), vuelve a la comun sin cortar el gesto.
                End(finger);
                Plain(finger);
                return;
            }
            Vector3 tip = hand.IndexTip;
            Vector3 back = hands.Rig.TransformPoint(hand.Sample.Wrist);
            int n = Physics.OverlapSphereNonAlloc(tip, ProbeRadius, hits, ~0, QueryTriggerInteraction.Collide);
            DrawingCanvas best = null;
            float bestScore = float.MaxValue, bestSide = 1f;
            Vector3 bestPoint = tip;
            for (int i = 0; i < n; i++)
            {
                if (!hits[i].TryGetComponent(out DrawingCanvas canvas)) continue;
                float side = canvas.SignedPlaneDistance(back) >= 0f ? 1f : -1f;
                float signed = canvas.SignedPlaneDistance(tip);
                float height = TipContactMath.Height(signed, side);
                bool same = canvas == finger.Canvas;
                if (height < -TipContactMath.MaxDepth || !TipContactMath.Touches(height, same)) continue;
                Vector3 onPlane = tip - canvas.FaceNormal * signed;
                if ((hits[i].ClosestPoint(onPlane) - onPlane).sqrMagnitude > SheetEdge * SheetEdge) continue;
                float score = same ? -1f : Mathf.Abs(height);
                if (score >= bestScore) continue;
                bestScore = score;
                best = canvas;
                bestSide = side;
                bestPoint = onPlane;
            }
            if (best == null)
            {
                if (finger.Canvas != null && Time.unscaledTime - finger.LostAt > TipContactMath.Grace) End(finger);
                return;
            }
            finger.LostAt = Time.unscaledTime;
            Vector2 uv = best.GetUVFromWorldPosition(bestPoint);
            if (best != finger.Canvas)
            {
                End(finger);
                finger.Canvas = lastCanvas = best;
                finger.LastUv = uv;
                best.NoteInkViewer(bestPoint + best.FaceNormal * (bestSide * 0.2f));
                finger.Pen.OnPointerDown(uv, best);
                if (best.Session.Strokes.Count > 0) best.Session.Strokes[best.Session.Strokes.Count - 1].Ink = finger.Kind;
                return;
            }
            float meters = Vector2.Scale(uv - finger.LastUv, best.WorldSize).magnitude;
            if (!finger.Ink.TryConsume(InkMath.FreeStrokeCost(meters, best.WorldSize, BrushRules.InkPerMeter(FingerWidth), finger.Kind)))
            {
                End(finger);
                if (finger.Kind == InkKind.Normal) Plain(finger);
                return;
            }
            finger.Pen.MinSpeed = ContactSpeed;
            finger.Pen.OnPointerDrag(uv, best);
            finger.LastUv = uv;
        }

        private void End(Finger finger)
        {
            if (finger.Canvas == null) return;
            finger.Pen.OnPointerUp();
            DrawingCanvas done = finger.Canvas;
            finger.Canvas = null;
            if (done == null) return;
            if (caster == null) caster = FindFirstObjectByType<SpellCaster>();
            if (caster != null) caster.OnStrokeFinished(done);
        }
    }
}
