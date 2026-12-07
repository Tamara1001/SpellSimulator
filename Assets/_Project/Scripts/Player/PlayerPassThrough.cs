using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] El cuerpo y las manos del jugador no empujan lienzos ni atriles (KI-193): para dibujar hay que pegar la mano y la
    /// pluma al lienzo, y la capsula lo corria (los lienzos sueltos pesan 1 kg; los atriles son <see cref="Movable"/> dinamicos).
    /// Cada <see cref="ScanSeconds"/> busca lienzos (<see cref="PhysicalCanvas"/>) y atriles (<see cref="CanvasEasel"/>) cerca
    /// del jugador y les ignora la colision contra todos los colliders del jugador (se vuelve a aplicar siempre: Unity la olvida si
    /// un collider se apaga). Siguen chocando con el mundo, la magia y el viento, y se agarran igual. En PC no se monta.
    /// Sin allocations por cuadro (buffers fijos).
    /// </summary>
    public sealed class PlayerPassThrough : MonoBehaviour
    {
        public const float ScanSeconds = 0.2f;
        public const float Radius = 3f;

        private readonly Collider[] nearby = new Collider[96];
        private readonly List<Collider> playerColliders = new List<Collider>(8);
        private readonly List<Collider> buffer = new List<Collider>(16);
        private float nextScan;

        private void Update()
        {
            if (Time.time < nextScan) return;
            nextScan = Time.time + ScanSeconds;
            Scan(transform, gameObject.scene.GetPhysicsScene(), nearby, playerColliders, buffer);
        }

        /// <summary>
        /// Una pasada: los lienzos y atriles a menos de <see cref="Radius"/> del jugador dejan de chocar con sus colliders.
        /// Devuelve cuantos colliders de lienzos/atriles quedaron ignorados. Publica para el harness (escena de fisica aparte).
        /// </summary>
        public static int Scan(Transform playerRoot, PhysicsScene physics, Collider[] nearby, List<Collider> playerColliders, List<Collider> scratch)
        {
            if (playerRoot == null) return 0;
            playerRoot.GetComponentsInChildren(false, scratch);
            playerColliders.Clear();
            for (int i = 0; i < scratch.Count; i++)
            {
                Collider c = scratch[i];
                // Solo el cuerpo y las manos: lo que lleva en la mano tiene su propia regla (HeldBodySafety).
                if (c.enabled && !c.isTrigger && !IsPassThrough(c.attachedRigidbody)) playerColliders.Add(c);
            }
            if (playerColliders.Count == 0) return 0;
            int n = physics.OverlapSphere(playerRoot.position, Radius, nearby, ~0, QueryTriggerInteraction.Ignore);
            int ignored = 0;
            for (int i = 0; i < n; i++)
            {
                Collider other = nearby[i];
                if (other == null || other.transform.IsChildOf(playerRoot) || !IsPassThrough(other.attachedRigidbody)) continue;
                for (int j = 0; j < playerColliders.Count; j++) Physics.IgnoreCollision(other, playerColliders[j], true);
                ignored++;
            }
            return ignored;
        }

        /// <summary>True si el cuerpo es un lienzo o un atril (el jugador lo atraviesa en vez de empujarlo).</summary>
        public static bool IsPassThrough(Rigidbody body) =>
            body != null && (body.TryGetComponent(out PhysicalCanvas _) || body.TryGetComponent(out CanvasEasel _));
    }
}
