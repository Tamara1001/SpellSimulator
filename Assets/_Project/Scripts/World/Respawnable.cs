using UnityEngine;
using SpellSimulator.World.Map;

namespace SpellSimulator.World
{
    /// <summary>
    /// Devuelve el objeto a su pose inicial si cae fuera del mundo o si se pide un reinicio (modo Libre).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Respawnable : MonoBehaviour
    {
        [SerializeField, Tooltip("Altura (m) por debajo de la cual el objeto vuelve a su lugar.")]
        private float killHeight = -8f;

        // Revision barata (cada 0.5 s, sin allocations) de objetos que atravesaron el terreno o se alejaron demasiado.
        private const float CheckPeriod = 0.5f;
        private const float MaxDistance = 150f;
        private const float TowerRadius = 9f;
        private const float GroundMargin = 1.5f;
        /// <summary>Motivo por defecto de <see cref="Respawn"/> (reinicio del mundo): no se registra.</summary>
        public const string WorldResetReason = "reinicio del mundo";

        private static readonly System.Collections.Generic.List<Interfaces.IResettable> resettables = new System.Collections.Generic.List<Interfaces.IResettable>();

        private Rigidbody rb;
        private Net.NetBody netBody;
        private Vector3 startPosition;
        private Quaternion startRotation;
        private float nextLostCheck;

        // auditoria-quickwins (#5): los revisa en ronda WorldFixedTicker (antes, un FixedUpdate por cuerpo y por paso de física).
        private static readonly System.Collections.Generic.List<Respawnable> registered = new System.Collections.Generic.List<Respawnable>(320);

        /// <summary>Reposicionables activos y habilitados (alta en OnEnable, baja en OnDisable). Lo recorre <see cref="WorldFixedTicker"/>.</summary>
        internal static System.Collections.Generic.List<Respawnable> Registered => registered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => registered.Clear();

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            // Deteccion continua solo en lo chico (lapices, piedras), que si atraviesa el piso al chocar fuerte; en el visor, la especulativa
            // (auditoria-quickwins #4: antes ContinuousDynamic en los ~277 cuerpos, cajas y lienzos grandes incluidos).
            rb.collisionDetectionMode = CcdPolicy.For(rb.collisionDetectionMode, CcdPolicy.SizeOf(gameObject), Player.PlatformDetector.IsVR);
            startPosition = transform.position;
            startRotation = transform.rotation;
        }

        private void OnEnable()
        {
            if (!registered.Contains(this)) registered.Add(this);
            WorldFixedTicker.Ensure();
        }

        private void OnDisable() => registered.Remove(this);

        /// <summary>Lo que antes hacía FixedUpdate: altura mínima en cada visita y «perdido» cada <see cref="CheckPeriod"/>.</summary>
        internal void Check(float now)
        {
            // mpbarrido25d: en un cliente los cuerpos compartidos los mueve el anfitrión (y él los devuelve si se pierden); si no, un instante
            // bajo el terreno por la interpolación lo devolvía a su lugar (y le borraba el lienzo) solo en esta máquina.
            if (Net.NetCast.IsClientOnly)
            {
                // NetWorld agrega el NetBody en runtime: se busca hasta encontrarlo y después se usa el guardado (antes, un TryGetComponent
                // por cuerpo y por paso de física en cada cliente).
                if (netBody == null) TryGetComponent(out netBody);
                if (netBody != null) return;
            }
            if (rb.position.y < killHeight)
            {
                Respawn("cayo por debajo de la altura minima");
                return;
            }
            if (now < nextLostCheck) return;
            nextLostCheck = now + CheckPeriod;
            if (IsLost(rb.position)) Respawn("se considera perdido (lejos del origen o bajo el terreno)");
        }

        /// <summary>
        /// Perdido: a mas de MaxDistance del origen, o por debajo del terreno fuera de la torre (dentro de la torre el piso
        /// esta por encima del terreno, asi que ahi no se compara).
        /// </summary>
        private static bool IsLost(Vector3 p)
        {
            if (p.sqrMagnitude > MaxDistance * MaxDistance) return true;
            float dx = p.x - ValleyShape.TowerCenter.x;
            float dz = p.z - ValleyShape.TowerCenter.y;
            if (dx * dx + dz * dz <= TowerRadius * TowerRadius) return false;
            return p.y < ValleyShape.Height(p.x, p.z) - GroundMargin;
        }

        public void Respawn(string reason = WorldResetReason)
        {
            // El reinicio del mundo mueve a todos los objetos a la vez: una línea por objeto (con su stack) llenaba el
            // Editor.log a ~90 KB/s en los harness que reinician en cada intento. Solo se registran las caídas al vacío.
            if (!ReferenceEquals(reason, WorldResetReason)) Debug.Log($"[Respawnable] {name} vuelve a su lugar: {reason} (pos {rb.position})", this);
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            rb.position = startPosition;
            rb.rotation = startRotation;
            transform.SetPositionAndRotation(startPosition, startRotation);
            Rendering.MotionVectorReset.Reset(gameObject); // spacewarp: saltó, sin estela en el cuadro inventado
            // Todos los componentes con estado propio (lienzo, cuaderno con paginas, estampa...).
            GetComponents(resettables);
            for (int i = 0; i < resettables.Count; i++) resettables[i].ResetToInitial();
        }

        /// <summary>
        /// Reinicia los objetos reposicionables de la escena. Los cinematicos (herramientas en la mano, el jugador)
        /// no se tocan: el reinicio no te saca lo que tenes agarrado.
        /// </summary>
        public static void RespawnAll()
        {
            FarFreeze.ThawAll();   // optim27a (F1): lo congelado por lejanía es cinemático, pero sí vuelve a su lugar
            foreach (var r in FindObjectsByType<Respawnable>(FindObjectsSortMode.None))
            {
                if (r.rb == null || IsHeldByPlayer(r.transform)) continue;
                r.Respawn();
            }
        }

        /// <summary>Lo que cuelga de la camara o del jugador (manos, herramienta en la mano) no se reinicia.</summary>
        private static bool IsHeldByPlayer(Transform t) => Player.PlayerHeld.IsAttachedToAnyPlayer(t);
    }
}
