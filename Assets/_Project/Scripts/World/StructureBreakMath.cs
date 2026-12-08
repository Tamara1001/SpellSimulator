using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Lógica pura de las estructuras que se rompen de un golpe (destrucción D, fisica-romper1; Tamara 2026-12-08: «pegarle un piedrazo a una casa»):
    /// cuáles (por nombre), qué tan grande es el hueco según el impulso, qué cara no se corta (piso, plataforma) y cómo son sus escombros.
    /// La usa <see cref="StructureBreak"/>.
    /// </summary>
    public static class StructureBreakMath
    {
        /// <summary>Impulso (kg·m/s) desde el que un golpe rompe (el mismo que corta el puente y hunde el suelo).</summary>
        public const float MinImpulse = 600f;
        /// <summary>Masa mínima (kg) de un objeto de piedra suelto para que su golpe cuente.</summary>
        public const float MinThrownMass = 30f;
        /// <summary>Cara «de piso»: con la normal más vertical que esto (techo plano, piso, plataforma, rampa) no se corta.</summary>
        public const float FloorNormalY = 0.7f;
        /// <summary>Distancia (m) a un hueco de un exhibidor (DisplayStock) que el corte nunca toca.</summary>
        public const float StockClearance = 0.45f;
        /// <summary>Distancia extra (m) al jugador: no se rompe lo que tiene al lado o debajo.</summary>
        public const float PlayerClearance = 1.2f;

        public enum Debris { Default, Wood, Stone }

        /// <summary>Raíz del armado de los puestos del bazar (MapRestocker.RootName) y nombre de la malla de cada puesto.</summary>
        public const string BazaarRoot = "Restocker", StallFrame = "Frame";

        /// <summary>
        /// ¿Se rompe de un golpe? Cabañas, peñascos, círculo de piedras, santuario y la malla de los puestos del bazar. Nunca la torre, los
        /// tutoriales, el altar de reciclaje, el Archivo, los campos ni lo demás (aunque lleven <see cref="Breakable"/> para el crush).
        /// </summary>
        public static bool IsTarget(string name, string parentName, string grandName)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string n = name.StartsWith("Struct_") ? name.Substring(7) : name;
            if (n.StartsWith("Cabin_") || n.StartsWith("Crag_") || n == "StoneCircle" || n == "Shrine") return true;
            return name == StallFrame && grandName == BazaarRoot;
        }

        /// <summary>Escombros que suelta cada estructura: tablas (cabañas, puestos), piedras (peñascos, menhires, santuario) o los de siempre.</summary>
        public static Debris DebrisFor(string name, string parentName, string grandName)
        {
            if (string.IsNullOrEmpty(name)) return Debris.Default;
            string n = name.StartsWith("Struct_") ? name.Substring(7) : name;
            if (n.StartsWith("Cabin_") || (name == StallFrame && grandName == BazaarRoot)) return Debris.Wood;
            if (n.StartsWith("Crag_") || n == "StoneCircle" || n == "Shrine") return Debris.Stone;
            return Debris.Default;
        }

        /// <summary>Radio del hueco (m): 0,5 con el golpe mínimo, hasta 1 con uno muy fuerte.</summary>
        public static float RadiusFor(float impulse) => Mathf.Clamp(0.5f + (impulse - MinImpulse) / 4000f, 0.5f, 1f);

        /// <summary>¿La cara golpeada es de piso o techo plano? (no se corta: puede sostener al jugador).</summary>
        public static bool FloorFace(Vector3 normal) => Mathf.Abs(normal.normalized.y) > FloorNormalY;

        /// <summary>¿Un hueco del exhibidor queda dentro de la esfera de corte (con margen)?</summary>
        public static bool TouchesStock(Vector3 center, float radius, Vector3 slot)
        {
            float reach = radius + StockClearance;
            return (slot - center).sqrMagnitude < reach * reach;
        }
    }
}
