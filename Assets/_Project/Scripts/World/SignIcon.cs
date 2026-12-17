using TMPro;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.World
{
    /// <summary>
    /// iconos23: ícono de un cartel del mundo que cambia según con qué se juega (teclado, mandos o manos). Lo arma el constructor del mapa
    /// (Editor/Map/SignIcons) con los íconos de <see cref="SignIconMath"/>; la flecha grande (stick arriba o abajo) se ve solo con mandos.
    /// Las etiquetas se arman una vez; se repinta solo al cambiar el dispositivo (<see cref="PlatformDetector.DeviceChanged"/>).
    /// </summary>
    [DisallowMultipleComponent]
    public class SignIcon : MonoBehaviour
    {
        [SerializeField] private TMP_Text icon;
        [SerializeField] private GameObject arrow;
        [SerializeField] private string pc, controllers, hands;

        private string pcTag, controllersTag, handsTag;
        private int shown = -1;

        /// <summary>Lo llama el constructor del mapa al armar el cartel.</summary>
        public void Setup(TMP_Text label, GameObject arrowGo, SignIconSet set)
        {
            icon = label;
            arrow = arrowGo;
            pc = set.Pc; controllers = set.Controllers; hands = set.Hands;
            if (icon != null) icon.text = SignIconMath.Tag(pc);
            if (arrow != null) arrow.SetActive(false);
        }

        private void Awake()
        {
            pcTag = SignIconMath.Tag(pc);
            controllersTag = SignIconMath.Tag(controllers);
            handsTag = SignIconMath.Tag(hands);
        }

        // auditoria-quickwins (#5): sin Update; se repinta al prender y cuando cambia el dispositivo (antes, 69 carteles preguntando cada cuadro).
        private void OnEnable()
        {
            shown = -1;
            PlatformDetector.DeviceChanged += Refresh;
            Refresh();
        }

        private void OnDisable() => PlatformDetector.DeviceChanged -= Refresh;

        private void Refresh()
        {
            HintDevice device = ControlHintProgress.CurrentDevice;
            if ((int)device == shown) return;
            shown = (int)device;
            if (icon != null) icon.text = device == HintDevice.Hands ? handsTag : device == HintDevice.Controllers ? controllersTag : pcTag;
            if (arrow != null) arrow.SetActive(device == HintDevice.Controllers);
        }
    }
}
