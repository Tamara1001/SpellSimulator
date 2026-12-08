using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Quilla de los barquitos del lago (Tamara 2026-12-07: «barquitos para agua»): baja el centro de masa para que el barco se
    /// enderece solo cuando el viento o un chorro lo vuelcan. La flotacion la pone <see cref="Reactions.WaterVolume"/> (perfil Madera).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public class BoatKeel : MonoBehaviour
    {
        [SerializeField, Tooltip("Centro de masa (local): bien abajo del casco.")] private Vector3 centerOfMass = new Vector3(0f, -0.12f, 0f);

        private void Awake() => Apply();

        /// <summary>Vuelve a fijar el centro de masa (Unity lo recalcula si cambian los colliders).</summary>
        public void Apply()
        {
            var rb = GetComponent<Rigidbody>();
            rb.centerOfMass = centerOfMass;
        }
    }
}
