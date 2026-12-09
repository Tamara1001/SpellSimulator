using UnityEngine;
using UnityEngine.UIElements;
using SpellSimulator.Interfaces;
using SpellSimulator.Learning;
using SpellSimulator.UI;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Menú de acciones en la muñeca derecha (munecas21, aprobado por Tamara): el compañero de la barra de objetos de la izquierda
    /// (<see cref="VrWristHotbar"/>). Abre con el mismo gesto, mirar el reloj (<see cref="VrWristGesture"/>; un menú por vez), y usa los
    /// mismos keycaps de la HUD en una <see cref="VrCard"/>, sin leyenda.
    /// Botones: Deshacer, Dejar flotando, Recargar, Fijar grimorio, Ayuda, Menú y Cinturón aquí; con manos además Limpiar dedo, Altura
    /// y Reiniciar (mantener). Reemplaza a los botones de manos que iban debajo de la barra izquierda (VrHandButtons).
    /// Se elige tocando con la punta del mando izquierdo o la yema del índice izquierdo, o apuntando con su rayo + Gatillo (pellizco).
    /// Los botones piden lo mismo que los botones del mando (<see cref="PlayerInputReader.RequestHandCommand"/>): no dependen de qué
    /// tecla haga qué.
    /// </summary>
    public class VrWristActions : MonoBehaviour
    {
        private enum Action { Undo, Float, Reload, PinBook, Help, Menu, Belt, CleanFinger, Height, Reset }

        private static readonly Action[] ControllerActions = { Action.Undo, Action.Float, Action.Reload, Action.PinBook, Action.Help, Action.Menu, Action.Belt };
        private static readonly Action[] HandActions = { Action.Undo, Action.Float, Action.Reload, Action.PinBook, Action.Help, Action.Menu, Action.Belt,
                                                         Action.CleanFinger, Action.Height, Action.Reset };

        /// <summary>
        /// «Cinturón aquí»: lo pone vr-cinturon (cinturon21) con <c>VrWristActions.BeltCalibration = VrInventoryBelt.BeginCalibration;</c>.
        /// Sin eso el botón no aparece.
        /// </summary>
        public static System.Action BeltCalibration;

        private const int Columns = 4, PanelWidth = 640;
        private const float PanelMeters = 0.24f;
        private const float Margin = 14f, CellWidth = 147f, CellHeight = 88f, Pitch = 155f, RowPitch = 100f;
        private const float TouchDepth = 0.03f, HoldSeconds = 1.5f, FingerReach = 0.07f, PointRange = 1.5f;
        // Mismo anclaje que la barra izquierda (KI-174): la muñeca real queda detrás del centro del mando y el panel flota sobre la mano.
        private const float WristBack = 0.07f, HandClearance = 0.05f, FaceOffset = 0.04f, FollowSharpness = 18f;

        private PlayerInteractor interactor;
        private PlayerInputReader input;
        private VrHandHelp help;
        private VrCard card;
        private Label[] cells;
        private Action[] actions;
        private int count;
        private bool builtForHands;
        private readonly VrWristGesture gesture = new VrWristGesture(true);
        private bool shown;
        private Vector3 position;
        private int hover = -1, touched = -1;
        private float touchedAt;
        // ui25-vr C8: «Reiniciar (mantener)» también con el rayo: apuntarlo y mantener el Gatillo de arriba (o el pellizco) 1,5 s.
        private float rayResetAt = -1f;

        public void Init(PlayerInteractor owner, PlayerInputReader reader)
        {
            interactor = owner;
            input = reader;
        }

        private void OnDestroy()
        {
            gesture.Close();
            card?.Destroy();
            card = null;
        }

        private bool Build()
        {
            builtForHands = PlatformDetector.HandsActive;
            Action[] all = builtForHands ? HandActions : ControllerActions;
            int n = 0;
            for (int i = 0; i < all.Length; i++) if (all[i] != Action.Belt || BeltCalibration != null) n++;
            actions = new Action[n];
            n = 0;
            for (int i = 0; i < all.Length; i++) if (all[i] != Action.Belt || BeltCalibration != null) actions[n++] = all[i];
            count = n;
            int rows = (count + Columns - 1) / Columns;
            int height = Mathf.RoundToInt(Margin * 2f + RowPitch * rows - (RowPitch - CellHeight));
            card = VrCard.Create(FindFirstObjectByType<UIDocument>(), "VrWristActions", PanelWidth, height, PanelMeters);
            if (card == null) return false;
            VisualElement root = card.Card.parent;
            cells = new Label[count];
            for (int i = 0; i < count; i++)
            {
                var label = new Label(Name(actions[i])) { pickingMode = PickingMode.Ignore };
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

        private static string Name(Action a)
        {
            switch (a)
            {
                case Action.Undo: return "Deshacer";
                case Action.Float: return "Dejar flotando";
                case Action.Reload: return "Recargar";
                case Action.PinBook: return "Fijar grimorio";
                case Action.Help: return "Ayuda";
                case Action.Menu: return "Menú";
                case Action.Belt: return "Cinturón aquí";
                case Action.CleanFinger: return "Limpiar dedo";
                case Action.Height: return "Altura";
                default: return "Reiniciar (mantener)";
            }
        }

        private void LateUpdate()
        {
            if (!PlatformDetector.IsVR || interactor == null || input == null) return;
            Camera cam = Camera.main;
            Transform wrist = interactor.VrHandTransform(true);
            if (cam == null || wrist == null) { SetShown(false); return; }
            // Los botones dependen de la fuente de entrada (con manos hay más) y de si vr-cinturon expuso la calibración.
            bool wantsBelt = BeltCalibration != null;
            if (card != null && (builtForHands != PlatformDetector.HandsActive || wantsBelt != HasBelt())) { SetShown(false); card.Destroy(); card = null; }
            Transform head = cam.transform;
            bool busy = input.Gate != InputGate.Full || MainMenu.IsActive || BookReaderUI.IsOpen;
            bool blockOpen = input.VrTrigger(true) > 0.1f || input.VrGripHeld(true);
            bool want = gesture.Step(wrist, head, busy, blockOpen, Time.unscaledDeltaTime);
            if (want && card == null && !Build()) { gesture.Close(); return; }
            if (want != shown) SetShown(want);
            if (!shown) return;
            Vector3 target = Anchor(wrist, head);
            position = Vector3.Lerp(position, target, 1f - Mathf.Exp(-FollowSharpness * Time.unscaledDeltaTime));
            Vector3 away = position - head.position;
            if (away.sqrMagnitude > 1e-4f) card.Transform.SetPositionAndRotation(position, Quaternion.LookRotation(away, Vector3.up));
            HandlePointer();
        }

        private bool HasBelt()
        {
            for (int i = 0; i < count; i++) if (actions[i] == Action.Belt) return true;
            return false;
        }

        private void SetShown(bool on)
        {
            if (on == shown) return;
            shown = on;
            SetHover(-1);
            touched = -1;
            if (!on) gesture.Close();
            if (card == null) return;
            if (on)
            {
                Transform wrist = interactor.VrHandTransform(true);
                Camera cam = Camera.main;
                if (wrist != null && cam != null) position = Anchor(wrist, cam.transform);
                RefreshLabels();
            }
            card.Visible = on;
        }

        /// <summary>Textos que dependen del estado (solo al abrir): el grimorio fijo se suelta con el mismo botón.</summary>
        private void RefreshLabels()
        {
            Grimoire book = Grimoire.Instance;
            for (int i = 0; i < count; i++)
                if (actions[i] == Action.PinBook) cells[i].text = book != null && book.IsFocused ? "Soltar grimorio" : "Fijar grimorio";
        }

        /// <summary>Centro del panel: sobre la muñeca derecha, por encima de la mano y hacia los ojos (como la barra izquierda).</summary>
        private Vector3 Anchor(Transform wrist, Transform head)
        {
            Vector3 joint = wrist.position - wrist.forward * WristBack;
            Vector3 toEye = (head.position - joint).normalized;
            Vector3 up = Vector3.ProjectOnPlane(head.up, toEye).normalized;
            float lift = (card != null ? card.Height : PanelMeters * 0.5f) * 0.5f + HandClearance;
            return joint + toEye * FaceOffset + up * lift;
        }

        /// <summary>La punta del mando izquierdo (o la yema del índice izquierdo) dentro del panel = toque; si no, su rayo + Gatillo.</summary>
        private void HandlePointer()
        {
            if (interactor.VrHandTransform(false) == null) { SetHover(-1); return; }
            Ray ray = interactor.VrPointerRay(false);
            Transform quad = card.Transform;
            Vector3 tip = quad.InverseTransformPoint(PlatformDetector.HandsActive ? interactor.VrIndexTip(false) : ray.origin + ray.direction * FingerReach);
            bool touching = Inside(tip) && Mathf.Abs(tip.z) <= TouchDepth;
            int cell = touching ? CellAt(tip) : -1;
            if (!touching)
            {
                var plane = new Plane(quad.forward, quad.position);
                if (plane.Raycast(ray, out float t) && t <= PointRange)
                {
                    Vector3 p = quad.InverseTransformPoint(ray.GetPoint(t));
                    if (Inside(p)) cell = CellAt(p);
                }
            }
            SetHover(cell);
            bool reset = cell >= 0 && actions[cell] == Action.Reset;
            if (touching && cell >= 0)
            {
                if (cell != touched)
                {
                    touched = cell;
                    touchedAt = Time.unscaledTime;
                    if (!reset) Press(actions[cell]);
                }
                else if (reset && touchedAt >= 0f && Time.unscaledTime - touchedAt >= HoldSeconds)
                {
                    touchedAt = -1f;
                    Press(Action.Reset);
                }
                return;
            }
            touched = -1;
            if (cell >= 0 && !reset && input.VrTriggerDownLeft) { rayResetAt = -1f; Press(actions[cell]); return; }
            bool holding = input.VrTrigger(false) > 0.5f;
            if (!reset || !holding) { rayResetAt = -1f; return; }
            if (input.VrTriggerDownLeft) rayResetAt = Time.unscaledTime;
            else if (rayResetAt >= 0f && Time.unscaledTime - rayResetAt >= HoldSeconds)
            {
                rayResetAt = -1f;
                Press(Action.Reset);
            }
        }

        private static bool Inside(Vector3 local) => Mathf.Abs(local.x) <= 0.5f && Mathf.Abs(local.y) <= 0.5f;

        private int CellAt(Vector3 local)
        {
            float x = (local.x + 0.5f) * PanelWidth - Margin;
            float panelHeight = card.Height / PanelMeters * PanelWidth;
            float y = (0.5f - local.y) * panelHeight - Margin;
            if (x < 0f || y < 0f) return -1;
            int column = (int)(x / Pitch), row = (int)(y / RowPitch);
            if (column >= Columns || x - column * Pitch > CellWidth || y - row * RowPitch > CellHeight) return -1;
            int index = row * Columns + column;
            return index < count ? index : -1;
        }

        private void SetHover(int cell)
        {
            if (cell == hover) return;
            if (hover >= 0 && cells != null && hover < cells.Length) cells[hover].style.scale = StyleKeyword.Null;
            hover = cell;
            if (cell < 0) return;
            cells[cell].style.scale = new Scale(new Vector3(1.1f, 1.1f, 1f));
            Haptics.Pulse(HandType.Left, 0.12f, 0.02f);
        }

        private void Press(Action a)
        {
            Haptics.Pulse(HandType.Left, 0.45f, 0.05f);
            VrFingerInk ink = input.Hands != null ? input.Hands.FingerInk : null;
            // Aviso junto a la mano (ActionFeedback): deshacer con herramienta y recargar los avisa quien los ejecuta.
            switch (a)
            {
                case Action.Undo:
                    if (interactor.MainItem == null && PlatformDetector.HandsActive && ink != null) { ink.Undo(); ActionFeedback.Done(PlayerAction.Undo); }
                    else input.RequestHandCommand(VrHandCommand.Undo);
                    break;
                case Action.Float:
                    if (interactor.ReleaseFloating(false) || interactor.ReleaseFloating(true)) ActionFeedback.Done(PlayerAction.Throw, "Dejar flotando");
                    else ActionFeedback.Denied(PlayerAction.Throw, "No tenés nada en la mano");
                    break;
                case Action.Reload: input.RequestHandCommand(VrHandCommand.Reload); break;
                case Action.PinBook:
                    // Paridad con la B de PC (no había forma en VR): fija el grimorio delante de los ojos, o lo suelta.
                    Grimoire book = Grimoire.Instance;
                    if (book == null) { ActionFeedback.Denied(PlayerAction.Grimoire, "No hay grimorio"); break; }
                    book.ToggleFocus();
                    ActionFeedback.Done(PlayerAction.Grimoire, book.IsFocused ? "Grimorio fijo" : "Grimorio suelto");
                    RefreshLabels();
                    break;
                case Action.Help:
                    // Primer toque: lo que se puede hacer ahora con la mano derecha. Con esa tarjeta a la vista: el cartel de todos los controles.
                    if (help == null) help = FindFirstObjectByType<VrHandHelp>();
                    if (help != null && !help.Shown && help.ShowFor(true)) break;
                    if (help != null) help.Hide();
                    input.RequestHandCommand(VrHandCommand.Help);
                    ActionFeedback.Done(PlayerAction.Controls, "Ayuda");
                    break;
                case Action.Menu:
                    input.RequestHandCommand(VrHandCommand.Menu);
                    gesture.CloseUntilLowered();
                    SetShown(false);
                    break;
                case Action.Belt:
                    BeltCalibration?.Invoke();
                    gesture.CloseUntilLowered();
                    SetShown(false);
                    break;
                case Action.CleanFinger:
                    if (ink != null) { ink.Clean(); ActionFeedback.Done(PlayerAction.Reload, "Dedo limpio (tinta común)"); }
                    break;
                case Action.Height:
                    input.RequestHandCommand(VrHandCommand.Recalibrate);
                    ActionFeedback.Done(PlayerAction.Recalibrate, "Altura recalibrada");
                    break;
                case Action.Reset:
                    input.RequestHandCommand(VrHandCommand.Reset);
                    ActionFeedback.Done(PlayerAction.ResetWorld);
                    break;
            }
        }
    }
}
