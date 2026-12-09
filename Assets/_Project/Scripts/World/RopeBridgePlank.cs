using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>Tabla de un <see cref="RopeBridge"/> (la crea el puente en Play): le avisa los golpes para que decida si se corta.</summary>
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

        // puente18: PhysX corto una junta de esta tabla por fuerza (no un golpe pesado, que la corta con Destroy y no pasa por aca).
        private void OnJointBreak(float breakForce)
        {
            if (bridge != null) bridge.JointBrokeByForce(index, breakForce);
        }
    }
}
