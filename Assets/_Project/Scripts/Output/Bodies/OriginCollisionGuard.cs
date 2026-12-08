using UnityEngine;

namespace SpellSimulator.Output
{
    /// <summary>
    /// Un cuerpo solido de un hechizo de tierra (la roca, las piezas del muro, el puente y las estacas) no choca con el lienzo ni con el atril del
    /// que salio mientras sigue encimado (atriles14, 2026-12-08).
    /// <para>Antes, una roca grande que caia delante del papel, o una estaca que nacia entre las patas, empujaba al caballete y lo tiraba.
    /// Cuando el cuerpo ya se separo del atril (<see cref="SpellOriginMath.Clear"/>), los choques vuelven a la normal y el componente se va:
    /// una roca arrojada despues contra el atril si lo golpea.</para>
    /// <para>Los colliders de estos cuerpos nacen apagados mientras se forman, y un collider apagado pierde los IgnoreCollision. Por eso el
    /// ignorar se aplica cuando el collider se prende (y de nuevo si se apaga y se vuelve a prender). Se revisa cuatro veces por segundo y nunca
    /// hay mas de unas decenas vivos.</para>
    /// </summary>
    public class OriginCollisionGuard : MonoBehaviour
    {
        private const float CheckInterval = 0.25f;

        private SpellOrigin origin;
        private Collider col;
        private bool applied;
        private float nextCheck;

        /// <summary>Lo agrega quien crea el cuerpo. Sin origen o sin collider no hace nada.</summary>
        public static void Attach(GameObject body, Collider collider, SpellOrigin origin)
        {
            if (body == null || collider == null || origin == null) return;
            var guard = body.AddComponent<OriginCollisionGuard>();
            guard.origin = origin;
            guard.col = collider;
        }

        private void FixedUpdate()
        {
            if (origin == null || col == null || origin.Body == null) { Destroy(this); return; }
            if (!col.enabled) { applied = false; return; }
            if (!applied)
            {
                origin.IgnoreCollisions(col, true);
                applied = true;
                nextCheck = Time.time + CheckInterval;
                return;
            }
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + CheckInterval;
            if (!SpellOriginMath.Clear(col.bounds, origin.Bounds)) return;
            origin.IgnoreCollisions(col, false);
            Destroy(this);
        }
    }
}
