using UnityEngine;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Capa de los escombros (optimización fase B, auditoría `fisica.md` §8): las piezas de <see cref="DebrisPool"/> y las sueltas de
    /// <see cref="FracturedProp"/> no chocan con los lienzos, las herramientas, los cuerpos visuales del jugador ni con el jugador mismo
    /// (capa «Player», <c>PlayerLayer</c>, opt-faseB-fisica2: el jugador los atraviesa). Siguen chocando con el piso, las paredes y entre sí. La capa la crea <c>PhysicsSettingsSetup</c> (Editor); si todavía no existe, todo queda como antes
    /// (capa del objeto, matriz completa). La matriz la guarda el mismo script y la ejecución la vuelve a asegurar una vez.
    /// </summary>
    public static class DebrisLayer
    {
        public const string Name = "Debris";

        /// <summary>Capas con las que un escombro no choca (las que existan).</summary>
        private static readonly string[] Ignored = { "Canvas", "Interactable", "LocalAvatar", "FirstPersonArms", "Player" };

        private static bool resolved;
        private static int layer = -1;

        /// <summary>Índice de la capa o -1 si el proyecto todavía no la tiene.</summary>
        public static int Layer
        {
            get
            {
                if (resolved) return layer;
                resolved = true;
                layer = LayerMask.NameToLayer(Name);
                if (layer >= 0) ApplyMatrix(layer);
                return layer;
            }
        }

        /// <summary>
        /// Apaga los pares de <paramref name="debrisLayer"/> con las capas ignoradas. Devuelve true si cambió alguno. Lo llaman la
        /// ejecución y <c>PhysicsSettingsSetup</c> (en el Editor la matriz en memoria es la del asset: así quedan iguales).
        /// </summary>
        public static bool ApplyMatrix(int debrisLayer)
        {
            bool changed = false;
            for (int i = 0; i < Ignored.Length; i++)
            {
                int other = LayerMask.NameToLayer(Ignored[i]);
                if (other < 0 || Physics.GetIgnoreLayerCollision(debrisLayer, other)) continue;
                Physics.IgnoreLayerCollision(debrisLayer, other, true);
                changed = true;
            }
            return changed;
        }

        /// <summary>Pasa <paramref name="go"/> a la capa de escombros (si existe). Devuelve la capa que tenía, para devolverla después.</summary>
        public static int Assign(GameObject go)
        {
            int previous = go.layer;
            int l = Layer;
            if (l >= 0) go.layer = l;
            return previous;
        }
    }
}
