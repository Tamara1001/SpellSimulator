namespace SpellSimulator.Player
{
    /// <summary>Pedidos de los botones de la muñeca en modo manos (reemplazan botones del mando).</summary>
    public enum VrHandCommand { Undo, Throw, Reload, Grimoire, Help, Recalibrate, Reset, Menu }

    /// <summary>
    /// Parte de <see cref="PlayerInputReader"/>: con manos rastreadas (<see cref="VrHandInput"/>) llena las MISMAS entradas de VR que
    /// los mandos, asi el resto del juego no distingue la fuente.
    /// </summary>
    public partial class PlayerInputReader
    {
        internal VrHandInput Hands { get; set; }
        /// <summary>[VR manos] Un cuadro: pellizco izquierdo con la palma hacia la cara (menu).</summary>
        public bool VrMenuGesture { get; private set; }

        private int handCommands;

        public void RequestHandCommand(VrHandCommand command) => handCommands |= 1 << (int)command;

        private bool Take(VrHandCommand command) => (handCommands & (1 << (int)command)) != 0;

        /// <summary>
        /// Comandos pedidos por los botones de las muñecas (<see cref="VrWristActions"/>), con manos y con mandos (munecas21): los mismos
        /// efectos que los botones del mando. Se piden en LateUpdate y se aplican en la lectura del cuadro siguiente.
        /// </summary>
        private void ApplyHandCommands()
        {
            if (handCommands == 0) return;
            if (Take(VrHandCommand.Help)) VrControlsToggle = true;
            if (Take(VrHandCommand.Recalibrate)) VrRecalibrate = true;
            if (Take(VrHandCommand.Undo)) IsSecondaryUsingTool = true;
            if (Take(VrHandCommand.Throw)) IsThrowing = true;
            if (Take(VrHandCommand.Reload)) IsReloading = true;
            if (Take(VrHandCommand.Grimoire)) IsTogglingBook = true;
            if (Take(VrHandCommand.Reset)) IsResettingWorld = true;
            if (Take(VrHandCommand.Menu)) VrMenuButton = true;
            handCommands = 0;
        }

        private void ReadVrHands()
        {
            VrHandInput.Hand left = Hands.Get(false), right = Hands.Get(true);
            VrGripDownLeft = left.Grip && !VrGripHeldLeft;
            VrGripDownRight = right.Grip && !VrGripHeldRight;
            VrGripUpLeft = !left.Grip && VrGripHeldLeft;
            VrGripUpRight = !right.Grip && VrGripHeldRight;
            VrGripHeldLeft = left.Grip;
            VrGripHeldRight = right.Grip;
            vrGripRawLeft = left.Grip;
            vrGripRawRight = right.Grip;
            vrGripValueLeft = left.Grip ? 1f : 0f;
            vrGripValueRight = right.Grip ? 1f : 0f;
            if (VrGripDownLeft || VrGripDownRight) IsInteracting = true;

            VrTriggerLeft = left.Trigger;
            VrTriggerRight = right.Trigger;
            VrTriggerDownLeft = VrTriggerLeft > 0.5f && prevTriggerLeft <= 0.5f;
            VrTriggerDownRight = VrTriggerRight > 0.5f && prevTriggerRight <= 0.5f;
            prevTriggerLeft = VrTriggerLeft;
            prevTriggerRight = VrTriggerRight;
            if (VrTrigger(VrMainRight) > 0.1f || World.PhysicalTool.TipPressing) IsUsingTool = true;

            VrMenuGesture = Hands.ConsumeMenu();
            // Caminar: joystick de aire de la mano libre; girar / saltar / agacharse: el de la mano principal (KI-174).
            bool mainRight = Hands.MainRight;
            MoveValue = Hands.Get(!mainRight).Stick;
            // Arrastrar el pellizco de caminar más lejos = correr (como Shift en PC).
            if (Hands.Get(!mainRight).Run) IsRunning = true;
            VrControlsToggle = false;
            VrRecalibrate = false;
            ReadVrStick(Hands.Get(mainRight).Stick, true);
            ApplyHandCommands();
            ReadTwoHandGestures(Hands.ConsumeEvents());
        }

        /// <summary>
        /// Gestos de dos manos (opción B, Tamara 2026-12-07), los mismos efectos que los botones del mando: dorso de la muñeca derecha =
        /// A, dorso de la mano derecha = B, dorso de la muñeca izquierda = X, palmas = grimorio (Y), marco = vista de frente.
        /// </summary>
        private void ReadTwoHandGestures(HandEvent events)
        {
            if (events == HandEvent.None) return;
            if ((events & HandEvent.Undo) != 0) IsSecondaryUsingTool = true;
            if ((events & HandEvent.Reload) != 0) IsReloading = true;
            if ((events & HandEvent.InkCycle) != 0) IsCyclingInk = true;
            if ((events & HandEvent.Throw) != 0) IsThrowing = true;
            if ((events & HandEvent.Grimoire) != 0) IsTogglingBook = true;
            if ((events & HandEvent.Frame) != 0) IsTogglingFocus = true;
            if ((events & HandEvent.NextOrPin) != 0)
            {
                VrBackPressed = true;
                if (!VrReleaseClaimed) VrReleasePressed = true;
            }
        }

        /// <summary>
        /// Stick derecho (real o virtual): golpes a los costados giran; abajo agacha; arriba levanta o, de pie, salta
        /// (mandos y manos; Tamara, 2026-12-07). La goma ya no cambia de tamaño en VR: cada herramienta tiene el suyo.
        /// </summary>
        /// <summary>
        /// Golpe del joystick de aire (pellizco del mayor): menos recorrido que el stick real para girar / saltar / agacharse
        /// (con <see cref="HandGestureMath.StickRange"/> = 7 cm: ~4,5 cm a un costado gira; volver a ~2 cm lo rearma).
        /// </summary>
        private const float VrHandFlickOn = 0.55f, VrHandFlickOff = 0.3f;

        private void ReadVrStick(UnityEngine.Vector2 stick, bool hands)
        {
            float flickOn = hands ? VrHandFlickOn : VrFlickOn;
            float flickOff = hands ? VrHandFlickOff : VrFlickOff;
            VrFlickX = 0;
            VrStickRight = stick;
            float mag = stick.magnitude;
            if (!stickArmed) { if (mag < flickOff) stickArmed = true; }
            else if (mag > flickOn)
            {
                stickArmed = false;
                if (UnityEngine.Mathf.Abs(stick.x) > UnityEngine.Mathf.Abs(stick.y)) VrFlickX = stick.x > 0f ? 1 : -1;
                else if (Gate == InputGate.Full)
                {
                    if (stick.y < 0f) { if (!VrStickVerticalBusy) SetVrCrouch(!vrCrouchLatched); }
                    else if (vrCrouchLatched) { if (!VrStickVerticalBusy) SetVrCrouch(false); }
                    else if (!VrStickVerticalBusy && !JumpBlockedNow) IsJumping = true;
                }
            }
            if (vrCrouchLatched) IsCrouching = true;
        }

        private bool JumpBlockedNow => VrJumpBlocked || VrHeldBook.IsReading;
    }
}
