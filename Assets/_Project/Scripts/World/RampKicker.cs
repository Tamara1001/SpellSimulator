using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Cabecera de la rampa de los bolos (KI-203): un volumen que empuja suave hacia la rampa lo pesado que queda quieto encima (la roca
    /// que se forma sobre el papel de arriba es facetada y en una plataforma plana no arrancaría sola). No empuja al jugador ni lo liviano.
    /// Va en un BoxCollider trigger; empuja a lo largo de <c>directionLocal</c> (por defecto -X local, hacia la rampa).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class RampKicker : MonoBehaviour
    {
        [SerializeField, Tooltip("Aceleracion hacia la rampa (m/s²).")] private float push = 3f;
        [SerializeField, Tooltip("Masa minima (kg) de lo que empuja.")] private float minMass = 5f;
        [SerializeField, Tooltip("Hacia donde empuja (local).")] private Vector3 directionLocal = Vector3.left;

        private void OnTriggerStay(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb == null || rb.isKinematic || rb.mass < minMass) return;
            if (rb.GetComponent<Player.PlayerMovement>() != null) return;
            Vector3 dir = transform.TransformDirection(directionLocal);
            if (Vector3.Dot(rb.linearVelocity, dir) > 1.5f) return;   // ya va rodando
            rb.AddForce(dir * push, ForceMode.Acceleration);
        }
    }
}
