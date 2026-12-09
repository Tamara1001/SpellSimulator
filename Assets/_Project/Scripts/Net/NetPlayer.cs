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

        private readonly NetworkVariable<Vector3> headPos = new NetworkVariable<Vector3>(new Vector3(0f, 0.7f, 0f), NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<Quaternion> headRot = new NetworkVariable<Quaternion>(Quaternion.identity, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<Vector3> mainHandPos = new NetworkVariable<Vector3>(new Vector3(0.3f, 0.2f, 0.3f), NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<Vector3> secondaryHandPos = new NetworkVariable<Vector3>(new Vector3(-0.3f, 0.2f, 0.3f), NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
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

        // Vida (0..100), VR y desmayos del jugador (PlayerListMath.PackStatus), para la lista de jugadores y el aviso de desmayo.
        private readonly NetworkVariable<ushort> status = new NetworkVariable<ushort>(PlayerListMath.PackStatus(-1, false, 0), NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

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
        private BodyPose smoothBody;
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

        public Transform Head => head;
        public string DisplayName => playerName.Value.ToString();

        /// <summary>Solo pruebas: hace que el dueno copie a este transform en vez de al jugador local.</summary>
        public void SetDriver(Transform t) => driver = t;

        public override void OnNetworkSpawn()
        {
            Tint();
            netTransform = GetComponent<NetworkTransform>();
            if (!all.Contains(this)) all.Add(this);
            PlayerRoster.Provider = FillRoster;
            PlayerRoster.RoomCodeProvider = CurrentRoomCode;
            status.OnValueChanged += OnStatusChanged;
            if (IsOwner)
            {
                PlayerRegistry.LocalOwnerId = (int)OwnerClientId;
                playerName.Value = new FixedString32Bytes(NetSession.PlayerName);
                SendLook();
                AvatarAppearance.Changed += SendLook;
                SetVisible(false);
            }
            else
            {
                remoteContext = new RemotePlayerContext(this);
                PlayerRegistry.Register(remoteContext);
                SetVisible(true);
                remoteHands = VrRemoteHands.Mount(transform);
                if (handMain != null) handMainRenderer = handMain.GetComponent<Renderer>();
                if (handSecondary != null) handSecondaryRenderer = handSecondary.GetComponent<Renderer>();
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
            playerName.OnValueChanged -= OnNameChanged;
            avatarLook.OnValueChanged -= OnLookChanged;
            buddyPose.OnValueChanged -= OnBuddyChanged;
            AvatarAppearance.Changed -= SendLook;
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
                remoteAppearance = source != null ? source.CreateRemote(pivot, out _, out remotePose) : null;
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

        private void SetVisible(bool on)
        {
            if (bodyRenderers != null) for (int i = 0; i < bodyRenderers.Length; i++) if (bodyRenderers[i] != null) bodyRenderers[i].enabled = on;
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
            if (driver == null && UI.MainMenu.IsActive)
            {
                // en el menu la camara orbita la torre: la cabeza queda en su sitio y las manos al costado
                headPos.Value = StandingHead;
                headRot.Value = Quaternion.identity;
                mainHandPos.Value = new Vector3(0.3f, 0.2f, 0.3f);
                secondaryHandPos.Value = new Vector3(-0.3f, 0.2f, 0.3f);
                leftHandPose.Value = default;
                rightHandPose.Value = default;
                bodyPose.Value = default;
                return;
            }
            headPos.Value = transform.InverseTransformPoint(eyes.position);
            headRot.Value = Quaternion.Inverse(transform.rotation) * eyes.rotation;
            if (main != null) mainHandPos.Value = transform.InverseTransformPoint(main.position);
            if (second != null) secondaryHandPos.Value = transform.InverseTransformPoint(second.position);
            if (driver == null && Time.unscaledTime >= nextHandSend)
            {
                nextHandSend = Time.unscaledTime + NetHandMath.SendInterval;
                leftHandPose.Value = ReadHand(false);
                rightHandPose.Value = ReadHand(true);
                bodyPose.Value = NetBodyPose.Encode(LocalBodyPose.Current);
            }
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
            float k = 1f - Mathf.Exp(-18f * Time.deltaTime);
            if (head != null) { head.localPosition = Vector3.Lerp(head.localPosition, headPos.Value, k); head.localRotation = Quaternion.Slerp(head.localRotation, headRot.Value, k); }
            if (handMain != null) handMain.localPosition = Vector3.Lerp(handMain.localPosition, mainHandPos.Value, k);
            if (handSecondary != null) handSecondary.localPosition = Vector3.Lerp(handSecondary.localPosition, secondaryHandPos.Value, k);
            if (remoteHands != null)
            {
                ApplyHand(false, leftHandPose.Value);
                ApplyHand(true, rightHandPose.Value);
                // Con manitos de VR no se muestran las esferas de las manos.
                bool spheres = !(leftHandPose.Value.Valid != 0 || rightHandPose.Value.Valid != 0);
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
            Vector3 main = handMain != null ? handMain.localPosition : mainHandPos.Value;
            Vector3 second = handSecondary != null ? handSecondary.localPosition : secondaryHandPos.Value;
            bool mainRight = RemoteGaitMath.MainIsRight(main, second);
            NetHandPose left = leftHandPose.Value, right = rightHandPose.Value;
            Vector3 leftTarget = left.Valid != 0 ? left.Position : (mainRight ? second : main);
            Vector3 rightTarget = right.Valid != 0 ? right.Position : (mainRight ? main : second);
            Quaternion headLocal = head != null ? head.localRotation : headRot.Value;
            remotePose.Tick(dt, headLocal, leftTarget, rightTarget, left.Valid != 0, right.Valid != 0, SmoothBody(bodyPose.Value.Decode(), dt));
        }

        /// <summary>La pose del cuerpo llega a 20 Hz: se suaviza como la cabeza (sin escalones).</summary>
        private BodyPose SmoothBody(BodyPose target, float dt)
        {
            if (!target.Valid) { smoothBody = default; return target; }
            if (!smoothBody.Valid) { smoothBody = target; return smoothBody; }
            float k = 1f - Mathf.Exp(-18f * dt);
            smoothBody.PelvisLocal = Vector3.Lerp(smoothBody.PelvisLocal, target.PelvisLocal, k);
            smoothBody.PelvisLocalRot = Quaternion.Slerp(smoothBody.PelvisLocalRot, target.PelvisLocalRot, k);
            smoothBody.SpineLocalRot = Quaternion.Slerp(smoothBody.SpineLocalRot, target.SpineLocalRot, k);
            smoothBody.ChestLocalRot = Quaternion.Slerp(smoothBody.ChestLocalRot, target.ChestLocalRot, k);
            smoothBody.BodyYaw = Mathf.LerpAngle(smoothBody.BodyYaw, target.BodyYaw, k);
            return smoothBody;
        }

        // ---------------------------------------------------------------- LOD del remoto (opt-faseB-red)

        /// <summary>Desfase por jugador: los remotos del mismo nivel se posan en cuadros distintos.</summary>
        private int LodStagger => (int)(OwnerClientId % 8UL);

        /// <summary>Cada cuadro: nivel por distancia a la cámara local y visibilidad del cuerpo; si cambió, aplica el detalle.</summary>
        private void UpdateLod()
        {
            if (labelCamera == null) { var l = PlayerRegistry.Local; labelCamera = l != null && l.Head != null ? l.Head.GetComponent<Camera>() : Camera.main; }
            float distance = labelCamera != null ? Vector3.Distance(labelCamera.transform.position, transform.position) : float.NaN;
            RemoteLod next = RemoteLodMath.Level(distance, BodyVisible(), lod);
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

        private void ApplyHand(bool isRight, NetHandPose pose)
        {
            if (pose.Valid == 0) { remoteHands.SetTarget(isRight, false, Vector3.zero, Quaternion.identity, handCurls); return; }
            pose.ReadCurls(handCurls);
            remoteHands.SetTarget(isRight, true, pose.Position, pose.Rotation, handCurls);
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
