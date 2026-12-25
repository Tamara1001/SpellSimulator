using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Player;
using SpellSimulator.World.Companion;

namespace SpellSimulator.Net
{
    /// <summary>
    /// Avatar de red de un jugador (F1). Cada cliente tiene el suyo: el DUENO lo mueve copiando su cuerpo local (raiz, cabeza y manos) y
    /// los demas lo ven interpolado. En el dueno el avatar esta oculto (se ve con su propio rig). Los demas se registran en
    /// <see cref="PlayerRegistry"/> como jugadores remotos, asi las reglas de mundo (presupuesto, cristal, portales) los cuentan.
    /// multiplayer4: tambien viajan la pose del cuerpo de VR (cadera y pecho, <see cref="LocalBodyPose"/>) y el Brushbuddy del jugador (los demas
    /// ven una copia, <see cref="BrushbuddyPuppet"/>). Un salto grande de la raiz (portal, reaparicion) se manda como teletransporte (sin que el
    /// avatar cruce el mapa deslizandose). En el anfitrion cada avatar remoto lleva una capsula de contacto (<see cref="NetPlayerContact"/>).
    /// </summary>
    [DisallowMultipleComponent]
    public class NetPlayer : NetworkBehaviour
    {
        [SerializeField] private Transform head;
        [SerializeField] private Transform handMain;
        [SerializeField] private Transform handSecondary;
        [SerializeField] private TextMesh nameLabel;
        [SerializeField] private Renderer[] bodyRenderers;

