using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using SpellSimulator.Interfaces;
using SpellSimulator.UI;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Ayuda de la mano: tarjeta chica de pergamino con lo que se puede hacer ahora con esa mano (lo que lleva, si sostiene algo).
    /// Desde munecas21 no tiene gesto propio: la abre el botón «Ayuda» del menú de la muñeca derecha (<see cref="VrWristActions"/>), así
    /// cada mano tiene un solo gesto (mirar el reloj). Queda quieta en el mundo junto a la mano y se va sola a los
    /// <see cref="ShowSeconds"/> segundos, al abrir un menú o un libro, o al alejar la mano. Reglas puras en <see cref="VrHandHelpText"/>.
    /// </summary>
    public class VrHandHelp : MonoBehaviour
    {
        private const int PixelWidth = 480, PixelHeight = 320;
        private const float CardWidth = 0.22f;
        private const float Lift = 0.05f;
        /// <summary>Segundos a la vista antes de irse sola.</summary>
        public const float ShowSeconds = 12f;
        /// <summary>Si la mano se aleja más que esto (m) de donde se abrió, la tarjeta se va.</summary>
        private const float LeaveDistance = 0.6f;

        private PlayerInteractor interactor;
        private PlayerInputReader input;
        private VrCard card;
        private readonly List<HudText.Hint> rows = new List<HudText.Hint>(8);
        private bool shownRight;
        private float shownAt;
        private Vector3 shownFrom;

        public void Init(PlayerInteractor owner, PlayerInputReader reader)
        {
            interactor = owner;
            input = reader;
        }

        private void OnDestroy() { card?.Destroy(); card = null; }

        /// <summary>True si la tarjeta está a la vista.</summary>
        public bool Shown => card != null && card.Visible;

        private void LateUpdate()
        {
            if (!Shown) return;
            if (interactor == null || input == null || !PlatformDetector.IsVR || MainMenu.IsActive || BookReaderUI.IsOpen
                || Time.unscaledTime - shownAt > ShowSeconds) { Hide(); return; }
            Transform hand = interactor.VrHandTransform(shownRight);
            if (hand == null || (hand.position - shownFrom).sqrMagnitude > LeaveDistance * LeaveDistance) Hide();
        }

        public void Hide()
        {
            if (Shown) card.Visible = false;
        }

        /// <summary>
        /// Muestra la ayuda de la mano <paramref name="right"/> junto a ella, de frente a los ojos. Devuelve false si no hay nada para
        /// mostrar (ni interfaz).
        /// </summary>
        public bool ShowFor(bool right)
        {
            Camera head = Camera.main;
            Transform hand = interactor != null ? interactor.VrHandTransform(right) : null;
            if (head == null || hand == null) return false;
            GameObject main = interactor.MainItem;
            bool mainHere = main != null && interactor.VrMainIsRight == right;
            bool holdHere = interactor.SecondaryItem != null && interactor.VrSecondaryIsRight == right;
            string hints = null;
            bool usesInk = false;
            if (mainHere)
            {
                IHudInfo info = main.GetComponent<IHudInfo>();
                if (info != null) { hints = info.HudHints; usesInk = info.HudGauge >= 0f; }
            }
            VrHandHelpText.Compose(hints, mainHere, usesInk, holdHere, holdHere && interactor.HoldsPageable, rows, PlatformDetector.HandsActive);
            if (rows.Count == 0) return false;
            if (card == null) card = VrCard.Create(FindFirstObjectByType<UIDocument>(), "VrHandHelp", PixelWidth, PixelHeight, CardWidth);
            if (card == null) return false;
            card.Card.Clear();
            for (int i = 0; i < rows.Count; i++) card.AddHint(rows[i]);
            Vector3 position = hand.position + Vector3.up * (Lift + card.Height * 0.5f);
            card.Transform.SetPositionAndRotation(position, Quaternion.LookRotation(position - head.transform.position, Vector3.up));
            card.Visible = true;
            shownRight = right;
            shownAt = Time.unscaledTime;
            shownFrom = hand.position;
            return true;
        }
    }
}
