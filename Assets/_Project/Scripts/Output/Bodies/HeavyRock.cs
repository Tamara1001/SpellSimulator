using UnityEngine;

namespace SpellSimulator.Output
{
    /// <summary>
    /// Peso de la roca del hechizo de tierra (cueva-tierra18, Tamara: «que se vea pesada»): mientras cae suelta (no agarrada ni
    /// cinematica) suma <see cref="RockMath.ExtraGravity"/> g, asi baja rapido y pega seco; al chocar contra el suelo o algo fijo a mas de
    /// <see cref="RockMath.LandingMinSpeed"/> m/s levanta una bocanada de polvo (Puffs, compartido). Sin allocations por cuadro.
    /// Solo en el anfitrion (las copias de red son cinematicas).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class HeavyRock : MonoBehaviour
    {
        private Rigidbody rb;
        private float nextDust;

        private void Awake() => rb = GetComponent<Rigidbody>();

        private void FixedUpdate()
        {
            if (rb.isKinematic || !rb.useGravity || !RockMath.PullsDown(rb.linearVelocity.y)) return;
            if (Player.PlayerHeld.IsHeld(transform)) return;
            rb.AddForce(Physics.gravity * RockMath.ExtraGravity, ForceMode.Acceleration);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (Time.time < nextDust || collision.collider == null || collision.collider.attachedRigidbody != null || collision.contactCount == 0) return;
            float radius = transform.lossyScale.x;
            int count = RockMath.LandingDustCount(collision.relativeVelocity.magnitude, radius);
            if (count == 0) return;
            nextDust = Time.time + RockMath.DustCooldown;
            ContactPoint contact = collision.GetContact(0);
            Reactions.Puffs.Emit(Reactions.Puffs.Kind.Dust, contact.point + contact.normal * 0.1f, RockMath.DustSize(radius), count);
        }
    }
}
