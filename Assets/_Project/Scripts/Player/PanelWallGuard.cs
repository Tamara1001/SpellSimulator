using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>Dónde va un panel flotante: giro, distancia a los ojos y escala (1 = tamaño pensado).</summary>
    public struct PanelSpot
    {
        public float Yaw;
        public float Distance;
        public float Scale;
        public Vector3 Forward => PanelPlacementMath.Direction(Yaw);
    }

    /// <summary>
    /// [Escena] Mide con la física el espacio libre entre la cabeza y el punto de un panel flotante, y lo ubica con
    /// <see cref="PanelPlacementMath"/> (tanda paneles24). Cuenta solo lo estático: paredes, pisos, muebles fijos. Ignora disparadores,
    /// lo que tiene Rigidbody (cajas, lo sostenido, las manos) y el propio jugador (CharacterController, del que sale el rayo).
    /// Sin allocations: un búfer fijo de golpes.
    /// </summary>
    public static class PanelWallGuard
    {
        /// <summary>Radio del rayo: un poco de cuerpo para que el borde del panel tampoco roce la pared de costado.</summary>
        public const float ProbeRadius = 0.12f;

        private static readonly RaycastHit[] hits = new RaycastHit[16];
        private static readonly float[] clearances = new float[PanelPlacementMath.YawOffsets.Length];
        private static int mask;

        private static int Mask
        {
            get
            {
                if (mask == 0) mask = ~LayerMask.GetMask("Ignore Raycast", "UI", "TransparentFX");
                return mask;
            }
        }

        /// <summary>Distancia a la primera pared estática desde <paramref name="eye"/> en <paramref name="direction"/>; infinito si no hay hasta <paramref name="maxDistance"/>.</summary>
        public static float Clearance(Vector3 eye, Vector3 direction, float maxDistance)
        {
            if (direction.sqrMagnitude < 0.0001f || maxDistance <= 0f) return float.PositiveInfinity;
            int n = Physics.SphereCastNonAlloc(eye, ProbeRadius, direction.normalized, hits, maxDistance, Mask, QueryTriggerInteraction.Ignore);
            float best = float.PositiveInfinity;
            for (int i = 0; i < n; i++)
            {
                Collider c = hits[i].collider;
                // distance 0 = ya estaba adentro al empezar (la cápsula del jugador, la cabeza contra algo): no es una pared adelante.
                if (c == null || hits[i].distance <= 0f || c.attachedRigidbody != null || c is CharacterController) continue;
                if (hits[i].distance < best) best = hits[i].distance;
            }
            return best;
        }

        /// <summary>
        /// Ubica un panel pensado a <paramref name="desired"/> m hacia <paramref name="yaw"/>: lo acerca y achica delante de una pared y,
        /// si ni así entra (y <paramref name="allowTurn"/>), lo gira hacia el lado más libre.
        /// </summary>
        public static PanelSpot Place(Vector3 eye, float yaw, float desired, float minDistance = PanelPlacementMath.MinDistance, bool allowTurn = true)
        {
            float probe = desired + PanelPlacementMath.WallMargin;
            float[] offsets = PanelPlacementMath.YawOffsets;
            clearances[0] = Clearance(eye, PanelPlacementMath.Direction(yaw), probe);
            float d = PanelPlacementMath.Fit(desired, clearances[0], minDistance, PanelPlacementMath.WallMargin, out float scale, out bool fits);
            if (fits || !allowTurn) return new PanelSpot { Yaw = yaw, Distance = d, Scale = scale };

            for (int i = 1; i < offsets.Length; i++) clearances[i] = Clearance(eye, PanelPlacementMath.Direction(yaw + offsets[i]), probe);
            int k = PanelPlacementMath.BestDirection(clearances, offsets.Length, desired, minDistance, PanelPlacementMath.WallMargin);
            d = PanelPlacementMath.Fit(desired, clearances[k], minDistance, PanelPlacementMath.WallMargin, out scale, out _);
            return new PanelSpot { Yaw = yaw + offsets[k], Distance = d, Scale = scale };
        }
    }
}
