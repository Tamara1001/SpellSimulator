using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Parte de <see cref="PlayerInteractor"/>: tocar a OTROS jugadores en red (fisica31).
    /// PC: mirando a otro de cerca, clic = empujarlo de un puñetazo y E = agarrarlo del brazo (otra E lo suelta).
    /// VR: el Gatillo de abajo con la mano vacía sobre el brazo o la mano de otro lo agarra mientras se mantiene; los golpes salen de
    /// mover la mano rápido (<see cref="Net.NetContact"/>). Sin sesión de red no hace nada. Sin allocations por cuadro.
    /// </summary>
    public partial class PlayerInteractor
    {
        /// <summary>El agarre (E o gatillo) de este cuadro ya se usó en otro jugador.</summary>
        private bool playerTouchClaims;
        /// <summary>El clic de este cuadro ya fue un empujón: no aprieta lo que hay detrás del otro.</summary>
        private bool playerClickClaims;
        private bool playerClickWas;
        private float playerArmDistance;
        private bool playerHintShown;
        /// <summary>Distancia (m) a la que queda la muñeca agarrada delante de la cámara de PC.</summary>
        private const float PcArmNear = 0.7f, PcArmFar = 1.3f;

        private void HandlePlayerTouch()
        {
            playerTouchClaims = playerClickClaims = false;
            Net.NetArmGrab arms = Net.NetArmGrab.Active;
            if (arms == null) return;
            if (PlatformDetector.IsVR) { TouchPlayerVr(arms, false); TouchPlayerVr(arms, true); }
            else TouchPlayerPc(arms, Net.NetContact.Active);
        }

        private void TouchPlayerVr(Net.NetArmGrab arms, bool right)
        {
            VrArmsRig rig = VrArmsRig.LocalVr;
            Vector3 fist = Vector3.zero;
            bool seen = rig != null && rig.TryGetFist(right, out fist);
            if (arms.Holding(right))
            {
                if (!seen || !VrGrabInput.Held(inputReader, right)) arms.Release(right);
                else arms.Move(right, fist);
                if (rayRight == right) playerTouchClaims = true;
                return;
            }
            if (!seen || !VrGrabInput.Down(inputReader, right) || IsHandOccupied(right) || VrHandHoldsOther(right) || VrBeltCanGrab(right)
                || VrNearActive(right) || !arms.TryBegin(right, fist)) return;
            Haptics.Pulse(right ? Interfaces.HandType.Right : Interfaces.HandType.Left, 0.5f, 0.08f);
            if (rayRight == right) playerTouchClaims = true;
        }

        private void TouchPlayerPc(Net.NetArmGrab arms, Net.NetContact contact)
        {
            bool clicking = inputReader.IsUsingTool;
            bool clicked = clicking && !playerClickWas;
            playerClickWas = clicking;
            if (cameraTransform == null || contact == null) return;
            var ray = new Ray(cameraTransform.position, cameraTransform.forward);
            // Con qué brazo: el libre. Con las dos manos ocupadas, el principal.
            bool myArm = inventory.HeldMain == null ? MainRight : inventory.Secondary == null ? !MainRight : MainRight;
            if (arms.Holding(true))
            {
                playerTouchClaims = true;
                if (inputReader.IsInteracting || FocusMode.Active) { arms.Release(true); return; }
                arms.Move(true, ray.GetPoint(playerArmDistance));
                if (arms.TryGetHeldWrist(true, out Vector3 wrist)) ArmReach.Set(myArm, wrist - ray.direction * 0.09f, 0.1f);
                return;
            }
            if (FocusMode.Active || IsManipulating) return;
            int target = contact.AimPlayer(ray, Net.ArmGrabMath.PcReach, out float distance);
            if (target < 0 || !RayClearTo(ray, distance, transform)) return;
            if (!playerHintShown)
            {
                playerHintShown = true; // una vez por partida
                Hud.Notify("player.touch", "Clic: empujar | E: agarrar del brazo", 4f);
            }
            // Lo que se apunta más allá está detrás del otro jugador (su cuerpo no frena el rayo de siempre): manda el jugador.
            if (clicked)
            {
                playerClickClaims = true;
                if (contact.TryPunch(target, ray, distance)) ArmReach.Set(myArm, ray.GetPoint(Mathf.Max(0.5f, distance)), 0.12f);
                clickConsumedByPressable = true; // la herramienta de la mano no usa ese clic
            }
            if (!inputReader.IsInteracting || IsDragging || inventory.HandSecondary != null) return;
            if (!arms.TryBeginAimed(target, ray, out float at)) return;
            playerArmDistance = Mathf.Clamp(at, PcArmNear, PcArmFar);
            playerTouchClaims = true;
        }
    }
}
