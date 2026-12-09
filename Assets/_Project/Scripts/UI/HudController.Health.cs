using UnityEngine;
using UnityEngine.UIElements;
using SpellSimulator.Player;

namespace SpellSimulator.UI
{
    /// <summary>
    /// Barra de vida del jugador (arriba al centro): aparece al recibir daño, muestra en claro lo que sacó el último golpe,
    /// destella con cada golpe, se pone roja con poca vida y se apaga sola unos segundos después del último golpe, falte vida o
    /// no (<see cref="VitalityRules.BarHold"/>; KI-173: en VR flotaba fija). Reglas puras en <see cref="VitalityRules"/>. Por frame solo compara la vida cuantizada al 0,1 % (sin GC).
    /// </summary>
    public partial class HudController
    {
        private const float HitFlashSeconds = 0.18f;
        private const float VitalityRetry = 1f;

        private PlayerVitality vitality;
        private VisualElement healthBar, healthFill, healthChip;
        private Label healthLabel;
        private float vitalityRetryTimer;
        private float healthShownFraction = -1f, healthChipFraction = 1f;
        private float lastHealthDamageAt = -999f, lastHealthLogAt = -999f;
        private int lastHealthQ = -1, lastChipQ = -1, lastHealthNumber = -1;
        private bool healthVisible, healthLow, healthHit;
        private float healthHitUntil;

        // Desmayo (PC): al morir la pantalla se oscurece con un cartel y se aclara ya en el nexo. En VR no: la HUD no cubre la vista.
        private const float FaintHold = 0.5f, FaintFade = 1.4f;
        private VisualElement faint;
        private Combat.Health faintSource;
        private float faintStart = -999f;
        private bool faintShown;

        /// <summary>¿Se está mostrando el desmayo? (para el test de humo).</summary>
        public bool FaintShown => faintShown;

        private static readonly string[] HealthNumbers = BuildHealthNumbers();

        private static string[] BuildHealthNumbers()
        {
            var n = new string[101];
            for (int i = 0; i <= 100; i++) n[i] = i.ToString();
            return n;
        }

        /// <summary>¿La barra de vida está a la vista? (para el test de humo).</summary>
        public bool HealthBarVisible => healthVisible;

        private void OnPlayerDied(Combat.Health h)
        {
            // ui25-vr C7: también en VR (antes solo un aviso): ahí el velo va pegado a la cámara (VrFaintVeil).
            faintStart = Time.unscaledTime;
        }

        /// <summary>Opacidad del desmayo: lleno <see cref="FaintHold"/> s y después se aclara. Solo escribe mientras dura.</summary>
        private void UpdateFaint()
        {
            float t = Time.unscaledTime - faintStart;
            bool on = FaintFadeMath.Active(t, FaintHold, FaintFade);
            if (!on && !faintShown) return;
            faintShown = on;
            if (PlatformDetector.IsVR)
            {
                // El HUD de VR es un panel flotante: su velo no tapa la vista. Va el de la cámara; el del panel queda apagado.
                faint.style.opacity = 0f;
                VrFaintVeil.SetAlpha(FaintFadeMath.Alpha(t, FaintHold, FaintFade, FaintFadeMath.VrMaxAlpha));
                return;
            }
            faint.style.opacity = FaintFadeMath.Alpha(t, FaintHold, FaintFade);
        }

        private void OnDestroy()
        {
            if (faintSource != null) faintSource.Died -= OnPlayerDied;
        }

        /// <summary>Crea la barra dentro de la HUD. Se llama desde <see cref="Bind"/> (UIDocument rehace el árbol en cada OnEnable).</summary>
        private void BindHealth(VisualElement hudRoot)
        {
            healthBar = NewBox(hudRoot, "health");
            NewBox(healthBar, "health-heart");
            VisualElement track = NewBox(healthBar, "health-track");
            healthChip = NewBox(track, "health-chip");
            healthFill = NewBox(track, "health-fill");
            healthLabel = NewLabel(healthBar, "100", "health-pct");
            faint = NewBox(hudRoot, "faint");
            NewLabel(faint, "Te desmayaste…", "faint-title");
            NewLabel(faint, "Volvés al Nexo", "faint-sub");
            faint.style.opacity = 0f;
            faintShown = false;
            healthShownFraction = -1f;
            lastHealthQ = lastChipQ = lastHealthNumber = -1;
            healthVisible = healthLow = healthHit = false;
            lastHealthDamageAt = -999f;
        }

        private void UpdateHealth()
        {
            if (healthBar == null) return;
            if (vitality == null || vitality.Health == null)
            {
                vitalityRetryTimer -= Time.unscaledDeltaTime;
                if (vitalityRetryTimer > 0f) return;
                vitalityRetryTimer = VitalityRetry;
                vitality = FindFirstObjectByType<PlayerVitality>();
                if (vitality == null || vitality.Health == null) return;
            }
            if (faintSource != vitality.Health)
            {
                if (faintSource != null) faintSource.Died -= OnPlayerDied;
                faintSource = vitality.Health;
                faintSource.Died += OnPlayerDied;
            }
            UpdateFaint();

            float now = Time.unscaledTime;
            float fraction = Mathf.Clamp01(vitality.Health.Fraction);
            if (healthShownFraction >= 0f && fraction < healthShownFraction - 0.0005f)
            {
                lastHealthDamageAt = now;
                healthHitUntil = now + HitFlashSeconds;
                // Rastro para la prueba en el visor (KI-173): si la barra no se va es que algo sigue lastimando. Uno cada 2 s.
                if (now - lastHealthLogAt > 2f)
                {
                    lastHealthLogAt = now;
                    Debug.Log($"[Hud] Vida del jugador {healthShownFraction * 100f:0} -> {fraction * 100f:0} %");
                }
            }
            // Al reaparecer la vida vuelve llena de golpe: la franja no debe quedar colgando.
            if (healthShownFraction >= 0f && fraction > healthShownFraction + 0.5f) healthChipFraction = fraction;
            healthShownFraction = fraction;

            healthChipFraction = VitalityRules.Chip(healthChipFraction, fraction, now - lastHealthDamageAt, Time.unscaledDeltaTime);
            bool visible = VitalityRules.BarVisible(now - lastHealthDamageAt);
            if (visible != healthVisible)
            {
                healthVisible = visible;
                healthBar.EnableInClassList("health--on", visible);
            }

            bool hit = now < healthHitUntil;
            if (hit != healthHit)
            {
                healthHit = hit;
                healthBar.EnableInClassList("health--hit", hit);
            }

            bool low = fraction < VitalityRules.LowFraction;
            if (low != healthLow)
            {
                healthLow = low;
                healthBar.EnableInClassList("health--low", low);
            }

            int q = Mathf.RoundToInt(fraction * 1000f);
            if (q != lastHealthQ)
            {
                lastHealthQ = q;
                healthFill.style.width = Length.Percent(q * 0.1f);
            }
            int cq = Mathf.RoundToInt(healthChipFraction * 1000f);
            if (cq != lastChipQ)
            {
                lastChipQ = cq;
                healthChip.style.width = Length.Percent(cq * 0.1f);
            }
            int number = Mathf.Clamp(Mathf.CeilToInt(vitality.Health.Current), 0, 100);
            if (number != lastHealthNumber)
            {
                lastHealthNumber = number;
                healthLabel.text = HealthNumbers[number];
            }
        }
    }
}
