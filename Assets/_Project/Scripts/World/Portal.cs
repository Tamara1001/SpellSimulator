using System;
using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Core;
using SpellSimulator.Interfaces;
using SpellSimulator.Player;

namespace SpellSimulator.World
{
    /// <summary>Estados de un portal. Dormant -> Charging -> Open -> Cooldown -> Dormant.</summary>
    public enum PortalState { Dormant, Charging, Open, Cooldown }

    /// <summary>
    /// Portal de runas. Cada portal tiene una IDENTIDAD (1 sigilo + 2 signos, portals.json) grabada en el propio portal. Para
    /// viajar se marca con los anillos del portal en el que se esta (<see cref="PortalDials"/>, o en una placa si tiene) la identidad del portal DESTINO: el portal de origen carga y se
    /// abre hacia el destino (y el destino se abre de vuelta) durante <c>openSeconds</c>. Para viajar hay que ATRAVESAR el portal
    /// abierto (volumen de cruce, <see cref="PortalGate"/>), no basta con estar cerca.
    ///
    /// La placa lleva un PortalPlate (ISealTrigger): cerrar el anillo deja el sello Armado y NO lo lanza. El portal lo lee con
    /// SpellCaster.ReadSeal; si coincide con una identidad abre la ruta, y si no, dispara el hechizo normal (SpellCaster.Trigger).
    ///
    /// Una ruta es un par mutuo (origen, destino): ambos se abren y se cierran juntos. Abrir otra ruta hacia el mismo destino, o
    /// reabrir el origen, cancela la anterior. Pensado para multijugador: el estado es una maquina simple (<see cref="State"/>) y
    /// sus cambios, rutas y viajes son eventos estaticos publicos. Hoy viaja el jugador local; un servidor reemplazaria OnCross.
    ///
    /// Objetos (tanda portales-objetos): un Rigidbody suelto cuyo centro cruza el disco abierto sale por el frente del destino con
    /// su velocidad y orientacion relativas al portal (<see cref="PortalTransitMath"/>). No viajan los cuerpos quietos (cinematicos:
    /// lo que esta en un exhibidor, fijado o es parte del portal), lo que alguien sostiene (mano, movedor, Holdable) ni lo que va
    /// unido con un Joint. En red lo decide el anfitrion y avisa con <see cref="BodyTraveled"/>.
    /// </summary>
    public class Portal : MonoBehaviour
    {
        [SerializeField] private string id;
        [SerializeField] private DrawingCanvas plate;
        [SerializeField] private Transform arrival;
        [SerializeField] private Transform effectAnchor;
        [SerializeField] private Collider crossTrigger;
        [SerializeField, Tooltip("portals.json. Si falta, el editor lo busca por ruta; en un build hay que asignarlo.")]
        private TextAsset recipesAsset;

        [Header("Tiempos (s)")]
        [SerializeField] private float chargeSeconds = 1.5f;
        [SerializeField] private float openSeconds = 30f;
        [SerializeField] private float cooldownSeconds = 3f;

        [Header("Viaje")]
        [SerializeField, Tooltip("Segundos sin poder volver a viajar tras un cruce (evita rebotar).")] private float travelerCooldown = 2f;
        [SerializeField, Tooltip("Elevacion (m) sobre el punto de llegada para no quedar clavado en el piso.")] private float arrivalLift = 0.1f;
        [SerializeField] private float minConfidence = PortalMath.DefaultMinConfidence;

        private static readonly List<Portal> all = new List<Portal>(8);
        private static PortalRecipes sharedRecipes;

        /// <summary>Si es mayor que 0, reemplaza el tiempo abierto de todos los portales (pruebas del harness).</summary>
        public static float OpenSecondsOverride;

        /// <summary>Portales activos en la escena (solo lectura, para pruebas y VFX).</summary>
        public static IReadOnlyList<Portal> All => all;

        /// <summary>Un jugador cruzo: (origen, destino).</summary>
        public static event Action<Portal, Portal> Traveled;

        /// <summary>
        /// Un objeto viajo: (origen, destino, cuerpo), ya en su lugar de llegada con la velocidad nueva. Gancho para la red
        /// (multiplayer4: mandar el salto a los clientes sin interpolar el camino), sonido y efectos. Solo lo dispara quien manda
        /// (anfitrion o juego sin red).
        /// </summary>
        public static event Action<Portal, Portal, Rigidbody> BodyTraveled;

