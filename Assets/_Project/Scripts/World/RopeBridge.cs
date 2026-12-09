using UnityEngine;
using SpellSimulator.Player;
using SpellSimulator.Reactions;

namespace SpellSimulator.World
{
    /// <summary>
    /// Puente colgante (KI-205): arma en Play una fila de tablas con fisica entre dos anclajes, unidas por articulaciones que se
    /// hamacan con el viento, el agua o lo que cae encima, y que se cortan con un golpe fuerte (una roca pesada). El reinicio del
    /// mundo (<see cref="MagicWorld.WorldReset"/>) lo vuelve a armar entero. La escena solo guarda este componente y los postes:
    /// las tablas son de runtime. Si se pasa el tope de eslabones (<see cref="RopeMath"/>) las tablas quedan fijas (se puede pasar).
    ///
    /// puente18 (Tamara: «el puente aparece siempre tirado en el agua»): si una junta se corta SOLA (por fuerza, sin el golpe pesado de
    /// <see cref="PlankHit"/>) o una tabla se cae sin que nadie la corte, el puente se rearma FIJO (tablas cinematicas, se camina igual) y
    /// queda asi hasta salir del juego; en el log queda la causa (junta, fuerza y lo primero que toco cada tabla al armarse).
    /// </summary>
    [DisallowMultipleComponent]
    public class RopeBridge : MonoBehaviour
    {
        [SerializeField, Tooltip("Anclaje del lado A (local), a la altura del tablero.")] private Vector3 anchorA = new Vector3(0f, 0f, -3.5f);
        [SerializeField, Tooltip("Anclaje del lado B (local).")] private Vector3 anchorB = new Vector3(0f, 0f, 3.5f);
        [SerializeField, Tooltip("Caida del tablero en el medio (m).")] private float sag = 0.35f;
        [SerializeField, Tooltip("Ancho del tablero (m).")] private float width = 1.1f;
        [SerializeField, Tooltip("Largo aproximado de cada tabla (m).")] private float plankDepth = 0.5f;
        [SerializeField, Tooltip("Rendija entre tablas (m).")] private float gap = 0.04f;
        [SerializeField, Tooltip("Espesor de la tabla (m).")] private float thickness = 0.07f;
        [SerializeField, Tooltip("Masa de cada tabla (kg).")] private float plankMass = 5f;
        // Campo renombrado (antes breakForce = 9000, que no cortaba ni con 400 kg): asi el valor viejo guardado en la escena no pisa este.
        [SerializeField, Tooltip("Fuerza (N) que corta una articulacion: el peso propio (~2000 N de tension) y el jugador no llegan; una roca pesada que cae si.")]
        private float cutForce = 4500f;
        [SerializeField, Tooltip("Impulso (kg·m/s) de un golpe que suelta la tabla (roca pesada que cae). El jugador nunca corta.")]
        private float cutImpulse = RopeMath.DefaultCutImpulse;
        [SerializeField, Tooltip("Altura de la baranda de soga (m); 0 = sin baranda.")] private float railHeight = 0.85f;
        [SerializeField, Tooltip("Malla de una tabla (con sus dos parantes y tramos de baranda), a lo largo de +Z, centrada.")] private Mesh plankMesh;
        [SerializeField] private Material plankMaterial;

        /// <summary>Eslabones con fisica de todos los puentes y sogas (tope por plataforma).</summary>
        public static int LinksInUse { get; private set; }

        private Rigidbody[] planks;
        private ConfigurableJoint[] joints;   // joints[i] une la tabla i con la anterior (o el anclaje A); joints[n] une la ultima con B
        private bool counted;
        // puente18: el puente se rompio solo una vez; desde ahi se arma fijo (tambien despues de un reinicio del mundo).
        private bool fixedFallback;
        private bool rebuildPending;
        private bool cutByHit;
        private float builtAt;
        private float nextCheck;
        private Vector3[] restPositions;
        private string firstContactLog;

        /// <summary>puente18: el puente quedo fijo porque se rompio solo (lo lee el smoke).</summary>
        public bool FixedFallback => fixedFallback;

        public int PlankCount => planks != null ? planks.Length : 0;
        public bool Dynamic => counted;
        public Rigidbody Plank(int i) => planks[i];
        public Vector3 AnchorA => transform.TransformPoint(anchorA);
        public Vector3 AnchorB => transform.TransformPoint(anchorB);

        /// <summary>Articulaciones cortadas (Unity destruye la que pasa su <c>breakForce</c>).</summary>
        public int BrokenJoints
        {
            get
            {
                if (joints == null) return 0;
                int broken = 0;
                for (int i = 0; i < joints.Length; i++) if (joints[i] == null) broken++;
                return broken;
            }
        }