        // Cabeza y esferas de las manos, cuantizadas y con la marca de tiempo del dueño (opt-faseB-red2, NetHeadPose). Se escribe a 20 Hz junto
        // con las manos y el cuerpo, solo si algo cambió. Reemplaza a headPos/headRot/mainHandPos/secondaryHandPos (float, 30 Hz).
        private readonly NetworkVariable<NetHeadPose> headPose = new NetworkVariable<NetHeadPose>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        // Manitos de VR (muñeca + cierre de dedos), a 20 Hz. Valid = 0 en PC: los demás ven las esferas de siempre.
        private readonly NetworkVariable<NetHandPose> leftHandPose = new NetworkVariable<NetHandPose>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<NetHandPose> rightHandPose = new NetworkVariable<NetHandPose>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        // Aspecto del vestidor (NetAvatarLook: un byte por opción). 0 = todavía no llegó: se ve la cápsula.
        private readonly NetworkVariable<ulong> avatarLook = new NetworkVariable<ulong>(0UL, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<FixedString32Bytes> playerName = new NetworkVariable<FixedString32Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        // Cadera y pecho del cuerpo de VR, a 20 Hz con las manos. Valid = 0: los demás derivan el cuerpo de la cabeza y del andar.
        private readonly NetworkVariable<NetBodyPose> bodyPose = new NetworkVariable<NetBodyPose>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        // Brushbuddy del jugador, a 10 Hz. Flags = 0: no tiene (otra escena o apagado).
        private readonly NetworkVariable<NetBuddyPose> buddyPose = new NetworkVariable<NetBuddyPose>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        // fisica31: brazos de un jugador de PC que van a un punto (se los agarraron, empuja o agarra a otro), a 20 Hz. En VR viaja en la mano.
        private readonly NetworkVariable<NetArmReach> armReach = new NetworkVariable<NetArmReach>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private float nextReachSend;
        private readonly Vector3[] reachPoint = new Vector3[2];
        private readonly float[] reachWeight = new float[2];
        private const float ReachBlendRate = 9f, ReachFollowRate = 18f;

        // Vida (0..100), VR y desmayos del jugador (PlayerListMath.PackStatus), para la lista de jugadores y el aviso de desmayo.
        private readonly NetworkVariable<ushort> status = new NetworkVariable<ushort>(PlayerListMath.PackStatus(-1, false, 0), NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        // altura25: altura de los ojos de pie del dueño (mm sobre los pies; 0 = todavía no): su cuerpo se ve con los ojos a esa altura.
        private readonly NetworkVariable<ushort> standingEye = new NetworkVariable<ushort>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private float remoteBuiltEye; // altura25: altura de ojos con la que se armó la copia del cuerpo remoto (0 = la escala del prefab)

        /// <summary>Jugadores en red de esta máquina (el propio incluido), para la lista de jugadores.</summary>
        private static readonly System.Collections.Generic.List<NetPlayer> all = new System.Collections.Generic.List<NetPlayer>(8);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRoster() => all.Clear();

        /// <summary>Un salto de la raíz mayor que esto (m) en un cuadro se manda como teletransporte (portal, reaparición, duelo).</summary>
        public const float TeleportDistance = 3f;
        private const float BuddySendInterval = 0.1f;

        private RemotePlayerContext remoteContext;
        private Transform driver;           // a quien copia el dueno (null = jugador local del registro)
        private Camera labelCamera;
        private VrRemoteHands remoteHands;
        private float remoteHandLength; // brazos25: largo de la mano del cuerpo remoto (m), para la escala de sus manitos
        private Renderer handMainRenderer;
        private Renderer handSecondaryRenderer;
        private float nextHandSend;
        private readonly float[] handCurls = new float[NetHandMath.Digits];
        // Cuerpo del vestidor de un jugador remoto (copia del modelo local con su aspecto); null = cápsula.
        private AvatarAppearance remoteAppearance;
        private Transform remoteModel;
        private RemoteAvatarPose remotePose;
        private bool remoteModelFailed;
        private readonly int[] lookBuffer = new int[NetAvatarLook.Options];
        private bool lookKnown;
        private NetworkTransform netTransform;
        private float nextBuddySend;
        private BrushbuddyPuppet buddyPuppet;
        private bool buddyPuppetFailed;
        // Búfer de interpolación del remoto (opt-faseB-red2, PoseBufferMath): las muestras llegan con la marca del dueño y se reproducen
        // 0,1 s atrás de la más nueva, interpolando. Lo que sale de acá (cur*) es lo que se ve: cabeza, esferas, manos de VR y cuerpo.
        private struct PoseSample
        {
            public Vector3 Head, Main, Secondary;
            public Quaternion HeadRotation;
            public NetHandPose Left, Right;
            public NetBodyPose Body;
            public bool HoldsMain, HoldsSecondary; // multiplayer22: qué sostiene cada mano (PC: el brazo va a la esfera o cuelga)
        }
        private readonly double[] bufferTimes = new double[PoseBufferMath.Capacity];
        private readonly PoseSample[] bufferSamples = new PoseSample[PoseBufferMath.Capacity];
        private int bufferCount;
        private bool bufferStarted;
        private ushort bufferStamp;
        private NetHeadPose bufferHeader; // última cabecera recibida (marca y contenido): una muestra igual no se suma dos veces
        private double bufferNewest, playTime;
        private Vector3 curHead = StandingHead, curMain = DefaultMain, curSecondary = DefaultSecondary;
        private Quaternion curHeadRotation = Quaternion.identity;
        private bool curLeftValid, curRightValid;
        private Vector3 curLeftPosition, curRightPosition;
        private Quaternion curLeftRotation = Quaternion.identity, curRightRotation = Quaternion.identity;
        private readonly float[] curLeftCurls = new float[NetHandMath.Digits], curRightCurls = new float[NetHandMath.Digits];
        private readonly float[] curlsA = new float[NetHandMath.Digits], curlsB = new float[NetHandMath.Digits];
        private BodyPose curBody;
        private bool curHoldsMain = true, curHoldsSecondary = true;
        private PlayerInteractor localInteractor; // dueño: qué sostiene cada mano (multiplayer22)
        // Dueño: últimas esferas conocidas (las pruebas con driver no tienen manos).
        private Vector3 lastMainLocal = DefaultMain, lastSecondaryLocal = DefaultSecondary;
        private static MaterialPropertyBlock block;

        // LOD del remoto (opt-faseB-red, RemoteLodMath): distancia a la cámara local y si se ve; decide cada cuántos cuadros se posan el
        // cuerpo, las manos y el gusano, si proyectan sombra y cuántos huesos usa el pielado. Los renderers se anotan con su valor original
        // al armarse (y al cambiar de ropa) para poder volver a «cerca» tal cual.
        private RemoteLod lod = RemoteLod.Near;
        private bool lodDirty = true;
        private float poseDt;
        private readonly List<Renderer> lodBody = new List<Renderer>(16);
        private readonly List<UnityEngine.Rendering.ShadowCastingMode> lodBodyShadow = new List<UnityEngine.Rendering.ShadowCastingMode>(16);
        private readonly List<SkinnedMeshRenderer> lodSkins = new List<SkinnedMeshRenderer>(8);
        private readonly List<SkinQuality> lodSkinQuality = new List<SkinQuality>(8);
        private readonly List<Renderer> lodBuddy = new List<Renderer>(8);
        private readonly List<UnityEngine.Rendering.ShadowCastingMode> lodBuddyShadow = new List<UnityEngine.Rendering.ShadowCastingMode>(8);
        private readonly List<SkinnedMeshRenderer> lodBuddySkins = new List<SkinnedMeshRenderer>(2);
        private BrushbuddyRig buddyRig;

        /// <summary>Nivel de detalle con que esta máquina anima a este jugador remoto (pruebas y diagnóstico).</summary>
        public RemoteLod Lod => lod;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private static readonly Vector3 StandingHead = new Vector3(0f, 0.7f, 0f);
        private static readonly Vector3 DefaultMain = new Vector3(0.3f, 0.2f, 0.3f);
        private static readonly Vector3 DefaultSecondary = new Vector3(-0.3f, 0.2f, 0.3f);

        public Transform Head => head;
        public string DisplayName => playerName.Value.ToString();

        /// <summary>Solo pruebas: hace que el dueno copie a este transform en vez de al jugador local.</summary>
        public void SetDriver(Transform t) => driver = t;

        private static Transform spectatorPark;

        /// <summary>
        /// Dueño en modo espectador: el avatar de red copia un punto lejos y bajo tierra (los demas no lo ven ni le pegan). Usa el
        /// mismo camino que el driver de las pruebas, asi que no cambia nada de lo que viaja por la red.
        /// </summary>
        private void ApplySpectator()
        {
            if (!IsOwner) return;
            if (SpectatorState.Active)
            {
                if (spectatorPark == null)
                {
                    var go = new GameObject("SpectatorPark") { hideFlags = HideFlags.HideInHierarchy };
                    DontDestroyOnLoad(go);
                    go.transform.position = SpectatorState.ParkedPosition;
                    spectatorPark = go.transform;
                }
                if (driver == null) driver = spectatorPark;
            }
            else if (driver != null && driver == spectatorPark) driver = null;
        }

        public override void OnNetworkSpawn()
        {
            Tint();
            netTransform = GetComponent<NetworkTransform>();
            if (!all.Contains(this)) all.Add(this);
            PlayerRoster.Provider = FillRoster;
            PlayerRoster.RoomCodeProvider = CurrentRoomCode;
            status.OnValueChanged += OnStatusChanged;
            standingEye.OnValueChanged += OnStandingEyeChanged;
            if (IsOwner)
            {
                PlayerRegistry.LocalOwnerId = (int)OwnerClientId;
                playerName.Value = new FixedString32Bytes(NetSession.PlayerName);
                SendLook();
                AvatarAppearance.Changed += SendLook;
                SpectatorState.Changed += ApplySpectator;
                ApplySpectator();
                SetVisible(false);
            }
            else
            {
                remoteContext = new RemotePlayerContext(this);
                PlayerRegistry.Register(remoteContext);
                SetVisible(true);
                remoteHands = VrRemoteHands.Mount(transform);
                if (remoteHands != null) remoteHands.SetSmoothing(false); // ya llega interpolada por el búfer (opt-faseB-red2)
                if (handMain != null) handMainRenderer = handMain.GetComponent<Renderer>();
                if (handSecondary != null) handSecondaryRenderer = handSecondary.GetComponent<Renderer>();
                if (!ShowHandSpheres)
                {
                    if (handMainRenderer != null) handMainRenderer.enabled = false;
                    if (handSecondaryRenderer != null) handSecondaryRenderer.enabled = false;
                }
                playerName.OnValueChanged += OnNameChanged;
                ShowName(playerName.Value.ToString());
                avatarLook.OnValueChanged += OnLookChanged;
                ShowLook(avatarLook.Value);
                buddyPose.OnValueChanged += OnBuddyChanged;
                ShowBuddy(buddyPose.Value);
                if (IsServer) NetPlayerContact.Mount(this); // el anfitrión decide los golpes de objetos a este jugador
            }
        }

        public override void OnNetworkDespawn()
        {
            if (remoteContext != null) { PlayerRegistry.Unregister(remoteContext); remoteContext = null; }
            all.Remove(this);
            if (all.Count == 0 && PlayerRoster.Provider == (System.Action<System.Collections.Generic.List<PlayerRosterEntry>>)FillRoster) { PlayerRoster.Provider = null; PlayerRoster.RoomCodeProvider = null; }
            status.OnValueChanged -= OnStatusChanged;
            standingEye.OnValueChanged -= OnStandingEyeChanged;
            playerName.OnValueChanged -= OnNameChanged;
            avatarLook.OnValueChanged -= OnLookChanged;
            buddyPose.OnValueChanged -= OnBuddyChanged;
            AvatarAppearance.Changed -= SendLook;
            SpectatorState.Changed -= ApplySpectator;
            if (buddyPuppet != null) { Destroy(buddyPuppet.gameObject); buddyPuppet = null; }
            if (remoteModel != null) { Destroy(remoteModel.gameObject); remoteModel = null; remotePose = null; remoteAppearance = null; }
            ClearLod();
            if (IsOwner) PlayerRegistry.LocalOwnerId = 0;
        }

        private void OnNameChanged(FixedString32Bytes previous, FixedString32Bytes now) => ShowName(now.ToString());

        /// <summary>Dueño: manda su vida, si está en VR y cuántas veces se desmayó (solo cuando cambia).</summary>
        private void SendStatus()
        {
            PlayerVitality v = PlayerVitality.Local;
            int health = v != null && v.Health != null ? PlayerListMath.Percent(v.Health.Fraction) : -1;
            ushort packed = PlayerListMath.PackStatus(health, PlatformDetector.IsVR, v != null ? v.Faints : 0);
            if (packed != status.Value) status.Value = packed;
            // altura25: y la altura de sus ojos de pie, cuando su cuerpo ya la tiene (cambia casi nunca).
            ushort eye = FullBodyIkMath.PackEye(PlayerAvatar.LocalStandingEye);
            if (eye != 0 && eye != standingEye.Value) standingEye.Value = eye;
        }

        /// <summary>
        /// altura25: remoto: si la altura de ojos del dueño cambió lo bastante (llegó después de armar el cuerpo, o pasó de PC a VR), el cuerpo
        /// se rearma con la escala nueva (sus huesos se miden al armarlo).
        /// </summary>
        private void OnStandingEyeChanged(ushort previous, ushort now)
        {
            if (IsOwner || remoteModel == null || !lookKnown) return;
            if (!FullBodyIkMath.NeedsRescale(remoteBuiltEye, FullBodyIkMath.UnpackEye(now))) return;
            Destroy(remoteModel.gameObject);
            remoteModel = null; remotePose = null; remoteAppearance = null;
            ShowLook(avatarLook.Value);
        }

        /// <summary>Remoto: si sumó un desmayo, se avisa a los demás (el dueño ya ve su propio cartel).</summary>
        private void OnStatusChanged(ushort previous, ushort now)
        {
            if (IsOwner) return;
            PlayerListMath.UnpackStatus(previous, out _, out _, out int before);
            PlayerListMath.UnpackStatus(now, out _, out _, out int after);
            if (after > before) Hud.Notify("net.faint", PlayerListMath.Name(Entry()) + " se desmayó y volvió al Nexo.", 3f);
        }

        private PlayerRosterEntry Entry()
        {
            PlayerListMath.UnpackStatus(status.Value, out int health, out bool vr, out int faints);
            return new PlayerRosterEntry
            {
                OwnerId = (int)OwnerClientId,
                Name = playerName.Value.ToString(),
                IsHost = OwnerClientId == NetworkManager.ServerClientId,
                IsLocal = IsOwner,
                IsVr = vr,
                HealthPercent = health,
                Faints = faints,
            };
        }

        private static string CurrentRoomCode() => NetSession.Exists && NetSession.Instance != null ? NetSession.Instance.JoinCode : "";

        private static void FillRoster(System.Collections.Generic.List<PlayerRosterEntry> into)
        {
            for (int i = 0; i < all.Count; i++) if (all[i] != null && all[i].IsSpawned) into.Add(all[i].Entry());
        }

        private void ShowName(string text) { if (nameLabel != null) nameLabel.text = text; }

        /// <summary>Dueño: manda su aspecto del vestidor (al entrar y cada vez que lo cambia en el grimorio).</summary>
        private void SendLook()
        {
            if (!IsSpawned || !IsOwner) return;
            avatarLook.Value = NetAvatarLook.Pack(AvatarAppearance.LocalLook());
        }

        private void OnLookChanged(ulong previous, ulong now) => ShowLook(now);

        /// <summary>Remoto: arma (una vez) el cuerpo del vestidor, esconde la cápsula y le pone el aspecto que llegó.</summary>
        private void ShowLook(ulong packed)
        {
            if (!NetAvatarLook.Unpack(packed, lookBuffer)) return;
            lookKnown = true;
            if (buddyPuppet != null) buddyPuppet.ApplyLook(lookBuffer); // el sombrerito del gusano sigue la ropa del dueño
            if (remoteHands != null) remoteHands.ApplyLook(lookBuffer); // manos VR del remoto: su piel y su túnica (manos13)
            if (remoteAppearance == null && !remoteModelFailed)
            {
                PlayerAvatar source = FindFirstObjectByType<PlayerAvatar>(FindObjectsInactive.Include);
                // Pivote del cuerpo: gira en Y hacia donde mira el cuerpo (RemoteAvatarPose) sin mover la raíz de red. La copia cuelga de él.
                Transform pivot = new GameObject("CuerpoRemoto").transform;
                pivot.gameObject.layer = gameObject.layer;
                pivot.SetParent(transform, false);
                Transform copyRoot = null;
                // altura25: con los ojos a la altura de los del dueño (si ya llegó; si no, la escala del prefab y se rearma al llegar).
                remoteBuiltEye = FullBodyIkMath.UnpackEye(standingEye.Value);
                remoteAppearance = source != null ? source.CreateRemote(pivot, remoteBuiltEye, out copyRoot, out remotePose) : null;
                // brazos25: largo de la mano del cuerpo, para agrandar las manitos de VR en proporción (se ven chicas al lado del cuerpo).
                if (remotePose != null) remoteHandLength = FullBodyIkMath.AvatarHandLength(PlayerAvatar.HandLength(copyRoot), remotePose.ForearmLength);
                remoteModel = pivot;
                if (remoteAppearance == null) { Destroy(pivot.gameObject); remoteModel = null; remotePose = null; remoteModelFailed = true; Debug.LogWarning("[Net] No se pudo armar el cuerpo del vestidor del jugador remoto: queda la cápsula.", this); return; }
                HideCapsule();
            }
            if (remoteAppearance != null)
            {
                remoteAppearance.ApplyLook(lookBuffer);
                CollectBodyLod(); // la ropa nueva puede traer otros renderers (pelo, sombrero)
            }
        }

        /// <summary>Con el cuerpo del vestidor no se ven la cápsula, la cabeza ni la nariz (las manos las maneja FollowNetwork).</summary>
        private void HideCapsule()
        {
            if (bodyRenderers == null) return;
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                Renderer r = bodyRenderers[i];
                if (r == null || r == handMainRenderer || r == handSecondaryRenderer) continue;
                r.enabled = false;
            }
        }

        /// <summary>Depuración: muestra las dos esferas de color que marcan los objetivos de las manos del avatar remoto. Apagado por defecto.</summary>
        public static bool ShowHandSpheres;

        private void SetVisible(bool on)
        {
            if (bodyRenderers != null)
                for (int i = 0; i < bodyRenderers.Length; i++)
                {
                    Renderer r = bodyRenderers[i];
                    if (r == null) continue;
                    bool isHandSphere = r == handMainRenderer || r == handSecondaryRenderer;
                    r.enabled = on && (!isHandSphere || ShowHandSpheres);
                }
            if (nameLabel != null) nameLabel.gameObject.SetActive(on);
        }

        private void Tint()
        {
            if (bodyRenderers == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            Color c = Color.HSVToRGB(Mathf.Repeat((int)OwnerClientId * 0.173f + 0.05f, 1f), 0.55f, 0.95f);
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                if (bodyRenderers[i] == null) continue;
                bodyRenderers[i].GetPropertyBlock(block);
                block.SetColor(BaseColor, c);
                bodyRenderers[i].SetPropertyBlock(block);
            }
        }

        private void LateUpdate()
        {
            if (!IsSpawned) return;
            if (IsOwner) { DriveFromSource(); SendStatus(); } else FollowNetwork();
        }

        /// <summary>Jugador de red de ese dueño (null si no está).</summary>
        public static NetPlayer ByOwner(ulong owner)
        {
            for (int i = 0; i < all.Count; i++) if (all[i] != null && all[i].OwnerClientId == owner) return all[i];
            return null;
        }

        /// <summary>fisica31: codo y muñeca (mundo) de un brazo de este jugador remoto como se ve acá. False sin cuerpo armado.</summary>
        public bool TryGetForearm(bool right, out Vector3 elbow, out Vector3 wrist)
        {
            elbow = wrist = Vector3.zero;
            return !IsOwner && remotePose != null && remotePose.TryGetForearm(right, out elbow, out wrist);
        }

        /// <summary>Dueño en PC: a dónde van sus brazos por <see cref="ArmReach"/> (recortado al largo del brazo), solo si cambia.</summary>
        private void SendReach(Transform eyes)
        {
            if (Time.unscaledTime < nextReachSend) return;
            nextReachSend = Time.unscaledTime + NetHandMath.SendInterval;
            NetArmReach next = default;
            if (!PlatformDetector.IsVR && eyes != null)
                for (int h = 0; h < 2; h++)
                {
                    bool right = h == 1;
                    if (!ArmReach.TryGet(right, out Vector3 world, out float weight) || weight < 0.05f) continue;
                    Vector3 shoulder = ArmGrabMath.Shoulder(eyes.position, transform.right, right);
                    next.Set(right, transform.InverseTransformPoint(ArmGrabMath.ClampReach(shoulder, world, ArmGrabMath.ArmLength)));
                }
            if (!next.Equals(armReach.Value)) armReach.Value = next;
        }

        /// <summary>Remoto: acerca (suave) el objetivo de cada brazo al punto que manda su dueño.</summary>
        private void BlendReach(bool right, ref Vector3 target, ref bool reach, float dt)
        {
            int h = right ? 1 : 0;
            bool active = armReach.Value.TryGet(right, out Vector3 point);
            if (active) reachPoint[h] = reachWeight[h] <= 0f ? point : Vector3.Lerp(reachPoint[h], point, 1f - Mathf.Exp(-ReachFollowRate * dt));
            reachWeight[h] = Mathf.MoveTowards(reachWeight[h], active ? 1f : 0f, ReachBlendRate * dt);
            if (reachWeight[h] <= 0f) return;
            target = reach ? Vector3.Lerp(target, reachPoint[h], reachWeight[h]) : reachPoint[h];
            reach |= active; // al terminar, StepReach lo devuelve a colgar
        }

        private void DriveFromSource()
        {
            Transform root, eyes, main = null, second = null;
            if (driver != null) { root = driver; eyes = driver; }
            else
            {
                IPlayerContext local = PlayerRegistry.Local;
                if (local == null || local.Root == null) return;
                root = local.Root; eyes = local.Head; main = local.MainHand; second = local.SecondaryHand;
            }
            // el avatar se pega al cuerpo local; la raiz de red lleva posicion y giro en Y (ClientNetworkTransform).
            // Un salto grande (portal, reaparicion) va como teletransporte: los demas no lo ven cruzar el mapa deslizandose.
            Quaternion yaw = Quaternion.Euler(0f, root.eulerAngles.y, 0f);
            if (netTransform != null && (root.position - transform.position).sqrMagnitude > TeleportDistance * TeleportDistance)
                netTransform.Teleport(root.position, yaw, transform.localScale);
            else transform.SetPositionAndRotation(root.position, yaw);
            if (driver == null) SendBuddy();
            SendPose(eyes, main, second);
            if (driver == null) SendReach(eyes);
        }

        /// <summary>
        /// Dueño, a 20 Hz: cabeza y esferas (NetHeadPose), manos de VR y pose del cuerpo, en el mismo cuadro (viajan en el mismo mensaje) y solo
        /// si algo cambió. La marca de tiempo nueva le dice al remoto cuándo se tomó la muestra.
        /// </summary>
        private void SendPose(Transform eyes, Transform main, Transform second)
        {
            if (Time.unscaledTime < nextHandSend) return;
            nextHandSend = Time.unscaledTime + NetHandMath.SendInterval;
            Vector3 headLocal, mainLocal, secondLocal;
            Quaternion headRotation;
            NetHandPose left = default, right = default;
            NetBodyPose body = default;
            if (driver == null && UI.MainMenu.IsActive)
            {
                // en el menu la camara orbita la torre: la cabeza queda en su sitio y las manos al costado
                headLocal = StandingHead;
                headRotation = Quaternion.identity;
                mainLocal = DefaultMain;
                secondLocal = DefaultSecondary;
            }
            else
            {
                headLocal = transform.InverseTransformPoint(eyes.position);
                headRotation = Quaternion.Inverse(transform.rotation) * eyes.rotation;
                if (main != null) lastMainLocal = transform.InverseTransformPoint(main.position);
                if (second != null) lastSecondaryLocal = transform.InverseTransformPoint(second.position);
                mainLocal = lastMainLocal;
                secondLocal = lastSecondaryLocal;
                if (driver == null)
                {
                    left = ReadHand(false);
                    right = ReadHand(true);
                    body = NetBodyPose.Encode(LocalBodyPose.Current);
                }
            }
            // Con las dos manos de VR seguidas, las esferas no hacen falta (los demás no las muestran).
            bool spheres = left.Valid == 0 || right.Valid == 0;
            NetHeadPose next = NetHeadPose.Encode(0, headLocal, headRotation, spheres, mainLocal, secondLocal, driver == null ? LocalHoldFlags() : (byte)0);
            NetHeadPose current = headPose.Value;
            if (current.Valid && next.SameContent(current) && left.Equals(leftHandPose.Value) && right.Equals(rightHandPose.Value) && body.Equals(bodyPose.Value))
                return; // quieto: no se manda nada (el remoto se queda en la última pose)
            leftHandPose.Value = left;
            rightHandPose.Value = right;
            bodyPose.Value = body;
            next.Stamp = NetHeadPose.StampFor(Time.unscaledTime);
            headPose.Value = next;
        }

        /// <summary>Dueño (multiplayer22): qué sostiene cada mano, para que los demás sepan si el brazo va a la esfera o cuelga.</summary>
        private byte LocalHoldFlags()
        {
            if (localInteractor == null)
            {
                IPlayerContext local = PlayerRegistry.Local;
                if (local == null || local.Root == null || !local.Root.TryGetComponent(out localInteractor)) return 0;
            }
            return NetHeadPose.HoldFlags(localInteractor.MainItem != null, localInteractor.SecondaryItem != null);
        }

        /// <summary>Dueño: manda su Brushbuddy a 10 Hz (o «no tiene»).</summary>
        private void SendBuddy()
        {
            if (Time.unscaledTime < nextBuddySend) return;
            nextBuddySend = Time.unscaledTime + BuddySendInterval;
            Brushbuddy buddy = BrushbuddySpawner.Current;
            if (buddy == null || !buddy.isActiveAndEnabled) { buddyPose.Value = default; return; }
            Transform t = buddy.transform;
            buddyPose.Value = NetBuddyPose.Encode(t.position, t.rotation, (byte)buddy.State, buddy.GroundSpeed, buddy.PlayerStillTime,
                                                  buddy.PlayerLooking, buddy.Celebrations, buddy.Startles);
        }

        private void OnBuddyChanged(NetBuddyPose previous, NetBuddyPose now) => ShowBuddy(now);

        /// <summary>Remoto: arma (una vez) la copia del gusano del dueño y le pasa lo que llegó; si el dueño ya no tiene, la saca.</summary>
        private void ShowBuddy(NetBuddyPose pose)
        {
            if (!pose.Valid)
            {
                if (buddyPuppet != null) { Destroy(buddyPuppet.gameObject); buddyPuppet = null; }
                lodBuddy.Clear(); lodBuddyShadow.Clear(); lodBuddySkins.Clear(); buddyRig = null;
                return;
            }
            if (buddyPuppet == null)
            {
                if (buddyPuppetFailed) return;
                buddyPuppet = BrushbuddySpawner.SpawnPuppet();
                if (buddyPuppet == null) { buddyPuppetFailed = true; return; }
                buddyPuppet.SetOwner(transform, head);
                CollectBuddyLod();
                if (lookKnown) buddyPuppet.ApplyLook(lookBuffer);
            }
            BuddyState state = pose.State <= (byte)BuddyState.Shake ? (BuddyState)pose.State : BuddyState.Idle;
            buddyPuppet.SetTarget(pose.Position, pose.Rotation, state, pose.GroundSpeed, pose.StillTime, pose.Looking, pose.Celebrations, pose.Startles);
        }

        /// <summary>Muñeca (relativa al avatar) y cierre de dedos de una mano local de VR; Valid = 0 si no hay manos de VR.</summary>
        private NetHandPose ReadHand(bool isRight)
        {
            VrArmsRig rig = VrArmsRig.LocalVr;
            if (rig == null || !rig.TryGetHand(isRight, out Vector3 position, out Quaternion rotation, handCurls)) return default;
            return NetHandPose.Encode(transform.InverseTransformPoint(position), Quaternion.Inverse(transform.rotation) * rotation, handCurls);
        }

        private void FollowNetwork()
        {
            UpdateLod();
            ReceivePose();
            PlayPose(Time.deltaTime);
            if (head != null) head.SetLocalPositionAndRotation(curHead, curHeadRotation);
            if (handMain != null) handMain.localPosition = curMain;
            if (handSecondary != null) handSecondary.localPosition = curSecondary;
            if (remoteHands != null)
            {
                remoteHands.SetTarget(false, curLeftValid, curLeftPosition, curLeftRotation, curLeftCurls);
                remoteHands.SetTarget(true, curRightValid, curRightPosition, curRightRotation, curRightCurls);
                // Con manitos de VR no se muestran las esferas de las manos.
                bool spheres = ShowHandSpheres && !(curLeftValid || curRightValid);
                if (handMainRenderer != null) handMainRenderer.enabled = spheres;
                if (handSecondaryRenderer != null) handSecondaryRenderer.enabled = spheres;
            }
            // El cuerpo (IK, marcha, cadera y pecho) se posa según el LOD, con el tiempo acumulado desde la última vez.
            poseDt += Time.deltaTime;
            if (RemoteLodMath.Due(Time.frameCount, RemoteLodMath.Interval(lod), LodStagger))
            {
                PoseRemoteBody(poseDt);
                poseDt = 0f;
            }
            if (nameLabel != null)
            {
                if (labelCamera == null) { var l = PlayerRegistry.Local; labelCamera = l != null && l.Head != null ? l.Head.GetComponent<Camera>() : Camera.main; }
                if (labelCamera != null)
                {
                    Transform t = nameLabel.transform;
                    t.position = (head != null ? head.position : transform.position) + Vector3.up * 0.38f;
                    t.rotation = Quaternion.LookRotation(t.position - labelCamera.transform.position);
                }
            }
        }

        /// <summary>
        /// Cuerpo del vestidor: camina según cómo se mueve la raíz por red, los brazos van a las manos y la cabeza gira como la del jugador.
        /// En VR las muñecas son las de las manos sincronizadas; si no hay (PC, o una mano sin seguimiento), la esfera de esa mano, asignada al
        /// brazo derecho o izquierdo por su lado. Nada extra por red.
        /// </summary>
        private void PoseRemoteBody(float dt)
        {
            if (remotePose == null) return;
            // brazos25: palmas de las manos de VR (codo y giro del antebrazo) y altura de la cabeza (largo del brazo calibrado).
            bool vr = remoteHands != null && (curLeftValid || curRightValid);
            remotePose.SetVrHands(curHead.y, vr,
                vr && curLeftValid ? remoteHands.PalmUp(false, curLeftRotation) : Vector3.zero,
                vr && curRightValid ? remoteHands.PalmUp(true, curRightRotation) : Vector3.zero, dt);
            if (vr) remoteHands.SetHandScale(FullBodyIkMath.HandScale(remoteHandLength * remotePose.ArmScale, remoteHands.HandLength));
            bool mainRight = RemoteGaitMath.MainIsRight(curMain, curSecondary);
            Vector3 leftTarget = curLeftValid ? curLeftPosition : (mainRight ? curSecondary : curMain);
            Vector3 rightTarget = curRightValid ? curRightPosition : (mainRight ? curMain : curSecondary);
            // multiplayer22: con mano de VR el brazo va a ella; con esfera (PC), solo si esa mano sostiene algo (si no, cuelga suelto).
            bool reachLeft = curLeftValid || (mainRight ? curHoldsSecondary : curHoldsMain);
            bool reachRight = curRightValid || (mainRight ? curHoldsMain : curHoldsSecondary);
            BlendReach(false, ref leftTarget, ref reachLeft, dt);
            BlendReach(true, ref rightTarget, ref reachRight, dt);
            remotePose.Tick(dt, curHeadRotation, leftTarget, rightTarget, curLeftValid, curRightValid, curBody, reachLeft, reachRight);
        }

        // ---------------------------------------------------------------- búfer de interpolación (opt-faseB-red2)

        /// <summary>Remoto: si llegó una muestra nueva (marca distinta), la suma al búfer con las manos y el cuerpo que vinieron con ella.</summary>
        private void ReceivePose()
        {
            NetHeadPose h = headPose.Value;
            // multiplayer22: se compara marca y contenido (antes solo la marca): tras un silencio de justo 65,5 s la marca se repite.
            if (!h.Valid || (bufferStarted && h.Equals(bufferHeader))) return;
            var sample = new PoseSample
            {
                Head = h.Head,
                HeadRotation = h.HeadRotation,
                Main = h.HasSpheres ? h.MainHand : (bufferCount > 0 ? bufferSamples[bufferCount - 1].Main : DefaultMain),
                Secondary = h.HasSpheres ? h.SecondaryHand : (bufferCount > 0 ? bufferSamples[bufferCount - 1].Secondary : DefaultSecondary),
                Left = leftHandPose.Value,
                Right = rightHandPose.Value,
                Body = bodyPose.Value,
                HoldsMain = h.HoldsMain,
                HoldsSecondary = h.HoldsSecondary,
            };
            double t = bufferStarted ? PoseBufferMath.Unwrap(bufferNewest, bufferStamp, h.Stamp) : 0.0;
            if (!bufferStarted)
            {
                bufferStarted = true;
                playTime = t - PoseBufferMath.Delay;
            }
            else if (bufferCount > 0 && PoseBufferMath.NeedsHold(bufferNewest, t))
            {
                // Estuvo quieto (no mandó nada): arranca a moverse ahora, no en cámara lenta desde la pose vieja.
                PushSample(t - PoseBufferMath.SendInterval, bufferSamples[bufferCount - 1]);
                playTime = t - PoseBufferMath.Delay;
            }
            PushSample(t, sample);
            bufferStamp = h.Stamp;
            bufferHeader = h;
            bufferNewest = t;
        }

        private void PushSample(double time, PoseSample sample)
        {
            if (bufferCount == PoseBufferMath.Capacity)
            {
                for (int i = 1; i < bufferCount; i++) { bufferTimes[i - 1] = bufferTimes[i]; bufferSamples[i - 1] = bufferSamples[i]; }
                bufferCount--;
            }
            bufferTimes[bufferCount] = time;
            bufferSamples[bufferCount] = sample;
            bufferCount++;
        }

        /// <summary>Remoto: avanza el reloj de reproducción e interpola la pose que se ve (cur*).</summary>
        private void PlayPose(float dt)
        {
            if (bufferCount == 0) return;
            playTime = PoseBufferMath.Advance(playTime, bufferNewest, dt, out _);
            int i = PoseBufferMath.Bracket(bufferTimes, bufferCount, playTime, out float f);
            PoseSample a = bufferSamples[i];
            PoseSample b = i + 1 < bufferCount ? bufferSamples[i + 1] : a;
            if (i + 1 >= bufferCount) f = 0f;
            curHead = Vector3.Lerp(a.Head, b.Head, f);
            curHeadRotation = Quaternion.Slerp(a.HeadRotation, b.HeadRotation, f);
            curMain = Vector3.Lerp(a.Main, b.Main, f);
            curSecondary = Vector3.Lerp(a.Secondary, b.Secondary, f);
            curHoldsMain = b.HoldsMain;
            curHoldsSecondary = b.HoldsSecondary;
            BlendHand(a.Left, b.Left, f, out curLeftValid, out curLeftPosition, out curLeftRotation, curLeftCurls);
            BlendHand(a.Right, b.Right, f, out curRightValid, out curRightPosition, out curRightRotation, curRightCurls);
            BodyPose ba = a.Body.Decode(), bb = b.Body.Decode();
            if (ba.Valid && bb.Valid)
            {
                curBody.Valid = true;
                curBody.PelvisLocal = Vector3.Lerp(ba.PelvisLocal, bb.PelvisLocal, f);
                curBody.PelvisLocalRot = Quaternion.Slerp(ba.PelvisLocalRot, bb.PelvisLocalRot, f);
                curBody.SpineLocalRot = Quaternion.Slerp(ba.SpineLocalRot, bb.SpineLocalRot, f);
                curBody.ChestLocalRot = Quaternion.Slerp(ba.ChestLocalRot, bb.ChestLocalRot, f);
                curBody.BodyYaw = Mathf.LerpAngle(ba.BodyYaw, bb.BodyYaw, f);
            }
            else curBody = f < 0.5f ? ba : bb; // la pose aparece o se va: sin mezclar con una que no hay
        }

        /// <summary>Mezcla dos poses de mano de VR (muñeca y dedos). Si una no tiene seguimiento, se usa la otra tal cual.</summary>
        private void BlendHand(NetHandPose a, NetHandPose b, float f, out bool valid, out Vector3 position, out Quaternion rotation, float[] curls)
        {
            if (a.Valid == 0 || b.Valid == 0)
            {
                NetHandPose only = b.Valid != 0 ? b : a;
                valid = only.Valid != 0;
                position = valid ? only.Position : Vector3.zero;
                rotation = valid ? only.Rotation : Quaternion.identity;
                if (valid) only.ReadCurls(curls);
                return;
            }
            valid = true;
            position = Vector3.Lerp(a.Position, b.Position, f);
            rotation = Quaternion.Slerp(a.Rotation, b.Rotation, f);
            a.ReadCurls(curlsA);
            b.ReadCurls(curlsB);
            for (int d = 0; d < curls.Length; d++) curls[d] = Mathf.Lerp(curlsA[d], curlsB[d], f);
        }

        // ---------------------------------------------------------------- LOD del remoto (opt-faseB-red)

        /// <summary>Desfase por jugador: los remotos del mismo nivel se posan en cuadros distintos.</summary>
        private int LodStagger => (int)(OwnerClientId % 8UL);

        /// <summary>Cada cuadro: nivel por distancia a la cámara local y visibilidad del cuerpo; si cambió, aplica el detalle.</summary>
        private void UpdateLod()
        {
            if (labelCamera == null) { var l = PlayerRegistry.Local; labelCamera = l != null && l.Head != null ? l.Head.GetComponent<Camera>() : Camera.main; }
            float distance = labelCamera != null ? Vector3.Distance(labelCamera.transform.position, transform.position) : float.NaN;
            RemoteLod next = RemoteLodMath.Level(distance, BodyVisible(), lod, Rendering.GraphicsQuality.Profile.RemoteLodScale);
            if (next == lod && !lodDirty) return;
            lod = next;
            lodDirty = false;
            ApplyLod();
        }

        /// <summary>Algún renderer del cuerpo (o del gusano) lo dibuja una cámara este cuadro. Sin cuerpo armado cuenta como visible.</summary>
        private bool BodyVisible()
        {
            if (lodBody.Count == 0) return true;
            for (int i = 0; i < lodBody.Count; i++) { Renderer r = lodBody[i]; if (r != null && r.enabled && r.isVisible) return true; }
            for (int i = 0; i < lodBuddy.Count; i++) { Renderer r = lodBuddy[i]; if (r != null && r.enabled && r.isVisible) return true; }
            return false;
        }

        private void ApplyLod()
        {
            bool shadows = RemoteLodMath.Shadows(lod);
            for (int i = 0; i < lodBody.Count; i++)
                if (lodBody[i] != null) lodBody[i].shadowCastingMode = shadows ? lodBodyShadow[i] : UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < lodSkins.Count; i++)
                if (lodSkins[i] != null) lodSkins[i].quality = RemoteLodMath.Quality(lod, lodSkinQuality[i]);
            for (int i = 0; i < lodBuddy.Count; i++)
                if (lodBuddy[i] != null) lodBuddy[i].shadowCastingMode = shadows ? lodBuddyShadow[i] : UnityEngine.Rendering.ShadowCastingMode.Off;
            bool alwaysSkinned = RemoteLodMath.BuddyAlwaysSkinned(lod);
            for (int i = 0; i < lodBuddySkins.Count; i++) if (lodBuddySkins[i] != null) lodBuddySkins[i].updateWhenOffscreen = alwaysSkinned;
            int interval = RemoteLodMath.Interval(lod);
            if (remoteHands != null) remoteHands.SetLod(interval, RemoteLodMath.Fingers(lod), LodStagger);
            if (buddyRig != null) buddyRig.SetLod(interval, LodStagger);
        }

