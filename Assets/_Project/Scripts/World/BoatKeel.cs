using UnityEngine;
using SpellSimulator.World.Map;

namespace SpellSimulator.World
{
    /// <summary>
    /// Quilla de los barquitos del lago (Tamara 2026-12-07: «barquitos para agua»): baja el centro de masa y, mientras flota, lo endereza
    /// cuando el viento, un chorro o un golpe lo vuelcan. La flotacion la pone <see cref="Reactions.WaterVolume"/> (perfil Madera).
    /// t3fix: deja un solo collider (el casco). WaterVolume calcula la flotacion con el ultimo collider del cuerpo que entro al agua y, con
    /// el de la vela, el barco se hundia hasta el fondo. Las escenas armadas antes de t3fix todavia traen el de la vela: se apaga aca.
    /// t3fix2: WaterVolume empuja en el centro de masa (sin par), asi que el centro de masa bajo no alcanza para enderezarlo: un resorte
    /// angular lo vuelve a poner derecho mientras esta en el agua (no en la mano ni en tierra).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public class BoatKeel : MonoBehaviour
    {
        [SerializeField, Tooltip("Centro de masa (local): bien abajo del casco.")] private Vector3 centerOfMass = new Vector3(0f, -0.12f, 0f);
        [SerializeField, Tooltip("Colliders cuyo borde de abajo (local) queda mas arriba que esto se apagan: la vela no flota.")]
        private float maxColliderBottom = 0.1f;
        [SerializeField, Tooltip("Fuerza del enderezado (rad/s² por radian de inclinacion, aprox.).")] private float rightingStrength = 40f;
        [SerializeField, Tooltip("Freno del vaiven al enderezarse (1/s).")] private float rightingDamping = 6f;
        [SerializeField, Tooltip("Endereza solo con el pivote a menos de esto sobre el agua (m): en la mano o en tierra, no.")] private float waterBand = 0.3f;

        private Rigidbody body;

        private void Awake()
        {
            foreach (var box in GetComponents<BoxCollider>())
                if (!box.isTrigger && box.center.y - box.size.y * 0.5f > maxColliderBottom) box.enabled = false;
            body = GetComponent<Rigidbody>();
            Apply();
        }

        /// <summary>Vuelve a fijar el centro de masa (Unity lo recalcula si cambian los colliders).</summary>
        public void Apply()
        {
            if (body == null) body = GetComponent<Rigidbody>();
            body.centerOfMass = centerOfMass;
        }

        private void FixedUpdate()
        {
            if (body == null || body.isKinematic) return;
            if (transform.position.y > ValleyShape.WaterLevel + waterBand) return;
            Vector3 up = transform.up;
            // Eje y fuerza del enderezado: Cross(up, arriba) mide sen(inclinacion). Dado vuelta (> 90°) se usa el eje de la quilla y fuerza
            // plena, asi no se queda trabado boca abajo (ahi el producto cruz se anula).
            Vector3 axis = Vector3.Cross(up, Vector3.up);
            if (Vector3.Dot(up, Vector3.up) < 0f)
                axis = axis.sqrMagnitude > 1e-4f ? axis.normalized : transform.forward;
            Vector3 tilting = Vector3.ProjectOnPlane(body.angularVelocity, Vector3.up);
            body.AddTorque(axis * rightingStrength - tilting * rightingDamping, ForceMode.Acceleration);
        }
    }
}
