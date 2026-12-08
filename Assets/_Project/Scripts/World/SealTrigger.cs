using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Core;

namespace SpellSimulator.World
{
    /// <summary>
    /// Disparador de un sello inscripto en un objeto (GAME_DESIGN, sellos en objetos). Con este componente el anillo
    /// cerrado deja el sello ARMADO en vez de lanzarlo; el disparador lo activa:
    /// - Impact: un golpe fuerte (piedra arrojada);
    /// - Pressure: algo pesado apoyado encima (placa de presion).
    /// Va en el mismo objeto que el DrawingCanvas (o un padre suyo).
    /// </summary>
    public class SealTrigger : MonoBehaviour, Interfaces.ISealTrigger
    {
        public enum Mode { Impact, Pressure }

        [SerializeField] private Mode mode = Mode.Impact;
        [SerializeField] private SpellCaster caster;
        [SerializeField, Tooltip("Impact: velocidad relativa minima del golpe (m/s).")]
        private float impactSpeed = 3f;
        [SerializeField, Tooltip("Pressure: masa minima apoyada encima (kg).")]
        private float pressureMass = 1.5f;
        [SerializeField, Tooltip("Pressure: segundos que debe sostenerse el peso.")]
        private float pressureSeconds = 0.25f;
        [SerializeField, Tooltip("Pressure: la normal del contacto debe apuntar hacia arriba al menos asi (dot con up).")]
        private float minUpDot = 0.6f;

        [Header("Sello permanente (piedra de rayar)")]
        [SerializeField, Tooltip("Usos totales antes de gastarse. 1 = un solo lanzamiento (hay que volver a dibujar).")]
        private int maxUses = 1;
        [SerializeField, Tooltip("Segundos de enfriamiento antes de volver a armarse.")]
        private float cooldownSeconds = 3f;

        private DrawingCanvas canvas;
        private Rune rune;
        private int uses;
        private float lastFireTime = -100f;
        private float rearmAt = -1f;
        private float held;
        private float lastLoad;
        private float nextHitLog;

        /// <summary>
        /// Diagnostico a mano de cada golpe y de cada disparo fallido. Apagado por defecto: con una runa rebotando llego a ~8500 lineas por
        /// minuto (Editor.log de 866 MB, tanda 3 de PC2). Prenderlo desde la consola o un RunCommand mientras se prueba.
        /// </summary>
        public static bool LogHits;
        /// <summary>Con <see cref="LogHits"/> prendido, como mucho un registro de golpe por runa cada tantos segundos.</summary>
        public const float HitLogPeriod = 0.5f;

        public Mode TriggerMode => mode;
        public int UsesLeft => Mathf.Max(0, EffectiveMaxUses - uses);

        // Con runa, el limite de por vida lo marca su desgaste; los usos por dibujo se reinician al borrar.
        private int EffectiveMaxUses => rune != null ? rune.Durability : maxUses;
        private float EffectiveCooldown => rune != null ? rune.CooldownSeconds : cooldownSeconds;

        public DrawingCanvas Canvas => canvas;
        public SpellCaster Caster => caster;
        public float ImpactSpeed => impactSpeed;
        public Rune Rune => rune;

        /// <summary>Armado y listo para disparar: anillo cerrado, dibujo presente y runa (si la hay) no agotada.</summary>
        public bool IsArmed => canvas != null && caster != null && !canvas.Session.IsEmpty
            && caster.GetPhase(canvas) == SealPhase.Armed && (rune == null || !rune.IsExhausted);

        /// <summary>Se disparo hace menos de <paramref name="seconds"/> segundos.</summary>
        public bool FiredRecently(float seconds) => GameClock.Time - lastFireTime < seconds;

        public void SetPermanent(int uses, float cooldown)
        {
            maxUses = Mathf.Max(1, uses);
            cooldownSeconds = cooldown;
        }