        /// <summary>Un portal cambio de estado (para animacion, luz, sonido y red).</summary>
        public static event Action<Portal> StateChanged;

        /// <summary>Una ruta quedo abierta: (portal de origen, portal de destino).</summary>
        public static event Action<Portal, Portal> RouteOpened;

        public string Id => id;
        public string DisplayName => Definition != null && !string.IsNullOrEmpty(Definition.DisplayName) ? Definition.DisplayName : id;
        public PortalState State { get; private set; } = PortalState.Dormant;
        public bool IsOpen => State == PortalState.Open;
        public DrawingCanvas Plate => plate;
        public Transform Arrival => arrival;
        public Collider CrossTrigger => crossTrigger;
        public Transform EffectAnchor => effectAnchor != null ? effectAnchor : transform;

        /// <summary>Hacia donde lleva ahora (null si esta cerrado). En el portal de vuelta es el portal que abrio la ruta.</summary>
        public Portal Destination { get; private set; }
        public string DestinationId => Destination != null ? Destination.id : null;

        /// <summary>Identidad de este portal leida de los datos por id (vacia si no esta en portals.json).</summary>
        public PortalIdentity Identity => Definition != null ? Definition.Identity : default;

        private float EffectiveOpenSeconds => OpenSecondsOverride > 0f ? OpenSecondsOverride : openSeconds;

        /// <summary>Segundos que le quedan abierto (0 si no esta Open).</summary>
        public float OpenSecondsLeft => State == PortalState.Open ? Mathf.Max(0f, EffectiveOpenSeconds - (GameClock.Time - stateStart)) : 0f;

        /// <summary>
        /// Avance del estado actual para la animacion: Charging 0 a 1; Open 1 a 0 (tiempo restante); Cooldown 0 a 1; Dormant 0.
        /// </summary>
        public float Progress01
        {
            get
            {
                float elapsed = GameClock.Time - stateStart;
                switch (State)
                {
                    case PortalState.Charging: return Mathf.Clamp01(elapsed / Mathf.Max(chargeSeconds, 1e-3f));
                    case PortalState.Open: return 1f - Mathf.Clamp01(elapsed / Mathf.Max(EffectiveOpenSeconds, 1e-3f));
                    case PortalState.Cooldown: return Mathf.Clamp01(elapsed / Mathf.Max(cooldownSeconds, 1e-3f));
                    default: return 0f;
                }
            }
        }

        private SpellCaster caster;
        private PortalDefinition definition;
        private float stateStart;
        private bool evaluatePending;
        private bool isOrigin;
        private PlayerMovement player;
        private Rigidbody playerBody;

        private PortalDefinition Definition
        {
            get
            {
                if (definition == null && !string.IsNullOrEmpty(id))
                    definition = EnsureRecipes(recipesAsset).Find(id);
                return definition;
            }
        }

        /// <summary>Reemplaza el catalogo compartido (pruebas y harness).</summary>
        public static void SetRecipes(PortalRecipes recipes) => sharedRecipes = recipes;

        /// <summary>Portal con ese id, o null.</summary>
        public static Portal Find(string portalId)
        {
            if (string.IsNullOrEmpty(portalId)) return null;
            for (int i = 0; i < all.Count; i++)
                if (all[i].id == portalId) return all[i];
            return null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            all.Clear();
            sharedRecipes = null;
            Traveled = null;
            BodyTraveled = null;
            StateChanged = null;
            RouteOpened = null;
            OpenSecondsOverride = 0f;
            PortalTravelerCooldowns.Clear();
            PortalBodyCooldowns.Clear();
        }

        private static PortalRecipes EnsureRecipes(TextAsset asset)
        {
            if (sharedRecipes != null) return sharedRecipes;
#if UNITY_EDITOR
            if (asset == null) asset = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(PortalRecipes.AssetPath);
#endif
            if (asset == null) return PortalRecipes.Empty; // sin cachear: puede asignarse despues
            sharedRecipes = PortalRecipes.Load(asset.text);
            return sharedRecipes;
        }

        /// <summary>Compatibilidad con el builder anterior (sin volumen de cruce: ese portal no se puede atravesar).</summary>
        [Obsolete("Usar la sobrecarga con crossTrigger.")]
        public void Configure(string portalId, DrawingCanvas portalPlate, Transform arrivalPoint, Transform anchor)
            => Configure(portalId, portalPlate, arrivalPoint, anchor, null);

