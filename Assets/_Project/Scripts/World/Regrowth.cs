using System;
using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Regeneracion con el tiempo (FISICAS_PLAN D4): lo destruido del mundo (por ahora, los huecos de <see cref="Breakable"/>) vuelve
    /// solo despues de <see cref="DefaultDelay"/> segundos sin cortes nuevos, si el jugador no esta encima. Se puede apagar
    /// (<see cref="On"/>, guardado en PlayerPrefs); el boton de reinicio restaura todo igual.
    /// </summary>
    public static class Regrowth
    {
        public const string OnKey = "libre.regrowth.on";
        /// <summary>Segundos desde el ultimo corte hasta que la estructura se rehace.</summary>
        public const float DefaultDelay = 120f;
        /// <summary>Distancia minima (m) entre el jugador y la zona cortada para rehacerla (no aparecer una pared encima suyo).</summary>
        public const float PlayerClearance = 1.5f;
        /// <summary>Cada cuanto se revisa (s): no hace falta mirar en todos los frames.</summary>
        public const float CheckInterval = 1f;
        /// <summary>Bocanadas de polvo al rehacerse una pared.</summary>
        public const int RegrowPuffs = 8;

        public static event Action Changed;

        public static bool On => PlayerPrefs.GetInt(OnKey, 1) == 1;

        /// <summary>
        /// optim27a: ¿se rehace algo ahora? La preferencia (<see cref="On"/>) y la regla de sala «Mundo vivo» (en Calmo nada vuelve solo;
        /// <see cref="Reactions.LivingWorldMath.Regrows"/>). Lo usan las paredes, el suelo blando y las zonas de bloques.
        /// </summary>
        public static bool Active => Reactions.LivingWorldMath.Regrows(On, Core.RoomRules.LivingWorld);

        public static void Set(bool on)
        {
            PlayerPrefs.SetInt(OnKey, on ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static void Toggle() => Set(!On);

        /// <summary>Regla pura: ¿se rehace ya? <paramref name="cutZone"/> es la caja que cubre los cortes.</summary>
        public static bool ShouldRegrow(bool enabled, float now, float lastCut, float delay, Bounds cutZone, Vector3 player)
        {
            if (!enabled || now - lastCut < delay) return false;
            return cutZone.SqrDistance(player) > PlayerClearance * PlayerClearance;
        }

        private static Runner runner;

        /// <summary>Asegura que haya quien revise la regeneracion (lo llama el primer corte).</summary>
        public static void Ensure()
        {
            if (runner != null) return;
            runner = new GameObject("Regrowth").AddComponent<Runner>();
        }

        private sealed class Runner : MonoBehaviour
        {
            private float wait;

            private void Update()
            {
                wait -= Time.deltaTime;
                if (wait > 0f) return;
                wait = CheckInterval;
                bool enabled = Active;
                if (!enabled) return;
                Camera cam = Camera.main;
                if (cam == null) return;
                Vector3 player = cam.transform.position;
                float now = Time.time;
                var all = Breakable.All;
                for (int i = 0; i < all.Count; i++)
                {
                    Breakable b = all[i];
                    if (b == null || !b.IsBroken) continue;
                    if (!ShouldRegrow(enabled, now, b.LastCutTime, DefaultDelay, b.CutZone, player)) continue;
                    Bounds zone = b.CutZone;
                    b.Restore();
                    // KI-158: la pared vuelve con una nube de polvo (no aparece de la nada) y sus cortes salen del registro que se
                    // manda a quien entra tarde a la sala (si no, veria un hueco que ya se cerro).
                    Reactions.Puffs.Emit(Reactions.Puffs.Kind.Dust, zone.center, Mathf.Clamp(zone.extents.magnitude, 0.6f, 2.5f), RegrowPuffs);
                    MeshBreaker.ForgetCuts(zone);
                }
            }

            private void OnDestroy()
            {
                if (runner == this) runner = null;
            }
        }
    }
}
