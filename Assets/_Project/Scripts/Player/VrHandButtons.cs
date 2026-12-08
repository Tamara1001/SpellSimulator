using UnityEngine;
using UnityEngine.UIElements;
using SpellSimulator.Interfaces;
using SpellSimulator.UI;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR manos] Botones que reemplazan a los del mando, debajo de la barra de la muñeca (aparecen al mirar la palma izquierda).
    /// Se tocan con la yema del indice derecho o apuntando y pellizcando. «Reiniciar» pide mantener el dedo.
    /// </summary>
    public class VrHandButtons : MonoBehaviour
    {
        private const int Columns = 4, Count = 8;
        private const int PanelWidth = 640, PanelHeight = 220;
        private const float PanelMeters = 0.24f;
        private const float Margin = 14f, CellWidth = 147f, CellHeight = 88f, Pitch = 155f, RowPitch = 100f;
        private const float TouchDepth = 0.02f, Drop = 0.095f, TowardEyes = 0.06f, HoldSeconds = 1.5f;
        private const int ResetCell = 7;

        private static readonly string[] Names = { "Deshacer", "Soltar flotando", "Goma", "Grimorio", "Ayuda", "Altura", "Limpiar dedo", "Reiniciar (mantener)" };

        private PlayerInteractor interactor;
        private PlayerInputReader input;
        private VrHandInput hands;
        private VrFingerInk ink;
        private VrCard card;
        private readonly Label[] cells = new Label[Count];
        private bool shown;
        private int hover = -1, touched = -1;
        private float touchedAt;

        public void Init(PlayerInteractor owner, PlayerInputReader reader, VrHandInput source, VrFingerInk finger)
        {
            interactor = owner;
            input = reader;
            hands = source;
            ink = finger;
        }

        private void OnDestroy() { card?.Destroy(); card = null; }

        private bool Build()
        {
            card = VrCard.Create(FindFirstObjectByType<UIDocument>(), "VrHandButtons", PanelWidth, PanelHeight, PanelMeters);
            if (card == null) return false;
            VisualElement root = card.Card.parent;
            for (int i = 0; i < Count; i++)
            {
                var label = new Label(Names[i]) { pickingMode = PickingMode.Ignore };
                label.AddToClassList("keycap");
                label.style.position = Position.Absolute;
                label.style.left = Margin + Pitch * (i % Columns);
                label.style.top = Margin + RowPitch * (i / Columns);
                label.style.width = CellWidth;
                label.style.height = CellHeight;
                label.style.fontSize = 22f;
                label.style.whiteSpace = WhiteSpace.Normal;
                label.style.unityTextAlign = TextAnchor.MiddleCenter;
                root.Add(label);
                cells[i] = label;
            }
            return true;
        }

        private void LateUpdate()
        {
            if (hands == null) return;
            Camera head = Camera.main;
            Transform wrist = interactor.VrHandTransform(false);
            if (!PlatformDetector.HandsActive || head == null || wrist == null || !hands.Get(false).Tracked) { SetShown(false); return; }
            Vector3 to = wrist.position - head.transform.position;
            float distance = to.magnitude;
            if (distance < 0.05f) { SetShown(false); return; }
            to /= distance;
            bool busy = input.Gate != InputGate.Full || MainMenu.IsActive || BookReaderUI.IsOpen;
            bool want = VrWristMath.Wants(shown, Vector3.Dot(wrist.right, -to), Vector3.Dot(head.transform.forward, to), distance, busy);
            if (want && card == null && !Build()) return;
            SetShown(want);
            if (!shown) return;
            Vector3 position = wrist.position - to * TowardEyes - Vector3.up * Drop;
            card.Transform.position = Vector3.Lerp(card.Transform.position, position, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            card.Transform.rotation = Quaternion.LookRotation(card.Transform.position - head.transform.position, Vector3.up);
            HandlePointer();
        }

        private void SetShown(bool on)
        {
            if (on == shown) return;
            shown = on;
            SetHover(-1);
            touched = -1;
            if (card == null) return;
            if (on)
            {
                Transform wrist = interactor.VrHandTransform(false);
                card.Transform.position = wrist.position - Vector3.up * Drop;
            }
            card.Visible = on;
        }

        private void HandlePointer()
        {
            VrHandInput.Hand hand = hands.Get(true);
            if (!hand.Tracked) { SetHover(-1); touched = -1; return; }
            Transform quad = card.Transform;
            Vector3 local = quad.InverseTransformPoint(hand.IndexTip);
            bool touching = Inside(local) && Mathf.Abs(local.z) <= TouchDepth;
            int cell = -1;
            if (touching) cell = CellAt(local);
            else
            {
                Ray ray = hands.AimRay(true);
                var plane = new Plane(quad.forward, quad.position);
                if (plane.Raycast(ray, out float t) && t < 1.5f)
                {
                    Vector3 p = quad.InverseTransformPoint(ray.GetPoint(t));
                    if (Inside(p)) cell = CellAt(p);
                }
            }
            SetHover(cell);

            if (touching && cell >= 0)
            {
                if (cell != touched)
                {
                    touched = cell;
                    touchedAt = Time.unscaledTime;
                    if (cell != ResetCell) Press(cell);
                }
                else if (cell == ResetCell && touchedAt >= 0f && Time.unscaledTime - touchedAt >= HoldSeconds)
                {
                    touchedAt = -1f;
                    Press(cell);
                }
                return;
            }
            touched = -1;
            if (cell >= 0 && cell != ResetCell && input.VrTriggerDownRight) Press(cell);
        }

        private static bool Inside(Vector3 local) => Mathf.Abs(local.x) <= 0.5f && Mathf.Abs(local.y) <= 0.5f;

        private static int CellAt(Vector3 local)
        {
            float x = (local.x + 0.5f) * PanelWidth - Margin, y = (0.5f - local.y) * PanelHeight - Margin;
            if (x < 0f || y < 0f) return -1;
            int column = (int)(x / Pitch), row = (int)(y / RowPitch);
            if (column >= Columns || row > 1 || x - column * Pitch > CellWidth || y - row * RowPitch > CellHeight) return -1;
            return row * Columns + column;
        }

        private void SetHover(int cell)
        {
            if (cell == hover) return;
            if (hover >= 0) cells[hover].style.scale = StyleKeyword.Null;
            hover = cell;
            if (cell >= 0) cells[cell].style.scale = new Scale(new Vector3(1.1f, 1.1f, 1f));
        }

        private void Press(int cell)
        {
            // Aviso junto a la mano (ActionFeedback de hud-ui). Deshacer con herramienta y la goma los avisa quien los ejecuta
            // (PlayerInteractor / PhysicalTool), para no avisar dos veces.
            switch (cell)
            {
                case 0:
                    if (interactor.MainItem != null) input.RequestHandCommand(VrHandCommand.Undo);
                    else { ink.Undo(); ActionFeedback.Done(PlayerAction.Undo); }
                    break;
                case 1:
                    // Respaldo del gesto «soltar un ave»: deja flotando lo que tenga cualquiera de las dos manos.
                    if (interactor.ReleaseFloating(false) || interactor.ReleaseFloating(true)) ActionFeedback.Done(PlayerAction.Throw, Names[cell]);
                    else ActionFeedback.Denied(PlayerAction.Throw, "No tenés nada en la mano");
                    break;
                case 2: input.RequestHandCommand(VrHandCommand.Width); break;
                case 3: input.RequestHandCommand(VrHandCommand.Grimoire); ActionFeedback.Done(PlayerAction.Grimoire); break;
                case 4: input.RequestHandCommand(VrHandCommand.Help); ActionFeedback.Done(PlayerAction.Controls, Names[cell]); break;
                case 5: input.RequestHandCommand(VrHandCommand.Recalibrate); ActionFeedback.Done(PlayerAction.Recalibrate, "Altura recalibrada"); break;
                case 6: ink.Clean(); ActionFeedback.Done(PlayerAction.Reload, "Dedo limpio (tinta común)"); break;
                case ResetCell: input.RequestHandCommand(VrHandCommand.Reset); ActionFeedback.Done(PlayerAction.ResetWorld); break;
            }
        }
    }
}
