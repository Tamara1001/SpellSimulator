using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Quilla de los barquitos del lago (Tamara 2026-12-07: «barquitos para agua»): baja el centro de masa para que el barco se
    /// enderece solo cuando el viento o un chorro lo vuelcan. La flotacion la pone <see cref="Reactions.WaterVolume"/> (perfil Madera).
    /// t3fix: deja un solo collider (el casco). WaterVolume calcula la flotacion con el ultimo collider del cuerpo que entro al agua y, con
    /// el de la vela, el barco se hundia hasta el fondo. Las escenas armadas antes de t3fix todavia traen el de la vela: se apaga aca.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public class BoatKeel : MonoBehaviour
    {
        [SerializeField, Tooltip("Centro de masa (local): bien abajo del casco.")] private Vector3 centerOfMass = new Vector3(0f, -0.12f, 0f);
        [SerializeField, Tooltip("Colliders cuyo borde de abajo (local) queda mas arriba que esto se apagan: la vela no flota.")]
        private float maxColliderBottom = 0.1f;

        private void Awake()
        {
            foreach (var box in GetComponents<BoxCollider>())
                if (!box.isTrigger && box.center.y - box.size.y * 0.5f > maxColliderBottom) box.enabled = false;
            Apply();
        }

        /// <summary>Vuelve a fijar el centro de masa (Unity lo recalcula si cambian los colliders).</summary>
        public void Apply()
        {
            var rb = GetComponent<Rigidbody>();
            rb.centerOfMass = centerOfMass;
        }
    }
}
