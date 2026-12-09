using TMPro;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.World
{
    /// <summary>
    /// textos24: texto de un cartel del mundo que cambia según con qué se juega (teclado, mandos o manos), como el ícono de
    /// <see cref="SignIcon"/>. Lo arma el constructor del mapa; los textos pasan por <c>ControlScheme.ToRich</c> (controles en rojo) una
    /// sola vez, al despertar. Cada cuadro solo compara el dispositivo con el último (sin allocations).
    /// </summary>
    [DisallowMultipleComponent]
    public class DeviceText : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField, TextArea] private string pc, controllers, hands;

        private string pcRich, controllersRich, handsRich;
        private int shown = -1;

        /// <summary>Lo llama el constructor del mapa. Sin texto de mandos o de manos, se usa el anterior (ver <see cref="DeviceTextMath"/>).</summary>
        public void Setup(TMP_Text target, string pcText, string controllersText = null, string handsText = null)
        {
            label = target;
            pc = pcText; controllers = controllersText; hands = handsText;
            if (label != null) label.text = SpellSimulator.UI.ControlScheme.ToRich(pc);
        }

        private void Awake()
        {
            pcRich = SpellSimulator.UI.ControlScheme.ToRich(DeviceTextMath.For(HintDevice.Pc, pc, controllers, hands));
            controllersRich = SpellSimulator.UI.ControlScheme.ToRich(DeviceTextMath.For(HintDevice.Controllers, pc, controllers, hands));
            handsRich = SpellSimulator.UI.ControlScheme.ToRich(DeviceTextMath.For(HintDevice.Hands, pc, controllers, hands));
        }

        private void OnEnable() => shown = -1;

        private void Update()
        {
            HintDevice device = ControlHintProgress.CurrentDevice;
            if ((int)device == shown || label == null) return;
            shown = (int)device;
            label.text = device == HintDevice.Hands ? handsRich : device == HintDevice.Controllers ? controllersRich : pcRich;
        }
    }
}