        /// <summary>
        /// Lo llama el builder: id, placa de dibujo, punto de llegada (mira hacia afuera), ancla del efecto y el volumen de cruce
        /// (un Collider en el disco del portal; se fuerza a trigger y se le agrega un PortalGate).
        /// </summary>
        public void Configure(string portalId, DrawingCanvas portalPlate, Transform arrivalPoint, Transform anchor, Collider crossVolume)
        {
            id = portalId;
            plate = portalPlate;
            arrival = arrivalPoint;
            effectAnchor = anchor;
            crossTrigger = crossVolume;
            definition = null;
#if UNITY_EDITOR
            if (recipesAsset == null) recipesAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(PortalRecipes.AssetPath);
#endif
            if (Application.isPlaying && isActiveAndEnabled) Hook();
        }

        private void Awake()
        {
            // Ningun hechizo destruye un portal ni deja sin apoyo lo que tiene cerca (Wall Breaker, MeshBreaker).
            if (!TryGetComponent<Indestructible>(out _)) gameObject.AddComponent<Indestructible>();
        }

        private void OnEnable()
        {
            if (!all.Contains(this)) all.Add(this);
            Hook();
        }

        private void OnDisable()
        {
            if (State != PortalState.Dormant && State != PortalState.Cooldown) Release(this);
            all.Remove(this);
            if (caster != null) caster.SealPhaseChanged -= OnSealPhaseChanged;
            caster = null;
        }

        /// <summary>Marca la placa como disparada, prepara el volumen de cruce y se suscribe al caster (idempotente).</summary>
        private void Hook()
        {
            if (plate != null && plate.GetComponentInParent<ISealTrigger>() == null)
                plate.gameObject.AddComponent<PortalPlate>();
            if (crossTrigger != null)
            {
                crossTrigger.isTrigger = true;
                PortalGate gate = crossTrigger.GetComponent<PortalGate>();
                if (gate == null) gate = crossTrigger.gameObject.AddComponent<PortalGate>();
                gate.Bind(this);
            }
            if (caster == null) caster = FindFirstObjectByType<SpellCaster>();
            if (caster == null) return;
            caster.SealPhaseChanged -= OnSealPhaseChanged;
            caster.SealPhaseChanged += OnSealPhaseChanged;
        }

        private void OnSealPhaseChanged(DrawingCanvas canvas, SealPhase phase)
        {
            // No se resuelve aca: SpellCaster esta a mitad de su cambio de fase (y otros oyentes aun no la vieron).
            if (canvas == plate && phase == SealPhase.Armed) evaluatePending = true;
        }

        private void Update()
        {
            if (caster == null && plate != null) Hook();
            if (Net.NetCast.IsClientOnly) return; // en red solo el anfitrion abre y cierra portales; los clientes reciben el estado
            float elapsed = GameClock.Time - stateStart;
            switch (State)
            {
                case PortalState.Dormant:
                    if (evaluatePending) Evaluate();
                    break;
                case PortalState.Charging:
                    if (elapsed >= chargeSeconds)
                    {
                        Enter(PortalState.Open);
                        if (isOrigin && Destination != null) RouteOpened?.Invoke(this, Destination);
                    }
                    break;
                case PortalState.Open:
                    if (elapsed >= EffectiveOpenSeconds) Release(this);
                    else if (evaluatePending) Evaluate(); // abierto a otro destino: se puede reabrir con uno nuevo
                    break;
                case PortalState.Cooldown:
                    if (elapsed >= cooldownSeconds) Enter(PortalState.Dormant);
                    break;
            }
        }

        private void Evaluate()
        {
            evaluatePending = false;
            if (plate == null || caster == null || caster.GetPhase(plate) != SealPhase.Armed) return;

            PortalRecipes recipes = EnsureRecipes(recipesAsset);
            if (caster.ReadSeal(plate, out PortalReading reading))
            {
                int index = PortalMath.BestMatch(recipes.Identities, reading, minConfidence);
                if (index >= 0)
                {
                    string targetId = recipes.Portals[index].Id;
                    if (targetId == id)
                    {
                        Hud.Notify("portal", "Ya estas en ese portal", 2f);
                        ConsumePlate();
                        return;
                    }
                    Portal target = Find(targetId);
                    if (target == null || target.arrival == null)
                    {
                        Hud.Notify("portal", "El portal no responde", 3f);
                        ConsumePlate();
                        return;
                    }
                    ConsumePlate(); // la identidad se consumio: la placa queda limpia para el proximo uso
                    OpenRoute(this, target);
                    return;
                }
            }
            // No es la identidad de ningun portal: la placa se comporta como un lienzo cualquiera.
            caster.Trigger(plate);
        }

