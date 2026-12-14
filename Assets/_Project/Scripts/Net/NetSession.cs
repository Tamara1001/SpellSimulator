using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace SpellSimulator.Net
{
    public enum NetState { Offline, Connecting, Hosting, Joined, Failed }

    /// <summary>
    /// Sesion de red (F1 de MULTIPLAYER_PLAN): crea o se une a una partida por codigo de Relay (red31: UDP cifrado en PC y Quest,
    /// WebSocket en WebGL; Relay los mezcla en la misma sala) o por IP directa (pruebas locales sin nube). Crea en tiempo de ejecucion el NetworkManager
    /// con el avatar de red de <c>Resources/Net/NetPlayer</c>; no hace falta nada en la escena.
    /// </summary>
    public sealed class NetSession : MonoBehaviour
    {
        public const int MaxPlayersCoop = 4;
        public const string RoomClosedReason = "La sala se cerró.";
        public const string AvatarResource = "Net/NetPlayer";
        /// <summary>Paquetes por cuadro de las colas del transporte, en todas las plataformas desde red25b (lo normal es 128).</summary>
        public const int WebGlPacketQueue = 512;
        private const string NameKey = "net.name";

        private static NetSession instance;
        private ISession session;
        private bool hooked;
        private string sessionHostId = ""; // red25: anfitrión de la sala al entrar, para notar si el servicio se la pasó a otro
        private int mainThreadId;
        private volatile bool pendingChanged;
        private volatile string pendingLost;
        private bool leaving;
        private DateTime connectedAt; // UTC: SetState puede correr fuera del hilo principal (Time.* no se puede leer ahi)

        // red25: diagnóstico de cortes y rechazos.
        /// <summary>Intentos de conexión del transporte (1 s cada uno). Lo normal es 60: una sala colgada dejaba «Conectando…» un minuto.</summary>
        public const int ConnectAttempts = 30; // red25b: 15 s era justo para el Quest (TLS por wss y cuadros largos al entrar)
        private const int MaxReportedErrors = 5;
        private NetworkManager hookedManager;
        private Action transportFailureHandler;
        private Action<bool> stoppedHandler;
        private Action<ulong> connectedHandler;
        private DateTime pausedAt;
        private bool paused;
        private double lastPauseSeconds;
        private DateTime lastPauseEnd = DateTime.MinValue;
        private int reportedErrors;
        private int reportedFreezes;
        private float lastFrameAt;
        private const int MaxReportedFreezes = 8;
        private string lastErrorText = "";
        /// <summary>Saludo (cuenta, nombre, plataforma) de cada cliente aceptado, para el anfitrión de la sesión.</summary>
        private static readonly Dictionary<ulong, NetLinkMath.Hello> hellos = new Dictionary<ulong, NetLinkMath.Hello>(8);

        public static NetSession Instance
        {
            get
            {
                if (instance != null) return instance;
                var go = new GameObject("NetSession");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<NetSession>();
                return instance;
            }
        }

        /// <summary>True si ya se creo la sesion (aunque este desconectada): NO sirve para saber si se juega en red, usar <see cref="InRoom"/>.</summary>
        public static bool Exists => instance != null;

        /// <summary>True si esta maquina esta en una sala (conectandose, anfitrion o cliente). Al salir o fallar vuelve a false (modo Libre).</summary>
        public static bool InRoom => instance != null && (instance.IsConnected || instance.State == NetState.Connecting);

        /// <summary>True mientras <see cref="Leave"/> esta cerrando la sala (lo que pase en ese momento es local, no se le pide al anfitrion).</summary>
        public static bool IsLeaving => instance != null && instance.leaving;

        /// <summary>Perfil de autenticacion (solo letras, numeros, - y _; max. 30). Vacio = el predeterminado. Los bots usan uno cada uno: varios ejecutables en la misma PC comparten el inicio de sesion anonimo guardado y Relay los tomaria por el mismo jugador.</summary>
        public static string AuthProfile { get; set; } = "";

        /// <summary>Obliga a usar WebSocket también en PC y Quest (pruebas de la mezcla de canales; los bots con «-botwss»).</summary>
        public static bool ForceWebSockets { get; set; }

        /// <summary>Latencia simulada de ida (ms) en el transporte, para probar con retraso (solo editor y builds de desarrollo).</summary>
        public static int SimulatedLatencyMs { get; set; }

        private void Awake() => mainThreadId = System.Threading.Thread.CurrentThread.ManagedThreadId;

        private void WarnIfOffMainThread(string where)
        {
            if (System.Threading.Thread.CurrentThread.ManagedThreadId != mainThreadId)
                Debug.LogWarning("[Net] " + where + " completo fuera del hilo principal (los eventos se pasan al hilo principal en Update).");
        }

        public NetState State { get; private set; } = NetState.Offline;
        /// <summary>Codigo para compartir (solo el anfitrion por Relay).</summary>
        public string JoinCode { get; private set; } = "";
        public string LastError { get; private set; } = "";
        /// <summary>Ultimo codigo al que se unio por Relay (para volver a entrar si se corto la conexion).</summary>
        public string LastJoinCode { get; private set; } = "";
        /// <summary>True si se perdio la conexion y la sala puede seguir viva (no si el anfitrion la cerro o se salio uno mismo).</summary>
        public bool CanReconnect { get; private set; }
        public bool IsHost => State == NetState.Hosting;
        /// <summary>salas26: la sala que creó esta máquina es privada (no sale en el buscador; se entra con el código).</summary>
        public bool IsPrivateRoom { get; private set; }
        public bool IsConnected => State == NetState.Hosting || State == NetState.Joined;
        /// <summary>Se emite al cambiar el estado, el codigo o el error.</summary>
        public event Action Changed;
        /// <summary>Se emite (en el hilo principal) cuando la conexion se pierde por causas ajenas: el anfitrion se fue o cerro la sala. No se emite al salir uno mismo.</summary>
        public static event Action<string> Disconnected;

        public static string PlayerName
        {
            get => PlayerPrefs.GetString(NameKey, "Mago");
            set { PlayerPrefs.SetString(NameKey, string.IsNullOrWhiteSpace(value) ? "Mago" : value.Trim()); }
        }

        /// <summary>Crea (si falta) el NetworkManager con UnityTransport y el avatar registrado. Publico para pruebas con varias instancias.</summary>
        public static NetworkManager CreateNetworkManager(string objectName = "NetworkManager", bool makeSingleton = true)
        {
            if (makeSingleton && NetworkManager.Singleton != null) return NetworkManager.Singleton;
            var prefab = Resources.Load<GameObject>(AvatarResource);
            if (prefab == null) { Debug.LogError("[Net] Falta Resources/" + AvatarResource + " (menu SpellSimulator/Net/Crear avatar de red)."); return null; }

            var go = new GameObject(objectName);
            go.SetActive(false); // asi la configuracion queda lista antes del Awake del NetworkManager
            DontDestroyOnLoad(go);
            var transport = go.AddComponent<UnityTransport>();
            // WebGL corre la red en el cuadro principal y a pocos cuadros por segundo: con la cola de 128 paquetes por cuadro de siempre, el
            // estado completo al entrar puede no entrar y se pierden paquetes ("Receive queue is full"). Hipotesis de la caida a los 2 s.
            // red25b: lo mismo le pasa al Quest (y al anfitrión que manda ese estado): un cuadro largo al entrar (cientos de objetos que
            // aparecen) llena la cola de 128 y se pierden paquetes. WebGL, que ya tenía 512, entraba siempre; el Quest, solo a veces. 512 en
            // todas las plataformas (unos cientos de KB de memoria).
            transport.MaxPacketQueueSize = WebGlPacketQueue;
            transport.MaxConnectAttempts = ConnectAttempts; // red25: una sala colgada falla con motivo, no al minuto
            var nm = go.AddComponent<NetworkManager>();
            nm.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                PlayerPrefab = prefab,
                EnableSceneManagement = false,
                TickRate = 30,
                // red25: cada jugador manda un saludo (versión de red, build, plataforma, cuenta) y el anfitrión rechaza con motivo las
                // versiones distintas, en vez de que el cliente se caiga «sin motivo» a los pocos segundos.
                ConnectionApproval = true,
                ConnectionData = NetLinkMath.Encode(LocalHello("")),
            };
            nm.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = prefab });
            nm.ConnectionApprovalCallback = (request, response) => Approve(nm, request, response);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (SimulatedLatencyMs > 0) transport.SetDebugSimulatorParameters(SimulatedLatencyMs, 0, 0);
