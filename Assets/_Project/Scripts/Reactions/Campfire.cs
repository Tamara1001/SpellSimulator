using UnityEngine;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Fogata (Tamara 2026-12-07, zona para experimentar): los leños son un <see cref="ElementReactive"/> de madera que se prende con
    /// fuego, se aviva con viento y se apaga con agua (todo eso ya lo hace la reaccion). Mientras arde, una columna de aire caliente
    /// levanta lo liviano (farolitos, papeles, plumas) y calienta lo que se pone justo encima. Al consumirse, a los pocos segundos
    /// vuelve a quedar lista para prender (leña nueva). Sin allocations por frame.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ElementReactive))]
    public class Campfire : MonoBehaviour
    {
        [SerializeField, Tooltip("Radio (m) de la columna de aire caliente.")] private float radius = 0.8f;
        [SerializeField, Tooltip("Segundos despues de consumirse hasta que vuelve a haber leña.")] private float refillSeconds = 4f;

        private static readonly Collider[] hits = new Collider[24];
        private static readonly Rigidbody[] seen = new Rigidbody[24];
        private ElementReactive reactive;
        private float refillAt = -1f;

        public bool Burning => reactive != null && reactive.State.Burning;
        public float Radius => radius;

        private void Awake() => reactive = GetComponent<ElementReactive>();

        private void OnEnable() { if (reactive != null) reactive.Reacted += OnReacted; }
        private void OnDisable() { if (reactive != null) reactive.Reacted -= OnReacted; }

        private void OnReacted(ElementReactive r, ReactionEvents ev)
        {
            if ((ev & ReactionEvents.BurnedOut) != 0) refillAt = Time.time + refillSeconds;
        }

        private void Update()
        {
            if (refillAt > 0f && Time.time >= refillAt)
            {
                refillAt = -1f;
                reactive.ResetState();
            }
        }

        private void FixedUpdate()
        {
            if (!Burning) return;
            Vector3 basePoint = transform.position;
            Vector3 top = basePoint + Vector3.up * CampfireMath.ColumnHeight;
            int n = Physics.OverlapCapsuleNonAlloc(basePoint, top, radius, hits, ~0, QueryTriggerInteraction.Ignore);
            int unique = 0;
            float dt = Time.fixedDeltaTime;
            for (int i = 0; i < n; i++)
            {
                var col = hits[i];
                if (col == null || col.transform.IsChildOf(transform)) continue;
                Vector3 p = col.bounds.center;
                float height = p.y - basePoint.y;
                float radial = new Vector2(p.x - basePoint.x, p.z - basePoint.z).magnitude;

                var hot = col.GetComponentInParent<ElementReactive>();
                if (hot != null && hot != reactive)
                {
                    float heat = CampfireMath.Heat(height, radial, radius);
                    // La exposicion es una tasa que MagicWorld consume una vez por tick (TickRate Hz): repartida entre los pasos fisicos de un tick.
                    if (heat > 0f) hot.AddExposure(new Exposure { Heat = heat }, dt * MagicWorld.TickRate);
                }

                var rb = col.attachedRigidbody;
                if (rb == null || rb.isKinematic) continue;
                bool dup = false;
                for (int j = 0; j < unique; j++) if (seen[j] == rb) { dup = true; break; }
                if (dup) continue;
                if (unique < seen.Length) seen[unique++] = rb;
                float lift = CampfireMath.Lift(height, radial, radius, rb.mass);
                if (lift > 0f) rb.AddForce(Vector3.up * lift, ForceMode.Acceleration);
            }
            for (int j = 0; j < unique; j++) seen[j] = null;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.5f, 0.1f, 0.6f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * CampfireMath.HoverHeight(9.81f), radius);
        }
    }
}
