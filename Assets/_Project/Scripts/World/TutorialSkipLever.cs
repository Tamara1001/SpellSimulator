using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Interfaces;
using SpellSimulator.Player;

namespace SpellSimulator.World
{
    /// <summary>
    /// Palanca de la terraza: saltea el tutorial y lleva al nexo. Sirve tambien en VR, que no tiene menu. En VR hay que agarrarla y
    /// bajarla hasta el tope (<see cref="PullLever"/>, tanda palancas17): tocarla o apuntarle con el grip ya no la acciona. En PC
    /// sigue andando con E, y tambien con clic y arrastrar hacia abajo.
    /// </summary>
    public class TutorialSkipLever : MonoBehaviour, IPressable, ILeverTarget
    {
        public string GetPressPrompt() => "Saltear el tutorial (ir al nexo)";

        /// <summary>E en PC (en VR el grip la agarra para bajarla: el Press de VR no hace nada).</summary>
        public void Press()
        {
            if (PlatformDetector.IsVR) return;
            if (TryGetComponent(out PullLever lever)) lever.Kick();
            Skip();
        }

        public bool LeverRestsDown => false;

        public void LeverThrown(bool down)
        {
            if (down) Skip();
        }

        /// <summary>Saltea el tutorial (tambien lo llama el harness).</summary>
        public void Skip()
        {
            IPlayerContext local = PlayerRegistry.Local;
            PlayerSpawn spawn = local != null && local.Root != null ? local.Root.GetComponent<PlayerSpawn>() : null;
            if (spawn == null) spawn = FindFirstObjectByType<PlayerSpawn>();
            if (spawn != null) spawn.Begin(true);
        }
    }
}
