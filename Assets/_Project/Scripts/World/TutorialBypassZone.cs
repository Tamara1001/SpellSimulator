using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.World
{
    /// <summary>
    /// [VR] Pasillo para saltear un obstaculo de la terraza del tutorial (agacharse y saltar no son obligatorios en VR): una
    /// abertura en la viga o en el muro bajo; atravesarla da por hecho «agacharse» o «saltar». La reja y el resto de las
    /// barreras no se tocan. Lo arma <see cref="TowerTutorial"/> al empezar en VR.
    /// </summary>
    public class TutorialBypassZone : MonoBehaviour
    {
        private TowerTutorial tutorial;
        private bool crouch, jump;

        public void Init(TowerTutorial owner, bool marksCrouch, bool marksJump)
        {
            tutorial = owner;
            crouch = marksCrouch;
            jump = marksJump;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (tutorial == null) return;
            if ((!crouch || tutorial.Crouched) && (!jump || tutorial.JumpedWall)) return;
            if (other.GetComponentInParent<PlayerMovement>() != null) tutorial.MarkTerraceDone(crouch, jump);
        }
    }
}
