using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Combat
{
    /// <summary>
    /// Vida de algo que puede recibir daño (muñecos de prueba en Libre; jugadores en Duelo). MagicWorld le aplica el
    /// daño de los hechizos y la quemadura; los golpes fisicos los suma ImpactDamage. Muestra numeros flotantes.
    /// </summary>
    public class Health : MonoBehaviour
    {
        public static readonly List<Health> All = new List<Health>();

        [SerializeField] private float maxHealth = 100f;
        [SerializeField, Tooltip("Cada cuanto se muestra el daño acumulado como numero flotante (s).")]
        private float popupInterval = 0.4f;

        public float Max => maxHealth;
        public float Current { get; private set; }
        public bool IsDead => Current <= 0f;
        public float Fraction => maxHealth > 0f ? Current / maxHealth : 0f;

        /// <summary>Si es true, <see cref="Damage"/> no hace nada (interruptor «sin daño» del modo Libre, PlayerVitality).</summary>
        public bool Invulnerable { get; set; }

        /// <summary>
        /// Protecciones temporales que se apilan (ImpactBreakable a quien cae al romperse el vidrio de la terraza). Van aparte de
        /// <see cref="Invulnerable"/>, que PlayerVitality reescribe cada 0,25 s: con el mismo flag la protección se borraba en plena
        /// caída y el jugador perdía vida al aterrizar (KI-216, 100 → 87).
        /// </summary>
        public bool Shielded => shields > 0;
        private int shields;

        /// <summary>Suma una protección temporal (cada AddShield necesita su RemoveShield).</summary>
        public void AddShield() => shields++;
        public void RemoveShield() { if (shields > 0) shields--; }

        /// <summary>(salud, daño) en cada golpe.</summary>
        public event Action<Health, float> Damaged;
        public event Action<Health> Died;
        /// <summary>Cualquier Health de la escena que llega a 0 (audio).</summary>
        public static event Action<Health> AnyDied;
        /// <summary>(salud, daño) de cualquier Health de la escena (audio20).</summary>
        public static event Action<Health, float> AnyDamaged;

        private float pendingPopup;
        private float nextPopup;
        private Collider body;

        private void Awake()
        {
            Current = maxHealth;
            body = GetComponentInChildren<Collider>();
            All.Add(this);
        }

        private void OnDestroy() => All.Remove(this);

        /// <summary>Centro del blanco (para medir la exposicion a un hechizo).</summary>
        public Vector3 Center => body != null ? body.bounds.center : transform.position;

        public void Damage(float amount)
        {
            if (amount <= 0f || IsDead || Invulnerable || shields > 0) return;
            Current = Mathf.Max(0f, Current - amount);
            pendingPopup += amount;
            Damaged?.Invoke(this, amount);
            AnyDamaged?.Invoke(this, amount);
            if (IsDead)
            {
                FlushPopup();
                Died?.Invoke(this);
                AnyDied?.Invoke(this);
            }
        }

        /// <summary>Cambia la vida maxima y llena la barra (coberturas, jugadores creados por codigo).</summary>
        public void SetMax(float max)
        {
            maxHealth = Mathf.Max(1f, max);
            Current = maxHealth;
        }

        /// <summary>Recupera vida sin pasar del maximo (regeneracion del jugador en Libre). No revive: un muerto sigue muerto.</summary>
        public void Heal(float amount)
        {
            if (amount <= 0f || IsDead) return;
            Current = Mathf.Min(maxHealth, Current + amount);
        }

        public void ResetHealth()
        {
            Current = maxHealth;
            pendingPopup = 0f;
        }

        private void Update()
        {
            if (pendingPopup <= 0f || Time.time < nextPopup) return;
            FlushPopup();
        }

        private void FlushPopup()
        {
            if (pendingPopup >= 0.5f) DamageNumbers.Show(Center + Vector3.up * 0.4f, pendingPopup);
            pendingPopup = 0f;
            nextPopup = Time.time + popupInterval;
        }
    }
}