        private void Fire()
        {
            if (rune != null && rune.IsExhausted) { rune.NotifyExhausted(); return; }
            bool launched = caster.Trigger(canvas);
            // Un disparo que no lanza (sello sin armar) se repite con cada golpe: solo con el diagnostico prendido.
            if (launched || LogHits) Debug.Log($"[SealTrigger] {name} dispara: {(launched ? "hechizo lanzado" : "no se lanzo (fase " + caster.GetPhase(canvas) + ")")}", this);
            if (!launched) return;
            RegisterFired();
        }

        /// <summary>
        /// Cuenta un lanzamiento (uso del dibujo + desgaste de por vida de la runa) y programa el rearme. Lo llama Fire
        /// y tambien RuneJoin cuando la runa se lanza fusionada (el hechizo ya se emitio por otra via).
        /// </summary>
        public void RegisterFired()
        {
            uses++;
            lastFireTime = GameClock.Time;
            if (rune != null) rune.RegisterUse();
            bool exhausted = rune != null && rune.IsExhausted;
            if (!exhausted && uses < EffectiveMaxUses) rearmAt = GameClock.Time + EffectiveCooldown;
        }

        public void Configure(Mode newMode, SpellCaster spellCaster, float threshold)
        {
            mode = newMode;
            caster = spellCaster;
            if (mode == Mode.Impact) impactSpeed = threshold; else pressureMass = threshold;
        }

        private void Awake()
        {
            canvas = GetComponentInChildren<DrawingCanvas>();
            rune = GetComponent<Rune>();
        }

        /// <summary>Un sello nuevo (el lienzo se borro) empieza con todos sus usos.</summary>
        private void OnEnable() => SealBreaker.SealBroken += OnBroken;
        private void OnDisable() => SealBreaker.SealBroken -= OnBroken;
        private void OnBroken(DrawingCanvas broken)
        {
            if (broken == canvas) { uses = 0; rearmAt = -1f; }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (mode != Mode.Impact || canvas == null || caster == null) return;
            float speed = collision.relativeVelocity.magnitude;
            // Diagnostico (prueba a mano): cada golpe relevante con lo que lo decidio.
            if (LogHits && speed >= 1f && GameClock.Time >= nextHitLog)
            {
                nextHitLog = GameClock.Time + HitLogPeriod;
                Debug.Log($"[SealTrigger] {name} golpea {collision.collider.name} a {speed:F1} m/s (umbral {impactSpeed:F1}), fase={caster.GetPhase(canvas)}, usos {uses}/{maxUses}", this);
            }
            if (speed < impactSpeed) return;
            if (rune != null && rune.IsExhausted) { rune.NotifyExhausted(); return; }
            // Sin sello armado no hay nada que disparar (antes cada rebote llamaba a Trigger y lo registraba).
            if (caster.GetPhase(canvas) != SealPhase.Armed) return;
            Fire();
        }

        private void OnCollisionStay(Collision collision)
        {
            if (mode != Mode.Pressure || canvas == null || caster == null) return;
            if (caster.GetPhase(canvas) != SealPhase.Armed) return;
            var body = collision.rigidbody;
            if (body == null || body.mass < pressureMass) return;
            // La carga cuenta solo si esta apoyada encima (el contacto empuja la placa hacia abajo).
            if (collision.contactCount == 0) return;
            if (Vector3.Dot(collision.GetContact(0).normal, Vector3.up) < minUpDot && Vector3.Dot(collision.GetContact(0).normal, Vector3.down) < minUpDot) return;
            lastLoad = GameClock.Time;
        }

        private void Update()
        {
            if (rearmAt < 0f || !CooldownMath.IsReady(GameClock.Time, rearmAt) || caster == null) return;
            rearmAt = -1f;
            if (rune != null && rune.IsExhausted) return;
            caster.Rearm(canvas);
        }

        private void FixedUpdate()
        {
            if (mode != Mode.Pressure || canvas == null || caster == null) return;
            bool loaded = GameClock.Time - lastLoad < GameClock.FixedDeltaTime * 2.5f;
            held = loaded ? held + GameClock.FixedDeltaTime : 0f;
            if (held >= pressureSeconds)
            {
                held = 0f;
                Fire();
            }
        }
    }
}