        private void ConsumePlate()
        {
            evaluatePending = false;
            if (plate == null) return;
            plate.Clear();
            if (caster != null) caster.OnSealEdited(plate);
        }

        /// <summary>Catálogo de portales (portals.json) que usa este portal.</summary>
        public PortalRecipes Recipes => EnsureRecipes(recipesAsset);

        /// <summary>
        /// Abre la ruta hacia <paramref name="target"/> sin pasar por la placa (lo usan los anillos, <see cref="PortalDials"/>).
        /// False si es el mismo portal o el destino no responde. En red, un cliente no abre: se lo pide al anfitrión (que valida que el
        /// portal esté libre y el jugador cerca) y devuelve true; el estado le llega después a todos.
        /// </summary>
        public bool RequestRoute(Portal target)
        {
            if (target == null || target == this) return false;
            if (Net.NetCast.IsClientOnly)
            {
                if (Net.NetWorld.Active == null) return false;
                Net.NetWorld.Active.RequestPortalOpen(this, target);
                return true;
            }
            if (target.arrival == null || !target.isActiveAndEnabled)
            {
                Hud.Notify("portal", "El portal no responde", 3f);
                return false;
            }
            OpenRoute(this, target);
            return true;
        }

        /// <summary>
        /// Abre la ruta origen -> destino (y destino -> origen). Cancela antes: la ruta del propio origen, cualquier otra ruta que
        /// ya llevara al destino y la ruta en la que estuviera el destino.
        /// </summary>
        private static void OpenRoute(Portal origin, Portal dest)
        {
            Release(origin);
            for (int i = 0; i < all.Count; i++)
            {
                Portal other = all[i];
                if (other != origin && other != dest && other.Destination == dest) Release(other);
            }
            Release(dest);

            origin.Destination = dest;
            dest.Destination = origin;
            origin.isOrigin = true;
            dest.isOrigin = false;
            origin.Enter(PortalState.Charging);
            dest.Enter(PortalState.Charging);
            Debug.Log($"[Portal] ruta {origin.id} -> {dest.id}");
        }

        /// <summary>Cierra el portal y, si la ruta era mutua, tambien su pareja. No hace nada si ya estaba cerrado.</summary>
        private static void Release(Portal portal)
        {
            if (portal == null || (portal.State != PortalState.Charging && portal.State != PortalState.Open)) return;
            Portal partner = portal.Destination;
            portal.Close();
            if (partner != null && partner.Destination == portal) partner.Close();
        }

        private void Close()
        {
            Destination = null;
            isOrigin = false;
            if (State == PortalState.Charging || State == PortalState.Open) Enter(PortalState.Cooldown);
        }

        private void Enter(PortalState next)
        {
            State = next;
            stateStart = GameClock.Time;
            Debug.Log($"[Portal] {id}: {next}", this);

            if (next == PortalState.Dormant && plate != null && caster != null && caster.GetPhase(plate) == SealPhase.Armed)
                evaluatePending = true; // alguien dibujo mientras estaba ocupado
            StateChanged?.Invoke(this);
            if (Net.NetWorld.Active != null) Net.NetWorld.Active.OnPortalState(this);
        }

        /// <summary>Segundos que lleva en el estado actual.</summary>
        public float SecondsInState => GameClock.Time - stateStart;
        public bool IsRouteOrigin => isOrigin;
        public float TravelerCooldown => travelerCooldown;

        /// <summary>Red: un cliente recibe del anfitrion el estado del portal (no decide nada por su cuenta).</summary>
        public void NetApply(PortalState state, Portal destination, bool origin, float elapsed)
        {
            bool routeOpened = state == PortalState.Open && origin && destination != null && (State != PortalState.Open || Destination != destination);
            State = state;
            Destination = destination;
            isOrigin = origin;
            stateStart = GameClock.Time - Mathf.Max(0f, elapsed);
            StateChanged?.Invoke(this);
            // Como en el anfitrión (Charging -> Open): los anillos y el tinte de los dos extremos se enteran de la ruta.
            if (routeOpened) RouteOpened?.Invoke(this, destination);
        }

