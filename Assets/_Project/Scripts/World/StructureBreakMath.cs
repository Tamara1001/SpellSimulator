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

        public enum Debris { Default, Wood, Stone, Ashlar, Tile }

        /// <summary>Torre nivel 1 (fisica-romper2): la cascara exterior y el techo se rompen; el resto de la torre nunca.</summary>
        public const string TowerRoot = "Tower", TowerShell = "TowerShell", TowerRoof = "TowerRoof";
        /// <summary>Radio interior del muro de la torre (= TowerBuilder.InnerRadius; lo verifica un test): golpes desde adentro no cuentan.</summary>
        public const float TowerInnerRadius = 5.8f;

        /// <summary>
        /// Piezas de la torre que nada rompe (fisica-romper2): muro de adentro, pisos, rampas y terraza. Vale tambien para mapas generados
        /// antes de la tanda, donde todavia llevan <see cref="Breakable"/>.
        /// </summary>
        public static bool TowerProtected(string name) =>
            !string.IsNullOrEmpty(name) && (name == "TowerWall" || name == "TowerTop" || name.StartsWith("TowerFloor_") || name.StartsWith("TowerRamp_"));

        /// <summary>¿El golpe pega en la torre desde afuera? (lejos del eje mas que el radio interior y con la normal hacia afuera).</summary>
        public static bool OutsideTowerHit(Vector3 towerCenter, Vector3 point, Vector3 normal)
        {
            var d = new Vector2(point.x - towerCenter.x, point.z - towerCenter.z);
            var n = new Vector2(normal.x, normal.z);
            if (d.sqrMagnitude < (TowerInnerRadius + 0.15f) * (TowerInnerRadius + 0.15f) || n.sqrMagnitude < 0.25f) return false;
            return Vector2.Dot(d.normalized, n.normalized) > 0.5f;
        }

        /// <summary>Raíz del armado de los puestos del bazar (MapRestocker.RootName) y nombre de la malla de cada puesto.</summary>
        public const string BazaarRoot = "Restocker", StallFrame = "Frame";

        /// <summary>
        /// ¿Se rompe de un golpe? Cabañas, peñascos, círculo de piedras, santuario, la malla de los puestos del bazar y (fisica-romper2) la
        /// cascara y el techo de la torre. Nunca el resto de la torre, los
        /// tutoriales, el altar de reciclaje, el Archivo, los campos ni lo demás (aunque lleven <see cref="Breakable"/> para el crush).
        /// </summary>
        public static bool IsTarget(string name, string parentName, string grandName)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string n = name.StartsWith("Struct_") ? name.Substring(7) : name;
            if (n.StartsWith("Cabin_") || n.StartsWith("Crag_") || n == "StoneCircle" || n == "Shrine") return true;
            if ((name == TowerShell || name == TowerRoof) && parentName == TowerRoot) return true;
            return name == StallFrame && grandName == BazaarRoot;
        }

        /// <summary>Escombros que suelta cada estructura: tablas (cabañas, puestos), piedras (peñascos, menhires, santuario) o los de siempre.</summary>
        public static Debris DebrisFor(string name, string parentName, string grandName)
        {
            if (string.IsNullOrEmpty(name)) return Debris.Default;
            string n = name.StartsWith("Struct_") ? name.Substring(7) : name;
            if (n.StartsWith("Cabin_") || (name == StallFrame && grandName == BazaarRoot)) return Debris.Wood;
            if (n.StartsWith("Crag_") || n == "StoneCircle" || n == "Shrine") return Debris.Stone;
            if (name == TowerShell) return Debris.Ashlar;
            if (name == TowerRoof) return Debris.Tile;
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