#endif
            go.AddComponent<NetWorld>(); // mundo compartido: replica los cuerpos fisicos de la escena
            go.SetActive(true);
            return nm;
        }

        // ---- Saludo y aprobación (red25) ----

        /// <summary>El saludo de esta máquina. <paramref name="playerId"/> es la cuenta de los servicios (vacía por IP directa).</summary>
        public static NetLinkMath.Hello LocalHello(string playerId)
            => new NetLinkMath.Hello(NetLinkMath.ProtocolVersion, Application.version, Application.platform.ToString(), playerId, PlayerName);

        /// <summary>Con la sesión iniciada, el saludo lleva la cuenta: así el anfitrión puede sacar de la sala al que se cae.</summary>
        private static void StampHello(NetworkManager nm)
        {
            string id = AuthenticationService.Instance.IsSignedIn ? AuthenticationService.Instance.PlayerId : "";
            nm.NetworkConfig.ConnectionData = NetLinkMath.Encode(LocalHello(id));
        }

        private static void Approve(NetworkManager nm, NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            bool decoded = NetLinkMath.TryDecode(request.Payload, out NetLinkMath.Hello hello);
            NetLinkMath.TryDecode(nm.NetworkConfig.ConnectionData, out NetLinkMath.Hello own);
            string reject = request.ClientNetworkId == NetworkManager.ServerClientId ? null : NetLinkMath.RejectReason(own, decoded, hello);
            response.Pending = false;
            response.Approved = reject == null;
            response.CreatePlayerObject = reject == null;
            response.Reason = reject ?? "";
            bool mine = nm == NetworkManager.Singleton;
            if (reject != null)
            {
                Report("rechacé a un jugador (cliente " + request.ClientNetworkId + (decoded ? ", " + hello.Describe() : "") + "): " + reject, mine);
                return;
            }
            if (request.ClientNetworkId == NetworkManager.ServerClientId) return; // el propio anfitrión
            if (decoded && hello.Build != own.Build)
                Report("entra " + hello.Describe() + " con otra build que la mía (" + own.Build + "); la versión de red coincide.", mine);
            if (!mine) return;
            // Si la misma cuenta ya está conectada, es esa persona reconectándose y el viejo es un fantasma (Netcode tarda hasta 30 s en
            // darlo por caído): se lo saca para que no quede un avatar duplicado.
            ulong ghost = ulong.MaxValue;
            foreach (KeyValuePair<ulong, NetLinkMath.Hello> pair in hellos)
                if (NetLinkMath.SameAccount(pair.Value.PlayerId, hello.PlayerId)) { ghost = pair.Key; break; }
            if (ghost != ulong.MaxValue)
            {
                Report(hello.Describe() + " volvió a entrar: saco su conexión vieja (cliente " + ghost + ").", true);
                hellos.Remove(ghost);
                if (nm.ConnectedClients.ContainsKey(ghost)) nm.DisconnectClient(ghost, "Entraste de nuevo desde otra conexión.");
            }
            hellos[request.ClientNetworkId] = hello;
        }

        /// <summary>Motivo de corte o rechazo: a la consola (Player.log / logcat) y, si es de esta sesión, a la UI de diagnóstico.</summary>
        private static void Report(string message, bool toUi = true)
        {
            Debug.LogWarning("[Net] " + message);
            if (toUi) SpellSimulator.DebugTools.DiagnosticBus.OnDiagnosticsUpdated?.Invoke("<b>[Red]</b> " + message);
        }

        // ---- Relay (internet) ----

        /// <summary>Crea una sala por Relay. <paramref name="isPrivate"/> (salas26): no aparece en el buscador; se entra solo con el código.</summary>
        public async Task<bool> HostAsync(int maxPlayers = MaxPlayersCoop, bool isPrivate = false)
        {
            if (!BeginConnect()) return false;
            try
            {
                await EnsureServicesAsync();
                session = await WithFallbackAsync(webSockets =>
                {
                    var options = new SessionOptions { MaxPlayers = maxPlayers, Name = NetRoomPick.RoomName(PlayerName), IsPrivate = isPrivate, SessionProperties = new Dictionary<string, SessionProperty> { { NetLinkMath.RoomProtocolKey, new SessionProperty(NetLinkMath.ProtocolVersion.ToString(), VisibilityPropertyOptions.Public) } } }.WithRelayNetwork().WithNetworkOptions(OptionsFor(webSockets));
                    return AsSession(MultiplayerService.Instance.CreateSessionAsync(options));
                });
                WarnIfOffMainThread("HostAsync");
                HookSession(session);
                JoinCode = session.Code ?? "";
                IsPrivateRoom = isPrivate;
                SetState(NetState.Hosting);
                return true;
            }
            catch (Exception e) { Fail(e); return false; }
        }

        public async Task<bool> JoinAsync(string code)
        {
            string problem = RoomCodeMath.Problem(code); // salas26: limpia espacios, guiones y minúsculas; frena lo vacío o muy corto
            if (problem != null) { Fail(new ArgumentException(problem), true); return false; }
            if (!BeginConnect()) return false;
            try
            {
                await EnsureServicesAsync();
                session = await WithFallbackAsync(webSockets => MultiplayerService.Instance.JoinSessionByCodeAsync(RoomCodeMath.Normalize(code), new JoinSessionOptions().WithNetworkOptions(OptionsFor(webSockets))));
                WarnIfOffMainThread("JoinAsync");
                HookSession(session);
                JoinCode = session.Code ?? code;
                LastJoinCode = JoinCode;
                CanReconnect = false;
                SetState(NetState.Joined);
                return true;
            }
            catch (Exception e) { Fail(e, true); return false; }
        }

        /// <summary>Una sala de la lista del buscador (lo que muestra el menú y el id para unirse).</summary>
        public readonly struct RoomInfo
        {
            public readonly string Id, Name;
            public readonly int Players, MaxPlayers;
            /// <summary>La sala la abrió una build con otra versión de red: no se puede unir (el anfitrión la rechazaría).</summary>
            public readonly bool OtherVersion;
            public RoomInfo(string id, string name, int players, int maxPlayers, bool otherVersion = false) { Id = id; Name = name; Players = players; MaxPlayers = maxPlayers; OtherVersion = otherVersion; }
        }

        /// <summary>
        /// Buscador de salas: las salas abiertas (con lugar, sin clave ni cerradas), la más nueva primero. No se une a ninguna: el jugador
        /// elige de la lista (Tamara, 2026-12-08: nunca entrar a una sala al azar). Lista vacía si no hay; null y LastError si falló.
        /// </summary>
        public async Task<List<RoomInfo>> QueryRoomsAsync()
        {
            try
            {
                await EnsureServicesAsync();
                QuerySessionsResults found = await MultiplayerService.Instance.QuerySessionsAsync(new QuerySessionsOptions { Count = 20 });
                WarnIfOffMainThread("QueryRoomsAsync");
                var open = new List<ISessionInfo>();
                if (found != null && found.Sessions != null)
                    foreach (ISessionInfo info in found.Sessions)
                        if (info != null && NetRoomPick.Joinable(info.IsLocked, info.HasPassword, info.AvailableSlots)) open.Add(info);
                open.Sort((x, y) => NetRoomPick.Better(x.Created, true, y.Created) ? -1 : (NetRoomPick.Better(y.Created, true, x.Created) ? 1 : 0));
                var rooms = new List<RoomInfo>(open.Count);
                foreach (ISessionInfo info in open)
                    rooms.Add(new RoomInfo(info.Id, info.Name, info.MaxPlayers - info.AvailableSlots, info.MaxPlayers, !RoomHasOwnVersion(info)));
                return rooms;
            }
            catch (Exception e)
            {
                LastError = e.Message;
                Debug.LogWarning("[Net] buscador de salas: " + e);
                return null;
            }
        }

        private static bool RoomHasOwnVersion(ISessionInfo info)
        {
            string value = null;
            if (info.Properties != null && info.Properties.TryGetValue(NetLinkMath.RoomProtocolKey, out SessionProperty p) && p != null) value = p.Value;
            return NetLinkMath.RoomSameVersion(value, NetLinkMath.ProtocolVersion);
        }

        /// <summary>Se une a la sala elegida en el buscador (por su id; el código no hace falta).</summary>
        public async Task<bool> JoinByIdAsync(string sessionId)
        {
            if (string.IsNullOrEmpty(sessionId)) { Fail(new ArgumentException("sala vacia")); return false; }
            if (!BeginConnect()) return false;
            try
            {
                await EnsureServicesAsync();
                session = await WithFallbackAsync(webSockets => MultiplayerService.Instance.JoinSessionByIdAsync(sessionId, new JoinSessionOptions().WithNetworkOptions(OptionsFor(webSockets))));
                WarnIfOffMainThread("JoinByIdAsync");
                HookSession(session);
                JoinCode = session.Code ?? "";
                LastJoinCode = JoinCode;
                CanReconnect = false;
                SetState(NetState.Joined);
                return true;
            }
            catch (Exception e) { Fail(e, true); return false; }
        }

        // ---- IP directa (pruebas locales sin nube) ----

        public bool StartDirectHost(ushort port = 7777)
        {
            if (!BeginConnect()) return false;
            var nm = CreateNetworkManager();
            if (nm == null) { Fail(new InvalidOperationException("sin avatar de red")); return false; }
            UseTransport(nm, false);
            nm.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", port, "0.0.0.0");
            if (!nm.StartHost()) { Fail(new InvalidOperationException("no se pudo iniciar el anfitrion")); return false; }
            JoinCode = "127.0.0.1:" + port;
            SetState(NetState.Hosting);
            return true;
        }

        public bool StartDirectClient(string ip = "127.0.0.1", ushort port = 7777)
        {
            if (!BeginConnect()) return false;
            var nm = CreateNetworkManager();
            if (nm == null) { Fail(new InvalidOperationException("sin avatar de red")); return false; }
            UseTransport(nm, false);
            nm.GetComponent<UnityTransport>().SetConnectionData(ip, port);
            if (!nm.StartClient()) { Fail(new InvalidOperationException("no se pudo conectar")); return false; }
            JoinCode = ip + ":" + port;
            SetState(NetState.Joined);
            return true;
        }

        /// <summary>Sale de la partida y vuelve a modo solitario.</summary>
        public async void Leave()
        {
            leaving = true;
            CanReconnect = false;
            try
            {
                if (session != null)
                {
                    var s = session; session = null;
                    UnhookSession(s);
                    if (s.IsHost) await s.AsHost().DeleteAsync(); else await s.LeaveAsync();
                }
            }
            catch (Exception e) { Debug.LogWarning("[Net] al salir: " + e.Message); }
            var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsListening) nm.Shutdown();
            JoinCode = "";
            pendingLost = null;
            hellos.Clear();
            leaving = false;
            SetState(NetState.Offline);
        }

        private void HookSession(ISession s)
        {
            s.RemovedFromSession += OnSessionGone;
            s.Deleted += OnSessionGone;
            s.SessionHostChanged += OnSessionHostChanged;
            sessionHostId = s.Host ?? "";
        }

        private void UnhookSession(ISession s)
        {
            s.RemovedFromSession -= OnSessionGone;
            s.Deleted -= OnSessionGone;
            s.SessionHostChanged -= OnSessionHostChanged;
        }

        private void OnSessionGone() => Lose(RoomClosedReason);

        /// <summary>
        /// red25: el servicio de salas (Lobby) le pasa la sala a otro jugador cuando el anfitrión deja de responder (pausa del visor, sin
        /// internet). Con anfitrión de Netcode eso no sirve (el mundo vive en el anfitrión): la sala está muerta y se avisa por qué.
        /// </summary>
        private void OnSessionHostChanged(string newHostId)
        {
            ISession s = session;
            if (s == null || leaving || string.IsNullOrEmpty(newHostId) || newHostId == sessionHostId) return;
            string previous = sessionHostId;
            sessionHostId = newHostId;
            string me = s.CurrentPlayer != null ? s.CurrentPlayer.Id : "";
            Report("la sala avisó cambio de anfitrión (" + (string.IsNullOrEmpty(previous) ? "?" : previous) + " -> " + newHostId + (newHostId == me ? ", ahora yo" : "") + ").");
            // mpfix-entrega: en Quest el servicio avisa «cambio de anfitrión» apenas entra alguien (la sala se cerraba sola en el anfitrión y
            // el que entraba veía «El anfitrión dejó de responder» al segundo). Solo se corta si Netcode también perdió la conexión: si el
            // anfitrión de verdad se cae, Netcode lo avisa por su lado (OnDisconnected / falla del transporte).
            if (string.IsNullOrEmpty(previous)) return;
            NetworkManager nm = NetworkManager.Singleton;
            if (nm != null && nm.IsListening && (nm.IsServer || nm.IsConnectedClient)) return;
            if (State == NetState.Hosting && newHostId != me) Lose("La sala te dio por caído (estuviste sin conexión o en pausa) y se cerró.");
            else if (State == NetState.Joined) Lose("El servicio de salas dio por caído al anfitrión (¿visor en pausa, sin internet o cerró la app?).");
        }

        /// <summary>Marca la conexion como perdida; la limpieza y los eventos corren en Update (hilo principal).</summary>
        private void Lose(string reason)
        {
            if (leaving || !IsConnected) return;
            pendingLost = reason;
        }

        private bool BeginConnect()
        {
            if (State == NetState.Connecting || IsConnected) return false;
            LastError = "";
            IsPrivateRoom = false;
            hellos.Clear();
            reportedErrors = 0;
            reportedFreezes = 0;
            lastErrorText = "";
            SetState(NetState.Connecting);
            return true;
        }

        /// <summary>El transporte tiene que saber si va por WebSocket antes de arrancar. La IP directa de pruebas va por UDP.</summary>
        private static void UseTransport(NetworkManager nm, bool webSockets)
        {
            if (nm == null) throw new InvalidOperationException("sin avatar de red");
            var t = nm.GetComponent<UnityTransport>();
            t.UseWebSockets = webSockets;
        }

        /// <summary>En WebGL, y en el editor con la plataforma WebGL elegida, el paquete de Unity solo arma salas por WebSocket.</summary>
