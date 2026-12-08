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
    /// Sesion de red (F1 de MULTIPLAYER_PLAN): crea o se une a una partida por codigo de Relay (transporte WebSocket/wss, para que
    /// PC, Quest y WebGL jueguen juntos) o por IP directa (pruebas locales sin nube). Crea en tiempo de ejecucion el NetworkManager
    /// con el avatar de red de <c>Resources/Net/NetPlayer</c>; no hace falta nada en la escena.
    /// </summary>
    public sealed class NetSession : MonoBehaviour
    {
        public const int MaxPlayersCoop = 4;
        public const string RoomClosedReason = "La sala se cerró.";
        public const string AvatarResource = "Net/NetPlayer";
        /// <summary>Paquetes por cuadro de las colas del transporte en WebGL (lo normal es 128).</summary>
        public const int WebGlPacketQueue = 512;
        private const string NameKey = "net.name";

        private static NetSession instance;
        private ISession session;
        private bool hooked;
        private int mainThreadId;
        private volatile bool pendingChanged;
        private volatile string pendingLost;
        private bool leaving;
        private DateTime connectedAt; // UTC: SetState puede correr fuera del hilo principal (Time.* no se puede leer ahi)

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
            if (Application.platform == RuntimePlatform.WebGLPlayer) transport.MaxPacketQueueSize = WebGlPacketQueue;
            var nm = go.AddComponent<NetworkManager>();
            nm.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                PlayerPrefab = prefab,
                EnableSceneManagement = false,
                TickRate = 30,
            };
            nm.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = prefab });
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (SimulatedLatencyMs > 0) transport.SetDebugSimulatorParameters(SimulatedLatencyMs, 0, 0);
#endif
            go.AddComponent<NetWorld>(); // mundo compartido: replica los cuerpos fisicos de la escena
            go.SetActive(true);
            return nm;
        }

        // ---- Relay (internet) ----

        public async Task<bool> HostAsync(int maxPlayers = MaxPlayersCoop)
        {
            if (!BeginConnect()) return false;
            try
            {
                UseTransport(CreateNetworkManager(), true);
                await EnsureServicesAsync();
                var options = new SessionOptions { MaxPlayers = maxPlayers, Name = NetRoomPick.RoomName(PlayerName) }.WithRelayNetwork().WithNetworkOptions(WssOptions());
                session = await MultiplayerService.Instance.CreateSessionAsync(options);
                WarnIfOffMainThread("HostAsync");
                HookSession(session);
                JoinCode = session.Code ?? "";
                SetState(NetState.Hosting);
                return true;
            }
            catch (Exception e) { Fail(e); return false; }
        }

        public async Task<bool> JoinAsync(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) { Fail(new ArgumentException("codigo vacio")); return false; }
            if (!BeginConnect()) return false;
            try
            {
                UseTransport(CreateNetworkManager(), true);
                await EnsureServicesAsync();
                session = await MultiplayerService.Instance.JoinSessionByCodeAsync(code.Trim().ToUpperInvariant(), new JoinSessionOptions().WithNetworkOptions(WssOptions()));
                WarnIfOffMainThread("JoinAsync");
                HookSession(session);
                JoinCode = session.Code ?? code;
                LastJoinCode = JoinCode;
                CanReconnect = false;
                SetState(NetState.Joined);
                return true;
            }
            catch (Exception e) { Fail(e); return false; }
        }

        /// <summary>Una sala de la lista del buscador (lo que muestra el menú y el id para unirse).</summary>
        public readonly struct RoomInfo
        {
            public readonly string Id, Name;
            public readonly int Players, MaxPlayers;
            public RoomInfo(string id, string name, int players, int maxPlayers) { Id = id; Name = name; Players = players; MaxPlayers = maxPlayers; }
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
                    rooms.Add(new RoomInfo(info.Id, info.Name, info.MaxPlayers - info.AvailableSlots, info.MaxPlayers));
                return rooms;
            }
            catch (Exception e)
            {
                LastError = e.Message;
                Debug.LogWarning("[Net] buscador de salas: " + e);
                return null;
            }
        }

        /// <summary>Se une a la sala elegida en el buscador (por su id; el código no hace falta).</summary>
        public async Task<bool> JoinByIdAsync(string sessionId)
        {
            if (string.IsNullOrEmpty(sessionId)) { Fail(new ArgumentException("sala vacia")); return false; }
            if (!BeginConnect()) return false;
            try
            {
                UseTransport(CreateNetworkManager(), true);
                await EnsureServicesAsync();
                session = await MultiplayerService.Instance.JoinSessionByIdAsync(sessionId, new JoinSessionOptions().WithNetworkOptions(WssOptions()));
                WarnIfOffMainThread("JoinByIdAsync");
                HookSession(session);
                JoinCode = session.Code ?? "";
                LastJoinCode = JoinCode;
                CanReconnect = false;
                SetState(NetState.Joined);
                return true;
            }
            catch (Exception e) { Fail(e); return false; }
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
            leaving = false;
            SetState(NetState.Offline);
        }

        private void HookSession(ISession s)
        {
            s.RemovedFromSession += OnSessionGone;
            s.Deleted += OnSessionGone;
        }

        private void UnhookSession(ISession s)
        {
            s.RemovedFromSession -= OnSessionGone;
            s.Deleted -= OnSessionGone;
        }

        private void OnSessionGone() => Lose(RoomClosedReason);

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
            SetState(NetState.Connecting);
            return true;
        }

        /// <summary>Relay va por WebSocket (wss): el transporte tiene que tenerlo activo antes de arrancar. La IP directa de pruebas va por UDP.</summary>
        private static void UseTransport(NetworkManager nm, bool webSockets)
        {
            if (nm == null) throw new InvalidOperationException("sin avatar de red");
            var t = nm.GetComponent<UnityTransport>();
            t.UseWebSockets = webSockets;
        }

        /// <summary>Todos van por WebSocket seguro (wss): es lo unico que entiende WebGL, y los demas deben usar el mismo transporte.</summary>
        private static NetworkOptions WssOptions() => new NetworkOptions { RelayProtocol = RelayProtocol.WSS };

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

        private void Fail(Exception e)
        {
            LastError = e.Message;
            Debug.LogWarning("[Net] " + e);
            session = null;
            var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsListening) nm.Shutdown();
            SetState(NetState.Failed);
        }

        private void SetState(NetState s)
        {
            if (s == NetState.Hosting || s == NetState.Joined) connectedAt = DateTime.UtcNow;
            State = s;
            pendingChanged = true; // el HUD y los eventos salen en Update, siempre en el hilo principal
        }

        private void Update()
        {
            // engancha el callback de desconexion cuando el NetworkManager aparece
            var nm = NetworkManager.Singleton;
            if (nm != null && !hooked)
            {
                nm.OnClientDisconnectCallback += OnDisconnected;
                nm.OnTransportFailure += () => Debug.LogWarning("[Net] falla del transporte (" + Application.platform + "), estado " + State);
                hooked = true;
            }

            string lost = pendingLost;
            if (lost != null)
            {
                pendingLost = null;
                if (IsConnected && !leaving) DropConnection(lost);
            }
            if (pendingChanged)
            {
                pendingChanged = false;
                if (IsConnected && GetComponent<NetHud>() == null) gameObject.AddComponent<NetHud>();
                Changed?.Invoke();
            }
        }

        private void DropConnection(string reason)
        {
            // PVP-11: si el anfitrion se va con el duelo en marcha, el cliente que lo jugaba gana por abandono.
            NetDuel duel = NetDuel.Active;
            bool running = duel != null && !duel.IsServer && duel.Match != null && !duel.Match.Over;
            string shown = SpellSimulator.Combat.DuelRulesMath.HostLeftMessage(reason, running, running && duel.IsSpectator);
            if (session != null) { UnhookSession(session); session = null; }
            var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsListening) nm.Shutdown();
            LastError = shown;
            CanReconnect = State == NetState.Joined && !string.IsNullOrEmpty(LastJoinCode) && reason != RoomClosedReason;
            JoinCode = "";
            State = NetState.Failed;
            pendingChanged = false;
            Changed?.Invoke();
            Disconnected?.Invoke(shown);
        }

        private void OnDisconnected(ulong clientId)
        {
            var nm = NetworkManager.Singleton;
            // Diagnóstico (WebGL se caía a los 2 s): quién se fue, por qué y a qué altura de la sesión. Lo ven el anfitrión y el cliente.
            if (nm != null)
            {
                string reason = string.IsNullOrEmpty(nm.DisconnectReason) ? "(sin motivo)" : nm.DisconnectReason;
                Debug.LogWarning("[Net] desconexión del cliente " + clientId + (clientId == nm.LocalClientId ? " (yo)" : "") + ": " + reason
                    + " | estado " + State + ", " + (DateTime.UtcNow - connectedAt).TotalSeconds.ToString("0.0") + " s desde que conecté, plataforma " + Application.platform);
            }
            if (nm == null || clientId != nm.LocalClientId || State != NetState.Joined) return;
            Lose("Se perdió la conexión con el anfitrión.");
        }

        private void OnDestroy() { if (instance == this) instance = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { instance = null; Disconnected = null; }
    }
}
