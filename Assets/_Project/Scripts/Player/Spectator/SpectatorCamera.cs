using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;
using SpellSimulator.Core;
using SpellSimulator.UI;

namespace SpellSimulator.Player.Spectator
{
    /// <summary>
    /// Modo espectador de PC para grabar el multijugador desde afuera (video de entrega). F8 entra y sale (o el argumento
    /// <c>-spectator</c> al abrir el juego). Toma la camara del jugador como lo hace el menu (apaga el CinemachineBrain), cierra la
    /// entrada del juego (<see cref="InputGate.None"/>), esconde el HUD y el cuerpo propio, y la red estaciona el avatar propio lejos
    /// (<see cref="SpectatorState"/>), asi que los demas no lo ven. Tomas: vuelo libre, tercera y primera persona de un jugador,
    /// grupo, aerea y puntos guardados, con transiciones suaves; el director automatico elige toma y jugador solo.
    /// En VR no existe. Ver Docs/GAME_DESIGN.md (controles del espectador).
    /// </summary>
    [DefaultExecutionOrder(10000)] // despues de todo lo que mueve la camara del jugador
    public sealed class SpectatorCamera : MonoBehaviour
    {
        private const string PointsKey = "Spectator.Points";
        private const int MaxPlayers = 16, MaxPoints = 9;
        private const float LookSensitivity = 0.08f, OrbitSensitivity = 0.15f;
        private const float AutoOrbitDegPerSec = 3f;

        public static SpectatorCamera Instance { get; private set; }

        /// <summary>Toma actual (para el smoke y el cartelito).</summary>
        public SpectatorShot Shot => shot;
        public bool DirectorOn => director;
        public float BlendSeconds => blendSeconds;
        public int PointCount => points.Count;
        /// <summary>Cartel de ayuda en pantalla (H). El trailer lo apaga para grabar.</summary>
        public bool Overlay { get => overlay; set => overlay = value; }

        // ---- camara tomada
        private Camera cam;
        private Transform camT;
        private Vector3 savedLocalPos;
        private Quaternion savedLocalRot;
        private float savedFov;
        private readonly List<Behaviour> brains = new List<Behaviour>(2);
        private PlayerInputReader input;
        private InputGate savedGate;
        private CursorLockMode savedLock;
        private bool savedCursorVisible;
        private readonly List<Renderer> hiddenRenderers = new List<Renderer>(64);
        private readonly List<UIDocument> hiddenDocs = new List<UIDocument>(16);
        private readonly List<UnityEngine.Canvas> hiddenCanvases = new List<UnityEngine.Canvas>(8);
        private bool autoArg, autoTried;

        // ---- tomas
        private SpectatorShot shot = SpectatorShot.Free;
        private bool director;
        private int targetOwner = int.MinValue;
        private Vector3 rigPos;
        private Quaternion rigRot = Quaternion.identity;
        private Vector3 blendFromPos;
        private Quaternion blendFromRot = Quaternion.identity;
        private float blendStart = -1f, blendDuration = 1f;
        private float blendSeconds = 1.2f;
        private bool snapRig;

        // vuelo libre
        private Vector3 freeVel;
        private float freeYaw, freePitch, freeYawSmooth, freePitchSmooth, freeSpeed = 8f;
        // seguimiento
        private float orbitYaw, orbitPitch = 14f, followDistance = 4f;
        // grupo / aerea / punto
        private float groupYaw, groupPitch = 28f, groupScale = 1f;
        private int pointIndex;
        private float pointStart;
        private readonly List<Pose> points = new List<Pose>(MaxPoints);

        // ---- jugadores y director
        private readonly List<IPlayerContext> remote = new List<IPlayerContext>(MaxPlayers);
        private readonly Dictionary<int, float> activity = new Dictionary<int, float>(MaxPlayers);
        private readonly Dictionary<int, float> lastShown = new Dictionary<int, float>(MaxPlayers);
        private readonly Dictionary<int, Vector3> lastRoot = new Dictionary<int, Vector3>(MaxPlayers);
        private readonly float[] actBuf = new float[MaxPlayers];
        private readonly float[] sinceBuf = new float[MaxPlayers];
        private readonly Vector3[] posBuf = new Vector3[MaxPlayers];
        private float nextShotAt, shotStartedAt;
        private System.Random rng = new System.Random(1234);
        private int pendingSpellOwner = int.MinValue;