#if UNITY_WEBGL
        public const bool OnlyWebSockets = true;
#else
        public const bool OnlyWebSockets = false;
#endif

        private static async Task<ISession> AsSession(Task<IHostSession> created) => await created;

        private static NetworkOptions OptionsFor(bool webSockets) => new NetworkOptions { RelayProtocol = webSockets ? RelayProtocol.WSS : RelayProtocol.DTLS };

        /// <summary>
        /// red31: cada máquina habla con Relay por su propio canal y Relay los mezcla en la misma sala. WebGL solo entiende WebSocket; PC y Quest
        /// van por UDP cifrado (DTLS): por WebSocket el Quest recibía la aceptación del anfitrión cortada y no podía entrar a ninguna sala. Si
        /// la red bloquea UDP (escuelas, oficinas) se reintenta una vez por WebSocket.
        /// </summary>
        private static async Task<ISession> WithFallbackAsync(Func<bool, Task<ISession>> connect)
        {
            bool webSockets = NetLinkMath.PrefersWebSockets(OnlyWebSockets, ForceWebSockets);
            for (int attempt = 0; ; attempt++)
            {
                UseTransport(CreateNetworkManager(), webSockets);
                StampHello(NetworkManager.Singleton);
                try
                {
                    ISession joined = await connect(webSockets);
                    Debug.Log("[Net] canal de Relay: " + (webSockets ? "WebSocket (WSS)" : "UDP cifrado (DTLS)") + ".");
                    return joined;
                }
                catch (SessionException e) when (NetLinkMath.RetryWithWebSockets(attempt, webSockets, e.Error == SessionError.NetworkManagerStartFailed || e.Error == SessionError.NetworkSetupFailed,
                    NetworkManager.Singleton != null ? ServerPart(NetworkManager.Singleton.DisconnectReason) : ""))
                {
                    Report("no pude conectar por UDP (" + e.Message + "): reintento por WebSocket.");
                }
                webSockets = true;
                // El NetworkManager se apaga en el cuadro siguiente: hay que esperarlo antes de volver a arrancarlo.
                for (int i = 0; i < 100 && NetworkManager.Singleton != null && (NetworkManager.Singleton.ShutdownInProgress || NetworkManager.Singleton.IsListening); i++)
                    await Task.Yield();
                await Task.Delay(Application.platform == RuntimePlatform.WebGLPlayer ? 0 : 1000); // el servicio de salas limita los pedidos seguidos
            }
        }

        private static async Task EnsureServicesAsync()
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                var init = new InitializationOptions();
                if (!string.IsNullOrEmpty(AuthProfile)) init.SetProfile(AuthProfile);
                await UnityServices.InitializeAsync(init);
            }
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        private void Fail(Exception e, bool joining = false)
        {
            // red25: si el anfitrión rechazó la conexión (versión distinta), el motivo viene de Netcode, no de la excepción de los servicios.
            var nm = NetworkManager.Singleton;
            string netReason = nm != null ? nm.DisconnectReason : "";
            string serverSays = ServerPart(netReason);
            LastError = joining ? NetLinkMath.DescribeJoinFailure(string.IsNullOrEmpty(serverSays) ? e.Message : serverSays) : e.Message;
            Debug.LogWarning("[Net] " + e);
            Report((joining ? "no pude entrar a la sala: " : "no pude crear la sala: ") + LastError
                + (string.IsNullOrEmpty(netReason) ? "" : " | Netcode: " + netReason.Replace('\n', ' ')) + " | " + Application.platform);
            if (session != null) ReleaseSession(session);
            session = null;
            if (nm != null && nm.IsListening) nm.Shutdown();
            SetState(NetState.Failed);
        }

        /// <summary>El motivo que mandó el anfitrión (Netcode lo pone en la segunda línea de <c>DisconnectReason</c>).</summary>
        private static string ServerPart(string reason)
        {
            if (string.IsNullOrEmpty(reason)) return "";
            int nl = reason.IndexOf('\n');
            return nl >= 0 && nl + 1 < reason.Length ? reason.Substring(nl + 1).Trim() : "";
        }

        /// <summary>
        /// red25: sale de verdad de la sala de los servicios al perder la conexión. Antes solo se apagaba Netcode y el jugador quedaba
        /// anotado en la sala (fantasma): ocupaba un lugar y al reintentar a veces no lo dejaba entrar. Si quedó como dueño de la sala
        /// (el servicio se la pasó al caerse el anfitrión), la borra para que no aparezca en el buscador.
        /// </summary>
        private static async void ReleaseSession(ISession s)
        {
            try
            {
                if (s.IsHost) await s.AsHost().DeleteAsync(); else await s.LeaveAsync();
            }
            catch (Exception e) { Debug.LogWarning("[Net] al soltar la sala perdida: " + e.Message); }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void SpellSim_KeepAlive(int on);
#endif
        /// <summary>red31: en el navegador, con sala abierta, el juego sigue andando aunque la pestaña quede oculta (si no, Relay lo corta).</summary>
        private static void KeepBrowserAlive(bool on)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            SpellSim_KeepAlive(on ? 1 : 0);
#endif
        }

        private void SetState(NetState s)
        {
            if (s == NetState.Hosting || s == NetState.Joined) connectedAt = DateTime.UtcNow;
            State = s;
            pendingChanged = true; // el HUD y los eventos salen en Update, siempre en el hilo principal
        }

        private void Update()
        {
            // red25b: un hueco entre cuadros es tiempo sin red (visor en pausa, pestaña del navegador oculta, tirón largo al entrar).
            // Se mide acá porque en WebGL no hay OnApplicationPause: la pestaña oculta simplemente deja de dibujar.
            float now = Time.realtimeSinceStartup;
            float gap = lastFrameAt > 0f ? now - lastFrameAt : 0f;
            lastFrameAt = now;
            if (gap >= NetLinkMath.FreezeSeconds && (InRoom || State == NetState.Failed)) NoteFreeze(gap);

            // engancha los callbacks cuando aparece el NetworkManager (y de nuevo si se reemplazó)
            var nm = NetworkManager.Singleton;
            if (nm != hookedManager) Hook(nm);

            string lost = pendingLost;
            if (lost != null)
            {
                pendingLost = null;
                if (IsConnected && !leaving) DropConnection(lost);
            }
            if (pendingChanged)
            {
                pendingChanged = false;
                KeepBrowserAlive(InRoom);
                if (IsConnected && GetComponent<NetHud>() == null) gameObject.AddComponent<NetHud>();
                Changed?.Invoke();
            }
        }

        private void Hook(NetworkManager nm)
        {
            if (hookedManager != null)
            {
                hookedManager.OnClientDisconnectCallback -= OnDisconnected;
                hookedManager.OnClientConnectedCallback -= connectedHandler;
                hookedManager.OnTransportFailure -= transportFailureHandler;
                hookedManager.OnServerStopped -= stoppedHandler;
                hookedManager.OnClientStopped -= stoppedHandler;
            }
            hookedManager = nm;
            hooked = nm != null;
            if (nm == null) return;
            if (transportFailureHandler == null) transportFailureHandler = OnTransportFailure;
            if (stoppedHandler == null) stoppedHandler = OnManagerStopped;
            if (connectedHandler == null) connectedHandler = OnConnected;
            nm.OnClientDisconnectCallback += OnDisconnected;
            nm.OnClientConnectedCallback += connectedHandler;
            nm.OnTransportFailure += transportFailureHandler;
            nm.OnServerStopped += stoppedHandler;
            nm.OnClientStopped += stoppedHandler;
        }

        private void OnConnected(ulong clientId)
        {
            var nm = hookedManager;
            if (nm == null) return;
            if (clientId == nm.LocalClientId) { connectedAt = DateTime.UtcNow; Report("conectado (" + State + ", " + Application.platform + ", red v" + NetLinkMath.ProtocolVersion + ", build " + Application.version + ")."); return; }
            if (nm.IsServer) Report("entró " + (hellos.TryGetValue(clientId, out NetLinkMath.Hello h) ? h.Describe() : "el cliente " + clientId) + ".");
        }

        private void OnTransportFailure()
        {
            Report("falla del transporte (" + Application.platform + ", estado " + State + ")" + PauseNote() + ".");
            // red25: el anfitrión no se daba por enterado (seguía «Hosting» con la sala listada pero muerta). Ahora se cierra con motivo.
            Lose(NetLinkMath.DescribeDrop("", SecondsConnected(), lastPauseSeconds, SincePause(), IsHost));
        }

        /// <summary>Netcode se apagó solo (sin <see cref="Leave"/>): sala perdida.</summary>
        private void OnManagerStopped(bool wasHost)
        {
            if (leaving || !IsConnected) return;
            Report("Netcode se detuvo sin salir de la sala (" + (wasHost ? "anfitrión" : "cliente") + ")" + PauseNote() + ".");
            Lose(NetLinkMath.DescribeDrop(hookedManager != null ? ServerPart(hookedManager.DisconnectReason) : "", SecondsConnected(), lastPauseSeconds, SincePause(), IsHost));
        }

        private void DropConnection(string reason)
        {
            // PVP-11: si el anfitrion se va con el duelo en marcha, el cliente que lo jugaba gana por abandono.
            NetDuel duel = NetDuel.Active;
            bool running = duel != null && !duel.IsServer && duel.Match != null && !duel.Match.Over;
            string shown = SpellSimulator.Combat.DuelRulesMath.HostLeftMessage(reason, running, running && duel.IsSpectator);
            Report("se cortó la sala: " + reason + " | " + State + ", " + SecondsConnected().ToString("0.0") + " s conectado" + PauseNote() + ", " + Application.platform);
            if (session != null) { var s = session; session = null; UnhookSession(s); ReleaseSession(s); }
            var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsListening) nm.Shutdown();
            hellos.Clear();
            LastError = shown;
            CanReconnect = State == NetState.Joined && !string.IsNullOrEmpty(LastJoinCode) && reason != RoomClosedReason;
            JoinCode = "";
            State = NetState.Failed;
            pendingChanged = false;
            KeepBrowserAlive(false);
            Changed?.Invoke();
            Disconnected?.Invoke(shown);
        }

        private void OnDisconnected(ulong clientId)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null) return;
            bool me = clientId == nm.LocalClientId;
            string reason = nm.DisconnectReason;
            // Diagnóstico: quién se fue, por qué y a qué altura de la sesión. Lo ven el anfitrión y el cliente.
            string who = hellos.TryGetValue(clientId, out NetLinkMath.Hello h) ? h.Describe() : "cliente " + clientId;
            Report("desconexión de " + (me ? "mí" : who) + ": " + (string.IsNullOrEmpty(reason) ? "(sin motivo)" : reason.Replace('\n', ' '))
                + " | estado " + State + ", " + SecondsConnected().ToString("0.0") + " s desde que conecté" + PauseNote() + ", " + Application.platform);

            if (!me && nm.IsServer)
            {
                hellos.Remove(clientId);
                // red25: el que se cae sin salir queda anotado en la sala de los servicios (lugar ocupado, «ya sos miembro» al volver).
                // El anfitrión lo saca. Si salió bien, ya no está y el servicio responde error: se ignora.
                if (session != null && session.IsHost && !string.IsNullOrEmpty(h.PlayerId)) RemoveFromSession(session, h.PlayerId);
                return;
            }
            if (!me || State != NetState.Joined) return;
            Lose(NetLinkMath.DescribeDrop(ServerPart(reason), SecondsConnected(), lastPauseSeconds, SincePause(), false));
        }

        private static async void RemoveFromSession(ISession s, string playerId)
        {
            try { await s.AsHost().RemovePlayerAsync(playerId); }
            catch (Exception e) { Debug.Log("[Net] sacar de la sala a " + playerId + ": " + e.Message); }
        }

        private double SecondsConnected() => (DateTime.UtcNow - connectedAt).TotalSeconds;
        private double SincePause() => lastPauseEnd == DateTime.MinValue ? -1 : (DateTime.UtcNow - lastPauseEnd).TotalSeconds;
        private string PauseNote()
        {
            double since = SincePause();
            return since >= 0 && since <= NetLinkMath.RecentPauseSeconds ? ", pausa de " + lastPauseSeconds.ToString("0.0") + " s hace " + since.ToString("0") + " s" : "";
        }

        // ---- Pausa del visor y errores (red25) ----

        /// <summary>
        /// En Quest la app se pausa al sacarse el visor o con el menú del sistema: no corre nada y no se manda el latido. Relay corta a los
        /// ~10 s, y si el pausado es el anfitrión se cae la sala para todos. Se anota cuánto duró para explicar el corte.
        /// </summary>
        private void OnApplicationPause(bool pause)
        {
            if (pause)
            {
                if (paused) return;
                paused = true;
                pausedAt = DateTime.UtcNow;
                if (InRoom) Debug.LogWarning("[Net] la app se pausó con la sala abierta (" + State + ").");
                return;
            }
            if (!paused) return;
            paused = false;
            // El reporte lo hace Update al medir el hueco entre cuadros (red25b): así una pausa no se anota dos veces.
            if (InRoom) Debug.Log("[Net] la app volvió de una pausa de " + (DateTime.UtcNow - pausedAt).TotalSeconds.ToString("0.0") + " s.");
        }

        /// <summary>Anota un congelamiento (pausa, pestaña oculta o tirón) para explicar un corte que venga después.</summary>
        private void NoteFreeze(float seconds)
        {
            lastPauseSeconds = seconds;
            lastPauseEnd = DateTime.UtcNow;
            if (reportedFreezes >= MaxReportedFreezes) return;
            reportedFreezes++;
            Report("el juego estuvo congelado " + seconds.ToString("0.0") + " s (estado " + State + ", " + Application.platform + ")"
                + (seconds >= NetLinkMath.RelayIdleSeconds ? ": más de ~10 s sin datos, Relay corta la conexión."
                    : Application.platform == RuntimePlatform.WebGLPlayer ? ": ¿pestaña oculta o cambio de ventana?" : ": ¿visor en pausa o tirón al cargar?"));
        }

        private void OnApplicationFocus(bool focus)
        {
            if (InRoom) Debug.Log("[Net] foco " + (focus ? "recuperado" : "perdido") + " (" + State + ").");
        }

        private void OnEnable() => Application.logMessageReceived += OnLog;
        private void OnDisable() => Application.logMessageReceived -= OnLog;

        /// <summary>
        /// red25: las excepciones durante la partida (p. ej. al aparecer el avatar del segundo jugador) van también a la UI de diagnóstico,
        /// las primeras <see cref="MaxReportedErrors"/> y sin repetir, para que el próximo test las muestre sin tener que sacar el log.
        /// </summary>
        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Exception || !InRoom || reportedErrors >= MaxReportedErrors) return;
            if (condition == lastErrorText) return;
            lastErrorText = condition;
            reportedErrors++;
            string where = "";
            if (!string.IsNullOrEmpty(stackTrace))
            {
                int nl = stackTrace.IndexOf('\n');
                where = " en " + (nl > 0 ? stackTrace.Substring(0, nl) : stackTrace);
            }
            SpellSimulator.DebugTools.DiagnosticBus.OnDiagnosticsUpdated?.Invoke("<b>[Red]</b> excepción con la sala abierta: " + condition + where);
        }

        private void OnDestroy() { if (instance == this) instance = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { instance = null; Disconnected = null; hellos.Clear(); }
    }
}
