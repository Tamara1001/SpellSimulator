using UnityEngine;
using SpellSimulator.Compiler;
using SpellSimulator.Core;
using SpellSimulator.Output;
using SpellSimulator.Player;
using SpellSimulator.Reactions;

namespace SpellSimulator.World
{
    /// <summary>
    /// Puente colgante (KI-205): arma en Play una fila de tablas entre dos anclajes. El reinicio del mundo (<see cref="MagicWorld.WorldReset"/>)
    /// lo vuelve a armar entero. La escena solo guarda este componente y los postes: las tablas son de runtime.
    ///
    /// puente25 (Tamara: «sigue medio roto, llega a tocar el agua, se tambalea raro y no se puede caminar normal»): las tablas son
    /// CINEMATICAS y siguen una curva calculada (<see cref="BridgeSwayMath"/>). Ya no es una cadena de juntas: el cuerpo del jugador
    /// empujaba tablas de 5 kg, el solver las sacudia y entre tabla y tabla quedaban escalones. Ahora el tablero:
    /// <list type="bullet">
    /// <item>cuelga poco (<see cref="BridgeSwayMath.RestSag"/>) y nunca baja de <see cref="BridgeSwayMath.LowestDeck"/>;</item>
    /// <item>se hunde suave bajo quien camina (la carga sigue al jugador local) y rebota apenas, y se hamaca un poco de costado;</item>
    /// <item>tiene la cara de arriba continua: las tablas se tocan sobre la curva y sus colliders se pisan (sin rendijas ni escalones).</item>
    /// </list>
    /// Un golpe fuerte (<see cref="RopeMath.CutsPlank"/>: una roca pesada que cae) sigue cortando la tabla, que cae con lo que tenga encima;
    /// un golpe mas chico la hamaca. El jugador nunca corta.
    /// </summary>
    [DisallowMultipleComponent]
    public class RopeBridge : MonoBehaviour
    {
        [SerializeField, Tooltip("Anclaje del lado A (local), a la altura del tablero.")] private Vector3 anchorA = new Vector3(0f, 0f, -3.5f);
        [SerializeField, Tooltip("Anclaje del lado B (local).")] private Vector3 anchorB = new Vector3(0f, 0f, 3.5f);
        [SerializeField, Tooltip("Caida del tablero en el medio, en reposo (m).")] private float sag = BridgeSwayMath.RestSag;
        [SerializeField, Tooltip("Ancho del tablero (m).")] private float width = 1.1f;
        [SerializeField, Tooltip("Largo aproximado de cada tabla (m).")] private float plankDepth = 0.5f;
        [SerializeField, Tooltip("Rendija visible entre tablas (m); los colliders la cubren.")] private float gap = 0.04f;
        [SerializeField, Tooltip("Espesor de la tabla (m).")] private float thickness = 0.07f;
        [SerializeField, Tooltip("Masa de una tabla cortada que cae (kg).")] private float plankMass = 5f;
        [SerializeField, Tooltip("Impulso (kg·m/s) de un golpe que suelta la tabla (roca pesada que cae). El jugador nunca corta.")]
        private float cutImpulse = RopeMath.DefaultCutImpulse;
        [SerializeField, Tooltip("Altura de la baranda de soga (m); 0 = sin baranda.")] private float railHeight = 0.85f;
        [SerializeField, Tooltip("Malla de una tabla (con sus dos parantes y tramos de baranda), a lo largo de +Z, centrada.")] private Mesh plankMesh;
        [SerializeField] private Material plankMaterial;

        private Rigidbody[] planks;
        private bool[] cut;
        private int cutCount;
        private float dip, dipVel, loadT = 0.5f, sway, swayVel;
        private bool playerOn;
        private float windSpeed;

        public int PlankCount => planks != null ? planks.Length : 0;
        /// <summary>Armado y animado (antes: con juntas fisicas). Lo lee el smoke.</summary>
        public bool Dynamic => planks != null;
        public Rigidbody Plank(int i) => planks[i];
        public Vector3 AnchorA => transform.TransformPoint(anchorA);
        public Vector3 AnchorB => transform.TransformPoint(anchorB);
        /// <summary>Caida de reposo (m) al medio.</summary>
        public float Sag => sag;
        /// <summary>Hundimiento actual (m) bajo la carga.</summary>
        public float Dip => dip;
        /// <summary>Vaiven de costado actual (m) al medio.</summary>
        public float Sway => sway;
        /// <summary>Viento de costado (m/s) que sopla sobre el tablero ahora.</summary>
        public float WindSpeed => windSpeed;
        /// <summary>El jugador local esta sobre el tablero.</summary>
        public bool PlayerOn => playerOn;

        /// <summary>Tablas cortadas por un golpe (antes, juntas cortadas: el smoke lo sigue leyendo con este nombre).</summary>
        public int BrokenJoints => cutCount;