        // ---- cartelito
        private bool overlay = true;
        private string label = "";
        private bool labelDirty = true;
        private GUIStyle labelStyle;
        private readonly StringBuilder sb = new StringBuilder(256);

        public static bool Active => SpectatorState.Active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null || Application.isBatchMode) return;
            // auditoria-quickwins (#21): en el visor no hay segunda pantalla para el espectador, y su OnGUI hacía correr IMGUI cada cuadro.
            if (Application.platform == RuntimePlatform.Android) return;
            var go = new GameObject("SpectatorCamera");
            DontDestroyOnLoad(go);
            go.AddComponent<SpectatorCamera>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++) if (args[i] == "-spectator") autoArg = true;
            LoadPoints();
            SpellActivity.Cast += OnSpellCast;
        }

        private void OnDestroy()
        {
            SpellActivity.Cast -= OnSpellCast;
            if (Instance == this)
            {
                if (SpectatorState.Active) Exit();
                Instance = null;
            }
        }

        // ================================================================ entrar / salir

        /// <summary>Entra al modo espectador. Devuelve false si no se puede (VR, menu abierto, sin camara).</summary>
        public bool Enter()
        {
            if (SpectatorState.Active) return true;
            if (PlatformDetector.IsVR || MainMenu.IsActive || BookReaderUI.IsOpen || FocusMode.Active) return false;
            cam = Camera.main;
            if (cam == null) return false;
            camT = cam.transform;
            savedLocalPos = camT.localPosition;
            savedLocalRot = camT.localRotation;
            savedFov = cam.fieldOfView;

            brains.Clear();
            foreach (Behaviour b in cam.GetComponents<Behaviour>())
                if (b != null && b.enabled && b.GetType().Name == "CinemachineBrain") { b.enabled = false; brains.Add(b); }

            input = FindFirstObjectByType<PlayerInputReader>();
            if (input != null) { savedGate = input.Gate; input.Gate = InputGate.None; }

            HideLocalBody();
            HideHud();
            savedLock = Cursor.lockState;
            savedCursorVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            freeYaw = freeYawSmooth = camT.eulerAngles.y;
            freePitch = freePitchSmooth = NormalizePitch(camT.eulerAngles.x);
            freeVel = Vector3.zero;
            rigPos = camT.position;
            rigRot = camT.rotation;
            blendStart = -1f;
            shot = SpectatorShot.Free;
            director = false;
            groupYaw = camT.eulerAngles.y;
            labelDirty = true;
            SpectatorState.Set(true);
            Debug.Log("[Espectador] adentro (F8 o Esc para salir)");
            return true;
        }

        /// <summary>Sale del modo espectador y devuelve la camara, la entrada, el HUD y el cuerpo como estaban.</summary>
        public void Exit()
        {
            if (!SpectatorState.Active) return;
            if (camT != null)
            {
                camT.localPosition = savedLocalPos;
                camT.localRotation = savedLocalRot;
            }
            if (cam != null) cam.fieldOfView = savedFov;
            for (int i = 0; i < brains.Count; i++) if (brains[i] != null) brains[i].enabled = true;
            brains.Clear();
            if (input != null) input.Gate = savedGate == InputGate.None ? InputGate.Full : savedGate;
            for (int i = 0; i < hiddenRenderers.Count; i++) if (hiddenRenderers[i] != null) hiddenRenderers[i].enabled = true;
            hiddenRenderers.Clear();
            ShowHud();
            Cursor.lockState = savedLock;
            Cursor.visible = savedCursorVisible;
            SpectatorState.Set(false);
            Debug.Log("[Espectador] afuera");
        }

        private void HideLocalBody()
        {
            hiddenRenderers.Clear();
            IPlayerContext local = PlayerRegistry.Local;
            if (local != null && local.IsLocal && local.Root != null) CollectRenderers(local.Root);
            if (camT != null) CollectRenderers(camT);
        }

        private void CollectRenderers(Transform root)
        {
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(false))
                if (r != null && r.enabled && !hiddenRenderers.Contains(r)) { r.enabled = false; hiddenRenderers.Add(r); }
        }

        private void HideHud()
        {
            hiddenDocs.Clear();
            foreach (UIDocument d in FindObjectsByType<UIDocument>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (d != null && d.rootVisualElement != null) hiddenDocs.Add(d);
            hiddenCanvases.Clear();
            foreach (UnityEngine.Canvas c in FindObjectsByType<UnityEngine.Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (c != null && c.enabled && c.isRootCanvas && c.renderMode != RenderMode.WorldSpace) { c.enabled = false; hiddenCanvases.Add(c); }
            KeepHudHidden();
        }

        /// <summary>Cada cuadro: el HUD puede volver a mostrarse solo; se lo vuelve a esconder (sin alocar).</summary>
        private void KeepHudHidden()
        {
            for (int i = 0; i < hiddenDocs.Count; i++)
            {
                UIDocument d = hiddenDocs[i];
                if (d == null || d.rootVisualElement == null) continue;
                if (d.rootVisualElement.style.display != DisplayStyle.None) d.rootVisualElement.style.display = DisplayStyle.None;
            }
        }

        private void ShowHud()
        {
            for (int i = 0; i < hiddenDocs.Count; i++)
                if (hiddenDocs[i] != null && hiddenDocs[i].rootVisualElement != null) hiddenDocs[i].rootVisualElement.style.display = StyleKeyword.Null;
            hiddenDocs.Clear();
            for (int i = 0; i < hiddenCanvases.Count; i++) if (hiddenCanvases[i] != null) hiddenCanvases[i].enabled = true;
            hiddenCanvases.Clear();
        }

        // ================================================================ tomas

        /// <summary>Cambia de toma (y de jugador, si <paramref name="owner"/> no es int.MinValue) con una transicion suave.</summary>
        public void SetShot(SpectatorShot next, int owner = int.MinValue, float blend = -1f)
        {
            if (!SpectatorState.Active) return;
            if (owner != int.MinValue) targetOwner = owner;
            if (next == SpectatorShot.Point && points.Count == 0) next = SpectatorShot.Free;
            if (next == SpectatorShot.Free)
            {
                // el vuelo libre arranca donde esta la camara: no hace falta transicion
                freeYaw = freeYawSmooth = camT.eulerAngles.y;
                freePitch = freePitchSmooth = NormalizePitch(camT.eulerAngles.x);
                freeVel = Vector3.zero;
                rigPos = camT.position;
                rigRot = camT.rotation;
                blendStart = -1f;
            }
            else
            {
                blendFromPos = camT.position;
                blendFromRot = camT.rotation;
                blendDuration = blend >= 0f ? blend : blendSeconds;
                blendStart = blendDuration > 0.01f ? Time.unscaledTime : -1f;
                snapRig = true;
                if (next == SpectatorShot.ThirdPerson && shot != SpectatorShot.ThirdPerson) { orbitYaw = 0f; orbitPitch = 14f; }
                if (next == SpectatorShot.Point) pointStart = Time.unscaledTime;
            }
            if (targetOwner != int.MinValue) lastShown[targetOwner] = Time.unscaledTime;
            shot = next;
            labelDirty = true;
        }

        /// <summary>Guarda la pose actual de la camara como punto (hasta 9; se guardan entre sesiones).</summary>
        public void SavePoint()
        {
            if (camT == null) return;
            if (points.Count >= MaxPoints) points.RemoveAt(0);
            points.Add(new Pose(camT.position, camT.rotation));
            pointIndex = points.Count - 1;
            StorePoints();
            labelDirty = true;
        }

        /// <summary>Solo pruebas/smoke: agrega un punto sin guardarlo en PlayerPrefs.</summary>
        public void AddPointForTest(Pose pose) { points.Add(pose); pointIndex = points.Count - 1; }

        public void ClearPoints()
        {
            points.Clear();
            pointIndex = 0;
            StorePoints();
            labelDirty = true;
        }

        public void SetDirector(bool on)
        {
            director = on;
            nextShotAt = 0f;
            labelDirty = true;
        }

        // ================================================================ cuadro a cuadro

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (PlatformDetector.IsVR) { if (SpectatorState.Active) Exit(); return; }

            if (!SpectatorState.Active)
            {
                if (kb != null && kb.f8Key.wasPressedThisFrame) Enter();
                else if (autoArg && !autoTried && !MainMenu.IsActive && Time.timeSinceLevelLoad > 2f) { autoTried = true; Enter(); }
                return;
            }
            if (MainMenu.IsActive || camT == null) { Exit(); return; }

            RefreshPlayers();
            TrackActivity();
            if (kb != null) HandleKeys(kb);
            if (director) RunDirector();
        }

        private void LateUpdate()
        {
            if (!SpectatorState.Active || camT == null) return;
            KeepHudHidden();
            float dt = Time.unscaledDeltaTime;
            ComputeRig(dt);
            Vector3 pos = rigPos;
            Quaternion rot = rigRot;
            if (blendStart >= 0f)
            {
                float t = (Time.unscaledTime - blendStart) / Mathf.Max(0.01f, blendDuration);
                if (t >= 1f) blendStart = -1f;
                else
                {
                    float e = SpectatorMath.Ease(t);
                    pos = Vector3.Lerp(blendFromPos, rigPos, e);
                    rot = Quaternion.Slerp(blendFromRot, rigRot, e);
                }
            }
            camT.SetPositionAndRotation(pos, rot);
        }

        private void HandleKeys(Keyboard kb)
        {
            if (kb.f8Key.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame) { Exit(); return; }
            bool shift = kb.shiftKey.isPressed, ctrl = kb.ctrlKey.isPressed;

            if (kb.tabKey.wasPressedThisFrame)
            {
                director = false;
                SpectatorShot next = SpectatorMath.Cycle(shot, shift ? -1 : 1);
                if (next == SpectatorShot.Point && points.Count == 0) next = SpectatorMath.Cycle(next, shift ? -1 : 1);
                EnsureTarget();
                SetShot(next);
            }
            for (int i = 0; i < 9; i++)
            {
                KeyControl k = kb[Key.Digit1 + i];
                if (k == null || !k.wasPressedThisFrame) continue;
                if (i >= remote.Count) break;
                director = false;
                SpectatorShot follow = shot == SpectatorShot.FirstPerson ? SpectatorShot.FirstPerson : SpectatorShot.ThirdPerson;
                SetShot(follow, remote[i].OwnerId);
            }
            if (kb.digit0Key.wasPressedThisFrame) { director = false; SetShot(remote.Count > 0 ? SpectatorShot.Group : SpectatorShot.Free); }
            if (kb.gKey.wasPressedThisFrame) SetDirector(!director);
            if (kb.hKey.wasPressedThisFrame) overlay = !overlay;
            if (kb.pKey.wasPressedThisFrame)
            {
                if (ctrl) ClearPoints();
                else if (shift) SavePoint();
                else if (points.Count > 0)
                {
                    director = false;
                    if (shot == SpectatorShot.Point) pointIndex = (pointIndex + 1) % points.Count;
                    SetShot(SpectatorShot.Point);
                }
            }
            if (kb.leftBracketKey.wasPressedThisFrame) { blendSeconds = Mathf.Max(0.2f, blendSeconds - 0.3f); labelDirty = true; }
            if (kb.rightBracketKey.wasPressedThisFrame) { blendSeconds = Mathf.Min(4f, blendSeconds + 0.3f); labelDirty = true; }
        }

        private void EnsureTarget()
        {
            if (FindTarget() != null || remote.Count == 0) return;
            targetOwner = remote[0].OwnerId;
        }

        private void ComputeRig(float dt)
        {
            Mouse mouse = Mouse.current;
            Vector2 md = mouse != null ? mouse.delta.ReadValue() : Vector2.zero;
            float wheel = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            bool hasWheel = Mathf.Abs(wheel) > 0.01f;
            float wheelStep = hasWheel ? Mathf.Sign(wheel) : 0f;
            float aspect = cam != null ? cam.aspect : 16f / 9f;
            float fov = cam != null ? cam.fieldOfView : 60f;

            SpectatorShot effective = shot;
            IPlayerContext target = FindTarget();
            bool needsTarget = shot == SpectatorShot.ThirdPerson || shot == SpectatorShot.FirstPerson;
            if (needsTarget && (target == null || target.Head == null))
            {
                // se fue el jugador: al grupo si quedan otros, si no a vuelo libre
                if (remote.Count > 0) { targetOwner = remote[0].OwnerId; target = remote[0]; }
                else { SetShot(SpectatorShot.Free); return; }
            }
            if ((effective == SpectatorShot.Group || effective == SpectatorShot.Aerial) && remote.Count == 0) { SetShot(SpectatorShot.Free); return; }

            Vector3 idealPos;
            Quaternion idealRot;
            float posSharp, rotSharp;
            switch (effective)
            {
                case SpectatorShot.ThirdPerson:
                {
                    orbitYaw += md.x * OrbitSensitivity;
                    orbitPitch = Mathf.Clamp(orbitPitch - md.y * OrbitSensitivity, -5f, 70f);
                    if (hasWheel) followDistance = Mathf.Clamp(followDistance * (wheelStep > 0f ? 0.88f : 1.12f), 1.5f, 20f);
                    float bodyYaw = target.Root != null ? target.Root.eulerAngles.y : target.Head.eulerAngles.y;
                    SpectatorMath.ThirdPersonPose(target.Head.position, bodyYaw, orbitYaw, orbitPitch, followDistance, out idealPos, out idealRot);
                    posSharp = 4f; rotSharp = 10f;
                    if (!snapRig)
                    {
                        rigPos = Vector3.Lerp(rigPos, idealPos, SpectatorMath.DampFactor(posSharp, dt));
                        rigRot = Quaternion.Slerp(rigRot, SpectatorMath.LookRotation(rigPos, target.Head.position + Vector3.up * 0.25f), SpectatorMath.DampFactor(rotSharp, dt));
                        return;
                    }
                    break;
                }
                case SpectatorShot.FirstPerson:
                {
                    Transform h = target.Head;
                    idealPos = h.position + h.forward * 0.12f;
                    idealRot = h.rotation;
                    posSharp = 25f; rotSharp = 5f; // la rotacion suavizada para que no maree (cabezas de VR)
                    break;
                }
                case SpectatorShot.Group:
                case SpectatorShot.Aerial:
                {
                    int n = Mathf.Min(remote.Count, MaxPlayers);
                    for (int i = 0; i < n; i++) posBuf[i] = remote[i].Head != null ? remote[i].Head.position : remote[i].Root.position;
                    SpectatorMath.GroupBounds(posBuf, n, out Vector3 center, out float radius);
                    groupYaw += AutoOrbitDegPerSec * dt + md.x * OrbitSensitivity;
                    if (hasWheel) groupScale = Mathf.Clamp(groupScale * (wheelStep > 0f ? 0.9f : 1.1f), 0.4f, 4f);
                    if (effective == SpectatorShot.Group)
                    {
                        groupPitch = Mathf.Clamp(groupPitch - md.y * OrbitSensitivity, 5f, 75f);
                        SpectatorMath.GroupPose(center, radius, fov, aspect, groupYaw, groupPitch, groupScale, out idealPos, out idealRot);
                    }
                    else
                    {
                        SpectatorMath.AerialPose(center, radius * groupScale, fov, aspect, groupYaw, out idealPos, out idealRot);
                    }
                    posSharp = 2f; rotSharp = 4f;
                    break;
                }
                case SpectatorShot.Point:
                {
                    Pose p = points[Mathf.Clamp(pointIndex, 0, points.Count - 1)];
                    // paneo lento de ida y vuelta (±4°) para que la toma fija respire
                    float pan = Mathf.Sin((Time.unscaledTime - pointStart) * 0.25f) * 4f;
                    idealPos = p.position;
                    idealRot = Quaternion.AngleAxis(pan, Vector3.up) * p.rotation;
                    posSharp = 6f; rotSharp = 6f;
                    break;
                }
                default:
                    FreeFly(dt, md, wheelStep);
                    return;
            }

            if (snapRig)
            {
                rigPos = idealPos;
                rigRot = idealRot;
                snapRig = false;
                return;
            }
            rigPos = Vector3.Lerp(rigPos, idealPos, SpectatorMath.DampFactor(posSharp, dt));
            rigRot = Quaternion.Slerp(rigRot, idealRot, SpectatorMath.DampFactor(rotSharp, dt));
        }

        private void FreeFly(float dt, Vector2 md, float wheelStep)
        {
            Keyboard kb = Keyboard.current;
            if (wheelStep != 0f) { freeSpeed = Mathf.Clamp(freeSpeed * (wheelStep > 0f ? 1.2f : 1f / 1.2f), 1f, 80f); labelDirty = true; }
            freeYaw += md.x * LookSensitivity;
            freePitch = Mathf.Clamp(freePitch - md.y * LookSensitivity, -85f, 85f);
            float k = SpectatorMath.DampFactor(14f, dt);
            freeYawSmooth = Mathf.LerpAngle(freeYawSmooth, freeYaw, k);
            freePitchSmooth = Mathf.Lerp(freePitchSmooth, freePitch, k);
            Quaternion rot = Quaternion.Euler(freePitchSmooth, freeYawSmooth, 0f);

            Vector3 wish = Vector3.zero;
            if (kb != null)
            {
                if (kb.wKey.isPressed) wish += Vector3.forward;
                if (kb.sKey.isPressed) wish += Vector3.back;
                if (kb.dKey.isPressed) wish += Vector3.right;
                if (kb.aKey.isPressed) wish += Vector3.left;
                if (kb.eKey.isPressed || kb.spaceKey.isPressed) wish += Vector3.up;
                if (kb.qKey.isPressed || kb.cKey.isPressed) wish += Vector3.down;
            }
            if (wish.sqrMagnitude > 1f) wish.Normalize();
            float speed = freeSpeed * (kb != null && kb.shiftKey.isPressed ? 3f : 1f);
            Vector3 worldWish = rot * new Vector3(wish.x, 0f, wish.z) + Vector3.up * wish.y;
            freeVel = Vector3.Lerp(freeVel, worldWish * speed, SpectatorMath.DampFactor(5f, dt));
            rigPos += freeVel * dt;
            rigRot = rot;
        }

        // ================================================================ jugadores y director

        private void RefreshPlayers()
        {
            int before = remote.Count;
            remote.Clear();
            IReadOnlyList<IPlayerContext> all = PlayerRegistry.Players;
            for (int i = 0; i < all.Count; i++)
            {
                IPlayerContext p = all[i];
                if (p == null || !p.IsAlive || p.IsLocal || p.Root == null) continue;
                if (remote.Count >= MaxPlayers) break;
                remote.Add(p);
            }
            // orden estable por dueño: el numero de cada jugador (1-9) no cambia mientras siga en la sala
            for (int i = 1; i < remote.Count; i++)
            {
                IPlayerContext x = remote[i];
                int j = i - 1;
                while (j >= 0 && remote[j].OwnerId > x.OwnerId) { remote[j + 1] = remote[j]; j--; }
                remote[j + 1] = x;
            }
            if (remote.Count != before) labelDirty = true;
        }

        private IPlayerContext FindTarget()
        {
            for (int i = 0; i < remote.Count; i++) if (remote[i].OwnerId == targetOwner) return remote[i];
            return null;
        }

        private void TrackActivity()
        {
            float dt = Mathf.Max(Time.unscaledDeltaTime, 1e-4f);
            float decay = Mathf.Exp(-0.35f * dt);
            for (int i = 0; i < remote.Count; i++)
            {
                IPlayerContext p = remote[i];
                int id = p.OwnerId;
                Vector3 now = p.Root.position;
                float speed = lastRoot.TryGetValue(id, out Vector3 before) ? Mathf.Min((now - before).magnitude / dt, 8f) : 0f;
                lastRoot[id] = now;
                activity.TryGetValue(id, out float a);
                activity[id] = a * decay + speed * dt * 0.12f;
            }
        }

        private void OnSpellCast(int owner, Vector3 at)
        {
            activity.TryGetValue(owner, out float a);
            activity[owner] = a + 4f;
            pendingSpellOwner = owner;
        }

        private void RunDirector()
        {
            float now = Time.unscaledTime;
            // corte temprano: alguien lanzo un hechizo y la toma actual ya duro lo suyo
            bool spellCut = pendingSpellOwner != int.MinValue && pendingSpellOwner != targetOwner && now - shotStartedAt > 3f;
            if (now < nextShotAt && !spellCut) { pendingSpellOwner = int.MinValue; return; }

            int n = remote.Count;
            int pick = -1;
            if (spellCut)
            {
                for (int i = 0; i < n; i++) if (remote[i].OwnerId == pendingSpellOwner) pick = i;
            }
            if (pick < 0)
            {
                for (int i = 0; i < n; i++)
                {
                    int id = remote[i].OwnerId;
                    activity.TryGetValue(id, out actBuf[i]);
                    sinceBuf[i] = lastShown.TryGetValue(id, out float t) ? now - t : -1f;
                }
                pick = SpectatorMath.PickPlayer(actBuf, sinceBuf, n);
            }
            pendingSpellOwner = int.MinValue;

            float roll = (float)rng.NextDouble();
            SpectatorShot next = spellCut ? SpectatorShot.ThirdPerson : SpectatorMath.DirectorShot(roll, n, points.Count);
            if (next == SpectatorShot.Point && points.Count > 0) pointIndex = rng.Next(points.Count);
            int owner = pick >= 0 ? remote[pick].OwnerId : int.MinValue;
            SetShot(next, owner, Mathf.Max(blendSeconds, 1.2f));
            shotStartedAt = now;
            nextShotAt = now + SpectatorMath.DirectorShotSeconds(next, (float)rng.NextDouble());
        }

        // ================================================================ puntos guardados

        private void LoadPoints()
        {
            points.Clear();
            string raw = PlayerPrefs.GetString(PointsKey, "");
            if (string.IsNullOrEmpty(raw)) return;
            foreach (string item in raw.Split(';'))
            {
                string[] f = item.Split(',');
                if (f.Length != 7) continue;
                var v = new float[7];
                bool ok = true;
                for (int i = 0; i < 7 && ok; i++) ok = float.TryParse(f[i], NumberStyles.Float, CultureInfo.InvariantCulture, out v[i]);
                if (ok && points.Count < MaxPoints) points.Add(new Pose(new Vector3(v[0], v[1], v[2]), new Quaternion(v[3], v[4], v[5], v[6])));
            }
        }

        private void StorePoints()
        {
            var b = new StringBuilder();
            for (int i = 0; i < points.Count; i++)
            {
                if (i > 0) b.Append(';');
                Pose p = points[i];
                AppendFloat(b, p.position.x, false); AppendFloat(b, p.position.y, true); AppendFloat(b, p.position.z, true);
                AppendFloat(b, p.rotation.x, true); AppendFloat(b, p.rotation.y, true); AppendFloat(b, p.rotation.z, true); AppendFloat(b, p.rotation.w, true);
            }
            PlayerPrefs.SetString(PointsKey, b.ToString());
            PlayerPrefs.Save();
        }

        private static void AppendFloat(StringBuilder b, float v, bool comma)
        {
            if (comma) b.Append(',');
            b.Append(v.ToString("R", CultureInfo.InvariantCulture));
        }

        // ================================================================ cartelito

        private void OnGUI()
        {
            if (!SpectatorState.Active || !overlay) return;
            if (labelStyle == null)
            {
                labelStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 14, wordWrap = true, richText = true };
                labelStyle.padding = new RectOffset(10, 10, 8, 8);
            }
            if (labelDirty) RebuildLabel();
            GUI.Box(new Rect(12f, 12f, 720f, 84f), label, labelStyle);
        }

        private void RebuildLabel()
        {
            labelDirty = false;
            sb.Clear();
            sb.Append("<b>ESPECTADOR</b> · ").Append(SpectatorMath.ShotName(shot));
            int idx = -1;
            for (int i = 0; i < remote.Count; i++) if (remote[i].OwnerId == targetOwner) idx = i;
            if ((shot == SpectatorShot.ThirdPerson || shot == SpectatorShot.FirstPerson) && idx >= 0) sb.Append(" · jugador ").Append(idx + 1);
            if (shot == SpectatorShot.Point) sb.Append(' ').Append(pointIndex + 1).Append('/').Append(points.Count);
            sb.Append(director ? " · <b>director automático</b>" : "");
            sb.Append(" · ").Append(remote.Count).Append(remote.Count == 1 ? " jugador" : " jugadores");
            sb.Append(" · transición ").Append(blendSeconds.ToString("0.0", CultureInfo.InvariantCulture)).Append(" s");
            sb.Append("\n[Tab] toma  [1-9] jugador  [0] grupo  [G] director  [P] punto  [Shift+P] guardar punto");
            sb.Append("\n[WASD/QE] volar  [rueda] velocidad/distancia  [ ] ] transición  [H] ocultar esto  [F8/Esc] salir");
            label = sb.ToString();
        }

        private static float NormalizePitch(float x) => x > 180f ? x - 360f : x;
    }
}