        /// <summary>Anota los renderers del cuerpo del vestidor con su sombra y su calidad de pielado originales (al armarse y al cambiar de ropa).</summary>
        private void CollectBodyLod()
        {
            RestoreBodyLod();
            lodBody.Clear(); lodBodyShadow.Clear(); lodSkins.Clear(); lodSkinQuality.Clear();
            if (remoteModel == null) return;
            remoteModel.GetComponentsInChildren(true, lodBody);
            for (int i = 0; i < lodBody.Count; i++)
            {
                lodBodyShadow.Add(lodBody[i].shadowCastingMode);
                if (lodBody[i] is SkinnedMeshRenderer skin) { lodSkins.Add(skin); lodSkinQuality.Add(skin.quality); }
            }
            lodDirty = true;
        }

        /// <summary>Anota los renderers de la copia del gusano (con el sombrero) y su rig.</summary>
        private void CollectBuddyLod()
        {
            lodBuddy.Clear(); lodBuddyShadow.Clear(); lodBuddySkins.Clear();
            buddyRig = null;
            if (buddyPuppet == null) return;
            buddyRig = buddyPuppet.GetComponent<BrushbuddyRig>();
            buddyPuppet.GetComponentsInChildren(true, lodBuddy);
            for (int i = 0; i < lodBuddy.Count; i++)
            {
                lodBuddyShadow.Add(lodBuddy[i].shadowCastingMode);
                if (lodBuddy[i] is SkinnedMeshRenderer skin)
                {
                    lodBuddySkins.Add(skin);
                    // Sin updateWhenOffscreen se recorta con la caja de reposo: se agranda para que no se apague al levantar la cabeza (KI-160).
                    Bounds b = skin.localBounds;
                    b.Expand(0.6f);
                    skin.localBounds = b;
                }
            }
            lodDirty = true;
        }

