using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Interfaces;
using SpellSimulator.Net;
using SpellSimulator.Player;
using SpellSimulator.UI;

namespace SpellSimulator.World
{
    /// <summary>
    /// Palanca gemela de <see cref="TutorialSkipLever"/>, afuera de la puerta de la torre (tanda mapa28, pedido de Tamara: «una palanca justo a
    /// la salida de la torre que permita volver al tutorial»). Misma funcionalidad: en VR se agarra y se baja hasta el tope
    /// (<see cref="PullLever"/>), en PC sirve E o clic y arrastrar hacia abajo. Al llegar al tope llama a <see cref="TutorialRestart.Restart"/>.
    /// En una sala multijugador no hace nada (los objetos del tutorial son compartidos): ni siquiera se anima el golpe de E.
    /// </summary>
    public class TutorialRestartLever : MonoBehaviour, IPressable, ILeverTarget
    {
        public string GetPressPrompt() => NetSession.InRoom ? TutorialRestart.BlockedReason : "Volver al tutorial (inicio de la torre)";

        /// <summary>E en PC (en VR el grip la agarra para bajarla: el Press de VR no hace nada).</summary>
        public void Press()
        {
            if (PlatformDetector.IsVR || NetSession.InRoom) return;
            if (TryGetComponent(out PullLever lever)) lever.Kick();
            Restart();
        }

        public bool LeverRestsDown => false;

        public void LeverThrown(bool down)
        {
            if (down) Restart();
        }

        /// <summary>Vuelve al inicio del tutorial (tambien lo llama el harness). False en una sala multijugador.</summary>
        public bool Restart() => !NetSession.InRoom && TutorialRestart.Restart();
    }
}
