using UnityEngine;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Golpe pesado contra el suelo (destrucción C/E, fisica-suelo2: «pegarle un piedrazo … que se sienta el impacto»): una roca que cae o pega con
    /// impulso ≥ <see cref="SoftGroundMath.MinImpactImpulse"/> hunde un cráter chico en el suelo blando; donde no se puede (camino, piedra,
    /// objetos fijos cerca) deja un calco con polvo. Rodar o apoyarse no cuenta (solo el primer contacto de cada golpe, con pausa).
    /// fisica-romper1: si lo golpeado es una estructura que se rompe (cabaña, peñasco, menhires, santuario, puesto del bazar) abre un hueco
    /// (<see cref="World.StructureBreak.TryImpact"/>). Va en las rocas del hechizo de tierra y en las piedras sueltas de 30 kg o más.
    /// En red solo el anfitrión: el cráter y el corte viajan por NetEffectsSync. Sin allocations por cuadro.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class GroundImpact : MonoBehaviour
    {
        /// <summary>Pausa entre golpes del mismo cuerpo (s): un rebote no hace otro cráter enseguida.</summary>
        public const float Cooldown = 0.6f;
        private float nextAllowed;

        private void OnCollisionEnter(Collision collision)
        {
            if (Time.time < nextAllowed || Net.NetCast.IsClientOnly) return;
            float impulse = collision.impulse.magnitude;
            if (impulse < SoftGroundMath.MinImpactImpulse) return;
            if (collision.collider == null || collision.collider.attachedRigidbody != null || collision.contactCount == 0) return;
            ContactPoint contact = collision.GetContact(0);
            if (collision.collider.GetComponentInParent<GroundSurface>() == null)
            {
                if (World.StructureBreak.TryImpact(collision.collider, contact.point, contact.normal, impulse)) nextAllowed = Time.time + Cooldown;
                return;
            }
            nextAllowed = Time.time + Cooldown;
            SoftGroundMath.ImpactCrater(impulse, out float radius, out float depth);
            if (!SoftGround.Crater(contact.point, radius, depth)) GroundMarks.Impact(contact.point, contact.normal, radius * 0.6f);
        }
    }
}