        /// <summary>Vuelve el cuerpo a su sombra y pielado originales (antes de volver a anotar).</summary>
        private void RestoreBodyLod()
        {
            for (int i = 0; i < lodBody.Count; i++) if (lodBody[i] != null) lodBody[i].shadowCastingMode = lodBodyShadow[i];
            for (int i = 0; i < lodSkins.Count; i++) if (lodSkins[i] != null) lodSkins[i].quality = lodSkinQuality[i];
        }

        private void ClearLod()
        {
            lodBody.Clear(); lodBodyShadow.Clear(); lodSkins.Clear(); lodSkinQuality.Clear();
            lodBuddy.Clear(); lodBuddyShadow.Clear(); lodBuddySkins.Clear();
            buddyRig = null;
            lod = RemoteLod.Near;
            lodDirty = true;
        }

    }

    /// <summary>Contexto de un jugador remoto (otro cliente) para <see cref="PlayerRegistry"/>.</summary>
    public sealed class RemotePlayerContext : IPlayerContext
    {
        private readonly NetPlayer player;
        public RemotePlayerContext(NetPlayer p) { player = p; }
        public int OwnerId => player != null ? (int)player.OwnerClientId : -1;
        public bool IsLocal => false;
        public Transform Root => player != null ? player.transform : null;
        public Transform Head => player != null ? player.Head : null;
        public Transform MainHand => null;
        public Transform SecondaryHand => null;
        public bool IsAlive => player != null && player.IsSpawned;
    }
}
