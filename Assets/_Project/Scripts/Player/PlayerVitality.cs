using UnityEngine;
using SpellSimulator.Combat;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Vida del jugador en el modo Libre (paso V, D28): recibe el daño de los hechizos y la quemadura (MagicWorld), se
    /// recupera sola tras un rato sin daño y, al llegar a 0, reaparece en el Nexo con la vida llena. Con el interruptor
    /// «sin daño» (NoDamageSetting, palanca del laboratorio) no recibe daño. En Duelo no hace nada: manda NetDuel.
    /// Revisa el estado cada <see cref="TickSeconds"/> en FixedUpdate (sin allocations).
    /// </summary>
    [RequireComponent(typeof(PlayerSpawn))]
    public class PlayerVitality : MonoBehaviour
    {
        private const float TickSeconds = 0.25f;

        private Health health;
        private PlayerSpawn spawn;
        private float lastDamageTime = -999f;
        private float lastWarningTime = -999f;
        private float tick;

        public Health Health => health;

        /// <summary>Jugador local (lo lee NetPlayer para mandar su vida y sus desmayos). null fuera de escena.</summary>
        public static PlayerVitality Local { get; private set; }

        /// <summary>Veces que se desmayó y reapareció en esta partida (en red, los demás lo ven en la lista y con un aviso).</summary>
        public int Faints { get; private set; }

        private void Awake()
        {
            spawn = GetComponent<PlayerSpawn>();
            health = GetComponent<Health>();
            if (health == null) health = gameObject.AddComponent<Health>();
            health.SetMax(VitalityRules.MaxHealth);
            // Golpes fisicos (caidas fuertes, piedras, escombros): el mapa no le pone ImpactDamage al jugador; se agrega aca con
            // la tabla de daño del mundo (sin regenerar la escena).
            if (!TryGetComponent(out ImpactDamage impact))
            {
                impact = gameObject.AddComponent<ImpactDamage>();
                var world = FindFirstObjectByType<Reactions.MagicWorld>();
                if (world != null) impact.SetTable(world.Damage);
            }
            ApplyProtection();
        }

        private void OnEnable()
        {
            Local = this;
            health.Damaged += OnDamaged;
            health.Died += OnDied;
            NoDamageSetting.Changed += ApplyProtection;
        }

        private void OnDisable()
        {
            if (Local == this) Local = null;
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
            NoDamageSetting.Changed -= ApplyProtection;
        }

        // NetDuel existe en toda partida en red: solo cuenta como duelo mientras hay una pelea y este jugador la pelea (el espectador
        // se desmaya como en Libre). Antes bastaba con estar conectado para no poder morir nunca.
        private static bool InDuel
        {
            get
            {
                Net.NetDuel duel = Net.NetDuel.Active;
                return duel != null && duel.InDuel && !duel.IsSpectator;
            }
        }

        private void FixedUpdate()
        {
            tick += Time.fixedDeltaTime;
            if (tick < TickSeconds) return;
            float dt = tick;
            tick = 0f;
            ApplyProtection();
            if (InDuel || health.IsDead) return;
            health.Heal(VitalityRules.RegenAmount(Time.time - lastDamageTime, dt));
        }

        private void ApplyProtection() => health.Invulnerable = VitalityRules.Protected(NoDamageSetting.On, InDuel);

        private void OnDamaged(Health h, float amount)
        {
            lastDamageTime = Time.time;
            if (InDuel || !VitalityRules.ShouldWarnLow(h.Fraction, Time.time - lastWarningTime)) return;
            lastWarningTime = Time.time;
            Hud.Notify("vitality", "¡Cuidado! Te queda poca vida: alejate del fuego y los hechizos.", 3f);
        }

        private void OnDied(Health h)
        {
            if (InDuel) return;
            // Autoridad: la vida del jugador vive en su propia máquina (ahí le llega todo el daño de Libre), así que el desmayo y la reaparición
            // los decide el dueño. La red solo lo cuenta: NetPlayer manda Faints y la posición nueva (teletransporte).
            Faints++;
            Hud.Notify("vitality", "Te desmayaste: volvés al Nexo.\nEn el laboratorio hay una palanca para jugar sin daño.", 5f);
            // mpbarrido25: suelta lo que tenía en las manos donde se desmayó (antes viajaba con él al nexo; en red el anfitrión lo hacía saltar).
            if (TryGetComponent(out PlayerInteractor hands)) hands.ClearHands();
            spawn.Respawn();
            health.ResetHealth();
            // Si se murio ardiendo, reaparece apagado (si no, el fuego lo vuelve a matar en el nexo).
            if (TryGetComponent(out Reactions.ElementReactive reactive)) reactive.ResetState();
            lastDamageTime = -999f;
        }
    }
}
