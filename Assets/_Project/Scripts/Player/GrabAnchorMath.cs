using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Agarre por el punto que toco el rayo (prueba de Tamara del 2026-12-08): si se agarra un libro de una esquina, queda
    /// tomado de esa esquina (antes se iba al centro, o al borde de abajo en las hojas). Tambien la distancia minima de lo que se
    /// sostiene a distancia: en VR se puede traer hasta cerca del cuerpo (antes una caja quedaba a mas de 1,3 m). Logica pura (test EditMode).
    /// </summary>
    public static class GrabAnchorMath
    {
        /// <summary>[VR] Distancia minima (m) de la mano al punto agarrado de lo que se sostiene con el rayo.</summary>
        public const float VrMinHoldDistance = 0.3f;

        // PC (sin cambios): distancia minima base y, para lo grande, radio * factor + margen (asi no se atraviesa al caminar).
        private const float PcMinDistance = 0.8f, PcRemoteMin = 0.6f;
        private const float PcRadiusFactor = 1.5f, PcMargin = 0.7f;

        /// <summary>
        /// Distancia minima de sujecion a distancia. En VR se mide hasta el punto agarrado (la cara cercana del objeto) y el cuerpo
        /// del jugador no choca con lo sostenido, asi que alcanza con no metérselo en la mano. En PC, la de siempre (al centro).
        /// </summary>
        public static float MinHoldDistance(bool vr, float radius, bool remoteGrabbable)
        {
            if (vr) return VrMinHoldDistance;
            float minBase = remoteGrabbable ? PcRemoteMin : PcMinDistance;
            return Mathf.Max(minBase, radius * (remoteGrabbable ? 1f : PcRadiusFactor) + (remoteGrabbable ? 0f : PcMargin));
        }

        /// <summary>Punto agarrado en el espacio del cuerpo (rotado, sin escala): se guarda al agarrar.</summary>
        public static Vector3 BodyOffset(Vector3 bodyPosition, Quaternion bodyRotation, Vector3 grabPoint) =>
            Quaternion.Inverse(bodyRotation) * (grabPoint - bodyPosition);

        /// <summary>Posicion del cuerpo para que su punto agarrado (<paramref name="offset"/>) quede en <paramref name="point"/>.</summary>
        public static Vector3 BodyTarget(Vector3 point, Quaternion bodyRotation, Vector3 offset) => point - bodyRotation * offset;

        /// <summary>
        /// True si el punto tocado sirve de ancla: esta sobre el objeto (no mas lejos que su tamaño de su centro). Un golpe de otra
        /// cosa, o el de un agarre sin rayo (bots, harness), no.
        /// </summary>
        public static bool IsUsableAnchor(Vector3 bodyCenter, float radius, Vector3 grabPoint) =>
            (grabPoint - bodyCenter).sqrMagnitude <= (radius + 0.05f) * (radius + 0.05f);
    }

    /// <summary>
    /// [VR mandos] Filtro «one euro» de la direccion del rayo (mas precision al apuntar): con la mano casi quieta suaviza el temblor
    /// (que a varios metros mueve el punto varios centimetros); al mover rapido casi no filtra, asi el rayo no se atrasa.
    /// Trabaja en el espacio de seguimiento (padre del mando): el giro del jugador y el caminar no se suavizan. Sin allocations.
    /// </summary>
    public sealed class VrRayFilter
    {
        /// <summary>Corte (Hz) con la mano quieta y cuanto sube por cada rad/s de giro de la mano.</summary>
        public const float MinCutoff = 1.5f, Beta = 4f;
        private const float SpeedCutoff = 1f;
        /// <summary>Un salto de tiempo mayor (pausa, mano perdida) reinicia el filtro.</summary>
        private const float MaxGap = 0.25f;

        private Vector3 direction;
        private float speed;
        private bool has;

        public bool HasValue => has;
        public Vector3 Direction => direction;

        public void Reset() => has = false;

        /// <summary>Filtra la direccion cruda (unitaria) con el paso de tiempo dado y devuelve la filtrada.</summary>
        public Vector3 Filter(Vector3 raw, float dt)
        {
            if (raw.sqrMagnitude < 1e-8f) return has ? direction : raw;
            raw.Normalize();
            if (!has || dt <= 0f || dt > MaxGap)
            {
                direction = raw;
                speed = 0f;
                has = true;
                return direction;
            }
            float rawSpeed = Vector3.Angle(direction, raw) * Mathf.Deg2Rad / dt;
            speed = Mathf.Lerp(speed, rawSpeed, Alpha(SpeedCutoff, dt));
            float a = Alpha(MinCutoff + Beta * speed, dt);
            direction = Vector3.Slerp(direction, raw, a).normalized;
            return direction;
        }

        private static float Alpha(float cutoff, float dt)
        {
            float tau = 1f / (2f * Mathf.PI * cutoff);
            return 1f / (1f + tau / dt);
        }
    }
}