        private void OnEnable()
        {
            MagicWorld.WorldReset += Rebuild;
            Build();
        }

        private void OnDisable()
        {
            MagicWorld.WorldReset -= Rebuild;
            Clear();
        }

        /// <summary>Desarma y vuelve a armar el puente (reinicio del mundo).</summary>
        public void Rebuild()
        {
            Clear();
            Build();
        }

        private void Build()
        {
            if (!Application.isPlaying) return;
            Vector3 a = AnchorA, b = AnchorB;
            int n = RopeMath.PlankCount(Vector3.Distance(a, b), plankDepth);
            counted = !fixedFallback && RopeMath.FitsBudget(LinksInUse, n, PlatformDetector.IsVR);
            if (counted) LinksInUse += n;
            cutByHit = false;
            rebuildPending = false;
            builtAt = Time.time;
            nextCheck = Time.time + 1f;
            firstContactLog = null;
            restPositions = new Vector3[n];

            float length = RopeMath.PlankLength(a, b, n, gap);
            Vector3 along = b - a; along.y = 0f;
            Quaternion yaw = Quaternion.LookRotation(along.sqrMagnitude > 1e-6f ? along.normalized : transform.forward, Vector3.up);
            planks = new Rigidbody[n];
            joints = new ConfigurableJoint[n + 1];
            for (int i = 0; i < n; i++)
            {
                Vector3 back = RopeMath.JointPoint(a, b, sag, i, n), front = RopeMath.JointPoint(a, b, sag, i + 1, n);
                Vector3 center = (back + front) * 0.5f;   // en la cuerda: las juntas de cada borde coinciden con las de la vecina
                Quaternion rot = Quaternion.LookRotation(front - back, Vector3.up);
                if (Vector3.Dot(rot * Vector3.right, yaw * Vector3.right) < 0f) rot = yaw;
                var go = new GameObject($"{name}_Plank_{i}");
                go.transform.SetParent(transform, true);
                go.transform.SetPositionAndRotation(center, rot);
                go.transform.localScale = Vector3.one;
                if (plankMesh != null)
                {
                    go.AddComponent<MeshFilter>().sharedMesh = plankMesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial = plankMaterial;
                }
                var deck = go.AddComponent<BoxCollider>();
                deck.size = new Vector3(width, thickness, length);
                if (railHeight > 0f)
                    foreach (float side in new[] { -1f, 1f })
                    {
                        var rail = go.AddComponent<BoxCollider>();
                        rail.center = new Vector3(side * (width * 0.5f + 0.03f), railHeight * 0.5f, 0f);
                        rail.size = new Vector3(0.06f, railHeight, length + gap);
                    }
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = plankMass;
                rb.linearDamping = 0.2f;
                rb.angularDamping = 1.5f;
                rb.solverIterations = 12;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.isKinematic = !counted;
                planks[i] = rb;
                restPositions[i] = center;
                go.AddComponent<RopeBridgePlank>().Init(this, i);

                // Articulacion en el borde de atras: con la tabla anterior, o con el mundo en la primera. Los anclajes van a media cuerda
                // del tramo curvo (no del largo plano): asi la forma de reposo es la de la caida pedida y la cadena no queda tirante
                // (antes la cadena era mas corta que la curva, las juntas se estiraban y el medio caia 0,88 m en vez de 0,35).
                float half = Vector3.Distance(back, front) * 0.5f;
                joints[i] = Hinge(go, new Vector3(0f, 0f, -half), i == 0 ? null : planks[i - 1], back);
                if (i == n - 1) joints[n] = Hinge(go, new Vector3(0f, 0f, half), null, front);
            }
        }

        private ConfigurableJoint Hinge(GameObject go, Vector3 localAnchor, Rigidbody connected, Vector3 worldPoint)
        {
            if (!counted) return null;
            var j = go.AddComponent<ConfigurableJoint>();
            j.axis = Vector3.right;            // bisagra a lo ancho: el tablero se dobla y se hamaca
            j.secondaryAxis = Vector3.up;
            j.anchor = localAnchor;
            j.connectedBody = connected;
            if (connected == null)
            {
                j.autoConfigureConnectedAnchor = false;
                j.connectedAnchor = worldPoint;
            }
            j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked;
            j.angularXMotion = ConfigurableJointMotion.Limited;
            j.angularYMotion = ConfigurableJointMotion.Limited;
            j.angularZMotion = ConfigurableJointMotion.Limited;
            j.lowAngularXLimit = new SoftJointLimit { limit = -50f };
            j.highAngularXLimit = new SoftJointLimit { limit = 50f };
            j.angularYLimit = new SoftJointLimit { limit = 12f };   // vaiven de costado
            j.angularZLimit = new SoftJointLimit { limit = 18f };   // giro del tablero sobre el tramo
            j.breakForce = cutForce;
            j.breakTorque = cutForce;
            j.enableCollision = false;
            return j;
        }

