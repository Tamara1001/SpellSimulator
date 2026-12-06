using UnityEngine;

namespace SpellSimulator.Combat
{
    /// <summary>Convierte golpes fisicos fuertes (rocas, fragmentos, cajas lanzadas) en daño sobre la Health del objeto.</summary>
    [RequireComponent(typeof(Health))]
    public class ImpactDamage : MonoBehaviour
    {
        [SerializeField] private DamageTable table;

        private Health health;

        private bool isPlayer;

        private void Awake()
        {
            health = GetComponent<Health>();
            isPlayer = GetComponent<Player.PlayerMovement>() != null;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (SpellSimulator.Net.NetDuel.Active != null && SpellSimulator.Net.NetDuel.Active.IsDuelHealth(health))
            {
                if (SpellSimulator.Net.NetDuel.Active.IsServer)
                {
                    var duelOther = collision.rigidbody;
                    float duelMass = duelOther != null ? duelOther.mass : 20f;
                    health.Damage(DamageModel.DuelImpactDamage(collision.relativeVelocity.magnitude, duelMass));
                }
                return;
            }
            if (table == null) return;
            var other = collision.rigidbody;
            // Golpes contra lo estatico (piso, paredes) cuentan con masa alta: caer fuerte tambien duele.
            float mass = other != null ? other.mass : 20f;
            float speed = collision.relativeVelocity.magnitude;
            health.Damage(DamageModel.ImpactDamage(table.values, speed, mass));
            VrFeedback(speed, mass);
        }

        /// <summary>
        /// F1: en VR un golpe fuerte (escombro, roca) se siente en los controles. Nunca se mueve la camara (D7). El umbral de
        /// velocidad x masa es el mismo del daño: golpes flojos no vibran.
        /// </summary>
        private void VrFeedback(float speed, float mass)
        {
            if (!Player.PlatformDetector.IsVR || !isPlayer) return;
            float energy = Reactions.ElementPhysicsMath.ImpactEnergy(speed, mass);
            if (energy <= 0f) return;
            Reactions.ElementPhysicsMath.ImpactHaptic(energy, out float amplitude, out float seconds);
            Player.Haptics.Pulse(Interfaces.HandType.Left, amplitude, seconds);
            Player.Haptics.Pulse(Interfaces.HandType.Right, amplitude, seconds);
        }
    }
}
