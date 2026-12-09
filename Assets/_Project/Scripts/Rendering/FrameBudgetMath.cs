using System;

namespace SpellSimulator.Rendering
{
    /// <summary>Qué gasta cada cuota por cuadro de <see cref="FrameBudget"/>.</summary>
    public enum BudgetKind
    {
        /// <summary>Partículas emitidas por <c>Puffs</c> (vapor, polvo, ceniza).</summary>
        Puffs,
        /// <summary>Hojas de <c>LeafBurst</c> (explosión y ráfaga).</summary>
        Leaves,
        /// <summary>Gotas de las copas (<c>FoliageDrips</c>).</summary>
        Drips,
        /// <summary>Salpicaduras y chorros de <c>WaterEffects</c>.</summary>
        Splash,
        /// <summary>Objetos que arman las capas extra de sus llamas (chispas, cuerpo, brillo, humo) en <c>BurnEffect</c>.</summary>
        FlameLayers,
        Count
    }

    /// <summary>Cuánto se gastó de una cuota en el cuadro <see cref="Frame"/>.</summary>
    public struct FrameQuota
    {
        public int Frame;
        public int Used;
    }

    /// <summary>
    /// Presupuestos por cuadro (tanda opt-faseB-cpu): lógica pura, sin Unity. Tres piezas:
    /// <list type="bullet">
    /// <item>cuotas por cuadro (cuántas partículas o capas se pueden crear en un mismo cuadro, por plataforma);</item>
    /// <item>el factor del tope global de partículas vivas (<see cref="ParticleBudget.MaxAlive"/>), con histéresis;</item>
    /// <item>el tope de hechizos activos por plataforma.</item>
    /// </list>
    /// </summary>
    public static class FrameBudgetMath
    {
        // Cuotas por cuadro, ya con la cantidad escalada por ParticleBudget.Scale. PC / visor.
        // Un incendio que se contagia a 20 objetos en el mismo cuadro, o 30 rocas que levantan polvo juntas, se reparte en
        // varios cuadros en vez de pagarlo todo en uno; lo normal (un combo, una salpicadura) entra holgado.
        public const int PuffsPc = 48, PuffsVr = 24;
        public const int LeavesPc = 72, LeavesVr = 36;
        public const int DripsPc = 32, DripsVr = 16;
        public const int SplashPc = 96, SplashVr = 48;
        public const int FlameLayersPc = 2, FlameLayersVr = 1;

        // Tope global de vivas: debajo de RestoreBelow (fracción del tope) el factor se recupera de a RecoverStep por muestra;
        // entre RestoreBelow y el tope queda quieto (histéresis); arriba del tope baja en proporción. Nunca baja de MinFactor.
        public const float MinFactor = 0.2f;
        public const float RestoreBelow = 0.8f;
        public const float RecoverStep = 0.1f;
        /// <summary>Cambio mínimo del factor para volver a escribir los topes de los sistemas (evita tocarlos en cada muestra).</summary>
        public const float ApplyEpsilon = 0.05f;

        // Hechizos activos a la vez: en el visor, como mucho VrMaxActiveSpells (cada uno trae varias pistas transparentes).
        public const int VrMaxActiveSpells = 4;

        /// <summary>Tope de la cuota por cuadro de <paramref name="kind"/> en la plataforma.</summary>
        public static int Limit(BudgetKind kind, bool isVr)
        {
            switch (kind)
            {
                case BudgetKind.Puffs: return isVr ? PuffsVr : PuffsPc;
                case BudgetKind.Leaves: return isVr ? LeavesVr : LeavesPc;
                case BudgetKind.Drips: return isVr ? DripsVr : DripsPc;
                case BudgetKind.Splash: return isVr ? SplashVr : SplashPc;
                case BudgetKind.FlameLayers: return isVr ? FlameLayersVr : FlameLayersPc;
                default: return int.MaxValue;
            }
        }

        /// <summary>
        /// Pide <paramref name="want"/> unidades de la cuota en el cuadro <paramref name="frame"/> y devuelve cuántas se conceden
        /// (0..want). En un cuadro nuevo la cuota arranca vacía.
        /// </summary>
        public static int Take(ref FrameQuota quota, int frame, int want, int limit)
        {
            if (want <= 0) return 0;
            if (quota.Frame != frame)
            {
                quota.Frame = frame;
                quota.Used = 0;
            }
            int granted = Math.Min(want, Math.Max(0, limit - quota.Used));
            quota.Used += granted;
            return granted;
        }

        /// <summary>
        /// Siguiente factor del tope global (0..1) a partir de las partículas vivas medidas, el tope y el factor actual.
        /// Arriba del tope baja en proporción (alive ya viene recortado por el factor viejo, así que converge sin oscilar);
        /// por debajo de <see cref="RestoreBelow"/> del tope se recupera de a poco; en el medio queda igual.
        /// </summary>
        public static float NextAliveFactor(int alive, int maxAlive, float current)
        {
            current = Clamp(current, MinFactor, 1f);
            if (maxAlive <= 0) return 1f;
            if (alive > maxAlive) return Clamp(current * maxAlive / alive, MinFactor, 1f);
            if (alive < maxAlive * RestoreBelow) return Math.Min(1f, current + RecoverStep);
            return current;
        }

        /// <summary>¿Cambió el factor lo suficiente como para reescribir los topes? Volver a 1 siempre se aplica.</summary>
        public static bool ShouldApply(float applied, float next)
        {
            if (next >= 1f) return applied < 1f;
            return Math.Abs(next - applied) >= ApplyEpsilon;
        }

        /// <summary>Tope de partículas de un sistema con el factor: como mínimo 1, nunca más que el original.</summary>
        public static int ScaledMax(int baseMax, float factor)
        {
            if (baseMax <= 1) return baseMax;
            int scaled = (int)Math.Round(baseMax * Clamp(factor, 0f, 1f), MidpointRounding.AwayFromZero);
            return Math.Max(1, Math.Min(baseMax, scaled));
        }

        /// <summary>Hechizos activos a la vez: el valor configurado en PC; en el visor, como mucho <see cref="VrMaxActiveSpells"/>.</summary>
        public static int MaxActiveSpells(int configured, bool isVr)
        {
            int value = Math.Max(1, configured);
            return isVr ? Math.Min(value, VrMaxActiveSpells) : value;
        }

        private static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
    }
}
