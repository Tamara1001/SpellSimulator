using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Capa física del cuerpo del jugador (opt-faseB-fisica2, pedido de Tamara: el jugador atraviesa los escombros). La capa «Player» existe
    /// desde siempre en el TagManager pero nadie la usaba: el jugador estaba en Default. <see cref="PlayerMovement"/> pasa a ella la raíz y
    /// los colliders sólidos del cuerpo al despertar. <c>DebrisLayer</c> apaga el par Player↔Debris. Para todo lo demás la capa se comporta
    /// como Default: está en <see cref="Physics.DefaultRaycastLayers"/>, en la máscara de piso del prefab (groundLayer = 123 incluye la 3) y
    /// choca con el resto de las capas. Ninguna máscara la excluye: las partículas de <c>ElementVfx</c> y el piso
    /// de los charcos (<c>WaterPuddleManager</c>, que también usan las partículas de agua) la nombraban y se les quitó: nada visible cambia.
    /// </summary>
    public static class PlayerLayer
    {
        public const string Name = "Player";

        /// <summary>Índice de la capa o -1 si el proyecto no la tiene.</summary>
        public static int Layer => LayerMask.NameToLayer(Name);

        /// <summary>
        /// Pasa a la capa del jugador la raíz y cada objeto del cuerpo con un collider sólido que esté en Default. No toca lo que ya tiene
        /// capa propia (avatar visual, brazos, contactos en Ignore Raycast) ni los triggers. Devuelve la capa o -1 si no existe.
        /// </summary>
        public static int Apply(GameObject root)
        {
            int layer = Layer;
            if (layer < 0) return layer;
            if (root.layer == 0) root.layer = layer;
            foreach (var col in root.GetComponentsInChildren<Collider>(true))
                if (!col.isTrigger && col.gameObject.layer == 0) col.gameObject.layer = layer;
            return layer;
        }
    }
}
