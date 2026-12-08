using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.UI;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR manos] G9 (MANOS_QUEST_PLAN §8): sacudir la mano abierta (tres cambios de sentido rápidos, de costado a la palma).
    /// Con la palma a pocos cm de un lienzo borra el trazo más cercano a la mano (<see cref="StrokePickMath"/>); lejos de la hoja,
    /// con tinta de clase en ese dedo, la limpia (vuelve a la común). Deshacer el último trazo sigue en el dorso de la muñeca
    /// izquierda (manos4). No cuenta con algo en la mano, con el puño, señalando ni con un pellizco. Sin allocations por cuadro.
    /// El borrado se sincroniza en red solo (<c>NetCanvasSync</c> compara los trazos por dueño e id).
    /// </summary>
    public class VrHandShake : MonoBehaviour
    {
        /// <summary>Distancia (m) de la palma al plano del lienzo para que la sacudida sea «sobre la hoja».</summary>
        public const float SheetMin = 0.03f, SheetMax = 0.15f;
        /// <summary>Margen (m) fuera del borde del papel que todavía cuenta como sobre la hoja.</summary>
        public const float SheetEdge = 0.03f;

        private readonly Collider[] hits = new Collider[24];
        private readonly HandGestureMath.ShakeState[] states = { HandGestureMath.ShakeState.Initial, HandGestureMath.ShakeState.Initial };
        private VrHandInput hands;
        private PlayerInteractor interactor;
        private PlayerInputReader input;
        private SpellCaster caster;

        public void Init(VrHandInput source, PlayerInteractor owner, PlayerInputReader reader)
        {
            hands = source;
            interactor = owner;
            input = reader;
        }

        private void Update()
        {
            if (hands == null || interactor == null || input == null || !PlatformDetector.HandsActive || hands.Rig == null) return;
            if (input.Gate != InputGate.Full) return;
            Step(false);
            Step(true);
        }

        private void Step(bool right)
        {
            ref HandGestureMath.ShakeState state = ref states[right ? 1 : 0];
            VrHandInput.Hand hand = hands.Get(right);
            if (!hand.Tracked || !hand.Placed) { state = HandGestureMath.ShakeState.Initial; return; }
            bool open = !hand.Gesture.Fist && !hand.Gesture.Point && !hands.Pinching(right) && !interactor.IsHandOccupied(right)
                        && HandGestureMath.IsOpenHand(hand.Sample);
            Vector3 normal = HandGestureMath.PalmNormal(hand.Sample, right);
            if (!HandGestureMath.StepShake(ref state, hand.PalmVelocity, normal, open, Time.unscaledTime)) return;

            Vector3 palm = hands.Rig.TransformPoint(HandGestureMath.Palm(hand.Sample));
            if (TryFindSheet(palm, out DrawingCanvas canvas, out Vector3 onPlane)) { Erase(right, canvas, onPlane); return; }
            VrFingerInk ink = hands.FingerInk;
            if (ink != null && ink.TryGetInk(right, out _, out _))
            {
                ink.Clean();
                Haptics.Pulse(right ? Interfaces.HandType.Right : Interfaces.HandType.Left, 0.25f, 0.05f);
                Hud.Notify("fingerink", "Dedo limpio: tinta común", 2f);
                Debug.Log("[VrHandShake] Dedo limpio");
            }
        }

        /// <summary>El lienzo con la palma a pocos cm (el más cercano) y la mano proyectada sobre su plano.</summary>
        private bool TryFindSheet(Vector3 palm, out DrawingCanvas best, out Vector3 bestPoint)
        {
            best = null;
            bestPoint = palm;
            float bestDistance = float.MaxValue;
            int n = Physics.OverlapSphereNonAlloc(palm, SheetMax + SheetEdge, hits, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                if (!hits[i].TryGetComponent(out DrawingCanvas canvas)) continue;
                float signed = canvas.SignedPlaneDistance(palm);
                float distance = Mathf.Abs(signed);
                if (distance < SheetMin || distance > SheetMax || distance >= bestDistance) continue;
                Vector3 onPlane = palm - canvas.FaceNormal * signed;
                if ((hits[i].ClosestPoint(onPlane) - onPlane).sqrMagnitude > SheetEdge * SheetEdge) continue;
                bestDistance = distance;
                best = canvas;
                bestPoint = onPlane;
            }
            return best != null;
        }

        private void Erase(bool right, DrawingCanvas canvas, Vector3 onPlane)
        {
            var strokes = canvas.Session.Strokes;
            int index = StrokePickMath.NearestStroke(strokes, canvas.GetUVFromWorldPosition(onPlane), canvas.WorldSize, StrokePickMath.EraseRadius);
            if (index < 0) { ActionFeedback.Denied(PlayerAction.Undo, "Ningún trazo cerca de la mano"); return; }
            strokes.RemoveAt(index);
            canvas.Session.MarkChanged();
            canvas.Redraw();
            if (caster == null) caster = FindFirstObjectByType<SpellCaster>();
            if (caster != null) caster.OnSealEdited(canvas);
            ActionFeedback.Done(PlayerAction.Undo, "Trazo borrado");
            Haptics.Pulse(right ? Interfaces.HandType.Right : Interfaces.HandType.Left, 0.35f, 0.08f);
            Debug.Log($"[VrHandShake] Trazo borrado en {canvas.name}");
        }
    }
}
