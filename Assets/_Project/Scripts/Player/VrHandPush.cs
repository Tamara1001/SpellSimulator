using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR manos] G7 (MANOS_QUEST_PLAN §8): con la mano VACÍA y abierta, un empujón hacia donde mira la palma lanza lo que flota
    /// (lo que se dejó flotando con «soltar un ave» o los papeles del ambiente) y un tirón hacia uno lo trae. Busca lo que flota
    /// delante de la palma y le da velocidad, como un tiro: sigue flotando (flotar-fisico), frena con el aire y queda donde para. Detección pura en <see cref="HandGestureMath.PalmPush"/>.
    /// No cuenta con algo en la mano, con un pellizco en uso, con el puño ni mientras se juntan o separan las palmas (grimorio).
    /// Sin allocations por cuadro.
    /// </summary>
    public class VrHandPush : MonoBehaviour
    {
        /// <summary>Alcance (m) y radio (m) de la búsqueda delante de la palma.</summary>
        public const float Reach = 4f, Radius = 0.3f;
        /// <summary>Velocidad (m/s) con que sale lo empujado, y la que lleva lo traído hacia la mano.</summary>
        public const float LaunchSpeed = 6f, PullSpeed = 4f;

        private readonly RaycastHit[] hits = new RaycastHit[16];
        private readonly bool[] armed = { true, true };
        private VrHandInput hands;
        private PlayerInteractor interactor;

        public void Init(VrHandInput source, PlayerInteractor owner)
        {
            hands = source;
            interactor = owner;
        }

        private void Update()
        {
            if (hands == null || interactor == null || !PlatformDetector.HandsActive || hands.Rig == null) return;
            bool quiet = hands.PalmsBusy;
            Step(false, quiet);
            Step(true, quiet);
        }

        private void Step(bool right, bool quiet)
        {
            VrHandInput.Hand hand = hands.Get(right);
            if (!hand.Tracked || !hand.Placed) { armed[right ? 1 : 0] = false; return; }
            bool free = !quiet && !hand.Gesture.Fist && !hand.Gesture.Point && !hands.Pinching(right) && !interactor.IsHandOccupied(right);
            bool open = free && HandGestureMath.IsOpenHand(hand.Sample);
            Vector3 normal = HandGestureMath.PalmNormal(hand.Sample, right);
            int push = HandGestureMath.PalmPush(normal, hand.PalmVelocity, open, ref armed[right ? 1 : 0]);
            if (push == 0) return;

            Transform rig = hands.Rig;
            Vector3 palm = rig.TransformPoint(HandGestureMath.Palm(hand.Sample));
            Vector3 facing = rig.TransformDirection(normal).normalized;
            Rigidbody target = FindFloating(palm, facing);
            if (target == null) return;
            // En red, el mismo camino que agarrar y arrojar (PlayerInteractor.TryGrab / Throw): se toma el cuerpo (lo que sostiene otro
            // jugador no se toca), se lanza y se suelta en el mismo cuadro; NetWorld manda la soltada con la velocidad final.
            GameObject body = target.gameObject;
            // mpbarrido25d: en un cliente lo compartido que sigue al anfitrión (cinemático) no se empuja: el empujón no lo movía y la soltada
            // llegaba sin la marca de flotar, así que en el anfitrión se caía.
            if (Net.NetCast.IsClientOnly && target.isKinematic && body.TryGetComponent(out Net.NetBody _)) return;
            if (!Net.NetWorld.AllowLocalGrab(body)) return;
            Holdable.Mark(body, Holdable.LocalOwnerId);
            if (!target.isKinematic)
            {
                target.WakeUp();
                target.linearVelocity = push > 0
                    ? facing * LaunchSpeed + Vector3.up * 0.5f
                    : (palm - target.worldCenterOfMass).normalized * PullSpeed + Vector3.up * 1f;
                // flotar20: lo que flota se inclina con el empujon y vuelve; lo traido hacia uno se queda donde frena.
                if (PinnedBody.IsFloating(target))
                {
                    if (push > 0) target.angularVelocity += FloatSpringMath.PushTumble(facing);
                    else PinnedBody.Drift(target);
                }
            }
            Holdable.Mark(body, Holdable.NoOwner);
            if (target.isKinematic) return;
            Haptics.Pulse(right ? Interfaces.HandType.Right : Interfaces.HandType.Left, 0.3f, 0.06f);
            Debug.Log($"[VrHandPush] {(push > 0 ? "Empujón" : "Tirón")}: {target.name}");
        }

        /// <summary>Lo que flota más cerca delante de la palma (<see cref="FloatVisual"/> o fijado en el aire), sin contar al jugador.</summary>
        private Rigidbody FindFloating(Vector3 palm, Vector3 facing)
        {
            int count = Physics.SphereCastNonAlloc(palm, Radius, facing, hits, Reach, ~0, QueryTriggerInteraction.Collide);
            Transform player = interactor.transform.root;
            Rigidbody best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Rigidbody rb = hits[i].rigidbody;
                if (rb == null || rb.transform.root == player) continue;
                if (!FloatVisual.IsFloatingVisual(rb.gameObject) && !rb.TryGetComponent(out PinnedBody _)) continue;
                if (hits[i].distance < bestDistance) { bestDistance = hits[i].distance; best = rb; }
            }
            return best;
        }
    }
}
