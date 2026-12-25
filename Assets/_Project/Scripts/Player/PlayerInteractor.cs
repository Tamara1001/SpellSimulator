using System;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.DebugTools;
using SpellSimulator.Interfaces;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Mirar / agarrar / soltar / usar objetos.
    /// - Mano principal (derecha por defecto, ver PlayerSettings): 3 slots (teclas 1-3) con lo que se usa: lapiz, goma, estampas.
    ///   E sobre una herramienta la guarda en el primer slot libre y la equipa. Q la arroja. La rueda cambia el grosor.
    /// - Mano secundaria: 1 slot con lo que se agarra con E: lienzos, cajas, el grimorio... Se ARRASTRA por el mundo con fisica
    ///   (ObjectMover): rueda = distancia (o pagina si es un cuaderno), clic derecho + mouse = rotar, F = dar vuelta,
    ///   V = pantalla para dibujar, clic de la rueda = dejar flotando, E = soltar.
    /// En PC el rayo sale de la camara; en VR del controlador derecho (y lo secundario se lleva en la mano izquierda).
    /// Partes (F0 de MULTIPLAYER_PLAN): este archivo = ENTRADA (teclas, clics, rueda); <c>PlayerInteractor.Hints.cs</c> = mirar
    /// (rayo, pistas de la HUD, vista completa); <c>PlayerInteractor.Grab.cs</c> = pedidos de agarre/soltar/arrojar y efectos de
    /// escena de las manos. El ESTADO del inventario vive en <see cref="PlayerInventory"/>.
    /// </summary>
    [RequireComponent(typeof(PlayerInputReader))]
    public partial class PlayerInteractor : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform cameraTransform;
        // Ojo: LocalPlayerContext lee rightHoldPoint/leftHoldPoint por reflexion; no renombrar.
        [SerializeField, Tooltip("Punto de agarre de la mano derecha.")]
        private Transform rightHoldPoint;
        [SerializeField, Tooltip("Punto de agarre de la mano izquierda.")]
        private Transform leftHoldPoint;

        [Header("VR References")]
        [SerializeField, Tooltip("[VR] Controlador derecho: origen del rayo y punto de agarre.")]
        private Transform vrRightController;
        [SerializeField, Tooltip("[VR] Controlador izquierdo.")]
        private Transform vrLeftController;
        [SerializeField, Tooltip("[VR] Rotacion (grados, sobre el eje X del controlador) para alinear el rayo con la mano.")]
        private float vrRayPitchOffset = 90f;
        [SerializeField, Tooltip("[VR] Material del puntero laser. Si falta se usa Sprites/Default.")]
        private Material vrPointerMaterial;

        [Header("Settings")]
        [SerializeField] private float interactRange = 3f;
        /// <summary>[VR] Alcance minimo del rayo (el serializado, pensado para la mira de PC, quedaba corto).</summary>
        private const float VrInteractRange = 8f;
        private float Reach => PlatformDetector.IsVR ? Mathf.Max(interactRange, VrInteractRange) : interactRange;
        [SerializeField, Tooltip("Velocidad (m/s) con que sale lo que se arroja (Q).")]
        private float throwSpeed = 7f;
        [SerializeField] private LayerMask interactLayer = Physics.DefaultRaycastLayers;

        /// <summary>Slots de la barra (teclas 1-3), con o sin cinturon.</summary>
        public const int HotbarSlots = HotbarMath.BaseSlots;
        // Alias obsoletos (valen 3): la HUD los usaba para los slots del cinturon.
        public const int BaseHotbarSlots = HotbarSlots;
        public const int MaxHotbarSlots = HotbarSlots;

        private PlayerInputReader inputReader;
        private InkSupply inkSupply;
        private Rigidbody body;
        private ObjectMover mover;

        private bool wasClicking;
        private bool wasUsingTool;
        /// <summary>
        /// El clic (o gatillo en VR) en curso lo consumio un IPressable con PressWithClick: hasta soltarlo, la herramienta de la
        /// mano no recibe OnUseStart/Hold/End (si no, el lapiz tambien "usaba" al apretar un boton del grimorio o una placa).
        /// </summary>
        private bool clickConsumedByPressable;
        private LineRenderer vrPointerLine;

        // Estado del inventario (barra, manos, cinturon). Lo de la mano principal que se USA se cachea aca (componente de escena).
        private readonly PlayerInventory inventory = new PlayerInventory();
        private IUsable mainUsable;

        /// <summary>Cambio en la barra de objetos o en lo agarrado: la HUD vuelve a dibujar.</summary>
        public event Action InventoryChanged;

        /// <summary>Estado del inventario (sin escena). Para leerlo; los cambios pasan por el interactor.</summary>
        public PlayerInventory Inventory => inventory;

        /// <summary>Objeto de un slot de la barra (null si esta vacio).</summary>
        public GameObject HotbarItem(int index) => inventory.HotbarItem(index);
        /// <summary>True con el cinturon equipado (una clase de tinta por slot de cartuchos).</summary>
        public bool HasBelt => inventory.HasBelt;
        /// <summary>Slots de la barra: siempre 3.</summary>
        public int SlotCount => inventory.SlotCount;

        /// <summary>Equipa o quita el cinturon (permite llevar cartuchos de varias clases de tinta; no cambia la barra).</summary>
        public void SetBelt(bool equipped)
        {
            if (inventory.HasBelt == equipped) return;
            inventory.SetBelt(equipped);
            if (inkSupply != null) inkSupply.Cartridges.SetBelt(equipped);
        }
        public int ActiveHotbar => inventory.ActiveSlot;
        /// <summary>Lo que esta en la mano principal (null si ninguno).</summary>
        public GameObject MainItem => inventory.HeldMain;
        /// <summary>Lo que se agarro con E (mano secundaria), arrastrado o en la mano en VR. Null si nada.</summary>
        public GameObject SecondaryItem => inventory.Secondary;

        private Transform MainHold => MainRight ? rightHoldPoint : leftHoldPoint;
        private bool IsDragging => mover != null && mover.IsHolding;

        private void Awake()
        {
            inputReader = GetComponent<PlayerInputReader>();
            inkSupply = GetComponent<InkSupply>();
            if (inkSupply != null) inkSupply.Cartridges.Changed += RefreshInkCycleHints;
            RefreshInkCycleHints();
            body = GetComponent<Rigidbody>();
            mover = GetComponent<ObjectMover>();
            inventory.DraggedQuery = DraggedObject;
            inventory.Changed += Changed;
        }

        private void Start()
        {
            if (!PlatformDetector.IsVR)
            {
                VrArmsRig.MountPc(this, cameraTransform, leftHoldPoint, rightHoldPoint);
                return;
            }
            StartVr();
        }

        private void StartVr()
        {
            if (vrRightController != null) rightHoldPoint = vrRightController;
            if (vrLeftController != null) leftHoldPoint = vrLeftController;
            if (vrRightController != null) vrPointerLine = CreatePointer(vrRightController.gameObject);
            InitVr();
        }

        /// <summary>
        /// [Harness/Trailer, solo Editor] Rig de VR simulado después de <c>Start</c> (<see cref="PlatformDetector.SimulateVrForHarness"/>):
        /// arma una vez la interacción de VR (mandos, manos, cinturón) que en un visor de verdad se arma al empezar.
        /// </summary>
        internal void EnsureVrForHarness()
        {
            if (!PlatformDetector.IsVR || vrHands != null) return;
            StartVr();
        }

        private LineRenderer CreatePointer(GameObject host)
        {
            var line = host.AddComponent<LineRenderer>();
            line.startWidth = 0.005f;
            line.endWidth = 0.005f;
            line.material = vrPointerMaterial != null ? vrPointerMaterial : new Material(Shader.Find("Sprites/Default"));
            line.startColor = Color.white;
            line.endColor = new Color(1f, 1f, 1f, 0f);
            line.useWorldSpace = true;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private void Update()
        {
            // Lo de la mano que ya no esta (destruido, desactivado) se suelta solo.
            if (inventory.HeldMain != null && !inventory.HeldMain.activeInHierarchy) DropMain(false, Vector3.zero);
            GameObject hand = inventory.HandSecondary;
            if (hand != null && !hand.activeInHierarchy)
            {
                World.Holdable.Mark(hand, World.Holdable.NoOwner);
                inventory.ClearHandSecondary();
            }
            FollowMainHandSetting();
            if (PlatformDetector.IsVR)
            {
                UpdateVrHands();
                FollowVrTriggerGrab();
            }
            inventory.PollSecondary();

            playerClickClaims = false;
            // fisica31: con el brazo agarrado, saltar zafa; leer o dibujar en vista completa, también (antes de los cortes de abajo).
            if (Net.NetArmGrab.Active != null)
                Net.NetArmGrab.Active.LocalFrame(inputReader.IsJumping || UI.BookReaderUI.IsOpen || SurfaceFocus.IsActive || FocusMode.Active);

            // Con el lector de libros abierto el juego no recibe clics, rueda ni teclas de mano.
            if (UI.BookReaderUI.IsOpen)
            {
                CancelReleasePress();
                return;
            }

            // Esc: lector de libros -> vista completa -> grimorio (el lector ya cerro arriba; el grimorio ignora este Esc).
            if (FocusMode.CanvasView && inputReader.IsPressingEscapeRaw && Time.frameCount != UI.BookReaderUI.ClosedFrame)
            {
                ExitCanvasView();
                return;
            }

            // Vista completa de algo que no se agarro: solo se dibuja, se cambia de herramienta o se sale.
            if (SurfaceFocus.IsActive)
            {
                if (SurfaceFocus.IsPanel)
                {
                    // Cuadro del mundo (mapa): solo apuntar y tocar sus botones con clic; ninguna herramienta actua sobre el.
                    HandlePanelHover();
                    HandleClickPress();
                    if (inputReader.IsTogglingFocus || inputReader.IsFlipping) SurfaceFocus.Close();
                    return;
                }
                ClearHover();
                HandleHotbarKeys();
                HandleWheel();
                HandleUsage();
                if (inputReader.IsReloading) Reload();
                HandleInkCycle();
                if (inputReader.IsTogglingFocus || inputReader.IsFlipping) SurfaceFocus.Close();
                return;
            }

            HandleHotbarKeys();
            HandleHover();
            HandlePlayerTouch(); // fisica31: empujar o agarrar del brazo a otro jugador (antes que E y el clic de siempre)
            HandleInteraction();
            HandleVrRelease();
            HandleVrToolRelease(); // controles22: otro toque de grip suelta la herramienta (junto a la cintura la guarda el cinturon)
            HandleReleasePress();
            HandlePin();
            HandleClickPress();
            HandleManipulation();
            HandleThrow();
            HandleFlip();
            HandleCanvasReach(); // lienzos20: rueda / clic derecho / stick sacan la hoja de la mano o la devuelven
            HandleWheel();
            HandlePageKeys();
            HandleUsage();
            if (inputReader.IsReloading) Reload();
            HandleInkCycle();
            if (!HandleHeldFocus() && inputReader.IsTogglingFocus) ToggleFocus(); // PC: con una hoja en la mano, Tab se mantiene
        }

        private void Changed() => InventoryChanged?.Invoke();

        private void OnDestroy()
        {
            if (inkSupply != null) inkSupply.Cartridges.Changed -= RefreshInkCycleHints;
            inventory.Changed -= Changed;
            vrAim?.Dispose();
        }

        // ---------------------------------------------------------------- entrada: E

        private void HandleInteraction()
        {
            bool touch = PlatformDetector.IsVR && !PlatformDetector.HandsActive;
            // libros24: el Gatillo de abajo siempre agarra (también sobre el borde de una hoja: levanta el libro del atril); la hoja
            // se agarra con el Gatillo de arriba (LeafGrabRule). Antes (hojear18) el apretón sobre el borde se reservaba para hojear.
            bool triggerGrab = touch && VrTriggerPressed(rayRight) && !IsHandOccupied(rayRight)
                && !VrHandHoldsOther(rayRight) && !VrBeltCanGrab(rayRight);
            if ((!inputReader.IsInteracting && !triggerGrab) || IsManipulating || BeltClaimsGrip) return;
            if (playerTouchClaims) return; // esa E o ese gatillo fue para el brazo de otro jugador

            // Otra E: un toque suelta (cae) y mantenerla deja flotando lo sostenido (HandleReleasePress). En VR lo decide el
            // Gatillo de esa mano (FollowVrTriggerGrab) o gesto de agarre (HandleVrRelease).
            if (IsDragging || inventory.HandSecondary != null)
            {
                if (!PlatformDetector.IsVR) BeginReleasePress(false);
                if (!PlatformDetector.IsVR || (IsDragging && !triggerGrab)) return;
            }

            // ui25-vr C1: con mandos los botones y puertas se aprietan con el Gatillo de arriba (HandleClickPress): el de abajo agarra y,
            // con la herramienta en la mano, la suelta. Así apuntar una puerta con la pluma ya no la deja caer.
            if (hoveredPressable != null) { if (!hoveredPressable.PressWithClick && !VrPadPressesWithTrigger) hoveredPressable.Press(); return; }
            if (currentHovered == null || (touch && !triggerGrab)) return;

            // Tinteros: los portatiles se guardan como cartucho, los fijos no se levantan.
            if (currentHovered is World.Inkwell inkwell)
            {
                if (!inkwell.Portable) Hud.Notify("inkinfo", ControlHintProgress.Text("Tintero fijo: apuntalo y apretá R para recargar",
                    "Tintero fijo: mojá la punta o apuntalo y apretá A", "Tintero fijo: mojá la punta de la pluma o el índice"), 2f); // ui25-textos (A3)
                // mpbarrido25: en red un cliente no lo guarda (se destruía solo en su máquina: el anfitrión lo seguía viendo y salían dos cartuchos).
                else if (Net.NetCast.IsClientOnly && inkwell.TryGetComponent(out Net.NetBody _))
                    Hud.Notify("inkinfo", "En red, solo el anfitrión guarda tinteros como cartucho: mojá la pluma en él", 3f);
                else if (inkSupply != null && !inkSupply.Cartridges.CanCarry(inkwell.Kind))
                    Hud.Notify("inkinfo", "Necesitas el cinturon para llevar tintas de distintas clases", 3f);
                else if (!inkwell.TryPocket(inkSupply)) Hud.Notify("inkinfo", "Sin lugar para mas cartuchos", 2f);
                else { currentHovered = null; Hud.Notify("inkinfo", "Tintero guardado como cartucho", 2f); }
                return;
            }

            // Cinturon: se equipa y permite llevar cartuchos de las tres clases de tinta.
            if (currentHovered is World.Belt belt)
            {
                if (HasBelt) Hud.Notify("belt", "Ya llevas un cinturon", 2f);
                else
                {
                    SetBelt(true);
                    Hud.Notify("belt", ControlHintProgress.Text("Cinturón equipado: guarda una clase de tinta por slot (V cambia la activa)",
                        "Cinturón equipado: guarda una clase de tinta por frasco (A mantenida cambia la activa)",
                        "Cinturón equipado: guarda una clase de tinta por frasco (tocá la tinta en la muñeca para cambiarla)"), 3f); // ui25-textos (A3)
                    currentHovered = null;
                    Destroy(belt.gameObject);
                }
                return;
            }

            // controles21: de cerca (la mano al lado del objeto) queda pegado con su pose; de lejos se sostiene con el rayo.
            bool near = triggerGrab && VrNearActive(rayRight);
            pendingGrab = !triggerGrab ? GrabKind.Default : near ? GrabKind.Near : GrabKind.Far;
            if (!(currentHovered is MonoBehaviour target)) { pendingGrab = GrabKind.Default; return; }
            bool grabbed;
            try { grabbed = TryGrab(new GrabRequest(LocalOwnerId, target.gameObject, hoverDistance)); }
            finally { pendingGrab = GrabKind.Default; }
            if (grabbed && triggerGrab)
            {
                if (inventory.HeldMain == target.gameObject)
                {
                    // controles22 (Tamara, build 8): la herramienta queda en la mano sin mantener el grip (dolia la mano al dibujar);
                    // otro toque del grip la suelta (HandleVrToolRelease). Antes volvia sola al cinturon al soltar el grip.
                    toolGrabFrame = Time.frameCount;
                }
                else if (near)
                {
                    // De cerca: queda tomado aunque se suelte el grip; otro toque del grip lo suelta (mantenerlo: flota). HandleVrRelease.
                    secondarySticky = true;
                }
                else
                {
                    // De lejos: se sostiene mientras se mantiene el grip y al soltarlo sale con la velocidad de la mano.
                    vrTriggerOther = HeldSecondaryObject();
                    vrOtherTriggerRight = rayRight;
                }
            }
        }

        // ---------------------------------------------------------------- entrada: barra de objetos (mano principal)

        private void HandleHotbarKeys()
        {
            int key = HotbarMath.ClampKey(inputReader.HotbarKey, SlotCount);
            // Mando: cruceta izquierda / derecha = objeto anterior / siguiente, salvo con paginas a mano (ahi pasa la hoja).
            if (key < 0 && inputReader.PadSlotStep != 0 && !HoldsPageable && !BookReaderOpenOrGrimoire())
                key = HotbarMath.Step(inventory.ActiveSlot, inputReader.PadSlotStep, SlotCount);
            if (key >= 0) SelectSlotInternal(key);
        }

        private static bool BookReaderOpenOrGrimoire()
        {
            Learning.Grimoire book = Learning.Grimoire.Instance;
            return UI.BookReaderUI.IsOpen || (book != null && book.IsOpen);
        }

        // ---------------------------------------------------------------- entrada: otras acciones

        private void HandleClickPress()
        {
            bool clicking = PointerHeld;
            bool pressed = clicking && !wasClicking;
            wasClicking = clicking;
            if (playerClickClaims) return;
            // PC: clic en una pestaña de cuaderno = salta a esa hoja (hojear18b). En VR lo hace VrPageFlip con el gatillo.
            if (!PlatformDetector.IsVR && HandleNotebookTabs(pressed)) { clickConsumedByPressable = true; return; }
            // En la vista completa de un cuadro del mundo (mapa) el clic sobre sus botones SI vale; en el modo dibujo no.
            if (!pressed || (FocusMode.Active && !SurfaceFocus.IsPanel) || hoveredPressable == null
                || !(hoveredPressable.PressWithClick || VrPadPressesWithTrigger)) return;
            hoveredPressable.Press();
            // Corre antes que HandleUsage en el mismo frame: marca el clic para que la herramienta no lo use.
            clickConsumedByPressable = true;
        }

        /// <summary>
        /// [VR con mandos] Todo lo que se aprieta (puertas, palancas, botones) va con el Gatillo de arriba, como dice el cartel de controles
        /// (controles23; ui25-vr C1). Con manos y en PC sigue siendo E / pellizco para lo que no es de clic.
        /// </summary>
        private static bool VrPadPressesWithTrigger => PlatformDetector.IsVR && !PlatformDetector.HandsActive;

        private World.NotebookTabs pcHotTabs;

        /// <summary>
        /// [PC] Pestañas de colores de los cuadernos (hojear18b): la que mira la retícula se resalta y el clic salta a esa hoja.
        /// True si el clic de este cuadro fue de una pestaña. No tienen collider: se eligen con <see cref="World.NotebookTabs.Pick"/>.
        /// </summary>
        private bool HandleNotebookTabs(bool pressed)
        {
            World.NotebookTabs tabs = null;
            int index = -1;
            if (!FocusMode.Active && cameraTransform != null)
            {
                var ray = new Ray(cameraTransform.position, cameraTransform.forward);
                if (!World.NotebookTabs.Pick(ray, Reach, out tabs, out index, out float distance) || !RayClearTo(ray, distance, tabs.transform)) tabs = null;
            }
            if (pcHotTabs != null && pcHotTabs != tabs) pcHotTabs.SetHot(-1);
            pcHotTabs = tabs;
            if (tabs == null) return false;
            tabs.SetHot(index);
            if (!pressed) return false;
            tabs.Jump(index);
            return true;
        }

        /// <summary>Q: arroja lo arrastrado, lo de la mano secundaria (VR) o lo de la mano principal.</summary>
        private void HandleThrow()
        {
            if (!inputReader.IsThrowing) return;
            // El botón de la muñeca o su gesto arrojan la herramienta. Con mandos, lo agarrado se arroja al soltar el agarre en movimiento.
            if (PlatformDetector.IsVR)
            {
                if (inventory.HeldMain == null) { ActionFeedback.Denied(PlayerAction.Throw, "Mano vacía"); return; }
                DropMain(true, MainThrowVelocity());
                ActionFeedback.Done(PlayerAction.Throw);
                return;
            }
            // tiro26: tiro cargado. Un toque de Q tira suave y cerca; mantenida carga y sale mas lejos. Lo pesado sale mas lento.
            // La velocidad viaja como siempre: el anfitrion la recibe en el MRelease (NetWorld.SendRelease) y la aplica.
            bool hand = !IsDragging && inventory.HandSecondary == null;
            if (hand && inventory.HeldMain == null) return;
            Vector3 velocity = Core.ThrowChargeMath.Velocity(cameraTransform.forward, inputReader.ThrowCharge, ThrowTargetMass(), throwSpeed);
            if (hand && body != null) velocity += body.linearVelocity; // lo de la mano principal hereda el paso del jugador (como antes)
            Throw(LocalOwnerId, velocity);
        }

        /// <summary>tiro26: masa de lo que arrojaria Q (arrastrado, mano secundaria o principal); 1 kg si no tiene cuerpo.</summary>
        private float ThrowTargetMass()
        {
            Rigidbody rb = null;
            if (IsDragging) rb = mover.HeldBody;
            else if (inventory.HandSecondary != null) rb = inventory.HandSecondary.GetComponentInParent<Rigidbody>();
            else if (inventory.HeldMain != null) inventory.HeldMain.TryGetComponent(out rb);
            return rb != null ? rb.mass : 1f;
        }

        /// <summary>
        /// tiro26: carga del tiro para el indicador bajo la mira (PC): -1 si no se carga, si es todavia un toque o si no hay nada que
        /// arrojar; si no, 0 a 1.
        /// </summary>
        public float ThrowChargeShown
        {
            get
            {
                if (PlatformDetector.IsVR || inputReader == null || inventory == null) return -1f;
                if (!IsDragging && inventory.HandSecondary == null && inventory.HeldMain == null) return -1f;
                return Core.ThrowChargeMath.Indicator(inputReader.ThrowChargeSeconds);
            }
        }

        private void HandleFlip()
        {
            if (!inputReader.IsFlipping) return;
            // F saca la hoja de la vista completa y la da vuelta.
            if (IsDragging && mover.HeldBody != null && mover.HeldBody.TryGetComponent(out IFocusable focused) && focused.Focused)
                focused.SetFocus(cameraTransform, false);
            if (IsDragging) { mover.Flip(); return; }
            GameObject hand = inventory.HandSecondary;
            if (hand != null && hand.TryGetComponent(out IFlippable held)) { held.Flip(); return; }
            hoveredFlippable?.Flip();
        }

        /// <summary>Clic de la rueda: deja flotando al instante lo sostenido (como mantener E, ver HandleReleasePress).</summary>
        private void HandlePin()
        {
            if (!inputReader.IsPinning) return;
            ReleaseFloatingHeld();
        }

        /// <summary>
        /// Rueda del mouse: cambia SOLO el grosor de la herramienta equipada (tambien con un cuaderno en la otra mano).
        /// Las paginas pasan con Z / X (HandlePageKeys). Arrastrando otra cosa, la rueda la acerca o aleja (ObjectMover).
        /// </summary>
        private void HandleWheel()
        {
            // VR: el stick derecho arriba salta y abajo agacha (la goma ya no cambia de tamaño: cada herramienta tiene el suyo).
            if (PlatformDetector.IsVR)
            {
                // Arrastrando algo a distancia, el stick vertical lo acerca o aleja: no agacha ni salta.
                // lienzos20: con una hoja en la mano tambien (el stick adelante la aleja).
                inputReader.VrStickVerticalBusy = IsDragging || HandCanvasCanReach(out _);
                // Con algo con páginas o manipulando una perilla tampoco salta (mismos bloqueos que el giro).
                inputReader.VrJumpBlocked = HoldsPageable || IsManipulating;
                return;
            }
            float scroll = inputReader.Scroll;
            if (scroll == 0f) return;
            var book = Learning.Grimoire.Instance;
            if (book != null && book.IsOpen) return;
            // La rueda sobre una perilla o deslizador es del control (HandleManipulation): no cambia el grosor.
            if (WheelOwnedByManipulable) return;
            int step = scroll > 0f ? 1 : -1;

            // Arrastrando cualquier cosa (tambien un cuaderno) la rueda es del movedor (distancia), salvo en vista completa,
            // donde la distancia no tiene sentido y la rueda vuelve a ser el grosor de la herramienta.
            // lienzos20: con una hoja en la mano tambien: la rueda la saca a distancia (HandleCanvasReach).
            if ((IsDragging || HandCanvasCanReach(out _)) && !inputReader.IsRunning && !FocusMode.CanvasView) return;
            GameObject main = inventory.HeldMain;
            if (main != null && main.TryGetComponent(out IWidthSelectable widths)) widths.CycleWidth(step);
        }

        /// <summary>Z (anterior) / X (siguiente): pasa la pagina del cuaderno agarrado o arrastrado (con el grimorio cerrado).</summary>
        private void HandlePageKeys()
        {
            TrackPageHint();
            int delta = inputReader.PageDelta;
            // VR: golpe del stick derecho hacia los costados pasa la pagina de lo agarrado (si no tiene paginas, gira la vista: PlayerLook).
            if (delta == 0 && PlatformDetector.IsVR) delta = inputReader.VrFlickX;
            if (delta == 0) return;
            var book = Learning.Grimoire.Instance;
            if (book != null && book.IsOpen) return;
            IPageable pages = null;
            if (IsDragging) mover.HeldBody.TryGetComponent(out pages);
            GameObject hand = inventory.HandSecondary;
            if (pages == null && hand != null) pages = hand.GetComponentInParent<IPageable>();
            // Con una hoja a medio pasar con la mano, el stick no pasa otra encima (hojear18).
            if (PlatformDetector.IsVR && VrPageFlip.Busy) return;
            if (pages == null) return;
            pages.Turn(delta);
            PageHints.Done();
        }

        private GameObject pageHintHeld;

        /// <summary>
        /// Pista «cómo pasar de página» (hojear18b): sale una vez al agarrar un cuaderno (en la mano o arrastrado) y se va sola. El
        /// sistema de pistas (Hints) decide si todavía corresponde.
        /// </summary>
        private void TrackPageHint()
        {
            GameObject held = null;
            if (IsDragging && mover.HeldBody != null && mover.HeldBody.TryGetComponent(out IPageable _)) held = mover.HeldBody.gameObject;
            else if (inventory.HandSecondary != null && inventory.HandSecondary.GetComponentInParent<IPageable>() is Component pages) held = pages.gameObject;
            if (held == pageHintHeld) return;
            pageHintHeld = held;
            if (held != null) PageHints.Show(secondaryRight ? HandType.Right : HandType.Left);
        }

        private void HandleUsage()
        {
            // Al soltar el clic se libera la marca; mientras dure, el clic fue de un IPressable y no de la herramienta.
            if (!inputReader.IsUsingTool) clickConsumedByPressable = false;
            bool using_ = inputReader.IsUsingTool && !clickConsumedByPressable;
            // controles21: el grip sostiene la herramienta y el gatillo dibuja (ya no hay que filtrar el cuadro del agarre, agarre17).
            // El gatillo o el pellizco que agarra el borde de una hoja no dibuja (hojear18).
            if (PlatformDetector.IsVR && using_ && VrPageFlip.ClaimsGrab(vrMainRight)) using_ = false;
            if (mainUsable != null)
            {
                if (using_ && !wasUsingTool) mainUsable.OnUseStart();
                else if (using_) mainUsable.OnUseHold();
                else if (wasUsingTool) mainUsable.OnUseEnd();
                if (inputReader.IsSecondaryUsingTool) mainUsable.OnSecondaryUseStart();
            }
            else if (inputReader.IsSecondaryUsingTool) ActionFeedback.Denied(PlayerAction.Undo, "Sin herramienta");
            wasUsingTool = using_ && mainUsable != null;
        }

        /// <summary>
        /// Recargar tinta de la herramienta equipada. Si se apunta un tintero fijo, la pluma toma su clase de tinta; si no,
        /// se gasta UN uso de cartucho: la pluma se llena y queda cargada con la clase del cartucho.
        /// </summary>
        public void Reload()
        {
            // VR (A o «Recargar» de la muñeca): sin tintero fijo apuntado, un cartucho con el aviso junto a la mano.
            if (PlatformDetector.IsVR && (hoveredInkSource == null || hoveredInkSource is InkSupply)) { TryReloadFromCartridge(); return; }
            if (!(mainUsable is IInkUser user) || !user.UsesInk)
            {
                if (hoveredInkSource != null && !(hoveredInkSource is InkSupply)) Hud.Notify("inkinfo", "Equipá una herramienta con tinta para recargar", 2f);
                return;
            }

            if (hoveredInkSource != null && !(hoveredInkSource is InkSupply))
            {
                // Tintero apuntado: fijo = recarga (clase del tintero); portatil = hay que guardarlo con E.
                if (hoveredInkSource is World.Inkwell well && well.Portable)
                {
                    Hud.Notify("inkinfo", ControlHintProgress.Text("Guardalo con E para tener sus cartuchos", "Agarralo con el gatillo de abajo para tener sus cartuchos",
                        "Cerrá la mano sobre el frasco para tener sus cartuchos"), 2f); // ui25-textos (A3)
                    return;
                }
                if (user.Ink.Missing <= 0f && (!(hoveredInkSource is World.Inkwell same) || user.LoadedInk == same.Kind)) return;
                if (user.RefillFrom(hoveredInkSource) > 0f) { Haptics.Pulse(Haptics.MainHand, 0.3f, 0.08f); ActionFeedback.Done(PlayerAction.Reload); }
                Hud.Notify("inkinfo", $"{SpellSimulator.Core.InkKindInfo.DisplayName(user.LoadedInk)} {user.Ink.Fraction:P0}", 2.5f);
                return;
            }

            if (inkSupply == null) return;
            var stock = inkSupply.Cartridges;
            if (!stock.TryUse(out SpellSimulator.Core.InkKind kind))
            {
                Hud.Notify("inkinfo", "Sin cartuchos de tinta", 2.5f);
                return;
            }
            user.LoadInk(kind);
            Haptics.Pulse(Haptics.MainHand, 0.3f, 0.08f);
            Hud.Notify("inkinfo", $"{SpellSimulator.Core.InkKindInfo.DisplayName(kind)} | cartuchos {stock.CartridgeCount(kind)} ({stock.TotalUses(kind)} usos)", 2.5f);
        }

        /// <summary>V en PC, mantener A en VR: cicla la clase de tinta activa entre las que tienen cartuchos (hace falta el cinturon).</summary>
        private void HandleInkCycle()
        {
            if (!inputReader.IsCyclingInk || inkSupply == null) return;
            var stock = inkSupply.Cartridges;
            if (!stock.CycleActive())
            {
                string why = stock.TotalCartridges == 0 ? "Sin cartuchos de tinta" : "No hay otra clase de tinta para cambiar";
                Hud.Notify("inkinfo", why, 2f);
                ActionFeedback.Denied(PlayerAction.InkCycle, stock.TotalCartridges == 0 ? "Sin cartuchos" : "No hay otra tinta");
                return;
            }
            SpellSimulator.Core.InkKind kind = stock.ActiveKind;
            Hud.Notify("inkinfo", $"Tinta activa: {SpellSimulator.Core.InkKindInfo.DisplayName(kind)} ({stock.CartridgeCount(kind)} cartuchos)", 2f);
            ActionFeedback.Done(PlayerAction.InkCycle, "Tinta: " + SpellSimulator.Core.InkKindInfo.DisplayName(kind));
        }

        /// <summary>V: fija el lienzo agarrado delante de la camara para dibujar sin sostener la mira.</summary>
        private void ToggleFocus()
        {
            // VR: la vista de frente trae el lienzo apuntado delante de los ojos (agarre-vr5; clic del stick derecho o el marco).
            if (PlatformDetector.IsVR) { ToggleVrCanvasView(); return; }
            // Ya hay una vista completa: V la cierra.
            if (SurfaceFocus.IsActive) { SurfaceFocus.Close(); return; }
            GameObject target = SecondaryItem;
            if (target != null && target.TryGetComponent(out IFocusable focusable))
            {
                focusable.SetFocus(cameraTransform, !focusable.Focused);
                return;
            }
            if (FocusMode.CanvasView) return;
            // Sin nada agarrado: vista completa de lo que se mira.
            if (viewCanvas != null) SurfaceFocus.ShowCanvas(cameraTransform, viewCanvas);
            else if (viewSurface) SurfaceFocus.ShowRegion(cameraTransform, viewPoint, viewNormal);
            else if (viewPanel != null && viewPanel.TryGetFocusFrame(out Vector3 center, out Vector3 normal, out Vector2 size))
                SurfaceFocus.ShowPanel(cameraTransform, center, normal, size.x, size.y);
        }

        /// <summary>Esc con la vista completa activa: la cierra (la de un lienzo agarrado o la de lo que se miraba).</summary>
        private void ExitCanvasView()
        {
            if (SurfaceFocus.IsActive) { SurfaceFocus.Close(); return; }
            GameObject target = SecondaryItem;
            if (target != null && target.TryGetComponent(out IFocusable focusable) && focusable.Focused)
            {
                focusable.SetFocus(cameraTransform, false);
                if (target == inventory.HandSecondary) PlaceHeldInHandVr(target, target.transform.parent); // vuelve a la mano (PC)
            }
            else FocusMode.ExitCanvasView();
        }

        // ---------------------------------------------------------------- harness y tests

        /// <summary>Agarra un objeto como si se apuntara y apretara E (la usan el harness y los tests de Play).</summary>
        public void GrabItem(GameObject item)
        {
            if (item == null) return;
            TryGrab(new GrabRequest(LocalOwnerId, item, hoverDistance));
        }

        /// <summary>Elige un slot como si se apretara su tecla (0 a 2).</summary>
        public void SelectHotbar(int key) => SelectSlotInternal(Mathf.Clamp(key, 0, SlotCount - 1));
    }
}
