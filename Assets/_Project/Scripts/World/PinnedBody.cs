using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Objeto (banco, mesa, caja, pluma...) dejado flotando en el aire: soltar con la tecla de flotar en PC o manteniendo el agarre en VR, y
    /// los props que arrancan flotando (<see cref="StartsFloating"/>). Desde flotar-fisico (Tamara, 2026-12-08) flota con fisica: queda
    /// dinamico y sin gravedad, y <see cref="FloatSpringMath"/> lo lleva con un resorte amortiguado a la altura donde lo dejaron y lo frena de
    /// costado y de giro. Si le pegan, lo empujan o le cae un hechizo, sale volando, frena, vuelve a esa altura y sigue flotando donde quedo
    /// (a su lugar lo devuelve el reinicio del mundo). Quieto, deja de aplicar fuerzas y se duerme: no cuesta fisica ni manda poses por red, y
    /// cualquier choque o fuerza lo despierta. Antes era kinematico y anclado, con un vaiven de 3 cm (se saco: lo tenia siempre despierto).
    /// Queda hasta que lo vuelvan a agarrar o se reinicie el mundo; recuerda la fisica original para devolverla (<see cref="Release"/>).
    /// </summary>
    [DisallowMultipleComponent]
    public class PinnedBody : MonoBehaviour
    {
        private Rigidbody rb;
        private bool originalKinematic, originalGravity;
        private RigidbodyInterpolation originalInterpolation;
        private float hoverY;
        private int calmSteps;
        private bool resetHooked;

        /// <summary>Altura (m, mundo) a la que flota.</summary>
        public float HoverHeight => hoverY;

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
            pin.hoverY = body.position.y;
            pin.calmSteps = 0;
            if (!pin.resetHooked) { Reactions.MagicWorld.WorldReset += pin.OnWorldReset; pin.resetHooked = true; }
            body.isKinematic = false;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;   // se mueve por fisica: sin esto tiembla entre pasos
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.Sleep();   // queda quieto en su altura: duerme hasta que algo lo toque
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
            // Kinematico: lo maneja otro (NetBody seguidor, la mano). Dormido: quieto en su altura, sin costo.
            if (rb == null || rb.isKinematic || rb.IsSleeping()) return;
            Vector3 v = rb.linearVelocity, w = rb.angularVelocity;
            float dy = hoverY - rb.position.y;
            if (FloatSpringMath.Settled(dy, v, w))
            {
                if (++calmSteps < FloatSpringMath.SettleSteps) return;
                calmSteps = 0;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.Sleep();
                return;
            }
            calmSteps = 0;
            rb.AddForce(FloatSpringMath.Acceleration(dy, v), ForceMode.Acceleration);
            rb.AddTorque(FloatSpringMath.SpinAcceleration(w), ForceMode.Acceleration);
        }
    }
}
