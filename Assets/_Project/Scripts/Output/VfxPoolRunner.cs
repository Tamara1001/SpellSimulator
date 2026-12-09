using UnityEngine;

namespace SpellSimulator.Output
{
    /// <summary>Rellena <see cref="VfxPool"/> de a pocos objetos por cuadro.</summary>
    [AddComponentMenu("")]
    public sealed class VfxPoolRunner : MonoBehaviour
    {
        private void Update() => VfxPool.Refill();
    }
}
