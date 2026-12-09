using UnityEngine;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Reglas puras del vidrio que se rompe de un golpe (<see cref="ImpactBreakable"/>): que golpe lo rompe y como se reparten las
    /// esquirlas sobre el disco. Sin MonoBehaviour.
    /// </summary>
    public static class GlassBreakMath
    {
        /// <summary>Velocidad (m/s) desde la que un objeto liviano rompe el vidrio: una piedra tirada (~7 m/s) si, soltarla (~4) no.</summary>
        public const float DefaultMinSpeed = 5f;
        /// <summary>Impulso (kg·m/s) que tiene que traer un objeto rapido: 1,5 kg a 5 m/s. Un pedregullo tirado no lo rompe.</summary>
        public const float DefaultLightImpulse = 6f;
        /// <summary>Impulso que rompe aunque venga lento: la roca de tierra (~120 kg) que cae o rueda encima.</summary>
        public const float DefaultHeavyImpulse = 150f;
        /// <summary>Masa de cada esquirla (kg): liviana, para que no lastime ni empuje de mas.</summary>
        public const float ShardMass = 1.5f;
        /// <summary>Esquirlas en PC y en Quest (salen del DebrisPool, tope 128 / 64).</summary>
        public const int ShardsPC = 30;
        public const int ShardsVR = 14;
        /// <summary>Angulo aureo (grados): reparte las esquirlas parejo sobre el disco sin grilla.</summary>
        public const float GoldenAngle = 137.50776f;

        /// <summary>smoke16: velocidad de caida (m/s) por debajo de la cual el que cayo por el vidrio cuenta como apoyado.</summary>
        public const float LandedMaxFallSpeed = 1.5f;
        /// <summary>smoke16: lo minimo (m) que tiene que haber bajado desde donde estaba parado para contar como aterrizado.</summary>
        public const float LandedMinDrop = 0.3f;

        /// <summary>
        /// smoke16: ¿el que estaba encima del vidrio ya aterrizo? En el piso, casi sin velocidad de caida y mas abajo que al romperse. Antes
        /// bastaba con que el control dijera «en el piso» una vez despues de 0,3 s: si eso pasaba en plena caida (apoyado un instante en
        /// algo que tambien caia), la proteccion vencia antes del golpe contra el piso 2 y la caida de 5 m le sacaba vida (100 → 86).
        /// </summary>
        public static bool RiderLanded(bool grounded, float verticalSpeed, float dropped)
            => grounded && verticalSpeed > -LandedMaxFallSpeed && dropped >= LandedMinDrop;

        /// <summary>
        /// ¿Este golpe rompe el vidrio? Lo rompe un objeto rapido con impulso suficiente o uno muy pesado aunque venga lento.
        /// <paramref name="mass"/> es la masa del otro (0 si es estatico: nunca rompe).
        /// </summary>
        public static bool ShouldBreak(float relativeSpeed, float mass, float minSpeed, float lightImpulse, float heavyImpulse)
        {
            if (mass <= 0f || relativeSpeed <= 0f) return false;
            float impulse = relativeSpeed * mass;
            if (impulse >= heavyImpulse) return true;
            return relativeSpeed >= minSpeed && impulse >= lightImpulse;
        }

        /// <summary>
        /// Lugar de la esquirla <paramref name="index"/> de <paramref name="count"/> sobre un disco de radio <paramref name="radius"/>
        /// (plano XZ local, centro 0), su lado y su giro. Espiral aurea (densidad pareja) con un poco de variacion fija por indice.
        /// </summary>
        public static void Shard(int index, int count, float radius, out Vector2 localXZ, out float side, out float yawDeg)
        {
            count = Mathf.Max(1, count);
            float r = radius * Mathf.Sqrt((index + 0.5f) / count);
            float a = index * GoldenAngle * Mathf.Deg2Rad;
            localXZ = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            float cell = Mathf.Sqrt(Mathf.PI * radius * radius / count);
            side = cell * Mathf.Lerp(0.7f, 1.0f, Hash01(index));
            yawDeg = Hash01(index + 101) * 360f;
        }

        /// <summary>Velocidad de salida de una esquirla: hacia afuera del golpe y un poco hacia abajo, mas fuerte cerca.</summary>
        public static Vector3 ShardVelocity(Vector3 shard, Vector3 hit, float reach, float strength)
        {
            Vector3 d = shard - hit;
            d.y = 0f;
            float dist = d.magnitude;
            float falloff = 1f - Mathf.Clamp01(dist / Mathf.Max(reach, 0.01f));
            Vector3 outward = dist > 1e-4f ? d / dist : Vector3.zero;
            return (outward * 2.2f + Vector3.down * 1.5f) * (falloff * Mathf.Clamp01(strength));
        }

        /// <summary>Numero fijo en [0, 1) a partir de un entero (sin Random: el mismo patron cada vez).</summary>
        public static float Hash01(int i)
        {
            float x = Mathf.Sin(i * 12.9898f + 78.233f) * 43758.5453f;
            return x - Mathf.Floor(x);
        }
    }
}
