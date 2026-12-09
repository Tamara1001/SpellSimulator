using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>Tabla de un <see cref="RopeBridge"/> (la crea el puente en Play): le avisa los golpes para que decida si se corta o se hamaca.</summary>
    [DisallowMultipleComponent]
    public sealed class RopeBridgePlank : MonoBehaviour
    {
        private RopeBridge bridge;
        private int index;

        public void Init(RopeBridge owner, int plankIndex)
        {
            bridge = owner;
            index = plankIndex;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (bridge != null) bridge.PlankHit(index, collision);
        }
    }
}
