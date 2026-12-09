using System;
using System.Collections.Generic;
using SpellSimulator.Player;
using UnityEngine;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// Presupuestos por cuadro en juego (tanda opt-faseB-cpu); la cuenta está en <see cref="FrameBudgetMath"/>.
    /// <list type="bullet">
    /// <item><see cref="Take"/>: cuotas por cuadro de partículas emitidas y de capas de llamas.</item>
    /// <item><see cref="Track"/>: los sistemas de hechizos y reacciones se anotan; cada <see cref="SampleSeconds"/> se suman sus
    /// partículas vivas y, si pasan de <see cref="ParticleBudget.MaxAlive"/>, se achica el tope de cada uno (las vivas no se matan:
    /// dejan de nacer hasta bajar; un Emit que no entra se recorta solo). Cuando bajan, el tope vuelve de a poco al original.</item>
    /// </list>
    /// Fuera de Play no limita nada (herramientas del Editor y tests).
    /// </summary>
    public static class FrameBudget
    {
        public const float SampleSeconds = 0.25f;
        private const int TrackCapacity = 256;

        private struct Entry
        {
            public ParticleSystem System;
            public int BaseMax;
            public int Applied;
        }

        private static readonly FrameQuota[] quotas = new FrameQuota[(int)BudgetKind.Count];
        private static readonly List<Entry> tracked = new List<Entry>(TrackCapacity);
        private static float factor = 1f;
        private static float nextSample;
        private static GameObject runner;

        /// <summary>Factor del tope global de vivas (1 = sin recorte; baja hasta <see cref="FrameBudgetMath.MinFactor"/>).</summary>
        public static float AliveFactor => factor;
        /// <summary>Partículas vivas de los sistemas anotados en la última muestra (para medir y para el harness).</summary>
        public static int LastAlive { get; private set; }
        public static int TrackedCount => tracked.Count;
        /// <summary>Unidades negadas por las cuotas por cuadro desde el arranque (para medir).</summary>
        public static int Denied { get; private set; }

        /// <summary>Se dispara una vez por cuadro, antes de que el resto use las cuotas: ahí se terminan los trabajos diferidos.</summary>
        public static event Action FrameStarted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Array.Clear(quotas, 0, quotas.Length);
            tracked.Clear();
            factor = 1f;
            nextSample = 0f;
            runner = null;
            LastAlive = 0;
            Denied = 0;
            FrameStarted = null;
        }

        /// <summary>Crea el objeto que muestrea y dispara <see cref="FrameStarted"/>. Idempotente; fuera de Play no hace nada.</summary>
        public static void Ensure()
        {
            if (runner != null || !Application.isPlaying) return;
            runner = new GameObject("FrameBudget");
            UnityEngine.Object.DontDestroyOnLoad(runner);
            runner.AddComponent<FrameBudgetRunner>();
        }

        /// <summary>Pide <paramref name="want"/> unidades de la cuota de este cuadro; devuelve cuántas se conceden.</summary>
        public static int Take(BudgetKind kind, int want)
        {
            if (!Application.isPlaying || want <= 0) return want;
            int granted = FrameBudgetMath.Take(ref quotas[(int)kind], Time.frameCount, want, FrameBudgetMath.Limit(kind, PlatformDetector.IsVR));
            Denied += want - granted;
            return granted;
        }

        /// <summary>¿Queda al menos una unidad de la cuota en este cuadro? La consume si queda.</summary>
        public static bool TryTake(BudgetKind kind) => Take(kind, 1) > 0;

        /// <summary>Anota un sistema para el tope global de vivas. Se olvida solo cuando se destruye.</summary>
        public static void Track(ParticleSystem system)
        {
            if (system == null || !Application.isPlaying) return;
            Ensure();
            // Applied = -1: el tope original se lee en la próxima muestra, cuando quien lo creó ya terminó de configurarlo.
            tracked.Add(new Entry { System = system, BaseMax = -1, Applied = -1 });
        }

        /// <summary>Anota el sistema (ver <see cref="Track"/>) y lo devuelve, para encadenar.</summary>
        public static ParticleSystem Tracked(ParticleSystem system)
        {
            Track(system);
            return system;
        }

        /// <summary>Lo llama el runner cada cuadro.</summary>
        internal static void Tick(float now)
        {
            FrameStarted?.Invoke();
            if (now < nextSample) return;
            nextSample = now + SampleSeconds;
            Sample();
        }

        private static void Sample()
        {
            int alive = 0;
            for (int i = tracked.Count - 1; i >= 0; i--)
            {
                var e = tracked[i];
                if (e.System == null)
                {
                    // Swap-remove sin alocar.
                    tracked[i] = tracked[tracked.Count - 1];
                    tracked.RemoveAt(tracked.Count - 1);
                    continue;
                }
                alive += e.System.particleCount;
            }
            LastAlive = alive;

            float next = FrameBudgetMath.NextAliveFactor(alive, ParticleBudget.MaxAlive, factor);
            if (FrameBudgetMath.ShouldApply(factor, next)) factor = next;

            for (int i = 0; i < tracked.Count; i++)
            {
                var e = tracked[i];
                var main = e.System.main;
                int current = main.maxParticles;
                // Si el dueño cambió el tope (o es nuevo), ese pasa a ser el original.
                if (current != e.Applied) e.BaseMax = current;
                int target = FrameBudgetMath.ScaledMax(e.BaseMax, factor);
                if (target != current) main.maxParticles = target;
                e.Applied = target;
                tracked[i] = e;
            }
        }
    }
}