        /// <summary>
        /// Un golpe en la tabla <paramref name="i"/> (lo avisa <see cref="RopeBridgePlank"/>): si es fuerte (<see cref="RopeMath.CutsPlank"/>) se
        /// cortan las dos sogas de esa tabla y cae con lo que tenga encima. El jugador, las otras tablas y lo cinematico no cortan.
        /// </summary>
        internal void PlankHit(int i, Collision collision)
        {
            // puente18: en el primer segundo se anota lo primero que toca cada tabla que no sea del puente (diagnostico si despues se rompe solo).
            if (counted && Time.time - builtAt < 1f && collision.collider != null && !collision.collider.transform.IsChildOf(transform)
                && (firstContactLog == null || firstContactLog.Length < 400))
                firstContactLog += $" tabla {i} toca {collision.collider.name} a {collision.relativeVelocity.magnitude:F1} m/s;";
            if (!counted || joints == null || i < 0 || i + 1 >= joints.Length) return;
            Rigidbody other = collision.rigidbody;
            if (other == null || other.isKinematic) return;
            if (other.GetComponent<RopeBridgePlank>() != null || other.GetComponentInParent<PlayerMovement>() != null) return;
            if (!RopeMath.CutsPlank(collision.relativeVelocity.magnitude, other.mass, cutImpulse)) return;
            cutByHit = true;
            if (joints[i] != null) Destroy(joints[i]);
            if (joints[i + 1] != null) Destroy(joints[i + 1]);
        }

        /// <summary>puente18: PhysX corto una junta de la tabla <paramref name="i"/> por fuerza (lo avisa <see cref="RopeBridgePlank"/>).</summary>
        internal void JointBrokeByForce(int i, float force)
        {
            if (!counted || fixedFallback) return;
            if (!RopeMath.BrokeOnItsOwn(true, cutByHit, 0f)) return;
            FallBackToFixed($"se corto sola una junta de la tabla {i} ({force:F0} N)");
        }

        private void FallBackToFixed(string why)
        {
            fixedFallback = true;
            rebuildPending = true;   // se rearma en Update (no dentro del paso de fisica que corto la junta)
            Debug.LogWarning($"[Puente] {name}: {why} a los {Time.time - builtAt:F1} s de armarse; queda fijo para que se pueda caminar." +
                (string.IsNullOrEmpty(firstContactLog) ? " Sin contactos al armarse." : " Al armarse:" + firstContactLog), this);
        }

        private void Update()
        {
            if (rebuildPending)
            {
                Rebuild();
                return;
            }
            // Cada medio segundo (sin allocations): una tabla que cayo lejos de su lugar sin que nadie la corte tambien cuenta como roto solo.
            if (!counted || fixedFallback || planks == null || restPositions == null || Time.time < nextCheck) return;
            nextCheck = Time.time + 0.5f;
            float worst = 0f;
            for (int i = 0; i < planks.Length; i++)
                if (planks[i] != null) worst = Mathf.Max(worst, restPositions[i].y - planks[i].position.y);
            if (RopeMath.BrokeOnItsOwn(false, cutByHit, worst)) FallBackToFixed($"una tabla cayo {worst:F1} m sin que nadie la corte");
        }

        private void Clear()
        {
            if (counted) LinksInUse = Mathf.Max(0, LinksInUse - PlankCount);
            counted = false;
            if (planks != null)
                for (int i = 0; i < planks.Length; i++)
                    if (planks[i] != null)
                    {
                        // puente18: se apaga ya (Destroy espera al fin del cuadro): las tablas nuevas nacen en el mismo lugar y no se empujan con las viejas.
                        planks[i].gameObject.SetActive(false);
                        Destroy(planks[i].gameObject);
                    }
            planks = null;
            joints = null;
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 a = AnchorA, b = AnchorB;
            Gizmos.color = new Color(0.6f, 0.4f, 0.2f);
            for (int i = 0; i < 16; i++) Gizmos.DrawLine(RopeMath.PointAt(a, b, sag, i / 16f), RopeMath.PointAt(a, b, sag, (i + 1) / 16f));
        }
    }
}
