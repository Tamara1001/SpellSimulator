using UnityEngine;
using SpellSimulator.Interfaces;

namespace SpellSimulator.World
{
    /// <summary>
    /// Objeto movible que arranca flotando en el aire (piso 2 de la torre-tutorial: «objetos flotando que puedas agarrar y hacer que dejen de
    /// flotar», Tamara). Al empezar, y despues de cada reinicio del mundo, lo deja fijo con <see cref="PinnedBody"/> (el mismo vaiven que lo que
    /// deja flotando el jugador, con su <see cref="FloatVisual"/>). Al agarrarlo se desfija con su fisica normal (gravedad), asi que un toque de soltar lo hace caer y mantenerlo lo
    /// vuelve a dejar flotando.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class StartsFloating : MonoBehaviour, IResettable
    {
        /// <summary>Cuadros que espera antes de fijarlo: PinnedBody se quita al final del cuadro del reinicio.</summary>
        private const int WaitFrames = 2;

        private Rigidbody rb;
        private int pendingFrames;

        private void Awake() => rb = GetComponent<Rigidbody>();

        private void OnEnable()
        {
            Reactions.MagicWorld.WorldReset += OnWorldReset;
            pendingFrames = 1;
        }

        private void OnDisable() => Reactions.MagicWorld.WorldReset -= OnWorldReset;

        private void OnWorldReset() => pendingFrames = WaitFrames;

        /// <summary>Respawnable lo devolvio a su lugar: vuelve a flotar ahi.</summary>
        public void ResetToInitial() => pendingFrames = WaitFrames;

        private void Update()
        {
            if (pendingFrames <= 0) return;
            if (--pendingFrames > 0) return;
            if (rb == null || Player.PlayerHeld.IsAttachedToAnyPlayer(transform)) return;
            if (rb.TryGetComponent(out PinnedBody _)) return;
            // Su fisica «de antes» es la normal (con gravedad): al agarrarlo y soltarlo cae.
            PinnedBody.Pin(rb, false, true);
            // Mismo aspecto que lo que deja flotando el jugador (anillo y motas; se quita solo cuando deja de flotar).
            FloatVisual.Attach(gameObject);
        }
    }
}
