using UnityEngine;

namespace SpellSimulator.Output
{
    /// <summary>Numeros del hechizo de piedra (logica pura, con test EditMode). Ver PLAN_OCTAVA_TANDA seccion 3.</summary>
    public static class RockMath
    {
        public const float MinRadius = 0.08f, MaxRadius = 2f;
        /// <summary>Radio de la roca = anillo * este factor (prueba manual: las rocas salian muy chicas).</summary>
        public const float RingToRockFactor = 1.4f;
        public const float MinFormSeconds = 0.6f, MaxFormSeconds = 1.6f;
        public const float Density = 1800f, MinMass = 1f, MaxMass = 600f;
        /// <summary>Segundos de vida de una roca antes de empezar a achicarse.</summary>
        public const float LifeSeconds = 120f;
        public const float ShrinkSeconds = 1.5f;
        public const int MaxRocks = 10;
        /// <summary>Maximo de rocas vivas por duenio (anti-agotamiento en multijugador).</summary>
        public const int MaxRocksPerOwner = 4;

        // ---------------------------------------------------------------- peso y polvo (cueva-tierra18)

        /// <summary>Cada roca sale entre 0,82 y 1,22 del radio que pide el anillo (Tamara: «variacion de tamaño»).</summary>
        public const float SizeJitterMin = 0.82f, SizeJitterMax = 1.22f;
        /// <summary>Gravedad extra (x g) mientras la roca suelta cae: baja rapido y pega seco, sin flotar.</summary>
        public const float ExtraGravity = 0.6f;
        /// <summary>Freno de giro: rueda poco y se asienta (antes rodaba como una pelota).</summary>
        public const float AngularDamping = 0.8f;
        /// <summary>
        /// bolos21: freno de giro de la pelota de piedra (tierra + Orbe). En la rampa de los bolos (simulada) voltea los A 23 de 24 veces
        /// y nunca se queda arriba; la roca de siempre, 3 de 24.
        /// </summary>
        public const float BallAngularDamping = 0.2f;
        /// <summary>bolos21: con el signo Orbe en el anillo (largo &gt; 0 en el plan) la piedra sale redonda: una pelota que rueda.</summary>
        public static bool IsBall(float planOrb) => planOrb > 0f;
        /// <summary>Velocidad de choque (m/s) desde la que levanta polvo al pegar contra el suelo o algo fijo.</summary>
        public const float LandingMinSpeed = 1.6f;
        /// <summary>Pausa entre bocanadas de polvo de la misma roca (s).</summary>
        public const float DustCooldown = 0.5f;

        /// <summary>Factor de tamaño para un azar 0..1.</summary>
        public static float SizeJitter(float u01) => Mathf.Lerp(SizeJitterMin, SizeJitterMax, Mathf.Clamp01(u01));

        /// <summary>Tamaño (m) de la bocanada de polvo de una roca de ese radio.</summary>
        public static float DustSize(float rockRadius) => Mathf.Clamp(rockRadius * 1.4f, 0.35f, 1.6f);

        /// <summary>Bocanadas de polvo al chocar: 0 si va lento; mas si va rapido o es grande (2 a 7).</summary>
        public static int LandingDustCount(float speed, float rockRadius) =>
            speed < LandingMinSpeed ? 0 : Mathf.Clamp(Mathf.RoundToInt(1f + speed * 0.4f + rockRadius * 2f), 2, 7);

        /// <summary>La gravedad extra solo rige cayendo (vy &lt; 0): no acorta la subida de una roca lanzada.</summary>
        public static bool PullsDown(float verticalSpeed) => verticalSpeed < 0f;

        /// <summary>
        /// True si, con esos conteos de rocas vivas, hay que achicar la mas vieja. El tope por duenio solo rige con varios
        /// jugadores (<paramref name="limitPerOwner"/>); en solitario solo cuenta el total.
        /// </summary>
        public static bool OverLimit(int aliveTotal, int aliveOfOwner, bool limitPerOwner) =>
            aliveTotal > MaxRocks || (limitPerOwner && aliveOfOwner > MaxRocksPerOwner);

        /// <summary>Radio de la roca: 0.9 x anillo, mas grande con tinta poderosa (raiz cubica: crece el volumen, no el diametro).</summary>
        public static float Radius(float ringRadius, float inkPower)
        {
            float ink = Mathf.Max(inkPower, 0.0001f);
            return Mathf.Clamp(ringRadius * RingToRockFactor * Mathf.Pow(ink, 1f / 3f), MinRadius, MaxRadius);
        }

        // ---------------------------------------------------------------- formas con columna (muro, puente), estacas y lanzamiento

        /// <summary>Segundos que dura un muro, puente o estaca antes de hundirse (salvo que el sello lleve convergencia: queda fijo).</summary>
        public const float SolidLifeSeconds = 60f;
        public const float SolidShrinkSeconds = 2f;
        /// <summary>Tope de piezas solidas vivas (muros, estacas) y, dentro de ellas, de las fijas (convergencia).</summary>
        public const int MaxSolidPieces = 48, MaxPermanentPieces = 24;
        /// <summary>Con un lente de convergencia por encima de este valor (SpellPlan.Focus), la forma queda fija.</summary>
        public const float PermanentFocus = 1.25f;

        public static bool IsPermanent(float planFocus) => planFocus >= PermanentFocus;

        /// <summary>Ancho del muro (m): crece con el anillo y la tinta.</summary>
        public static float WallWidth(float ringRadius, float inkPower) =>
            Mathf.Clamp(ringRadius * 7f * Mathf.Pow(Mathf.Max(inkPower, 0.0001f), 1f / 3f), 1.4f, 6f);

        /// <summary>Alto del muro o largo del puente (m) a partir del largo del chorro de la columna.</summary>
        public static float WallHeight(float coneLength) => Mathf.Clamp(coneLength * 0.45f, 1.2f, 5f);

        public static float BridgeLength(float coneLength) => Mathf.Clamp(coneLength * 0.7f, 2f, 7f);

        /// <summary>Rocas que forman un muro del ancho dado (cada una de ~0,9 m).</summary>
        public static int WallRocks(float width) => Mathf.Clamp(Mathf.RoundToInt(width / 0.9f), 2, 7);

        /// <summary>Estacas del abanico (dispersion) alrededor del sello.</summary>
        public static int SpikeCount(float ringRadius) => Mathf.Clamp(Mathf.RoundToInt(ringRadius * 40f), 6, 14);

        /// <summary>Velocidad (m/s) con la que sale lanzada una roca con el signo de region.</summary>
        public static float LaunchSpeed(float force) => 8f + 14f * Mathf.Clamp01(force);

        /// <summary>Cuanto tarda en formarse: las grandes tardan mas.</summary>
        public static float FormSeconds(float rockRadius)
        {
            float t = Mathf.InverseLerp(MinRadius, MaxRadius, rockRadius);
            return Mathf.Lerp(MinFormSeconds, MaxFormSeconds, t);
        }

        /// <summary>Masa (kg): densidad x volumen de esfera, acotada.</summary>
        public static float Mass(float rockRadius)
        {
            float volume = 4f / 3f * Mathf.PI * rockRadius * rockRadius * rockRadius;
            return Mathf.Clamp(Density * volume, MinMass, MaxMass);
        }
    }
}
