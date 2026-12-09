using UnityEngine;
using UnityEngine.UIElements;
using SpellSimulator.Core;
using SpellSimulator.Interfaces;
using SpellSimulator.Learning;
using SpellSimulator.UI;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Barra de objetos en la muñeca izquierda, con el MISMO estilo que la barra de la HUD de PC (clases «slot», «slot-tray» y
    /// keycaps de SpellUI.uss, dibujadas en una <see cref="VrCard"/>). Aparece al girar la muñeca hacia la cara (como mirar el reloj)
    /// y sigue a la muñeca de frente a los ojos. Celdas: los 3 slots de la barra, una por clase de tinta con cartuchos y el grimorio.
    /// Se elige tocando la celda con la punta del control derecho, o apuntándola con su rayo y apretando el Gatillo. Slot: lo pone
    /// en la mano principal (tocar el que está en la mano lo guarda); tinta: la deja activa y recarga la pluma con un cartucho (R de
    /// PC); grimorio: lo abre o lo cierra. Debajo, una leyenda corta de los controles del inventario en VR.
    /// Comparte el inventario con el cinturón (<see cref="VrInventoryBelt"/>). Reglas puras en <see cref="VrWristMath"/>. El arbol
    /// de la interfaz solo se rehace por eventos (inventario, cartuchos, grimorio), nunca por cuadro.
    /// </summary>
    public class VrWristHotbar : MonoBehaviour
    {
        private const int Cells = VrWristMath.MaxCells;
        private const int InkKinds = 3;
        /// <summary>La punta del control (donde «toca») queda a esta distancia de su centro, sobre el rayo (m).</summary>
        private const float FingerReach = 0.07f;
        /// <summary>Hasta esta distancia (m) se puede apuntar al panel con el rayo.</summary>
        private const float PointRange = 1.5f;
        /// <summary>El panel se corre desde la muñeca hacia los ojos (m).</summary>
        private const float FaceOffset = 0.04f;
        /// <summary>
        /// KI-174: la muñeca real queda detras del centro del control (m, sobre su -Z), y el panel flota por encima de la mano con
        /// este espacio libre (m) entre su borde de abajo y la muñeca. Antes iba centrado 6 cm delante del control: la mano lo tapaba
        /// o lo atravesaba.
        /// </summary>
        private const float WristBack = 0.07f, HandClearance = 0.05f;
        private const float FollowSharpness = 18f;
        private static readonly string[] SlotKeys = { "1", "2", "3" };

        private enum CellKind { Hotbar, Ink, Book }

        private struct Cell
        {
            public CellKind Kind;
            public int Index;
        }

        private sealed class CellView
        {
            public VisualElement Root, Frame, Icon;
            public Label Key, Name;
        }

        /// <summary>La barra de la muñeca activa (para que la ayuda de la mano no se muestre en la misma mano).</summary>
        private static VrWristHotbar current;

        private PlayerInteractor interactor;
        private PlayerInputReader input;
        private InkSupply inkSupply;
        private VrCard card;
        private VisualElement tray;
        private readonly CellView[] views = new CellView[Cells];
        private readonly Cell[] cells = new Cell[Cells];
        private int cellCount;
        private bool dirty = true;
        private bool shown;
        private bool builtForHands;
        // Gesto de mirar el reloj (munecas21): el mismo que la muñeca derecha (VrWristActions); un menú abierto a la vez.
        private readonly VrWristGesture gesture = new VrWristGesture(false);
        /// <summary>Tema de la leyenda de primeras veces (HintMemory): sale hasta 5 aperturas o 3 elecciones.</summary>
        private const string LegendTopic = "muneca.inventario";
        private const int LegendShows = 5, LegendDones = 3;
        private Vector3 position;
        private int hoverCell = -1, touchedCell = -1;

        /// <summary>[VR] True si esa mano tiene la barra de la muñeca (la izquierda): ahí no se muestra la ayuda de la mano.</summary>
        public static bool OwnsHand(bool right) => !right && current != null && current.isActiveAndEnabled;

        /// <summary>
        /// [VR] Cuadro de la barra si está a la vista, o null. Los botones de la muñeca en modo manos (<see cref="VrHandButtons"/>) se
        /// apilan debajo, en su mismo plano, para no pisarla.
        /// </summary>
        public static VrCard ShownPanel => current != null && current.isActiveAndEnabled && current.shown ? current.card : null;

        public void Init(PlayerInteractor owner, PlayerInputReader reader, InkSupply supply)
        {
            interactor = owner;
            input = reader;
            inkSupply = supply;
            current = this;
            // La chuleta de la mano izquierda (VrWorldHud, hud-ui2) se esconde mientras se ve la barra.
            // munecas21: las dos muñecas tienen menú; la chuleta de esa mano se esconde mientras está abierto.
            VrWorldHud.WristOpen = VrWristGesture.IsOpen;
            interactor.InventoryChanged += MarkDirty;
            if (inkSupply != null) inkSupply.Cartridges.Changed += MarkDirty;
            Grimoire.Opened += MarkDirty;
            Grimoire.Closed += MarkDirty;
        }

        private void OnDestroy()
        {
            gesture.Close();
            if (current == this) current = null;
            if (interactor != null) interactor.InventoryChanged -= MarkDirty;
            if (inkSupply != null) inkSupply.Cartridges.Changed -= MarkDirty;
            Grimoire.Opened -= MarkDirty;
            Grimoire.Closed -= MarkDirty;
            card?.Destroy();
            card = null;
        }

        private void MarkDirty() => dirty = true;

        /// <summary>
        /// [Harness] Arma la tarjeta con el inventario actual y la deja a <paramref name="distance"/> m delante de
        /// <paramref name="eye"/>, de frente, para sacarle una captura en PC (sin visor). Devuelve false si no hay interfaz.
        /// </summary>
        public bool HarnessPreview(Transform eye, float distance)
        {
            if (eye == null || (card == null && !Build())) return false;
            shown = true;
            card.Visible = true;
            Refresh();
            position = eye.position + eye.forward * distance;
            card.Transform.SetPositionAndRotation(position, Quaternion.LookRotation(eye.forward, eye.up));
            return true;
        }

        // ---------------------------------------------------------------- armado

        /// <summary>Tarjeta de pergamino con la leyenda abajo; la bandeja y las celdas van encima, en posiciones fijas (px).</summary>
        private bool Build()
        {
            card = VrCard.Create(FindFirstObjectByType<UIDocument>(), "VrWristHotbar", VrWristMath.PanelWidth, VrWristMath.PanelHeight,
                VrWristMath.PanelMeters);
            if (card == null) return false;
            VisualElement root = card.Card.parent;
            tray = new VisualElement { pickingMode = PickingMode.Ignore };
            tray.AddToClassList("slot-tray");
            tray.style.position = Position.Absolute;
            tray.style.left = VrWristMath.CellsLeft - 14f;
            tray.style.top = VrWristMath.CellsTop - 18f;
            tray.style.height = VrWristMath.CellHeight + 30f;
            root.Add(tray);
            for (int i = 0; i < Cells; i++)
            {
                views[i] = MakeCell(root, VrWristMath.CellX(i));
                views[i].Root.style.display = DisplayStyle.None;
            }

            // Leyenda corta (mismos textos que el cartel de controles y GAME_DESIGN).
            builtForHands = PlatformDetector.HandsActive;
            // Una sola línea y solo las primeras veces (munecas21): el cinturón y las tintas tienen su propia ayuda.
            card.AddHint(builtForHands ? new HudText.Hint("Tocar", "elegir con el índice derecho")
                                       : new HudText.Hint("Tocar", "elegir (o apuntar + Gatillo de arriba)"));
            return true;
        }

        private static CellView MakeCell(VisualElement parent, float x)
        {
            var view = new CellView { Root = new VisualElement { pickingMode = PickingMode.Ignore } };
            view.Root.AddToClassList("slot");
            view.Root.style.position = Position.Absolute;
            view.Root.style.left = x;
            view.Root.style.top = VrWristMath.CellsTop;
            view.Root.style.marginLeft = 0f;
            view.Root.style.marginRight = 0f;
            view.Frame = new VisualElement { pickingMode = PickingMode.Ignore };
            view.Frame.AddToClassList("slot-frame");
            var glow = new VisualElement { pickingMode = PickingMode.Ignore };
            glow.AddToClassList("slot-glow");
            view.Icon = new VisualElement { pickingMode = PickingMode.Ignore };
            view.Icon.AddToClassList("slot-icon");
            view.Key = new Label { pickingMode = PickingMode.Ignore };
            view.Key.AddToClassList("keycap");
            view.Key.AddToClassList("keycap--small");
            view.Key.AddToClassList("slot-key");
            view.Frame.Add(glow);
            view.Frame.Add(view.Icon);
            view.Frame.Add(view.Key);
            view.Name = new Label { pickingMode = PickingMode.Ignore };
            view.Name.AddToClassList("slot-name");
            view.Root.Add(view.Frame);
            view.Root.Add(view.Name);
            parent.Add(view.Root);
            return view;
        }

        /// <summary>Rearma las celdas (solo por eventos): slots de la barra, tintas con cartuchos y grimorio.</summary>
        private void Refresh()
        {
            dirty = false;
            cellCount = 0;
            int held = interactor.HeldSlot;
            for (int i = 0; i < PlayerInteractor.HotbarSlots && cellCount < Cells; i++)
            {
                GameObject item = interactor.HotbarItem(i);
                CellView v = Show(CellKind.Hotbar, i, SlotKeys[i], held == i && item != null, item == null);
                if (item == null)
                {
                    v.Icon.AddToClassList("slot-icon--empty");
                    v.Name.text = "";
                    continue;
                }
                v.Name.text = NameOf(item);
                Texture icon = ItemIcons.Get(item);
                if (icon is RenderTexture rt) { v.Icon.style.backgroundImage = Background.FromRenderTexture(rt); continue; }
                IHudInfo info = item.GetComponentInParent<IHudInfo>(true); // true: lo guardado está desactivado (si no, salía el nombre de Unity en inglés)
                v.Icon.AddToClassList("slot-icon--color");
                v.Icon.style.unityBackgroundImageTintColor = info != null ? info.HudColor : new Color(0.85f, 0.75f, 0.55f);
            }

            if (inkSupply != null)
            {
                InkCartridgeStock stock = inkSupply.Cartridges;
                for (int k = 0; k < InkKinds && cellCount < Cells; k++)
                {
                    var kind = (InkKind)k;
                    int count = stock.CartridgeCount(kind);
                    if (count <= 0) continue;
                    CellView v = Show(CellKind.Ink, k, null, stock.ActiveKind == kind, false);
                    v.Icon.AddToClassList("slot-icon--color");
                    v.Icon.style.unityBackgroundImageTintColor = InkKindInfo.Color(kind);
                    v.Name.text = InkKindInfo.DisplayName(kind) + " " + stock.TotalUses(kind);
                }
            }

            Grimoire book = Grimoire.Instance;
            if (book != null && cellCount < Cells)
            {
                CellView v = Show(CellKind.Book, 0, "Y", book.IsOpen, false);
                v.Icon.AddToClassList("slot-icon--book");
                v.Name.text = "Grimorio";
            }

            for (int i = cellCount; i < Cells; i++) views[i].Root.style.display = DisplayStyle.None;
            tray.style.width = VrWristMath.CellPitch * cellCount + 22f;
            SetHover(-1);
        }

        /// <summary>Prepara la proxima celda libre (limpia lo que tenia) y la deja visible.</summary>
        private CellView Show(CellKind kind, int index, string key, bool active, bool empty)
        {
            cells[cellCount] = new Cell { Kind = kind, Index = index };
            CellView v = views[cellCount++];
            v.Root.style.display = DisplayStyle.Flex;
            v.Root.EnableInClassList("slot--active", active);
            v.Root.EnableInClassList("slot--empty", empty);
            v.Icon.RemoveFromClassList("slot-icon--empty");
            v.Icon.RemoveFromClassList("slot-icon--color");
            v.Icon.RemoveFromClassList("slot-icon--book");
            v.Icon.style.backgroundImage = StyleKeyword.Null;
            v.Icon.style.unityBackgroundImageTintColor = StyleKeyword.Null;
            v.Key.text = key ?? "";
            v.Key.style.display = key != null ? DisplayStyle.Flex : DisplayStyle.None;
            return v;
        }

        /// <summary>Nombre corto (el de la HUD sin el detalle tras «:»).</summary>
        private static string NameOf(GameObject item)
        {
            IHudInfo info = item.GetComponentInParent<IHudInfo>(true); // true: lo guardado está desactivado (si no, salía el nombre de Unity en inglés)
            string name = info != null ? info.HudName : HudText.PrettyName(item.name);
            int colon = name.IndexOf(':');
            return colon > 0 ? name.Substring(colon + 1).Trim() : name;
        }

        // ---------------------------------------------------------------- cuadro

        private void LateUpdate()
        {
            if (!PlatformDetector.IsVR || interactor == null || input == null) return;
            Camera cam = Camera.main;
            Transform wrist = interactor.VrHandTransform(false);
            if (cam == null || wrist == null) { SetShown(false); return; }
            // La leyenda depende de la fuente de entrada.
            if (card != null && builtForHands != PlatformDetector.HandsActive) { SetShown(false); card.Destroy(); card = null; }
            Transform head = cam.transform;

            bool busy = input.Gate != InputGate.Full || MainMenu.IsActive || BookReaderUI.IsOpen;
            // Gatillo o agarre de esta mano: está agarrando o usando algo, no mirando la hora (solo impide abrir).
            bool blockOpen = input.VrTrigger(false) > 0.1f || input.VrGripHeld(false);
            // Mirar el reloj (munecas21): dorso de la muñeca a los ojos, no la palma (VrWristWatchMath).
            bool want = gesture.Step(wrist, head, busy, blockOpen, Time.unscaledDeltaTime);
            if (want && card == null && !Build()) { gesture.Close(); return; }
            if (want != shown) SetShown(want);
            if (!shown) return;
            if (dirty) Refresh();

            Vector3 target = Anchor(wrist, head);
            position = Vector3.Lerp(position, target, 1f - Mathf.Exp(-FollowSharpness * Time.unscaledDeltaTime));
            Vector3 away = position - head.position;
            if (away.sqrMagnitude > 1e-4f) card.Transform.SetPositionAndRotation(position, Quaternion.LookRotation(away, Vector3.up));
            HandlePointer();
        }

        private void SetShown(bool on)
        {
            if (on == shown) return;
            shown = on;
            if (card == null) return;
            if (on)
            {
                Transform wrist = interactor.VrHandTransform(false);
                Camera cam = Camera.main;
                if (wrist != null && cam != null) position = Anchor(wrist, cam.transform);
                dirty = true;
            }
            else
            {
                SetHover(-1);
                touchedCell = -1;
                gesture.Close();
            }
            card.Visible = on;
            if (on) ShowLegendIfNew();
        }

        /// <summary>La leyenda sale solo mientras el tema esté pendiente (primeras veces, HintMemory); cada apertura cuenta una muestra.</summary>
        private void ShowLegendIfNew()
        {
            bool pending = HintMemory.Pending(LegendTopic, LegendShows, LegendDones);
            if (pending) HintMemory.CountShow(LegendTopic);
            foreach (VisualElement row in card.Card.Children()) row.style.display = pending ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Punto donde va el centro del panel: sobre la muñeca, por encima de la mano (arriba de la vista) y hacia los ojos.</summary>
        private Vector3 Anchor(Transform wrist, Transform head)
        {
            Vector3 joint = wrist.position - wrist.forward * WristBack;
            Vector3 toEye = (head.position - joint).normalized;
            Vector3 up = Vector3.ProjectOnPlane(head.up, toEye).normalized;
            float lift = (card != null ? card.Height : VrWristMath.PanelMeters * VrWristMath.PanelHeight / VrWristMath.PanelWidth) * 0.5f + HandClearance;
            return joint + toEye * FaceOffset + up * lift;
        }

        /// <summary>
        /// La punta del control derecho dentro del panel = toque (elige al entrar en una celda); si no, su rayo sobre el panel
        /// resalta la celda y el Gatillo la elige.
        /// </summary>
        private void HandlePointer()
        {
            Transform other = interactor.VrHandTransform(true);
            if (other == null) { SetHover(-1); return; }
            Ray ray = interactor.VrPointerRay(true);
            Transform quad = card.Transform;
            int cell = -1;
            Vector3 tip = quad.InverseTransformPoint(PlatformDetector.HandsActive ? interactor.VrIndexTip(true) : ray.origin + ray.direction * FingerReach);
            bool touching = VrWristMath.IsTouching(tip);
            if (touching) cell = VrWristMath.CellAt(VrWristMath.LocalToPixel(tip), cellCount);
            else
            {
                Vector3 normal = quad.forward;
                float denom = Vector3.Dot(normal, ray.direction);
                if (Mathf.Abs(denom) > 1e-4f)
                {
                    float t = Vector3.Dot(quad.position - ray.origin, normal) / denom;
                    if (t > 0f && t <= PointRange)
                    {
                        Vector3 local = quad.InverseTransformPoint(ray.origin + ray.direction * t);
                        if (Mathf.Abs(local.x) <= 0.5f && Mathf.Abs(local.y) <= 0.5f)
                            cell = VrWristMath.CellAt(VrWristMath.LocalToPixel(local), cellCount);
                    }
                }
            }
            SetHover(cell);

            if (touching && cell >= 0)
            {
                if (cell != touchedCell) { touchedCell = cell; Select(cell); }
                return;
            }
            if (!touching) touchedCell = -1;
            if (cell >= 0 && input.VrTriggerDownRight) Select(cell);
        }

        private void SetHover(int cell)
        {
            if (cell == hoverCell) return;
            if (hoverCell >= 0 && hoverCell < Cells) views[hoverCell].Frame.style.scale = StyleKeyword.Null;
            hoverCell = cell;
            if (cell < 0) return;
            views[cell].Frame.style.scale = new Scale(new Vector3(1.12f, 1.12f, 1f));
            Haptics.Pulse(HandType.Right, 0.12f, 0.02f);
        }

        private void Select(int index)
        {
            if (index < 0 || index >= cellCount) return;
            Cell cell = cells[index];
            switch (cell.Kind)
            {
                case CellKind.Hotbar:
                    // Tocar el slot que esta en la mano lo guarda; cualquier otro lo saca (un slot vacio deja la mano vacia).
                    if (interactor.HeldSlot == cell.Index) interactor.StowMainToSlot();
                    else interactor.SelectHotbar(cell.Index);
                    break;
                case CellKind.Ink:
                    var kind = (InkKind)cell.Index;
                    if (inkSupply != null) inkSupply.Cartridges.SetActive(kind);
                    if (interactor.MainItem != null && interactor.MainItem.GetComponent<IInkUser>() is IInkUser user && user.UsesInk)
                        interactor.TryReloadFromCartridge();
                    else if (PlatformDetector.HandsActive && !interactor.IsHandOccupied(true)) interactor.VrLoadFinger(true, kind);
                    else Hud.Notify("inkinfo", "Tinta activa: " + InkKindInfo.DisplayName(kind), 2f);
                    break;
                case CellKind.Book:
                    Grimoire book = Grimoire.Instance;
                    if (book == null) break;
                    if (book.IsOpen) book.Close(); else book.Open();
                    break;
            }
            Haptics.Pulse(HandType.Right, 0.45f, 0.05f);
            HintMemory.CountDone(LegendTopic);
        }
    }
}
