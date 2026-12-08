using UnityEngine;

namespace SpellSimulator.World.Ambient
{
    /// <summary>
    /// Marca una tela del mapa (estandarte, banderin) para que flamee con el viento natural (<see cref="AmbientWind"/>). La pone
    /// el Build (Editor/Map/MapCloth): la tela es un objeto aparte, no estatico, con el pivote en el borde de donde cuelga y la
    /// tela hacia -Y local (la cara mira a +Z). En runtime AmbientWind le cambia el material por un clon con _ClothFlutter, y
    /// el shader la ondula por vertice segun la distancia al pivote (sin scripts por frame).
    /// </summary>
    [DisallowMultipleComponent]
    public class AmbientCloth : MonoBehaviour
    {
        public enum Kind { Hanging, Pennant }

        [SerializeField] private Kind kind = Kind.Hanging;

        public Kind ClothKind => kind;

        /// <summary>Amplitud (m en la punta, intensidad media) y largo de referencia (m) del flameo por tipo.</summary>
        public static Vector2 Flutter(Kind k) => k == Kind.Pennant ? new Vector2(0.05f, 0.3f) : new Vector2(0.1f, 1.4f);

        public void Configure(Kind k) => kind = k;
    }
}