        /// <summary>Red: el anfitrion autorizo el cruce de este jugador: se teletransporta a la llegada del portal de destino.</summary>
        public void NetTeleportLocal(Portal dest)
        {
            if (dest == null || !TeleportLocalPlayer(dest.arrival)) return;
            Debug.Log($"[Portal] {id} -> {dest.id}: cruce del jugador (autorizado por el anfitrion)", this);
            Traveled?.Invoke(this, dest);
        }

        /// <summary>
        /// Lleva al jugador local a la llegada de ESTE portal sin cruzar uno abierto (lo usa el mapa de la torre al presionar
        /// el rombo del portal). Mismo teletransporte que el cruce, con el enfriamiento de viaje del jugador para que no rebote
        /// si el portal esta abierto. No dispara <see cref="Traveled"/> (no hay portal de origen). False si no hay jugador local
        /// o el portal no tiene punto de llegada.
        /// </summary>
        public bool TeleportLocalPlayerHere()
        {
            if (!TeleportLocalPlayer(arrival)) return false;
            int ownerId = player.TryGetComponent(out IPlayerContext traveler) ? traveler.OwnerId : 0;
            PortalTravelerCooldowns.Mark(ownerId, GameClock.Time, travelerCooldown);
            Debug.Log($"[Portal] mapa -> {id}: viaje del jugador local", this);
            return true;
        }

        private bool TeleportLocalPlayer(Transform destination)
        {
            if (destination == null) return false;
            IPlayerContext local = PlayerRegistry.Local;
            PlayerMovement mover = local != null && local.Root != null ? local.Root.GetComponent<PlayerMovement>() : null;
            if (mover == null) return false;
            player = mover;
            playerBody = mover.GetComponent<Rigidbody>();
            Teleport(destination);
            return true;
        }

        /// <summary>mpbarrido25d: segundos que un cliente espera la respuesta del anfitrión antes de poder volver a intentar el cruce.</summary>
        private const float ClientCrossWait = 0.75f;

        /// <summary>Lo llama PortalGate cuando algo entra al volumen de cruce. Viaja si el portal esta Open y es el jugador.</summary>
        internal void OnCross(Collider other)
        {
            if (State != PortalState.Open || Destination == null || Destination.arrival == null) return;

            // El viajero se identifica por su contexto de jugador (PlayerRegistry); el enfriamiento es por jugador.
            PlayerMovement mover = other.GetComponentInParent<PlayerMovement>();
            if (mover == null) return;
            int ownerId = mover.TryGetComponent(out IPlayerContext traveler) ? traveler.OwnerId : 0;
            if (!PortalTravelerCooldowns.Ready(ownerId, GameClock.Time)) return;
            if (Net.NetCast.IsClientOnly)
            {
                // En red el cruce lo valida el anfitrion (portal abierto, cerca, enfriamiento de este jugador) y el contesta con la orden de teletransportarse.
                // No insistir mientras llega la respuesta. mpbarrido25d: espera corta (antes el enfriamiento entero): si el anfitrión lo rechaza
                // (por la latencia lo ve más lejos o el portal todavía no abierto), se puede volver a cruzar enseguida. El enfriamiento de
                // verdad lo marca la orden de teletransporte.
                PortalTravelerCooldowns.Mark(ownerId, GameClock.Time, Mathf.Min(travelerCooldown, ClientCrossWait));
                Net.NetWorld.Active.RequestPortalCross(this);
                return;
            }
            player = mover;
            playerBody = mover.GetComponent<Rigidbody>();

            Portal dest = Destination;
            Teleport(dest.arrival);
            PortalTravelerCooldowns.Mark(ownerId, GameClock.Time, travelerCooldown);
            Debug.Log($"[Portal] {id} -> {dest.id}: cruce del jugador", this);
            Traveled?.Invoke(this, dest);
        }

