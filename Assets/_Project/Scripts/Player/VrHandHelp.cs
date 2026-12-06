using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using SpellSimulator.Interfaces;
using SpellSimulator.UI;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Ayuda en la mano: al girar la palma hacia la cara (como mirar el reloj) y sostenerlo un instante aparece una tarjeta
    /// chica de pergamino con lo que se puede hacer ahora. No aparece dibujando, caminando, moviendo la mano ni con menus abiertos,
    /// y una vez mostrada queda quieta en el mundo (no tiembla con la mano). Reglas puras en <see cref="VrHandHelpText"/>.
    /// La mano izquierda no la muestra: ahí aparece la barra de la muñeca con su leyenda (<see cref="VrWristHotbar"/>).
    /// </summary>
    public class VrHandHelp : MonoBehaviour
    {
        private const int PixelWidth = 480, PixelHeight = 320;
        private const float CardWidth = 0.22f;
        private const float Lift = 0.05f;
        private const float MaxHandSpeed = 0.45f;

        private PlayerInteractor interactor;
        private PlayerInputReader input;
        private VrCard card;
        private readonly List<HudText.Hint> rows = new List<HudText.Hint>(8);
        private readonly Vector3[] lastPos = new Vector3[2];
        private readonly float[] speed = new float[2];
        private float heldFor;
        private bool candidateRight, shownRight;

        public void Init(PlayerInteractor owner, PlayerInputReader reader)
        {
            interactor = owner;
            input = reader;
        }

        private void OnDestroy() { card?.Destroy(); card = null; }

        private bool Shown => card != null && card.Visible;

        private void LateUpdate()
        {
            if (interactor == null || input == null || !PlatformDetector.IsVR) return;
            // Con manos, la palma derecha hacia la cara es el gesto del sistema del Quest: sin tarjeta.
            if (PlatformDetector.HandsActive) { Hide(); return; }
            Camera head = Camera.main;
            if (head == null) return;
            float dt = Time.unscaledDeltaTime;
            bool busy = MainMenu.IsActive || BookReaderUI.IsOpen || input.VrTrigger(false) > 0.1f || input.VrTrigger(true) > 0.1f
                        || input.MoveValue.sqrMagnitude > 0.04f;

            int best = -1;
            float bestGaze = -1f;
            for (int i = 0; i < 2; i++)
            {
                bool right = i == 1;
                // La muñeca izquierda tiene la barra de objetos con su leyenda (VrWristHotbar): ahí no va esta tarjeta.
                if (VrWristHotbar.OwnsHand(right)) continue;
                Transform hand = interactor.VrHandTransform(right);
                if (hand == null) continue;
                Vector3 position = hand.position;
                if (dt > 0f) speed[i] = Mathf.Lerp(speed[i], (position - lastPos[i]).magnitude / dt, 0.3f);
                lastPos[i] = position;

                Vector3 to = position - head.transform.position;
                float distance = to.magnitude;
                if (distance < 0.05f) continue;
                to /= distance;
                bool shownHere = Shown && shownRight == right;
                // La palma mira hacia el cuerpo: +X en el control izquierdo, -X en el derecho.
                Vector3 palm = right ? -hand.right : hand.right;
                float gaze = Vector3.Dot(head.transform.forward, to);
                bool handBusy = busy || (!shownHere && speed[i] > MaxHandSpeed);
                if (VrHandHelpText.Wants(shownHere, Vector3.Dot(palm, -to), gaze, distance, handBusy) && gaze > bestGaze)
                {
                    best = i;
                    bestGaze = gaze;
                }
            }

            if (best < 0) { Hide(); return; }
            bool bestRight = best == 1;
            if (Shown && shownRight == bestRight) return; // ya visible: queda quieta
            if (bestRight != candidateRight) { candidateRight = bestRight; heldFor = 0f; }
            if (Shown) card.Visible = false;
            heldFor += dt;
            if (heldFor >= VrHandHelpText.Dwell) Show(bestRight, head.transform);
        }

        private void Hide()
        {
            heldFor = 0f;
            if (Shown) card.Visible = false;
        }

        private void Show(bool right, Transform head)
        {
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
            VrHandHelpText.Compose(hints, mainHere, usesInk, holdHere, holdHere && interactor.HoldsPageable, rows);
            heldFor = 0f;
            if (rows.Count == 0) return;
            if (card == null) card = VrCard.Create(FindFirstObjectByType<UIDocument>(), "VrHandHelp", PixelWidth, PixelHeight, CardWidth);
            if (card == null) return;
            card.Card.Clear();
            for (int i = 0; i < rows.Count; i++) card.AddHint(rows[i]);
            Vector3 position = interactor.VrHandTransform(right).position + Vector3.up * (Lift + card.Height * 0.5f);
            card.Transform.SetPositionAndRotation(position, Quaternion.LookRotation(position - head.position, Vector3.up));
            card.Visible = true;
            shownRight = right;
        }
    }
}
