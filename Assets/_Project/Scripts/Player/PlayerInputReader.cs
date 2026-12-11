using UnityEngine;
using UnityEngine.InputSystem;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Lee el Input del jugador usando el New Input System desde codigo puro.
    /// Esto evita tener que configurar el .inputactions a mano por ahora, 
    /// y facilita la integracion para VR mas adelante.
    /// </summary>
    public partial class PlayerInputReader : MonoBehaviour
    {
        public Vector2 MoveValue { get; private set; }
        public Vector2 LookValue { get; private set; }
        public bool IsJumping { get; private set; }
        public bool IsInteracting { get; private set; }
        /// <summary>La accion Interact sigue apretada (E / gatillo der. del gamepad): mantenerla deja flotando lo sostenido.</summary>
        public bool IsInteractHeld { get; private set; }
        
        // Uso continuo (ej. mantener click izquierdo para dibujar)
        public bool IsUsingTool { get; private set; }
        
        // Uso secundario (click derecho / A: deshacer)
        public bool IsSecondaryUsingTool { get; private set; }

        // Recargar tinta (R / boton West). En VR se recarga mojando la punta en un tintero o en un frasco del cinturon
        // (VrInventoryBelt), o tocando una tinta en la muñeca (VrWristHotbar).
        public bool IsReloading { get; private set; }
        /// <summary>Ciclar la clase de tinta activa (V; solo PC). En VR se elige tocando la tinta en la muñeca o tomando su frasco.</summary>
        public bool IsCyclingInk { get; private set; }
        /// <summary>Reiniciar el mundo (modo Libre): Backspace, Select del gamepad, mantener Y del control izquierdo 1,5 s.</summary>
        public bool IsResettingWorld { get; private set; }
        /// <summary>Abrir/cerrar el grimorio: T, Y del gamepad; en VR, boton de menu o toque de Y del control izquierdo.</summary>
        public bool IsTogglingBook { get; private set; }

        /// <summary>Correr: Shift / clic del stick izquierdo. En VR un toque alterna mientras se camina.</summary>
        public bool IsRunning { get; private set; }
        /// <summary>Agacharse (mantener): Ctrl. En VR, el estado alternado del stick derecho abajo.</summary>
        public bool IsCrouching { get; private set; }
        /// <summary>
        /// Arrojar lo que se tiene en la mano: Q, hombro izquierdo. tiro26: en PC se dispara al SOLTAR la tecla, con la carga en
        /// <see cref="ThrowCharge"/> (un toque = 0, tiro corto; mantenida hasta 1 s = 1). En VR (boton de la muñeca, gesto) es al instante.
        /// </summary>
        public bool IsThrowing { get; private set; }
        /// <summary>tiro26: carga del tiro de este cuadro (0 a 1, <see cref="Core.ThrowChargeMath.Charge"/>); vale cuando IsThrowing.</summary>
        public float ThrowCharge { get; private set; }
        /// <summary>tiro26: segundos que lleva apretada Q (o LB) cargando el tiro; -1 si no se esta cargando. Para el indicador.</summary>
        public float ThrowChargeSeconds { get; private set; } = -1f;
        private float throwPressedAt = -1f;
        /// <summary>Dar vuelta la hoja en la mano (o la que se mira): F, hombro derecho. En VR se gira con la mano.</summary>
        public bool IsFlipping { get; private set; }
        /// <summary>Fijar el lienzo en mano a la camara para dibujar comodo (alterna): V.</summary>
        public bool IsTogglingFocus { get; private set; }
        /// <summary>Tab mantenida (PC): lo que se sostiene en la mano va a la posicion de dibujo mientras se mantiene.</summary>
        public bool IsFocusHeld { get; private set; }
        /// <summary>Pasar pagina (cuaderno, grimorio, lector): -1 / +1 (Z / X, flechas, cruceta). Valido solo el frame en que se aprieta.</summary>
        public int PageDelta { get; private set; }
        /// <summary>Pagina anterior (Z, flecha izquierda, cruceta izquierda) en este frame.</summary>
        public bool IsTurningPagePrev => PageDelta < 0;
        /// <summary>Pagina siguiente (X, flecha derecha, cruceta derecha) en este frame.</summary>
        public bool IsTurningPageNext => PageDelta > 0;
        /// <summary>Rueda del mouse (grosor del pincel; acerca/aleja lo que se sostiene). Ya no pasa paginas.</summary>
        public float Scroll { get; private set; }
        /// <summary>Escape apretado en este frame (abre/cierra el grimorio).</summary>
        public bool IsPressingEscape { get; private set; }
        /// <summary>Escape apretado, sin filtrar por la vista completa (la usa el interactor para cerrarla).</summary>
        public bool IsPressingEscapeRaw { get; private set; }

        /// <summary>terraza18: agacharse / levantarse (alterna, un toque): C o clic del stick derecho del mando. Ya no hay tumbarse.</summary>
        public bool IsTogglingCrouch { get; private set; }
        /// <summary>Dejar lo que llevas flotando en el aire (en vez de soltarlo): G.</summary>
        public bool IsPinning { get; private set; }

        /// <summary>Zoom (mantener): Alt izquierdo, cruceta arriba.</summary>
        public bool IsZooming { get; private set; }
        /// <summary>Sin uso: mover a distancia ahora se hace con E sobre algo movible (ObjectMover).</summary>
        public bool IsRemoteGrabbing { get; private set; }
        /// <summary>Clic derecho mantenido (con G: rotar el objeto con el mouse en vez de la vista).</summary>
        public bool IsRotateHeld { get; private set; }
        /// <summary>Mostrar u ocultar el panel de depuracion: F3.</summary>
        public bool IsTogglingDebug { get; private set; }
        /// <summary>Fijar el grimorio abierto a la camara: B.</summary>
        public bool IsTogglingBookFocus { get; private set; }
        /// <summary>Slot de la barra de objetos: teclas 1 a 4 (0 a 3; 1-2 mano derecha, 3-4 mano izquierda). -1 si no se apreto ninguna.</summary>
        public int HotbarKey { get; private set; } = -1;
        private InputAction[] hotbarActions;

        // ---------------------------------------------------------------- VR (Touch): una entrada por mano
        /// <summary>Segundos que hay que mantener Y (control izquierdo) para reiniciar el mundo; un toque corto cambia la tinta.</summary>
        public const float VrResetHoldSeconds = 1.5f;
        private const float VrBookTapSeconds = 0.4f;
        private const float VrFlickOn = 0.75f;
        private const float VrFlickOff = 0.4f;

        /// <summary>[VR] True si la mano principal es la derecha: su gatillo usa la herramienta. Lo fija el interactor.</summary>
        public bool VrMainRight { get; set; } = true;
        /// <summary>[VR] Grip de cada mano: se apreta este frame / se suelta este frame / esta apretado.</summary>
        public bool VrGripDownLeft { get; private set; }
        public bool VrGripDownRight { get; private set; }
        public bool VrGripUpLeft { get; private set; }
        public bool VrGripUpRight { get; private set; }
        public bool VrGripHeldLeft { get; private set; }
        public bool VrGripHeldRight { get; private set; }
        /// <summary>[VR] Recorrido del gatillo de cada mano (0 a 1) y si se paso del medio este frame.</summary>
        public float VrTriggerLeft { get; private set; }
        public float VrTriggerRight { get; private set; }
        public bool VrTriggerDownLeft { get; private set; }
        public bool VrTriggerDownRight { get; private set; }
        /// <summary>[VR] Golpe del stick derecho hacia los costados (-1 / +1): gira a saltos o pasa la pagina. Solo el frame del golpe.</summary>
        public int VrFlickX { get; private set; }
        /// <summary>[VR] Stick derecho, valor analogico (cero fuera de VR o con la entrada bloqueada).</summary>
        public Vector2 VrStickRight { get; private set; }
        /// <summary>[VR] Pulso de B (mando) o toque en el dorso derecho para soltar el objeto en mano.</summary>
        public bool VrReleasePressed { get; private set; }
        /// <summary>[VR] B sigue apretado y permite cargar la acción de dejar flotando.</summary>
        public bool VrReleaseHeld { get; private set; }
        /// <summary>[VR] Pulso de B (o el dorso derecho) aunque otro sistema lo haya reclamado (<see cref="VrReleaseClaimed"/>): «volver».</summary>
        public bool VrBackPressed { get; private set; }
        /// <summary>
        /// [VR] B es de otro sistema (espejo20: el vestidor del espejo abierto lo usa para cerrar): no suelta ni deja flotando lo que hay
        /// en la mano. Llega igual en <see cref="VrBackPressed"/>.
        /// </summary>
        public bool VrReleaseClaimed { get; set; }

        private InputAction bButtonAction, leftStickClickAction;
        private bool vrSprintLatched;
        /// <summary>[VR] Un cuadro: otro clic del stick izquierdo apagó correr (sprint18; PlayerMovement deja de correr).</summary>
        public bool SprintCancelled { get; private set; }
        /// <summary>sprint18: PlayerMovement avisa que el jugador se quedó quieto; el pestillo de correr de VR se suelta.</summary>
        public void StopSprint() => vrSprintLatched = false;
        private const float VrSprintMoveThresholdSquared = 0.04f;
        private bool vrCrouchLatched;
        private CrouchRules.CtrlCrouchState ctrlCrouch;

        /// <summary>
        /// tiro26: Q (o LB) carga el tiro mientras se mantiene y arroja al soltarla, con la carga de lo que se mantuvo
        /// (<see cref="Core.ThrowChargeMath"/>). Apretada y soltada en el mismo cuadro tambien arroja (toque).
        /// </summary>
        private void ReadThrowCharge()
        {
            IsThrowing = false;
            if (throwAction.WasPressedThisFrame()) throwPressedAt = Time.unscaledTime;
            if (throwPressedAt < 0f) { ThrowChargeSeconds = -1f; return; }
            float held = Time.unscaledTime - throwPressedAt;
            if (throwAction.IsPressed()) { ThrowChargeSeconds = held; return; }
            throwPressedAt = ThrowChargeSeconds = -1f;
            ThrowCharge = Core.ThrowChargeMath.Charge(held);
            IsThrowing = true;
        }

        /// <summary>ctrlz25: ¿agacha el Ctrl este cuadro? Solo mira el teclado mientras Ctrl esta apretado y todavia no se decidio (sin allocations).</summary>
        private bool CtrlCrouches(bool ctrlHeld)
        {
            bool shortcut = false;
            Keyboard kb = Keyboard.current;
            if (ctrlHeld && kb != null && !ctrlCrouch.Active && !ctrlCrouch.Chord)
            {
                var keys = kb.allKeys;
                for (int i = 0; i < keys.Count && !shortcut; i++)
                {
                    var key = keys[i];
                    if (key != null && key.isPressed && !CrouchRules.CrouchCompatibleKey(key.name)) shortcut = true;
                }
            }
            return CrouchRules.CtrlCrouchStep(ref ctrlCrouch, ctrlHeld, shortcut, Time.unscaledDeltaTime);
        }
        private float leftStickDownAt = -1f;
        private int leftStickHoldStage;
        private const float VrHoldControlsSeconds = 0.8f, VrHoldCalibrateSeconds = 2.5f;
        /// <summary>[VR] Un cuadro: se mantuvo el clic del stick izquierdo 0,8 s (abrir / cerrar el cartel de controles).</summary>
        public bool VrControlsToggle { get; private set; }
        /// <summary>[VR] Un cuadro: se siguio manteniendo hasta 2,5 s (recalibrar la altura del visor).</summary>
        public bool VrRecalibrate { get; private set; }

        private InputAction gripLeftAction, gripRightAction, triggerLeftAction, triggerRightAction;
        private InputAction primaryLeftAction, primaryRightAction, yButtonAction, stickRightAction;
        private float prevTriggerLeft, prevTriggerRight;
        private float yDownAt = -1f;
        private bool yHoldDone;
        /// <summary>A (der.): toque = recargar tinta (R de PC); mantener esto (s) = cambiar la tinta activa (V de PC).</summary>
        private const float VrInkCycleHoldSeconds = 0.6f;
        private float aDownAt = -1f;
        private bool aHoldDone;
        private bool legacyMenuWas;
        private float lastBookToggleAt = -10f;
        /// <summary>Dos pedidos de abrir/cerrar el grimorio mas juntos que esto cuentan como uno (el boton de menu llega por dos vias).</summary>
        private const float BookToggleDebounce = 0.3f;
        private bool stickArmed = true;

        /// <summary>[VR] Grip apretado de esa mano.</summary>
        public bool VrGripHeld(bool right) => right ? VrGripHeldRight : VrGripHeldLeft;
        /// <summary>
        /// [VR] Grip apretado tal cual viene del mando (o el puño de la mano rastreada), sin la compuerta: solo para la pose de los
        /// dedos. Con el menú abierto (Gate = None) <see cref="VrGripHeld"/> da false y las manos no se cerraban (tanda 17).
        /// </summary>
        public bool VrGripRaw(bool right) => right ? vrGripRawRight : vrGripRawLeft;
        private bool vrGripRawLeft, vrGripRawRight;
        /// <summary>
        /// [VR] Recorrido del grip (gatillo inferior) de esa mano, 0..1, sin compuerta (controles21): es el boton de agarrar
        /// (<see cref="VrGrabInput"/>) y cierra los dedos mayor, anular y meñique. Con manos rastreadas, 1 con el puño cerrado.
        /// </summary>
        public float VrGripValue(bool right) => right ? vrGripValueRight : vrGripValueLeft;
        private float vrGripValueLeft, vrGripValueRight;
        // controles21: B de la mano derecha apretado desde (deshacer con un toque si la mano principal es la izquierda).
        private float bDownAt = -1f;
        /// <summary>[VR] Recorrido del gatillo de esa mano.</summary>
        public float VrTrigger(bool right) => right ? VrTriggerRight : VrTriggerLeft;


        private InputAction zoomAction;
        private InputAction remoteAction;
        private InputAction rotateAction;
        private InputAction debugAction;
        private InputAction bookFocusAction;
        private InputAction pinAction;
        private InputAction runAction;
        private InputAction crouchAction;
        private InputAction crouchKeyAction;
        private InputAction escapeAction;
        private InputAction throwAction;
        private InputAction flipAction;
        private InputAction focusAction;
        private InputAction pagePrevAction;
        private InputAction pageNextAction;
        private InputAction scrollAction;
        private InputAction moveAction;
        private InputAction lookAction;
        private InputAction jumpAction;
        private InputAction interactAction;
        private InputAction useToolAction;
        private InputAction secondaryUseToolAction;
        private InputAction reloadAction;
        private InputAction inkCycleAction;
        private InputAction resetWorldAction;
        private InputAction bookAction, vrMenuAction, frontViewAction;

        private void Awake()
        {
            // Movimiento (WASD o Left Stick)
            moveAction = new InputAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            moveAction.AddBinding("<Gamepad>/leftStick");
            moveAction.AddBinding("<XRController>{LeftHand}/thumbstick"); // VR: Joystick izquierdo

            // Vista (Mouse o Right Stick)
            lookAction = new InputAction("Look", InputActionType.Value);
            lookAction.AddBinding("<Mouse>/delta");
            lookAction.AddBinding("<Gamepad>/rightStick");

            // Salto (Space o South Button A/Cross)
            jumpAction = new InputAction("Jump", InputActionType.Button);
            jumpAction.AddBinding("<Keyboard>/space");
            jumpAction.AddBinding("<Gamepad>/buttonSouth");

            // Interactuar (Tecla E, Right Trigger de Gamepad, o Grip del controlador VR)
            interactAction = new InputAction("Interact", InputActionType.Button);
            interactAction.AddBinding("<Keyboard>/e");
            interactAction.AddBinding("<Gamepad>/rightTrigger");
            // VR: el grip de cada mano se lee aparte (gripLeftAction / gripRightAction) y se suma a IsInteracting en Update.

            // Usar Herramienta (Click Izquierdo, Left Trigger de Gamepad, o Gatillo del controlador VR)
            // Definido como Value/Axis para que lea correctamente el recorrido del gatillo analógico
            useToolAction = new InputAction("UseTool", InputActionType.Value, "Axis");
            useToolAction.AddBinding("<Mouse>/leftButton");
            useToolAction.AddBinding("<Gamepad>/leftTrigger");
            // VR: el gatillo de la mano principal se suma a IsUsingTool en Update (triggerLeftAction / triggerRightAction).

            // Uso Secundario (Click Derecho, Boton East de Gamepad, o Boton A del controlador VR)
            secondaryUseToolAction = new InputAction("SecondaryUseTool", InputActionType.Button);
            // Mando: B toque = deshacer, B mantenido = girar lo sostenido (PlayerInputReader.Gamepad, tanda gamepad21).
            // controles21: el clic derecho queda solo para rotar lo sostenido; deshacer es Ctrl+Z o G (el clic de la rueda deja
            // flotando). VR: X o un toque de B, en la mano que no dibuja (ReadVr).
            secondaryUseToolAction.AddCompositeBinding("ButtonWithOneModifier")
                .With("Modifier", "<Keyboard>/ctrl")
                .With("Button", "<Keyboard>/z");
            secondaryUseToolAction.AddBinding("<Keyboard>/g");

            // Recargar tinta
            reloadAction = new InputAction("Reload", InputActionType.Button);
            reloadAction.AddBinding("<Keyboard>/r");
            // Mando: X toque = recargar, mantenida = cambiar la tinta (PlayerInputReader.Gamepad, tanda gamepad21).
            inkCycleAction = new InputAction("InkCycle", InputActionType.Button);
            inkCycleAction.AddBinding("<Keyboard>/v");

            resetWorldAction = new InputAction("ResetWorld", InputActionType.Button);
            resetWorldAction.AddBinding("<Keyboard>/backspace");
            // Mando: Select mantenido 1,5 s (PlayerInputReader.Gamepad); antes Select reiniciaba y fijaba el grimorio a la vez.
            // VR: Y (izquierda) se lee en Update (toque = grimorio, mantener = reiniciar el mundo).

            gripLeftAction = new InputAction("GripL", InputActionType.Button);
            gripLeftAction.AddBinding("<XRController>{LeftHand}/grip");
            gripRightAction = new InputAction("GripR", InputActionType.Button);
            gripRightAction.AddBinding("<XRController>{RightHand}/grip");
            triggerLeftAction = new InputAction("TriggerL", InputActionType.Value, expectedControlType: "Axis");
            triggerLeftAction.AddBinding("<XRController>{LeftHand}/trigger");
            triggerRightAction = new InputAction("TriggerR", InputActionType.Value, expectedControlType: "Axis");
            triggerRightAction.AddBinding("<XRController>{RightHand}/trigger");
            primaryLeftAction = new InputAction("PrimaryL", InputActionType.Button);
            primaryLeftAction.AddBinding("<XRController>{LeftHand}/primaryButton");
            primaryRightAction = new InputAction("PrimaryR", InputActionType.Button);
            primaryRightAction.AddBinding("<XRController>{RightHand}/primaryButton");
            yButtonAction = new InputAction("YButton", InputActionType.Button);
            yButtonAction.AddBinding("<XRController>{LeftHand}/secondaryButton");
            bButtonAction = new InputAction("BButton", InputActionType.Button);
            bButtonAction.AddBinding("<XRController>{RightHand}/secondaryButton");
            leftStickClickAction = new InputAction("LeftStickClick", InputActionType.Button);
            leftStickClickAction.AddBinding("<XRController>{LeftHand}/thumbstickClicked");
            stickRightAction = new InputAction("StickR", InputActionType.Value, expectedControlType: "Vector2");
            stickRightAction.AddBinding("<XRController>{RightHand}/thumbstick");

            pinAction = new InputAction("Pin", InputActionType.Button);
                pinAction.AddBinding("<Mouse>/middleButton"); // clic de la rueda: dejar lo que se sostiene donde esta

            zoomAction = new InputAction("Zoom", InputActionType.Button);
            zoomAction.AddBinding("<Keyboard>/leftAlt");
            // Mando: RB mantenido (la cruceta arriba / abajo pasa a ser la rueda).
            remoteAction = new InputAction("RemoteGrab", InputActionType.Button);
            rotateAction = new InputAction("RotateHeld", InputActionType.Button);
            rotateAction.AddBinding("<Mouse>/rightButton");
            debugAction = new InputAction("Debug", InputActionType.Button);
            debugAction.AddBinding("<Keyboard>/f3");
            bookFocusAction = new InputAction("BookFocus", InputActionType.Button);
            bookFocusAction.AddBinding("<Keyboard>/b");
            // Mando: Select con el grimorio abierto (PlayerInputReader.Gamepad).
            hotbarActions = new InputAction[3];
            for (int i = 0; i < hotbarActions.Length; i++)
            {
                hotbarActions[i] = new InputAction("Hotbar" + (i + 1), InputActionType.Button);
                hotbarActions[i].AddBinding("<Keyboard>/" + (i + 1));
            }
            // controles21: las teclas 5-0 de grosor se sacaron (cada pluma tiene su grosor; la goma usa la rueda).

            runAction = new InputAction("Run", InputActionType.Button);
            runAction.AddBinding("<Keyboard>/leftShift");
            runAction.AddBinding("<Gamepad>/leftStickPress");
            // VR: sin correr (mas comodo); agacharse es el stick derecho hacia abajo (alterna).

            crouchAction = new InputAction("Crouch", InputActionType.Button);
            crouchAction.AddBinding("<Keyboard>/leftCtrl");
            crouchKeyAction = new InputAction("CrouchKey", InputActionType.Button);
            crouchKeyAction.AddBinding("<Keyboard>/c");
            crouchKeyAction.AddBinding("<Gamepad>/rightStickPress"); // terraza18: el mando tambien alterna (antes era mantener)
            escapeAction = new InputAction("Escape", InputActionType.Button);
            escapeAction.AddBinding("<Keyboard>/escape");
            escapeAction.AddBinding("<Gamepad>/start"); // pausa / volver (tanda gamepad21)

            throwAction = new InputAction("Throw", InputActionType.Button);
            // tiro26: mantener carga el tiro; arroja al soltar (ReadThrowCharge).
            throwAction.AddBinding("<Keyboard>/q");
            throwAction.AddBinding("<Gamepad>/leftShoulder");
            // VR: B se usa para soltar o dejar flotando. El agarre en movimiento arroja.

            flipAction = new InputAction("Flip", InputActionType.Button);
            flipAction.AddBinding("<Keyboard>/f");
            // Mando: RB toque (PlayerInputReader.Gamepad; mantenido es zoom).
            // VR: sin atajo (el click del stick derecho abre el menu, ver VrUiPanel).

            focusAction = new InputAction("Focus", InputActionType.Button);
            focusAction.AddBinding("<Keyboard>/tab");

            pagePrevAction = new InputAction("PagePrev", InputActionType.Button);
            pagePrevAction.AddBinding("<Keyboard>/z");
            pagePrevAction.AddBinding("<Keyboard>/leftArrow");
            pagePrevAction.AddBinding("<Gamepad>/dpad/left");
            pageNextAction = new InputAction("PageNext", InputActionType.Button);
            pageNextAction.AddBinding("<Keyboard>/x");
            pageNextAction.AddBinding("<Keyboard>/rightArrow");
            pageNextAction.AddBinding("<Gamepad>/dpad/right");

            scrollAction = new InputAction("Scroll", InputActionType.Value);
            scrollAction.AddBinding("<Mouse>/scroll/y");

            bookAction = new InputAction("Book", InputActionType.Button);
            bookAction.AddBinding("<Keyboard>/t");
            bookAction.AddBinding("<Gamepad>/buttonNorth");
            // VR: el boton de menu (≡) ya no abre el grimorio (lo hace la Y): abre el menu del juego (VrMenuButton, Tamara 2026-12-07).
            // En el layout de los Touch (OpenXR) se llama "menu" (uso MenuButton); "menuButton" no existe como nombre.
            vrMenuAction = new InputAction("VrMenu", InputActionType.Button);
            vrMenuAction.AddBinding("<XRController>{LeftHand}/menu");
            vrMenuAction.AddBinding("<XRController>{LeftHand}/{MenuButton}");
            // Clic del stick derecho = vista de frente del lienzo apuntado (IsTogglingFocus, como la Tab de PC; lo arma agarre).
            frontViewAction = new InputAction("VrFrontView", InputActionType.Button);
            frontViewAction.AddBinding("<XRController>{RightHand}/thumbstickClicked");

            ApplyKeyBindings(); // teclas reasignadas en Ajustes (PlayerInputReader.Rebind)
        }

        private void OnEnable()
        {
            gripLeftAction.Enable(); gripRightAction.Enable();
            triggerLeftAction.Enable(); triggerRightAction.Enable();
            primaryLeftAction.Enable(); primaryRightAction.Enable();
            yButtonAction.Enable(); stickRightAction.Enable();
            bButtonAction.Enable(); leftStickClickAction.Enable();
            reloadAction.Enable();
            inkCycleAction.Enable();
            runAction.Enable();
            zoomAction.Enable();
            remoteAction.Enable();
            rotateAction.Enable();
            debugAction.Enable();
            bookFocusAction.Enable();
            foreach (var h in hotbarActions) h.Enable();
            pinAction.Enable();
            crouchAction.Enable();
            crouchKeyAction.Enable();
            escapeAction.Enable();
            throwAction.Enable();
            flipAction.Enable();
            focusAction.Enable();
            pagePrevAction.Enable();
            pageNextAction.Enable();
            scrollAction.Enable();
            resetWorldAction.Enable();
            bookAction.Enable(); vrMenuAction.Enable(); frontViewAction.Enable();
            moveAction.Enable();
            lookAction.Enable();
            jumpAction.Enable();
            interactAction.Enable();
            useToolAction.Enable();
            secondaryUseToolAction.Enable();
        }

        private void OnDisable()
        {
            gripLeftAction.Disable(); gripRightAction.Disable();
            triggerLeftAction.Disable(); triggerRightAction.Disable();
            primaryLeftAction.Disable(); primaryRightAction.Disable();
            yButtonAction.Disable(); stickRightAction.Disable();
            bButtonAction.Disable(); leftStickClickAction.Disable();
            reloadAction.Disable();
            inkCycleAction.Disable();
            runAction.Disable();
            zoomAction.Disable();
            remoteAction.Disable();
            rotateAction.Disable();
            debugAction.Disable();
            bookFocusAction.Disable();
            foreach (var h in hotbarActions) h.Disable();
            pinAction.Disable();
            crouchAction.Disable();
            crouchKeyAction.Disable();
            escapeAction.Disable();
            throwAction.Disable();
            flipAction.Disable();
            focusAction.Disable();
            pagePrevAction.Disable();
            pageNextAction.Disable();
            scrollAction.Disable();
            resetWorldAction.Disable();
            bookAction.Disable(); vrMenuAction.Disable(); frontViewAction.Disable();
            moveAction.Disable();
            lookAction.Disable();
            jumpAction.Disable();
            interactAction.Disable();
            useToolAction.Disable();
            secondaryUseToolAction.Disable();
        }

        private void Update()
        {
            MoveValue = moveAction.ReadValue<Vector2>();
            LookValue = lookAction.ReadValue<Vector2>();
            
            // triggered = True solo en el frame que se aprieta
            IsJumping = jumpAction.triggered;
            IsInteracting = interactAction.triggered;
            IsInteractHeld = interactAction.IsPressed();
            
            // Leer el valor como float > 0.1f garantiza que funcione tanto para botones de mouse como para gatillos VR
            IsUsingTool = useToolAction.ReadValue<float>() > 0.1f; 
            IsSecondaryUsingTool = secondaryUseToolAction.triggered; // Un solo click (deshacer)
            IsReloading = reloadAction.triggered;
            IsCyclingInk = inkCycleAction.triggered;
            IsResettingWorld = resetWorldAction.triggered;
            IsTogglingBook = bookAction.triggered;
            IsRunning = runAction.IsPressed();
            IsPressingEscapeRaw = escapeAction.triggered;
            // Con la vista completa activa Esc la cierra (lo hace el interactor) y NO abre el grimorio.
            IsPressingEscape = IsPressingEscapeRaw && !FocusMode.CanvasView && FocusMode.CanvasViewExitFrame != Time.frameCount;
            IsZooming = zoomAction.IsPressed();
            IsRemoteGrabbing = remoteAction.IsPressed();
            IsRotateHeld = rotateAction.IsPressed();
            IsTogglingDebug = debugAction.triggered;
            IsTogglingBookFocus = bookFocusAction.triggered;
            HotbarKey = -1;
            for (int i = 0; i < hotbarActions.Length; i++) if (hotbarActions[i].triggered) HotbarKey = i;
            IsPinning = pinAction.triggered;
            // terraza18: C alterna agacharse (un toque agacha, otro levanta; lo resuelve PlayerMovement); Ctrl sigue siendo mantener.
            IsTogglingCrouch = crouchKeyAction.triggered;
            // controles21: Ctrl+Z deshace; mientras se aprieta Z con Ctrl no se agacha ni pasa la pagina hacia atras.
            bool undoCombo = Keyboard.current != null && Keyboard.current.zKey.isPressed && Keyboard.current.ctrlKey.isPressed;
            // ctrlz25: Ctrl agacha solo mantenido solo (CrouchRules.CtrlCrouchStep); como modificador de un atajo (Ctrl+Z, Ctrl+Y…) no.
            IsCrouching = CtrlCrouches(crouchAction.IsPressed());
            ReadThrowCharge();
            IsFlipping = flipAction.triggered;
            IsTogglingFocus = focusAction.triggered;
            IsFocusHeld = focusAction.IsPressed();
            PageDelta = (pageNextAction.triggered ? 1 : 0) - (pagePrevAction.triggered && !undoCombo ? 1 : 0);
            Scroll = scrollAction.ReadValue<float>();
            ReadGamepad();
            ReadVr();
            if (IsTogglingBook)
            {
                if (Time.unscaledTime - lastBookToggleAt < BookToggleDebounce) IsTogglingBook = false;
                else lastBookToggleAt = Time.unscaledTime;
            }
            if (Gate != InputGate.Full) ApplyGate();
        }

        /// <summary>
        /// [VR] Lee los controles Touch y los suma a las acciones de siempre: grip de cualquier mano = interactuar, gatillo de la mano
        /// principal = usar, A = recargar tinta (mantener: cambiar la tinta activa), X = deshacer, stick derecho abajo = agacharse y arriba = saltar, Y (toque) = grimorio, Y (mantener) = reiniciar, Menu = menu del juego,
        /// clic del stick derecho = vista de frente, stick derecho (golpe) = girar / pasar pagina. Sin control conectado todo da cero y no cambia nada de PC.
        /// </summary>
        private void ReadVr()
        {
            VrMenuGesture = false;
            VrMenuButton = false;
            VrReleasePressed = VrReleaseHeld = VrBackPressed = false;
            if (PlatformDetector.HandsActive && Hands != null)
            {
                vrSprintLatched = false;
                leftStickDownAt = -1f;
                ReadVrHands();
                return;
            }
            VrGripDownLeft = gripLeftAction.WasPressedThisFrame();
            VrGripDownRight = gripRightAction.WasPressedThisFrame();
            VrGripUpLeft = gripLeftAction.WasReleasedThisFrame();
            VrGripUpRight = gripRightAction.WasReleasedThisFrame();
            VrGripHeldLeft = gripLeftAction.IsPressed();
            VrGripHeldRight = gripRightAction.IsPressed();
            vrGripRawLeft = VrGripHeldLeft;
            vrGripRawRight = VrGripHeldRight;
            vrGripValueLeft = GripValue(gripLeftAction, VrGripHeldLeft);
            vrGripValueRight = GripValue(gripRightAction, VrGripHeldRight);
            // controles21: el grip agarra (VrGrabInput lo lee analogico) pero no es IsInteracting: eso queda para E.

            VrTriggerLeft = triggerLeftAction.ReadValue<float>();
            VrTriggerRight = triggerRightAction.ReadValue<float>();
            VrTriggerDownLeft = VrTriggerLeft > 0.5f && prevTriggerLeft <= 0.5f;
            VrTriggerDownRight = VrTriggerRight > 0.5f && prevTriggerRight <= 0.5f;
            prevTriggerLeft = VrTriggerLeft;
            prevTriggerRight = VrTriggerRight;
            // controles21: el gatillo de la mano de la herramienta dibuja o borra a distancia (el grip la sostiene); de cerca alcanza
            // con apoyar la punta contra un lienzo.
            if (VrTrigger(VrMainRight) > 0.1f || World.PhysicalTool.TipPressing) IsUsingTool = true;
            // A / X reclamados por un libro abierto en esa mano (VrHeldBook): ni deshacen ni saltan.
            bool primaryLeft = primaryLeftAction.WasPressedThisFrame() && !VrPrimaryClaimedLeft;
            bool primaryRight = primaryRightAction.WasPressedThisFrame() && !VrPrimaryClaimedRight;

            if (yButtonAction.WasPressedThisFrame()) { yDownAt = Time.unscaledTime; yHoldDone = false; }
            else if (yDownAt >= 0f && !yHoldDone && yButtonAction.IsPressed() && Time.unscaledTime - yDownAt >= VrResetHoldSeconds)
            {
                IsResettingWorld = true;
                yHoldDone = true;
            }
            if (yButtonAction.WasReleasedThisFrame())
            {
                // Toque de Y: abre / cierra el grimorio (la tinta activa se elige en la muñeca o con el frasco del cinturon).
                if (!yHoldDone && yDownAt >= 0f && Time.unscaledTime - yDownAt < VrBookTapSeconds) IsTogglingBook = true;
                yDownAt = -1f;
            }

            // A (derecha): toque = recargar la herramienta (cartucho de la tinta activa, o el tintero apuntado), mantener 0,6 s = cambiar
            // la tinta activa. Saltar pasó al stick derecho arriba (Tamara, 2026-12-07). X (izquierda) deshace. No dependen de la mano
            // de la herramienta. Un libro abierto en esa mano reclama el botón (VrPrimaryClaimed*): ahí no recarga.
            if (primaryRight) { aDownAt = Time.unscaledTime; aHoldDone = false; }
            else if (VrPrimaryClaimedRight) aDownAt = -1f;
            else if (aDownAt >= 0f && !aHoldDone && primaryRightAction.IsPressed() && Time.unscaledTime - aDownAt >= VrInkCycleHoldSeconds)
            {
                IsCyclingInk = true;
                aHoldDone = true;
            }
            if (primaryRightAction.WasReleasedThisFrame())
            {
                if (aDownAt >= 0f && !aHoldDone) IsReloading = true;
                aDownAt = -1f;
            }
            // controles21: deshacer con el boton de la mano que NO dibuja: X si la principal es la derecha; si es la izquierda, un
            // toque de B (mantener B deja flotando lo sostenido).
            if (primaryLeft && VrMainRight) IsSecondaryUsingTool = true;

            // Boton de menu izquierdo (≡) = menu del juego / pausa (lo abre VrUiPanel). Ademas del binding ("menu" del layout de OpenXR)
            // se lee por el XR clasico: si el perfil del control no expone "menu" al Input System, igual anda (en el Quest no andaba).
            bool menu = ReadLegacyMenuButton();
            VrMenuButton = vrMenuAction.WasPressedThisFrame() || (menu && !legacyMenuWas);
            legacyMenuWas = menu;
            // Clic del stick derecho = vista de frente (agarre: el lienzo apuntado viene delante de los ojos; otro clic lo devuelve).
            if (frontViewAction.WasPressedThisFrame()) IsTogglingFocus = true;
            // Clic del stick izquierdo: mantener 0,8 s = cartel de controles; seguir hasta 2,5 s = recalibrar altura.
            VrControlsToggle = false;
            VrRecalibrate = false;
            if (leftStickClickAction.WasPressedThisFrame()) { leftStickDownAt = Time.unscaledTime; leftStickHoldStage = 0; }
            else if (leftStickDownAt >= 0f && leftStickClickAction.IsPressed())
            {
                float heldFor = Time.unscaledTime - leftStickDownAt;
                if (leftStickHoldStage == 0 && heldFor >= VrHoldControlsSeconds) { leftStickHoldStage = 1; VrControlsToggle = true; ActionFeedback.Done(PlayerAction.Controls); }
                else if (leftStickHoldStage == 1 && heldFor >= VrHoldCalibrateSeconds) { leftStickHoldStage = 2; VrRecalibrate = true; ActionFeedback.Done(PlayerAction.Recalibrate, "Altura recalibrada"); }
            }
            bool moving = MoveValue.sqrMagnitude >= VrSprintMoveThresholdSquared;
            // sprint18: centrar el stick ya no apaga correr; lo apaga PlayerMovement al quedarse quieto (StopSprint) u otro clic.
            SprintCancelled = false;
            if (leftStickClickAction.WasReleasedThisFrame())
            {
                bool tap = leftStickDownAt >= 0f && Time.unscaledTime - leftStickDownAt < VrHoldControlsSeconds;
                if (tap && vrSprintLatched) { vrSprintLatched = false; SprintCancelled = true; }
                else if (tap && moving) vrSprintLatched = true;
                leftStickDownAt = -1f;
            }
            if (vrSprintLatched) IsRunning = true;

            VrBackPressed = bButtonAction.WasPressedThisFrame();
            VrReleasePressed = VrBackPressed && !VrReleaseClaimed;
            VrReleaseHeld = bButtonAction.IsPressed() && !VrReleaseClaimed;
            if (VrBackPressed) bDownAt = Time.unscaledTime;
            if (bButtonAction.WasReleasedThisFrame())
            {
                if (!VrMainRight && !VrReleaseClaimed && bDownAt >= 0f
                    && Time.unscaledTime - bDownAt < Core.ReleaseHoldMath.HoldToFloatSeconds) IsSecondaryUsingTool = true;
                bDownAt = -1f;
            }

            ReadVrStick(stickRightAction.ReadValue<Vector2>(), false);
            // Botones de las muñecas (VrWristActions, munecas21): después de lo leído de los botones, así no lo pisan.
            ApplyHandCommands();
        }

        /// <summary>Recorrido analogico del grip; si el perfil solo da el boton, 0 o 1.</summary>
        private static float GripValue(InputAction action, bool pressed)
        {
            float value = action.ReadValue<float>();
            return pressed ? Mathf.Max(value, 0.75f) : value;
        }

        /// <summary>[VR] Boton de menu del control izquierdo por la API XR clasica (sin allocations). False sin visor.</summary>
        private static bool ReadLegacyMenuButton()
        {
            if (!PlatformDetector.IsVR) return false;
            UnityEngine.XR.InputDevice left = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.LeftHand);
            return left.isValid && left.TryGetFeatureValue(UnityEngine.XR.CommonUsages.menuButton, out bool pressed) && pressed;
        }

        private void SetVrCrouch(bool crouched)
        {
            vrCrouchLatched = crouched;
            // Aviso junto a la mano (vibración + cartelito) en vez del cartel de la HUD.
            ActionFeedback.Done(crouched ? PlayerAction.Crouch : PlayerAction.Stand, crouched ? "Agachado (stick der. arriba o abajo: levantarte)" : "De pie"); // ui25-textos (A4): la A ya no levanta, recarga
        }

        /// <summary>[VR] El stick derecho vertical esta acercando o alejando algo: no agacha. Lo fija el interactor.</summary>
        public bool VrStickVerticalBusy { get; set; }

        /// <summary>
        /// [VR] El stick derecho arriba no salta si está manipulando una perilla o navegando otro libro (lo fija el interactor).
        /// </summary>
        public bool VrJumpBlocked { get; set; }

        /// <summary>[VR] Un cuadro: se apretó el botón de menú (≡) del control izquierdo = abrir / cerrar el menú del juego (VrUiPanel).</summary>
        public bool VrMenuButton { get; private set; }

        /// <summary>[VR] A / X de esa mano son de otro sistema (un libro abierto en esa mano, <see cref="VrHeldBook"/>): no saltan ni deshacen.</summary>
        public bool VrPrimaryClaimedLeft { get; set; }
        public bool VrPrimaryClaimedRight { get; set; }

        private void ClearVrFrame()
        {
            VrGripDownLeft = VrGripDownRight = VrGripUpLeft = VrGripUpRight = false;
            VrGripHeldLeft = VrGripHeldRight = false;
            VrTriggerDownLeft = VrTriggerDownRight = false;
            VrFlickX = 0;
            VrReleasePressed = VrReleaseHeld = VrBackPressed = false;
            VrStickRight = Vector2.zero;
            VrRecalibrate = false; // el cartel de controles si se puede abrir con el menu abierto
        }

        /// <summary>
        /// Quien puede usar la entrada: todo el juego (Full), solo el grimorio (BookOnly: Tab/Esc, paginas y clic; lo usa
        /// la opcion Informacion del menu principal) o nadie (None: menu principal en pantalla). Lo maneja MainMenu.
        /// </summary>
        public InputGate Gate { get; set; } = InputGate.Full;

        private void ApplyGate()
        {
            bool book = Gate == InputGate.BookOnly;
            bool typing = Gate == InputGate.Typing;
            MoveValue = Vector2.zero;
            LookValue = Vector2.zero;
            vrSprintLatched = false;
            ClearVrFrame();
            IsJumping = IsInteracting = IsInteractHeld = IsSecondaryUsingTool = IsReloading = IsCyclingInk = IsResettingWorld = false;
            IsRunning = IsTogglingCrouch = IsZooming = IsRemoteGrabbing = IsRotateHeld = IsTogglingDebug = false;
            IsTogglingBookFocus = book && (bookFocusAction.triggered || padBookFocus);
            PadSlotStep = 0;
            IsPinning = IsCrouching = IsThrowing = IsFlipping = IsTogglingFocus = IsFocusHeld = false;
            throwPressedAt = ThrowChargeSeconds = -1f; // tiro26: con la entrada tomada (libro, texto) se pierde la carga
            HotbarKey = -1;
            Scroll = 0f;
            if (typing)
            {
                // Escribiendo un nombre: el teclado es del texto. Solo quedan el clic (botones del libro) y Esc "crudo" (cancelar).
                IsTogglingBook = IsPressingEscape = false;
                PageDelta = 0;
                return;
            }
            if (book) return;
            IsUsingTool = IsTogglingBook = IsPressingEscape = IsPressingEscapeRaw = false;
            PageDelta = 0;
        }
    }

    /// <summary>Compuerta de la entrada del jugador (ver <see cref="PlayerInputReader.Gate"/>).</summary>
    public enum InputGate { Full, BookOnly, None, Typing }
}
