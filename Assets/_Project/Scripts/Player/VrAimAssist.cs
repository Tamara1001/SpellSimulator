using UnityEngine;
using SpellSimulator.Interfaces;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR mandos] Ayuda de punteria para lo chico apoyado (hojas, plumas, frascos sobre la mesa). Con el rayo de lejos rozando
    /// un objeto chico, el rayo pegaba en la mesa de al lado y no habia nada que agarrar. Si lo primero que toca el rayo NO es
    /// agarrable, busca lo agarrable dentro de un cono chico alrededor de ese punto (<see cref="Degrees"/>) y el rayo de esa mano
    /// apunta al centro de lo elegido: el resaltado, la pista y el grip lo toman por el camino de siempre. Si el rayo ya toca algo
    /// agarrable, o no toca nada, no cambia. Sin allocations: el que llama pasa los buffers.
    /// </summary>
    public static class VrAimAssist
    {
        /// <summary>Abertura del cono de ayuda (grados alrededor del rayo).</summary>
        public const float Degrees = 4f;
        /// <summary>Radio minimo y maximo de la busqueda alrededor del punto tocado (de cerca el cono es muy fino; de lejos, muy ancho).</summary>
        public const float MinRadius = 0.05f, MaxRadius = 0.18f;
        /// <summary>Lo ya elegido se mantiene mientras su angulo no supere en este factor al del mejor (sin parpadeo entre dos frascos).</summary>
        public const float KeepFactor = 1.3f;

        /// <summary>Radio de busqueda a esa distancia del mando.</summary>
        public static float RadiusAt(float distance) =>
            Mathf.Clamp(distance * Mathf.Tan(Degrees * Mathf.Deg2Rad), MinRadius, MaxRadius);

        /// <summary>Angulo (grados) entre el rayo y la direccion del origen del rayo al punto.</summary>
        public static float AngleFromRay(Ray ray, Vector3 point)
        {
            Vector3 to = point - ray.origin;
            return to.sqrMagnitude < 1e-8f ? 0f : Vector3.Angle(ray.direction, to);
        }

        /// <summary>
        /// Lo primero «util» que toca el rayo: ignora lo que cuelga de <paramref name="self"/> y los disparadores que no se usan
        /// (como <c>PlayerInteractor.PickHit</c>). False si no toca nada.
        /// </summary>
        public static bool FirstHit(PhysicsScene physics, Ray ray, float reach, Transform self, RaycastHit[] hits, out RaycastHit best)
        {
            int count = physics.Raycast(ray.origin, ray.direction, hits, reach, ~0, QueryTriggerInteraction.Collide);
            best = default;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hits[i];
                Collider c = hit.collider;
                if (c == null || hit.distance >= bestDistance || (self != null && c.transform.IsChildOf(self))) continue;
                if (c.isTrigger && c.GetComponentInParent<IInteractable>() == null) continue;
                best = hit;
                bestDistance = hit.distance;
            }
            return bestDistance < float.MaxValue;
        }

        /// <summary>
        /// Lo agarrable a donde conviene apuntar, o null si el rayo ya toca algo agarrable (o nada). Entre los candidatos gana el de
        /// menor angulo respecto del rayo; <paramref name="current"/> se mantiene si sigue cerca del mejor (<see cref="KeepFactor"/>).
        /// </summary>
        public static Collider Find(PhysicsScene physics, Ray ray, float reach, Transform self, Collider current,
                                    RaycastHit[] hits, Collider[] buffer)
        {
            if (!FirstHit(physics, ray, reach, self, hits, out RaycastHit first)) return null;
            if (VrNearGrab.IsGrabbable(first.collider)) return null; // ya apunta bien
            int count = physics.OverlapSphere(first.point, RadiusAt(first.distance), buffer, ~0, QueryTriggerInteraction.Collide);
            Collider best = null;
            float bestAngle = float.MaxValue, currentAngle = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider c = buffer[i];
                if (c == null || (self != null && c.transform.IsChildOf(self)) || !VrNearGrab.IsGrabbable(c)) continue;
                float angle = AngleFromRay(ray, c.bounds.center);
                if (c == current) currentAngle = angle;
                if (angle < bestAngle) { bestAngle = angle; best = c; }
            }
            if (currentAngle < float.MaxValue && currentAngle <= bestAngle * KeepFactor + 0.01f) return current;
            return best;
        }

        /// <summary>Rayo del mando al centro de lo elegido.</summary>
        public static Ray AimAt(Vector3 hand, Collider target, Vector3 fallback)
        {
            Vector3 to = target.bounds.center - hand;
            return new Ray(hand, to.sqrMagnitude > 1e-6f ? to.normalized : fallback);
        }
    }
}
