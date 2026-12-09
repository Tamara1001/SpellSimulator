using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Objeto (banco, mesa, caja, pluma...) dejado flotando en el aire: soltar con la tecla de flotar en PC o manteniendo el agarre en VR, y
    /// los props que arrancan flotando (<see cref="StartsFloating"/>). Desde flotar-fisico (Tamara, 2026-12-08) flota con fisica: queda
    /// dinamico y sin gravedad, y <see cref="FloatSpringMath"/> lo lleva con resortes amortiguados a su lugar.
    /// flotar20 (Tamara, 2026-12-09: «muy tiesas»): resortes mas blandos y con algo de inercia, y vuelve tambien de costado y de giro. Si lo
    /// empujan o lo tocan se corre, se inclina un poco y vuelve a su lugar y a su orientacion; un golpe fuerte (un hechizo) arrastra el lugar
    /// (correa de <see cref="FloatSpringMath.Leash"/> m y <see cref="FloatSpringMath.TurnLeash"/>°) y sigue flotando cerca de donde quedo. Lo
    /// que se trae con la palma en VR (<see cref="Drift"/>) se queda donde frena. A su lugar original lo devuelve el reinicio del mundo.
    /// Quieto, deja de aplicar fuerzas y se duerme: no cuesta fisica ni manda poses por red, y cualquier choque o fuerza lo despierta. Sin
    /// vaiven quieto (se saco: lo tenia siempre despierto). Queda hasta que lo vuelvan a agarrar o se reinicie el mundo; recuerda la fisica
    /// original para devolverla (<see cref="Release"/>).
    /// </summary>
    [DisallowMultipleComponent]
    public class PinnedBody : MonoBehaviour
    {
        private Rigidbody rb;
        private bool originalKinematic, originalGravity;
        private RigidbodyInterpolation originalInterpolation;
        private Vector3 anchor;
        private Quaternion anchorRotation = Quaternion.identity;
        private bool drifting;
        private int calmSteps;
        private bool resetHooked;

        /// <summary>Altura (m, mundo) a la que flota.</summary>
        public float HoverHeight => anchor.y;

        /// <summary>¿El cuerpo esta flotando (dejado flotando por el jugador o un prop que flota)? Reemplaza al viejo «kinematico y con PinnedBody».</summary>
        public static bool IsFloating(Rigidbody body) => body != null && body.TryGetComponent(out PinnedBody pin) && pin.rb != null;

        /// <summary>Deja el cuerpo flotando donde esta. originalKinematic/originalGravity: lo que tenia antes de agarrarlo.</summary>
        public static void Pin(Rigidbody body, bool originalKinematic, bool originalGravity)
        {
            if (body == null) return;
            bool fresh = !body.TryGetComponent(out PinnedBody pin);
            if (fresh) pin = body.gameObject.AddComponent<PinnedBody>();
            if (fresh || pin.rb == null) pin.originalInterpolation = body.interpolation;
            pin.rb = body;
            pin.originalKinematic = originalKinematic;
            pin.originalGravity = originalGravity;
            pin.anchor = body.position;
            pin.anchorRotation = body.rotation;
            pin.drifting = false;
            pin.calmSteps = 0;
            if (!pin.resetHooked) { Reactions.MagicWorld.WorldReset += pin.OnWorldReset; pin.resetHooked = true; }
            body.isKinematic = false;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;   // se mueve por fisica: sin esto tiembla entre pasos
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.Sleep();   // queda quieto en su lugar: duerme hasta que algo lo toque
        }

        /// <summary>
        /// Lo que flota se deja llevar hasta que frene y ahi queda su lugar nuevo (a la altura de flotar de siempre): para traerlo con la
        /// palma en VR. No hace nada si no flota.
        /// </summary>
        public static void Drift(Rigidbody body)
        {
            if (body == null || !body.TryGetComponent(out PinnedBody pin) || pin.rb == null) return;
            pin.drifting = true;
            pin.calmSteps = 0;
        }

        /// <summary>Si el cuerpo esta flotando, lo suelta (restaura fisica original) y devuelve true.</summary>
        public static bool Unpin(Rigidbody body)
        {
            if (body == null || !body.TryGetComponent(out PinnedBody pin)) return false;
            pin.Release();
            return true;
        }

        private void OnWorldReset() => Release();

        private void OnDestroy()
        {
            if (resetHooked) Reactions.MagicWorld.WorldReset -= OnWorldReset;
        }

        /// <summary>Restaura la fisica original y se quita del objeto.</summary>
        public void Release()
        {
            if (rb != null)
            {
                rb.useGravity = originalGravity;
                rb.interpolation = originalInterpolation;
                if (originalKinematic && !rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
                rb.isKinematic = originalKinematic;
                if (!rb.isKinematic) rb.WakeUp();   // sin gravedad podia estar dormido: que caiga ya
            }
            rb = null; // el FixedUpdate de este cuadro ya no lo empuja
            Destroy(this);
        }

        private void FixedUpdate()
        {
            // Kinematico: lo maneja otro (NetBody seguidor, la mano). Dormido: quieto en su lugar, sin costo.
            if (rb == null || rb.isKinematic || rb.IsSleeping()) return;
            Vector3 position = rb.position;
            Quaternion rotation = rb.rotation;
            if (drifting)
            {
                // Traido con la palma: el lugar lo sigue (solo frena) y queda donde se aquieta.
                anchor = new Vector3(position.x, anchor.y, position.z);
                anchorRotation = rotation;
            }
            else
            {
                anchor = FloatSpringMath.DragAnchor(anchor, position);
                anchorRotation = FloatSpringMath.DragAnchorRotation(anchorRotation, rotation);
            }
            Vector3 v = rb.linearVelocity, w = rb.angularVelocity;
            Vector3 offset = anchor - position;
            Vector3 turn = FloatSpringMath.TurnOffset(anchorRotation, rotation);
            if (FloatSpringMath.Settled(offset, turn, v, w))
            {
                if (++calmSteps < FloatSpringMath.SettleSteps) return;
                calmSteps = 0;
                drifting = false;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.Sleep();
                return;
            }
            calmSteps = 0;
            rb.AddForce(FloatSpringMath.Acceleration(offset, v), ForceMode.Acceleration);
            rb.AddTorque(FloatSpringMath.SpinAcceleration(turn, w), ForceMode.Acceleration);
        }
    }
}