        /// <summary>Altura (m) de la cara de arriba mas baja de las tablas sin cortar (para el smoke: el agua queda abajo).</summary>
        public float LowestDeckY
        {
            get
            {
                float low = float.PositiveInfinity;
                if (planks == null) return low;
                for (int i = 0; i < planks.Length; i++)
                {
                    if (planks[i] == null || cut[i]) continue;
                    Transform p = planks[i].transform;
                    low = Mathf.Min(low, (p.position + p.up * (thickness * 0.5f)).y);
                }
                return low;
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
            dip = dipVel = sway = swayVel = 0f;
            loadT = 0.5f;
            playerOn = false;
            cutCount = 0;

            float length = RopeMath.PlankLength(a, b, n, gap);
            planks = new Rigidbody[n];
            cut = new bool[n];
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject($"{name}_Plank_{i}");
                go.transform.SetParent(transform, true);
                go.transform.localScale = Vector3.one;
                if (plankMesh != null)
                {
                    go.AddComponent<MeshFilter>().sharedMesh = plankMesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial = plankMaterial;
                }
                // El collider cubre la rendija (se pisa con el de la vecina): la cara de arriba queda continua para el cuerpo del jugador.
                var deck = go.AddComponent<BoxCollider>();
                // puente25b (KI-244): AddComponent ajusta el collider a la malla de la tabla (que incluye los parantes de la baranda), y deja el
                // centro 0,42 m arriba: el tablero sólido quedaba a la altura de la rodilla y frenaba al jugador en la tabla 0. Centro explícito.
                deck.center = Vector3.zero;
                deck.size = new Vector3(width, thickness, length + gap * 2f);
                if (railHeight > 0f)
                    foreach (float side in new[] { -1f, 1f })
                    {
                        var rail = go.AddComponent<BoxCollider>();
                        rail.center = new Vector3(side * (width * 0.5f + 0.03f), railHeight * 0.5f, 0f);
                        rail.size = new Vector3(0.06f, railHeight, length + gap);
                    }
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = plankMass;
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                planks[i] = rb;
                go.AddComponent<RopeBridgePlank>().Init(this, i);
            }
            Pose(true);
        }

        private void FixedUpdate()
        {
            if (planks == null) return;
            float dt = Time.fixedDeltaTime;
            playerOn = LocalPlayerOnDeck(out float playerT, out float lateral);
            if (playerOn) loadT = playerT;
            BridgeSwayMath.Spring(ref dip, ref dipVel, playerOn ? BridgeSwayMath.LoadDip : 0f, BridgeSwayMath.DipOmega, BridgeSwayMath.DipZeta, dt);
            BridgeSwayMath.ClampDip(ref dip, ref dipVel);
            windSpeed = LateralWind();
            float swayTarget = (playerOn ? BridgeSwayMath.SwayTarget(lateral) : 0f) + BridgeSwayMath.Ambient(Time.time) + BridgeSwayMath.WindSwayTarget(windSpeed, Time.time);
            BridgeSwayMath.Spring(ref sway, ref swayVel, swayTarget, BridgeSwayMath.SwayOmega, BridgeSwayMath.SwayZeta, dt);
            BridgeSwayMath.ClampSway(ref sway, ref swayVel, BridgeSwayMath.MaxWindSway);
            Pose(false);
        }

        /// <summary>Pone cada tabla sin cortar en su lugar de la curva (cara de arriba sobre la curva). Sin allocations.</summary>
        private void Pose(bool snap)
        {
            Vector3 a = AnchorA, b = AnchorB;
            Vector3 side = SideAxis(a, b);
            int n = planks.Length;
            for (int i = 0; i < n; i++)
            {
                if (cut[i] || planks[i] == null) continue;
                float t0 = i / (float)n, t1 = (i + 1) / (float)n;
                Vector3 back = BridgeSwayMath.DeckPoint(a, b, side, sag, t0, dip, loadT, sway);
                Vector3 front = BridgeSwayMath.DeckPoint(a, b, side, sag, t1, dip, loadT, sway);
                Vector3 dir = front - back;
                Vector3 up = Quaternion.AngleAxis(BridgeSwayMath.Roll((t0 + t1) * 0.5f, sway), dir) * Vector3.up;
                Quaternion rot = Quaternion.LookRotation(dir, up);
                Vector3 center = (back + front) * 0.5f - rot * Vector3.up * (thickness * 0.5f);
                Rigidbody rb = planks[i];
                if (snap)
                {
                    rb.transform.SetPositionAndRotation(center, rot);
                    rb.position = center;
                    rb.rotation = rot;
                }
                else
                {
                    rb.MovePosition(center);
                    rb.MoveRotation(rot);
                }
            }
        }