        /// <summary>
        /// Lo llama PortalGate en cada paso de fisica por cada collider dentro del volumen de cruce. Si el centro de un cuerpo suelto
        /// cruzo el disco en este paso, lo lleva al portal de destino. Sin allocations.
        /// </summary>
        internal void OnBodyStay(Collider other)
        {
            if (State != PortalState.Open || Destination == null || !Destination.IsOpen) return;
            if (other.isTrigger) return;
            Rigidbody body = other.attachedRigidbody;
            if (body == null || body.isKinematic) return;          // quietos: exhibidores, fijados, anillos del portal
            if (Net.NetCast.IsClientOnly) return;                   // en red lo decide el anfitrion (NetBody lo sincroniza)
            if (!PortalBodyCooldowns.Ready(body.GetInstanceID(), GameClock.Time)) return;
            if (!TryFrame(out PortalFrame from)) return;

            Vector3 now = body.worldCenterOfMass;
            Vector3 prev = now - body.linearVelocity * Time.fixedDeltaTime;
            if (!PortalTransitMath.Crossed(from.Side(prev), from.Side(now), out bool fromFront)) return;
            if (!CanTravel(body)) return;
            Portal dest = Destination;
            if (!dest.TryFrame(out PortalFrame to)) return;

            float clearance = Mathf.Min(other.bounds.extents.magnitude, 1.5f);
            Quaternion rotation = body.rotation;
            PortalTransitMath.Transit(from, to, fromFront, clearance, now, rotation, body.linearVelocity, body.angularVelocity,
                out Vector3 com, out Quaternion outRotation, out Vector3 velocity, out Vector3 angular);
            // El cruce y la salida se miden en el centro de masa; el Rigidbody se ubica por su pivote.
            Vector3 position = com - outRotation * (Quaternion.Inverse(rotation) * (now - body.position));
            body.position = position;
            body.rotation = outRotation;
            body.linearVelocity = velocity;
            body.angularVelocity = angular;
            body.transform.SetPositionAndRotation(position, outRotation);
            Physics.SyncTransforms();
            Rendering.MotionVectorReset.Reset(body.gameObject); // spacewarp: saltó, sin estela en el cuadro inventado
            PortalBodyCooldowns.Mark(body.GetInstanceID(), GameClock.Time, PortalTransitMath.BodyCooldown);
            BodyTraveled?.Invoke(this, dest, body);
        }

        /// <summary>Jugadores (viajan por OnCross), lo que alguien sostiene y lo que va unido con un Joint no viajan solos.</summary>
        private static bool CanTravel(Rigidbody body)
        {
            if (body.GetComponentInParent<PlayerMovement>() != null) return false;
            if (Holdable.IsObjectHeld(body) || PlayerHeld.IsHeldByMover(body) || PlayerHeld.IsAttachedToAnyPlayer(body.transform)) return false;
            return !body.TryGetComponent(out Joint _);
        }

        /// <summary>Marco del disco para el viaje de objetos: +Z hacia el lado de la llegada.</summary>
        private bool TryFrame(out PortalFrame frame)
        {
            frame = default;
            if (crossTrigger == null) return false;
            Transform t = crossTrigger.transform;
            Vector3 center;
            Vector2 half;
            float depth;
            if (crossTrigger is BoxCollider box)
            {
                center = t.TransformPoint(box.center);
                Vector3 s = Vector3.Scale(box.size, t.lossyScale) * 0.5f;
                half = new Vector2(Mathf.Abs(s.x), Mathf.Abs(s.y));
                depth = Mathf.Abs(s.z);
            }
            else
            {
                Bounds b = crossTrigger.bounds;
                center = b.center;
                half = new Vector2(b.extents.x, b.extents.y);
                depth = 0.1f;
            }
            Vector3 forward = t.forward;
            if (arrival != null && Vector3.Dot(arrival.position - center, forward) < 0f) forward = -forward;
            frame = new PortalFrame(center, Quaternion.LookRotation(forward, t.up), half, depth);
            return true;
        }

        private void Teleport(Transform destination)
        {
            Vector3 position = destination.position + Vector3.up * arrivalLift;
            Vector3 forward = Vector3.ProjectOnPlane(destination.forward, Vector3.up);
            Quaternion rotation = forward.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(forward.normalized, Vector3.up) : player.transform.rotation;

            if (playerBody != null)
            {
                playerBody.linearVelocity = Vector3.zero;
                playerBody.angularVelocity = Vector3.zero;
                playerBody.position = position;
                playerBody.rotation = rotation;
            }
            player.transform.SetPositionAndRotation(position, rotation);
            Physics.SyncTransforms();
            Rendering.AppSpaceWarp.NotifyCameraCut(); // spacewarp: la cámara saltó (Application SpaceWarp se apaga un par de cuadros)
        }
    }
}
