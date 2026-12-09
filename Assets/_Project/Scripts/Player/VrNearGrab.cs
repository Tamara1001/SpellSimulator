using UnityEngine;
using SpellSimulator.Interfaces;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR mandos] Agarre de cerca (matriz de agarre, punto 3). Con el mando encima de un objeto el rayo (a 90° del mando) no lo
    /// encontraba: 0 de 11 objetos. Si hay algo agarrable a menos de <see cref="Radius"/> del mando libre, el rayo de esa mano
    /// apunta ahi, y el grip lo agarra por el camino de siempre (resaltado, pista y agarre). Si no hay nada cerca, el rayo sigue
    /// como siempre para lo lejano. Es lo mismo que ya hacen las manos rastreadas (KI-172), con su propio radio.
    /// Sin allocations: el que llama pasa el buffer.
    /// </summary>
    public static class VrNearGrab
    {
        /// <summary>Distancia maxima del mando a la superficie del objeto para agarrarlo de cerca.</summary>
        public const float Radius = 0.15f; // 10 cm costaba sobre la mesa (agarre-vr3); 15 cm: el agarre de cerca de controles21
        /// <summary>Con el grip apretado, el objeto elegido se mantiene hasta este radio (no salta a otro al cerrar la mano).</summary>
        public const float KeepRadius = 0.21f;
        /// <summary>El rayo cercano arranca este tramo antes del objeto (asi el raycast lo toca de frente).</summary>
        public const float Back = 0.06f;

        /// <summary>Rayo que va de la mano al punto mas cercano del objeto (si estan encimados, usa <paramref name="fallback"/>).</summary>
        public static Ray AimAt(Vector3 palm, Vector3 target, Vector3 fallback)
        {
            Vector3 toward = target - palm;
            Vector3 dir = toward.sqrMagnitude > 1e-6f ? toward.normalized
                : (fallback.sqrMagnitude > 1e-6f ? fallback.normalized : Vector3.forward);
            return new Ray(target - dir * Back, dir);
        }

        /// <summary>True si el collider es de algo que se agarra (un IInteractable o un cuerpo dinamico solido).</summary>
        public static bool IsGrabbable(Collider c)
        {
            if (c == null || !c.enabled) return false;
            if (c.GetComponentInParent<IInteractable>() != null) return true;
            Rigidbody body = c.attachedRigidbody;
            return body != null && !body.isKinematic && !c.isTrigger;
        }

        /// <summary>Lo que el rayo cercano entra hacia el centro del objeto desde su punto mas cercano (smoke16-rayo).</summary>
        public const float Inward = 0.015f;

        /// <summary>
        /// A donde apunta el rayo cercano: el punto mas cercano de <paramref name="c"/> a la mano, corrido <see cref="Inward"/> hacia
        /// el centro de su caja. Al punto justo del borde el rayo llegaba rozando: con el mando encima del borde de arriba de un
        /// lienzo inclinado en un atril (un quad delgado) bajaba paralelo al papel y podia no tocarlo (smoke16-rayo).
        /// </summary>
        public static Vector3 AimPoint(Collider c, Vector3 palm) => TowardCenter(NearestPoint(c, palm), c.bounds.center, Inward);

        /// <summary><paramref name="point"/> movido hasta <paramref name="depth"/> hacia <paramref name="center"/>, sin pasarse.</summary>
        public static Vector3 TowardCenter(Vector3 point, Vector3 center, float depth) => Vector3.MoveTowards(point, center, depth);

        /// <summary>Punto del collider mas cercano a <paramref name="point"/> (las mallas no convexas, por su caja).</summary>
        public static Vector3 NearestPoint(Collider c, Vector3 point)
        {
            bool exact = c is BoxCollider || c is SphereCollider || c is CapsuleCollider || (c is MeshCollider mesh && mesh.convex);
            return exact ? c.ClosestPoint(point) : c.bounds.ClosestPoint(point);
        }

        /// <summary>
        /// Lo agarrable mas cercano a <paramref name="point"/> dentro de <paramref name="radius"/>, sin contar lo que cuelga de
        /// <paramref name="self"/> (el jugador y lo que lleva). Null si no hay.
        /// </summary>
        public static Collider Find(PhysicsScene physics, Vector3 point, float radius, Transform self, Collider[] buffer)
        {
            int count = physics.OverlapSphere(point, radius, buffer, ~0, QueryTriggerInteraction.Collide);
            Collider best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider c = buffer[i];
                if (c == null || (self != null && c.transform.IsChildOf(self)) || !IsGrabbable(c)) continue;
                float distance = (NearestPoint(c, point) - point).sqrMagnitude;
                if (distance < bestDistance) { bestDistance = distance; best = c; }
            }
            return best;
        }

        /// <summary>True si el objeto elegido sigue valido y a menos de <paramref name="radius"/> de la mano.</summary>
        public static bool StillNear(Collider c, Vector3 point, float radius)
        {
            if (c == null || !c.enabled || !c.gameObject.activeInHierarchy) return false;
            return (NearestPoint(c, point) - point).sqrMagnitude <= radius * radius;
        }
    }
}
