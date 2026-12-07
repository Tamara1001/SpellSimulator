using UnityEngine;
using SpellSimulator.Reactions;

namespace SpellSimulator.World
{
    /// <summary>
    /// Rampa de troncos del taller de piedra (KI-203, juguete sin objetivo): cada tantos segundos suelta un tronco arriba de la rampa,
    /// que baja rodando hacia el patio. Un muro de tierra lo frena o lo desvia; una roca lo empuja. Deposito fijo de troncos (sin
    /// allocations en juego); el reinicio del mundo los guarda a todos. Lejos del jugador no suelta nada.
    /// </summary>
    [DisallowMultipleComponent]
    public class RollingFeeder : MonoBehaviour
    {
        [SerializeField, Tooltip("Donde aparece cada tronco (local).")] private Vector3 releaseLocal = new Vector3(0f, 0.4f, 0f);
        [SerializeField, Tooltip("Hacia donde rueda (local, horizontal).")] private Vector3 rollLocal = Vector3.left;
        [SerializeField] private float interval = 7f;
        [SerializeField, Tooltip("Vida maxima de un tronco suelto (s).")] private float life = 16f;
        [SerializeField, Tooltip("Quieto este tiempo (s) vuelve al deposito.")] private float maxStill = 4f;
        [SerializeField] private float wakeDistance = 30f;
        [SerializeField] private int poolSize = 3;
        [SerializeField] private float logRadius = 0.22f, logLength = 1f, logMass = 25f;
        [SerializeField, Tooltip("Malla del tronco, a lo largo de X local.")] private Mesh logMesh;
        [SerializeField] private Material logMaterial;

        private Rigidbody[] logs;
        private float[] born, still;
        private float lastRelease;

        /// <summary>Troncos sueltos ahora.</summary>
        public int Active
        {
            get
            {
                int n = 0;
                if (logs != null) for (int i = 0; i < logs.Length; i++) if (logs[i] != null && logs[i].gameObject.activeSelf) n++;
                return n;
            }
        }

        public Rigidbody Log(int i) => logs[i];
        public int PoolSize => logs != null ? logs.Length : 0;

        private void Start()
        {
            logs = new Rigidbody[poolSize];
            born = new float[poolSize];
            still = new float[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                var go = new GameObject($"{name}_Log_{i}");
                if (logMesh != null)
                {
                    go.AddComponent<MeshFilter>().sharedMesh = logMesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial = logMaterial;
                }
                var col = go.AddComponent<CapsuleCollider>();
                col.direction = 0;
                col.radius = logRadius;
                col.height = logLength;
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = logMass;
                rb.angularDamping = 0.3f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                go.SetActive(false);
                logs[i] = rb;
            }
            lastRelease = Time.time - interval * 0.5f;
        }

        private void OnEnable() => MagicWorld.WorldReset += StoreAll;
        private void OnDisable() => MagicWorld.WorldReset -= StoreAll;

        private void OnDestroy()
        {
            if (logs == null) return;
            for (int i = 0; i < logs.Length; i++) if (logs[i] != null) Destroy(logs[i].gameObject);
        }

        private void Update()
        {
            if (logs == null) return;
            float now = Time.time, dt = Time.deltaTime;
            for (int i = 0; i < logs.Length; i++)
            {
                var rb = logs[i];
                if (rb == null || !rb.gameObject.activeSelf) continue;
                still[i] = rb.linearVelocity.sqrMagnitude < 0.04f ? still[i] + dt : 0f;
                if (RollingFeederMath.ShouldRecycle(now - born[i], life, rb.position.y, transform.position.y - 20f, still[i], maxStill))
                    rb.gameObject.SetActive(false);
            }

            var cam = Camera.main;
            float distSqr = cam != null ? (cam.transform.position - transform.position).sqrMagnitude : 0f;
            if (!RollingFeederMath.ShouldRelease(now, lastRelease, interval, distSqr, wakeDistance)) return;
            lastRelease = now;
            Release(now);
        }

        /// <summary>Suelta un tronco ahora (si hay uno guardado). Lo usa tambien el smoke.</summary>
        public bool Release(float now)
        {
            if (logs == null) return false;
            for (int i = 0; i < logs.Length; i++)
            {
                var rb = logs[i];
                if (rb == null || rb.gameObject.activeSelf) continue;
                Vector3 dir = transform.TransformDirection(rollLocal);
                dir.y = 0f;
                dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : transform.forward;
                rb.transform.SetPositionAndRotation(transform.TransformPoint(releaseLocal), Quaternion.LookRotation(dir, Vector3.up));
                rb.gameObject.SetActive(true);
                rb.linearVelocity = dir * 0.6f;
                rb.angularVelocity = Vector3.zero;
                born[i] = now;
                still[i] = 0f;
                return true;
            }
            return false;
        }

        private void StoreAll()
        {
            if (logs == null) return;
            for (int i = 0; i < logs.Length; i++) if (logs[i] != null) logs[i].gameObject.SetActive(false);
            lastRelease = Time.time;
        }
    }
}
