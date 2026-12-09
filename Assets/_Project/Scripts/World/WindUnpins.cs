using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Marca de los papeles agarrables del Archivo (ambiente 6). Hasta flotar-fisico desfijaba el papel cuando lo alcanzaba un hechizo de
    /// viento (flotaba kinematico y el viento no lo podia mover). Ahora lo que flota es dinamico (<see cref="PinnedBody"/> con
    /// <see cref="FloatSpringMath"/>): el viento del hechizo lo empuja con sus fuerzas de siempre (<c>MagicField</c>), el papel vuela, frena
    /// y sigue flotando (Tamara, 2026-12-08: «el viento empuja los papeles sin desfijarlos»). Queda el componente para no tocar la escena;
    /// no hace nada.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class WindUnpins : MonoBehaviour
    {
    }
}
