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
            body = GetComponent<Rigidbody>();
        }

        private Rigidbody body;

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
            if (isPlayer)
            {
                // Lo que el jugador lleva o arrastra no lo lastima; el resto, con las reglas del jugador (caidas y cosas que vuelan).
                if (other != null && (Player.PlayerHeld.IsHeld(other.transform) || Player.PlayerHeld.IsHeldByMover(other))) return;
                // En red, un cliente no se lastima con los golpes de cuerpos compartidos: esos los decide el anfitrión (NetContact). Caer
                // encima de uno (contacto bajo los pies, cuerpo quieto en su máquina) sí cuenta, como caer al piso.
                if (other != null && SpellSimulator.Net.NetWorld.IsClientSharedBody(other) && !LandedOn(collision, other)) return;
                bool isStatic = other == null || other.isKinematic;
                // Cuanto del choque pone el otro: la velocidad relativa menos la del jugador (correr contra una caja da ~0).
                float otherSpeed = body != null ? Mathf.Max(0f, speed - body.linearVelocity.magnitude) : speed;
                float hurt = DamageModel.PlayerImpactDamage(table.values, speed, isStatic, mass, otherSpeed);
                if (hurt <= 0f) return;
                health.Damage(hurt);
                VrFeedback(speed, mass);
                return;
            }
            health.Damage(DamageModel.ImpactDamage(table.values, speed, mass));
            VrFeedback(speed, mass);
        }

        private bool LandedOn(Collision collision, Rigidbody other)
        {
            if (!other.isKinematic || collision.contactCount == 0) return false;
            return collision.GetContact(0).point.y < transform.position.y - LandingBelow;
        }

        /// <summary>Un contacto más abajo que esto (m) desde el centro del jugador es «lo pisó».</summary>
        private const float LandingBelow = 0.5f;

        /// <summary>
        /// Golpe de un objeto que decidió el anfitrión (<c>Net.NetContact</c>): las mismas reglas del jugador que un choque local contra algo
        /// que vuela, con la velocidad y la masa que vio el anfitrión. Respeta «sin daño» (lo filtra Health).
        /// </summary>
        public void ApplyRemoteHit(float speed, float mass)
        {
            if (table == null || health == null) return;
            float hurt = DamageModel.PlayerImpactDamage(table.values, speed, false, mass, speed);
            if (hurt <= 0f) return;
            health.Damage(hurt);
            VrFeedback(speed, mass);
        }

        /// <summary>Tabla de daño para un ImpactDamage agregado por codigo (el del jugador, PlayerVitality).</summary>
        public void SetTable(DamageTable values) => table = values;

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
