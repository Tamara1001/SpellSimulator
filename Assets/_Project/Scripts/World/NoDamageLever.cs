using UnityEngine;
using SpellSimulator.Interfaces;
using SpellSimulator.Player;

namespace SpellSimulator.World
{
    /// <summary>
    /// Palanca del laboratorio (paso V, D33): la primera vez desbloquea el interruptor «sin daño» y lo enciende; después lo
    /// prende y apaga. El farolito (<see cref="glow"/>) muestra el estado. En PC anda con E, o con clic y arrastrar. En VR hay que
    /// agarrarla con el grip y moverla hasta el tope (<see cref="PullLever"/>, tanda palancas17): abajo, hacia quien la usa, es «sin
    /// daño»; arriba vuelve el daño. Tocarla o apuntarle ya no la acciona.
    /// </summary>
    public class NoDamageLever : MonoBehaviour, IPressable, ILeverTarget
    {
        [SerializeField, Tooltip("Farolito encendido mientras el jugador no recibe daño.")]
        private GameObject glow;

        [SerializeField, Tooltip("Mango de la palanca: se inclina hacia un lado u otro segun el estado (si no hay PullLever).")]
        private Transform handle;

        private const float HandleAngle = 28f;

        /// <summary>Angulo (grados, eje X local) del mango con «sin daño» (abajo, hacia quien llega) y sin (arriba): lo usa el mapa.</summary>
        public const float OnAngle = HandleAngle, OffAngle = -HandleAngle;

        private PullLever lever;

        public string GetPressPrompt() => NoDamageSetting.On ? "Volver a recibir daño" : "Jugar sin daño (no morís)";

        /// <summary>E en PC (en VR el grip la agarra para moverla: el Press de VR no hace nada).</summary>
        public void Press()
        {
            if (PlatformDetector.IsVR) return;
            Toggle();
        }

        public bool LeverRestsDown => NoDamageSetting.On;

        public void LeverThrown(bool down)
        {
            if (down != NoDamageSetting.On) Toggle();
        }

        private static void Toggle()
        {
            NoDamageSetting.Toggle();
            Hud.Notify("vitality", NoDamageSetting.On ? "Sin daño: los hechizos ya no te lastiman." : "Daño activado: cuidado con el fuego.", 3f);
        }

        private void Awake() => lever = GetComponent<PullLever>();

        private void OnEnable()
        {
            NoDamageSetting.Changed += Show;
            Show();
        }

        private void OnDisable() => NoDamageSetting.Changed -= Show;

        private void Show()
        {
            bool on = NoDamageSetting.On;
            if (glow != null && glow.activeSelf != on) glow.SetActive(on);
            // Con PullLever el mango lo mueve ella (va hacia su reposo segun LeverRestsDown).
            if (handle != null && lever == null) handle.localRotation = Quaternion.Euler(on ? OnAngle : OffAngle, 0f, 0f);
        }
    }
}