        /// <summary>
        /// fisica30: viento (m/s, con signo) que sopla de costado sobre el tablero, de los hechizos de viento vivos. Se prueban varios puntos
        /// del tablero y vale el de mayor viento. Sin allocations; sin hechizos de viento no recorre nada.
        /// </summary>
        /// <summary>Puntos del tablero donde se prueba el viento (un chorro angosto solo toca alguno) y altura sobre la cara de arriba (m, a media baranda).</summary>
        private const int WindSamples = 5;
        private const float WindSampleHeight = 0.4f;

        private float LateralWind()
        {
            var fields = MagicField.Active;
            if (fields.Count == 0) return 0f;
            Vector3 a = AnchorA, b = AnchorB;
            Vector3 side = SideAxis(a, b);
            float best = 0f;
            for (int f = 0; f < fields.Count; f++)
            {
                var field = fields[f];
                if (field == null || field.Element != ElementType.Wind) continue;
                for (int k = 1; k <= WindSamples; k++)
                {
                    Vector3 p = RopeMath.PointAt(a, b, sag, k / (float)(WindSamples + 1)) + Vector3.up * WindSampleHeight;
                    float lateralWind = Vector3.Dot(field.WindVelocityAt(p), side);
                    if (Mathf.Abs(lateralWind) > Mathf.Abs(best)) best = lateralWind;
                }
            }
            return best;
        }

        private Vector3 SideAxis(Vector3 a, Vector3 b)
        {
            Vector3 along = b - a;
            along.y = 0f;
            if (along.sqrMagnitude < 1e-6f) return transform.right;
            return Vector3.Cross(Vector3.up, along.normalized);
        }

        /// <summary>¿El jugador local esta parado sobre el tablero? Devuelve en que fraccion del tramo y cuanto se corre del eje.</summary>
        private bool LocalPlayerOnDeck(out float t, out float lateral)
        {
            t = 0.5f;
            lateral = 0f;
            IPlayerContext player = PlayerRegistry.Local;
            if (player == null || player.Root == null) return false;
            Vector3 a = AnchorA, b = AnchorB, p = player.Root.position;
            Vector3 ab = b - a;
            float len2 = ab.sqrMagnitude;
            if (len2 < 1e-6f) return false;
            t = Vector3.Dot(p - a, ab) / len2;
            if (t <= 0f || t >= 1f) return false;
            lateral = Vector3.Dot(p - a, SideAxis(a, b));
            if (Mathf.Abs(lateral) > width * 0.5f + 0.2f) return false;
            float above = p.y - BridgeSwayMath.DeckPoint(a, b, Vector3.zero, sag, t, dip, loadT, 0f).y;
            return above > -0.3f && above < 2.5f;
        }

        /// <summary>
        /// Un golpe en la tabla <paramref name="i"/> (lo avisa <see cref="RopeBridgePlank"/>): si es fuerte (<see cref="RopeMath.CutsPlank"/>) la
        /// tabla se suelta y cae con lo que tenga encima; si no, hamaca el tablero donde pego. El jugador, las tablas y lo cinematico no cuentan.
        /// </summary>
        internal void PlankHit(int i, Collision collision)
        {
            if (planks == null || i < 0 || i >= planks.Length || cut[i]) return;
            Rigidbody other = collision.rigidbody;
            if (other == null || other.isKinematic) return;
            if (other.GetComponent<RopeBridgePlank>() != null || other.GetComponentInParent<PlayerMovement>() != null) return;
            float speed = collision.relativeVelocity.magnitude;
            // mpbarrido25: en red no se cortan tablas (no se sincronizan: el cliente caminaba sobre una tabla que en el anfitrión ya había caído).
            if (!Net.NetSession.InRoom && RopeMath.CutsPlank(speed, other.mass, cutImpulse))
            {
                Cut(i);
                return;
            }
            if (!playerOn) loadT = (i + 0.5f) / planks.Length;
            dipVel += BridgeSwayMath.ImpactKick(speed * other.mass);
        }

        private void Cut(int i)
        {
            cut[i] = true;
            cutCount++;
            Rigidbody rb = planks[i];
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        private void Clear()
        {
            if (planks != null)
                for (int i = 0; i < planks.Length; i++)
                    if (planks[i] != null)
                    {
                        // puente18: se apaga ya (Destroy espera al fin del cuadro): las tablas nuevas nacen en el mismo lugar y no se empujan con las viejas.
                        planks[i].gameObject.SetActive(false);
                        Destroy(planks[i].gameObject);
                    }
            planks = null;
            cut = null;
            cutCount = 0;
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 a = AnchorA, b = AnchorB;
            Gizmos.color = new Color(0.6f, 0.4f, 0.2f);
            for (int i = 0; i < 16; i++) Gizmos.DrawLine(RopeMath.PointAt(a, b, sag, i / 16f), RopeMath.PointAt(a, b, sag, (i + 1) / 16f));
        }
    }
}
