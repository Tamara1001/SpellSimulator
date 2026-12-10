namespace SpellSimulator.World
{
    /// <summary>
    /// Reglas de <see cref="FarFreeze"/> (optim27a, F1), sin Unity para poder probarlas: cuándo un cuerpo dinámico lejano y dormido pasa a
    /// cinemático y cuándo vuelve. Hay histéresis (se congela a más de <see cref="FreezeDistance"/> y se descongela a menos de
    /// <see cref="ThawDistance"/>) para que un jugador parado justo en el borde no lo haga ir y volver.
    /// </summary>
    public static class FarFreezeMath
    {
        /// <summary>Más lejos que esto de todo jugador (y dormido) se congela.</summary>
        public const float FreezeDistance = 40f;
        /// <summary>Más cerca que esto de algún jugador se descongela.</summary>
        public const float ThawDistance = 35f;
        /// <summary>Margen alrededor del alcance de un hechizo vivo: ahí no se congela nada y lo congelado se suelta.</summary>
        public const float SpellMargin = 4f;
        /// <summary>Calor a partir del cual un objeto cuenta como «reaccionando» (se está por prender).</summary>
        public const float ReactiveHeat = 0.01f;

        /// <summary>Lo que hace que un cuerpo no se pueda congelar, o que se suelte si ya estaba congelado.</summary>
        public struct Body
        {
            /// <summary>Distancia² al jugador más cercano; negativo = no hay a quién medir (no se congela nada).</summary>
            public float NearestSqr;
            public bool Sleeping;
            /// <summary>Ya era cinemático por otra razón (agarrado por red, fijado, herramienta…): no es nuestro.</summary>
            public bool KinematicByOthers;
            public bool Held;
            /// <summary>Arde, se calienta o está roto: lo reactivo puede necesitar caer o partirse.</summary>
            public bool Reacting;
            /// <summary>Dentro del alcance de un hechizo vivo.</summary>
            public bool InSpell;
            /// <summary>Lo maneja otra máquina o lo sostiene alguien por red (NetBody fuera de «simulado»).</summary>
            public bool NetDriven;
            /// <summary>Lienzos, atriles y otros que nunca se congelan.</summary>
            public bool Excluded;
        }

        /// <summary>Un cuerpo dinámico que hoy no está congelado, ¿se congela?</summary>
        public static bool ShouldFreeze(in Body b)
        {
            if (b.NearestSqr < 0f || !b.Sleeping) return false;
            if (b.KinematicByOthers || b.Held || b.Reacting || b.InSpell || b.NetDriven || b.Excluded) return false;
            return b.NearestSqr > FreezeDistance * FreezeDistance;
        }

        /// <summary>Un cuerpo congelado, ¿se suelta? (cualquier motivo para no congelarlo, salvo estar dormido, que ya no se sabe).</summary>
        public static bool ShouldThaw(in Body b)
        {
            if (b.NearestSqr < 0f) return true;
            if (b.Held || b.Reacting || b.InSpell || b.NetDriven || b.Excluded) return true;
            return b.NearestSqr < ThawDistance * ThawDistance;
        }

        /// <summary>¿El punto está en el alcance de un hechizo con ese origen y radio (más el margen)?</summary>
        public static bool InReach(float dx, float dy, float dz, float reach)
        {
            float r = reach + SpellMargin;
            return dx * dx + dy * dy + dz * dz <= r * r;
        }
    }
}
