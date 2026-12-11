using SpellSimulator.World;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// colgantes30 (Tamara, 2026-12-10): los juguetes de los tutoriales externos (dummies, banderines, molinetes, veletas, mangas, ropa,
    /// aro, molino, carillon, pendulo) son cuerpos con joint (bisagra / resorte con limites) anclados a su base. Aca se les da <see cref="Movable"/>
    /// para que se puedan agarrar; <c>ObjectMover</c> detecta la joint y los toma del punto tocado tirando con una fuerza (sin forzarles
    /// posicion ni giro): se inclinan, giran y vuelven como las puertas. Corre despues de armar el mapa y antes de InteractionSetup.
    /// </summary>
    public static class MapSwingGrab
    {
        /// <summary>Prefijos de los objetos que se pueden agarrar (si otra sesion renombra uno, agregarlo aca).</summary>
        private static readonly string[] Prefixes = { "WindGarden_", "WindField_", "Dummy", "Banner", "Pinwheel", "Hoop" };

        public static int Apply(Transform map)
        {
            int added = 0;
            foreach (var rb in map.GetComponentsInChildren<Rigidbody>(true))
            {
                if (rb.isKinematic || rb.GetComponent<Joint>() == null || rb.GetComponent<Movable>() != null) continue;
                if (!HasPrefix(rb.name)) continue;
                var movable = rb.gameObject.AddComponent<Movable>();
                movable.SetName(Label(rb.name));
                added++;
            }
            Debug.Log($"[Colgantes] Movable (agarre por joint) en {added} juguetes");
            return added;
        }

        private static bool HasPrefix(string name)
        {
            foreach (var p in Prefixes) if (name.StartsWith(p)) return true;
            return false;
        }

        /// <summary>Nombre para la pista de agarre.</summary>
        public static string Label(string name)
        {
            if (name.Contains("Dummy")) return "muñeco";
            if (name.Contains("Banner")) return "banderín";
            if (name.Contains("Pinwheel")) return "molinete";
            if (name.Contains("Vane")) return "veleta";
            if (name.Contains("Sock")) return "manga de viento";
            if (name.Contains("Laundry")) return "ropa";
            if (name.Contains("Windmill")) return "molino";
            if (name.Contains("Chime")) return "carillón";
            if (name.Contains("Hoop")) return "aro";
            if (name.Contains("Pendulum")) return "péndulo";
            if (name.Contains("Chain")) return "cadena";
            if (name.Contains("Door")) return "puerta";
            return "juguete";
        }
    }
}
