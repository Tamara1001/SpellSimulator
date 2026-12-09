using UnityEngine;
using UnityEngine.UIElements;
using SpellSimulator.Core;
using SpellSimulator.Interfaces;
using SpellSimulator.Learning;
using SpellSimulator.UI;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Cinturón de inventario (rework cinturon21). Sigue al CUERPO: anclado al cuello (no se mueve al bajar la vista), con el
    /// rumbo de la cabeza suavizado. La altura sale de la postura (<see cref="PlayerSettings.VrBeltPosture"/>: De pie, Sentada o A
    /// medida con «Cinturón aquí», <see cref="BeginCalibration"/>). Adelante, 3 fundas con la miniatura de su objeto; en la cadera
    /// derecha un frasco de vidrio por clase de tinta con cartuchos (muestra el nivel); en la izquierda, el grimorio colgado de un aro
    /// y, con manos, la notita de gestos. Se ve en <see cref="VrBeltVisual"/>; las reglas puras están en <see cref="VrBeltMath"/>.
    /// Tomar y guardar con el botón de agarrar de cada mano (<see cref="VrGrabInput"/>: grip con mandos, puño con manos): en una funda
    /// la herramienta pasa a esa mano y, al soltar, vuelve sola a su funda (lo hace el interactor). Con la herramienta en la mano
    /// (manos), agarrar junto a la cintura la guarda. Frasco: se sostiene; mojar la punta de la pluma gasta un uso de cartucho.
    /// Grimorio: se abre en la mano y al soltarlo flota (o se cierra si se suelta junto a la cintura). Notita: se abre como tarjeta en
    /// la mano (el resumen de vr-manos, VrControlsPanel.HandGestureNote; la guía completa es el botón «Controles» de la muñeca) y al soltarla vuelve. Se resalta (aro, color y vibración) lo que haría el agarre de cada mano. Es otra cosa que
    /// <see cref="World.Belt"/> (el objeto del mundo que permite llevar las tres tintas): si está equipado, las fundas son de cuero.
    /// Sin allocations por cuadro (todo se arma al empezar y la apariencia se refresca solo por eventos).
    /// </summary>
    public class VrInventoryBelt : MonoBehaviour
    {
        private const int Hotbar = VrBeltVisual.Hotbar;
        private const int InkKinds = VrBeltVisual.InkKinds;
        private const int InkBase = VrBeltVisual.InkBase;
        private const int BookIndex = VrBeltVisual.BookIndex;
        private const int NoteIndex = VrBeltVisual.NoteIndex;
        private const int SlotTotal = VrBeltVisual.SlotTotal;

        /// <summary>Distancia (m) de la boca del frasco a la pluma que cuenta como mojarla, y espera entre recargas.</summary>
        private const float DipRadius = 0.05f, DipCooldown = 1f;
        /// <summary>Al acercar la mano: la ranura crece, se aclara, se enciende su aro y la mano vibra.</summary>
        private const float HoverScale = 1.15f, HoverLighten = 0.4f, HoverPulse = 0.3f, HoverPulseTime = 0.05f;
        /// <summary>Lo que está en la mano: su funda muestra la miniatura apagada (se ve adónde vuelve).</summary>
        private const float GhostAlpha = 0.3f;
        /// <summary>Sin cuerpo con collider: altura de ojos supuesta (m), la del personaje de VR.</summary>
        private const float DefaultEyeHeight = 1.75f;
        /// <summary>Tarjeta de gestos en la mano: ancho (m), píxeles y dónde queda respecto de la mano.</summary>
        private const float NoteCardWidth = 0.26f, NoteCardUp = 0.13f, NoteCardForward = 0.06f;
        private const int NoteCardPixelsWide = 900, NoteCardPixelsHigh = 720;

        private static readonly Color BookCover = new Color(0.45f, 0.16f, 0.14f);

        private enum Held { None, Flask, Book, Note }
        private enum BeltAction { None, Equip, Stow, Flask, Book, Note }

        /// <summary>El cinturón del jugador local (lo usa el botón «Cinturón aquí» de la muñeca).</summary>
        public static VrInventoryBelt Local { get; private set; }

        private PlayerInteractor interactor;
        private PlayerInputReader input;
        private InkSupply inkSupply;
        private Collider bodyCollider;

        private VrBeltVisual visual;
        private readonly Vector3[] slotWorld = new Vector3[SlotTotal];
        private readonly bool[] slotUsable = new bool[SlotTotal];

        private float yaw;
        private bool placed;
        private bool dirty = true;
        private int claimedFrame = -1;
        private readonly int[] hover = { -1, -1 };
        /// <summary>cinturon24: la suelta del agarre de esa mano guarda (la mano se alejó del cinturón con la herramienta).</summary>
        private readonly bool[] armed = new bool[2];
        private readonly GameObject[] armedTool = new GameObject[2];
        private readonly bool[] hotbarFree = new bool[Hotbar];
        private readonly Held[] held = new Held[2];
        private InkKind flaskKind;
        private int flaskHand = -1;
        private int noteHand = -1;
        private float nextDipAt;
        private GameObject cachedMain;
        private IInkUser cachedUser;
        private Renderer[] cachedRenderers;
        private bool handsShown;
        private float calibrateUntil = -1f;
        private VrCard noteCard;

        public void Init(PlayerInteractor owner, PlayerInputReader reader, InkSupply supply)
        {
            interactor = owner;
            input = reader;
            inkSupply = supply;
            bodyCollider = owner.GetComponent<Collider>();
            visual = new VrBeltVisual(CurrentReach());
            Local = this;
            VrWristActions.BeltCalibration = BeginCalibration; // botón «Cinturón aquí» de la muñeca (munecas21)
            interactor.InventoryChanged += MarkDirty;
            if (inkSupply != null) inkSupply.Cartridges.Changed += MarkDirty;
            Grimoire.Opened += MarkDirty;
            Grimoire.Closed += MarkDirty;
            PlayerSettings.Changed += MarkDirty;
        }

        private void OnDestroy()
        {
            if (Local == this)
            {
                Local = null;
                VrWristActions.BeltCalibration = null;
            }
            if (interactor != null) interactor.InventoryChanged -= MarkDirty;
            if (inkSupply != null) inkSupply.Cartridges.Changed -= MarkDirty;
            Grimoire.Opened -= MarkDirty;
            Grimoire.Closed -= MarkDirty;
            PlayerSettings.Changed -= MarkDirty;
            visual?.Destroy();
            noteCard?.Destroy();
        }

        private void MarkDirty() => dirty = true;

        // ---------------------------------------------------------------- API

        /// <summary>
        /// «Cinturón aquí» (botón de la muñeca): el próximo agarre de cualquier mano, dentro de
        /// <see cref="VrBeltMath.CalibrationTimeout"/>, pone el cinturón a la altura y distancia de esa mano y lo guarda (postura A
        /// medida). Ese agarre no toma nada.
        /// </summary>
        public static void BeginCalibration()
        {
            if (Local == null || !PlatformDetector.IsVR) return;
            Local.calibrateUntil = Time.unscaledTime + VrBeltMath.CalibrationTimeout;
            Hud.Notify("vrbelt", PlatformDetector.HandsActive
                ? "Llevá una mano a tu cintura y cerrala: el cinturón queda ahí"
                : "Llevá una mano a tu cintura y apretá el gatillo de abajo: el cinturón queda ahí", VrBeltMath.CalibrationTimeout);
        }

        /// <summary>True mientras se espera el agarre de «Cinturón aquí».</summary>
        public bool Calibrating => calibrateUntil > 0f && Time.unscaledTime < calibrateUntil;

        /// <summary>
        /// True si el agarre de este cuadro es del cinturón (ya actuó o actuaría). Lo consulta el interactor antes de agarrar con el
        /// rayo; no depende del orden de ejecución entre los dos componentes.
        /// </summary>
        public bool ClaimsGrip()
        {
            if (claimedFrame == Time.frameCount) return true;
            if (input == null) return false;
            bool left = VrGrabInput.Down(input, false), right = VrGrabInput.Down(input, true);
            if ((left || right) && Calibrating) return true;
            return (left && Resolve(false, out _, out _)) || (right && Resolve(true, out _, out _));
        }

        /// <summary>[VR] True si un agarre de esa mano haría algo en el cinturón.</summary>
        public bool CanGrab(bool right) => input != null && Resolve(right, out _, out _);

        /// <summary>[VR manos] La yema del índice toca un frasco (del cinturón o sostenido con la otra mano): gasta un uso.</summary>
        public bool TryDipFinger(bool right, Vector3 tip, out InkKind kind)
        {
            kind = default;
            if (visual == null || !visual.Root.gameObject.activeSelf || !placed || inkSupply == null || Time.unscaledTime < nextDipAt) return false;
            const float r2 = DipRadius * DipRadius;
            Vector3 mouth = Vector3.up * (VrBeltVisual.FlaskHeight * 0.5f);
            int found = -1;
            if (flaskHand >= 0 && flaskHand != (right ? 1 : 0) && (tip - visual.HeldFlask.position - mouth).sqrMagnitude <= r2) found = (int)flaskKind;
            for (int k = 0; k < InkKinds && found < 0; k++)
                if (slotUsable[InkBase + k] && (tip - slotWorld[InkBase + k] - mouth).sqrMagnitude <= r2) found = k;
            if (found < 0) return false;
            nextDipAt = Time.unscaledTime + DipCooldown;
            return inkSupply.Cartridges.SetActive((InkKind)found) && inkSupply.Cartridges.TryUse(out kind);
        }

        private static float CurrentReach() => VrBeltMath.Reach(PlayerSettings.VrBeltPosture, PlayerSettings.VrBeltReach);

        // ---------------------------------------------------------------- cuadro

        private void Update()
        {
            if (!PlatformDetector.IsVR || interactor == null || input == null || visual == null) return;
            if (calibrateUntil > 0f && Time.unscaledTime >= calibrateUntil) calibrateUntil = -1f;
            UpdateArming(false);
            UpdateArming(true);
            HandleHand(false);
            HandleHand(true);
            UpdateFlask();
            UpdateHover();
        }

        private void LateUpdate()
        {
            if (!PlatformDetector.IsVR || visual == null) return;
            Transform root = visual.Root;
            bool visible = input != null && input.Gate == InputGate.Full && !MainMenu.IsActive;
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            if (!visible) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            if (handsShown != PlatformDetector.HandsActive) { handsShown = PlatformDetector.HandsActive; dirty = true; }
            if (dirty) Refresh();

            Transform head = cam.transform;
            float headYaw = VrBeltMath.BodyYaw(head.forward, head.up);
            yaw = placed ? VrBeltMath.FollowYaw(yaw, headYaw, Time.unscaledDeltaTime) : headYaw;
            placed = true;
            float feet = bodyCollider != null && bodyCollider.enabled ? bodyCollider.bounds.min.y : head.position.y - DefaultEyeHeight;
            // Anclado al cuello, no a los ojos: al bajar la vista para buscar una funda el cinturón no se corre adelante ni abajo.
            Vector3 neck = VrBeltMath.NeckPivot(head.position, head.rotation);
            float drop = VrBeltMath.Drop(PlayerSettings.VrBeltPosture, neck.y + VrBeltMath.NeckDown - feet, PlayerSettings.VrBeltDrop);
            root.SetPositionAndRotation(VrBeltMath.WaistCenterAtDrop(head.position, head.rotation, drop), Quaternion.Euler(0f, yaw, 0f));

            for (int i = 0; i < SlotTotal; i++) slotWorld[i] = visual.Pivots[i].position;
            if (flaskHand >= 0)
            {
                Transform hand = interactor.VrHandTransform(flaskHand == 1);
                if (hand != null) visual.HeldFlask.SetPositionAndRotation(hand.position + Vector3.up * 0.02f, Quaternion.Euler(0f, yaw, 0f));
            }
            if (noteHand >= 0) PlaceNoteCard(head);
        }

        /// <summary>Apariencia: solo cuando cambia el inventario, los cartuchos, el grimorio, la postura o el modo manos (eventos).</summary>
        private void Refresh()
        {
            dirty = false;
            visual.Layout(CurrentReach());
            int heldSlot = interactor.HeldSlot;
            for (int i = 0; i < Hotbar; i++)
            {
                GameObject item = interactor.HotbarItem(i);
                // cinturon22: la maqueta 3D del objeto en la etiqueta (sus propias mallas: se ve igual en el visor). Mientras está en
                // la mano no hay maqueta y queda la miniatura apagada, para que se vea adónde vuelve.
                bool model = visual.SetModel(i, item);
                if (model) visual.Models[i].SetActive(heldSlot != i);
                Texture icon = item != null ? ItemIcons.Get(item) : null;
                Material iconMaterial = visual.IconMaterials[i];
                iconMaterial.mainTexture = icon;
                IHudInfo info = item != null && icon == null ? item.GetComponentInParent<IHudInfo>(true) : null;
                Color tint = info != null ? info.HudColor : Color.white;
                // Lo que está en la mano: miniatura apagada en su funda (se ve adónde vuelve).
                tint.a = heldSlot == i ? GhostAlpha : 1f;
                iconMaterial.color = tint;
                visual.Icons[i].SetActive(item != null && (!model || heldSlot == i));
                ApplyHover(i);
            }

            int order = 0;
            for (int k = 0; k < InkKinds; k++)
            {
                var kind = (InkKind)k;
                bool has = inkSupply != null && inkSupply.Cartridges.CartridgeCount(kind) > 0;
                // El frasco que se sostiene no se ve en el cinturón.
                bool inHand = flaskHand >= 0 && (int)flaskKind == k;
                slotUsable[InkBase + k] = has && !inHand;
                visual.Pivots[InkBase + k].gameObject.SetActive(has && !inHand);
                if (!has) continue;
                visual.PlaceFlask(k, order++);
                visual.SetFlask(k, FlaskLevel(kind), InkKindInfo.Color(kind));
            }
            if (flaskHand >= 0) visual.SetFlask(InkKinds, FlaskLevel(flaskKind), InkKindInfo.Color(flaskKind));

            Grimoire book = Grimoire.Instance;
            slotUsable[BookIndex] = book != null;
            visual.BookVisual.SetActive(book != null && !book.IsOpen);

            // La notita de gestos: solo con manos, y no mientras se lee.
            bool note = PlatformDetector.HandsActive && noteHand < 0;
            slotUsable[NoteIndex] = note;
            visual.NoteVisual.SetActive(note);
        }

        private float FlaskLevel(InkKind kind)
        {
            if (inkSupply == null) return 0f;
            InkCartridgeStock stock = inkSupply.Cartridges;
            return VrBeltMath.FlaskLevel(stock.TotalUses(kind), InkCartridgeStock.UsesPerCartridge, stock.MaxCartridges);
        }

        // ---------------------------------------------------------------- agarre

        private void HandleHand(bool right)
        {
            int h = right ? 1 : 0;
            if (held[h] != Held.None)
            {
                // Grip con mandos, puño con manos (el mismo botón para el mundo y el cinturón).
                bool up = VrGrabInput.Up(input, right);
                bool lost = input.Gate == InputGate.Full && !VrGrabInput.Held(input, right);
                if (up || lost) ReleaseHeld(right);
                return;
            }
            // cinturon24: soltar el agarre con la herramienta cerca de una funda libre la guarda ahí (si la mano se había alejado).
            if (VrGrabInput.Up(input, right) && armed[h] && Resolve(right, out BeltAction dropAction, out int dropSlot) && dropAction == BeltAction.Stow)
            {
                claimedFrame = Time.frameCount;
                Perform(right, BeltAction.Stow, dropSlot);
                return;
            }
            if (!VrGrabInput.Down(input, right)) return;
            if (Calibrating) { Calibrate(right); return; }
            if (!Resolve(right, out BeltAction action, out int slot)) { ExplainRefusal(right); return; }
            claimedFrame = Time.frameCount;
            Perform(right, action, slot);
        }

        private void Calibrate(bool right)
        {
            Transform hand = interactor.VrHandTransform(right);
            Camera cam = Camera.main;
            if (hand == null || cam == null) return;
            claimedFrame = Time.frameCount;
            calibrateUntil = -1f;
            VrBeltMath.Calibrate(cam.transform.position, cam.transform.rotation, hand.position, out float drop, out float reach);
            PlayerSettings.SetVrBeltCustom(drop, reach);
            Haptics.Pulse(right ? HandType.Right : HandType.Left, 0.6f, 0.12f);
            Hud.Notify("vrbelt", "Cinturón ajustado. En Ajustes → Cinturón volvés a De pie o Sentada", 3f);
        }

        /// <summary>
        /// Agarre junto a un frasco, al grimorio o a la notita con esa mano ocupada: no hace nada (la pluma va en la otra mano),
        /// pero se dice por qué; si no, parece que el cinturón no anda. Agarre en una funda vacía con la mano libre: trae de vuelta
        /// la última herramienta soltada (<see cref="PlayerInteractor.RecallLostTool"/>, controles22).
        /// </summary>
        private void ExplainRefusal(bool right)
        {
            if (!visual.Root.gameObject.activeSelf || !placed || input.Gate != InputGate.Full || held[right ? 1 : 0] != Held.None) return;
            Transform hand = interactor.VrHandTransform(right);
            if (hand == null) return;
            int nearest = VrBeltMath.Nearest(hand.position, slotWorld, slotUsable, SlotTotal, VrBeltMath.GrabRadius);
            if (nearest < 0) return;
            if (nearest < InkBase)
            {
                // cinturon22 + controles22: agarre en una funda vacía con la mano libre = vuelve la última herramienta que se soltó lejos.
                bool free = !(interactor.MainItem != null && interactor.VrMainIsRight == right) && !interactor.VrHandHoldsOther(right);
                if (!free || interactor.HotbarItem(nearest) != null) return;
                claimedFrame = Time.frameCount;
                if (interactor.RecallLostTool())
                {
                    Haptics.Pulse(right ? HandType.Right : HandType.Left, 0.5f, 0.08f);
                    Hud.Notify("vrbelt", "La herramienta que soltaste volvió a su funda", 2f);
                }
                else Hud.Notify("vrbelt", PlatformDetector.HandsActive ? "Funda vacía: guardá una herramienta cerrando la mano junto a la cintura"
                    : "Funda vacía: guardá una herramienta con el " + SpellSimulator.UI.ControlScheme.GripName.ToLowerInvariant() + " junto a la cintura", 2f); // textos24
                return;
            }
            bool busy = (interactor.MainItem != null && interactor.VrMainIsRight == right) || interactor.VrHandHoldsOther(right);
            if (!busy) return;
            string what = nearest == BookIndex ? "El grimorio" : nearest == NoteIndex ? "La notita" : "El frasco";
            Hud.Notify("vrbelt", what + " se saca con la mano libre", 2f);
        }

        /// <summary>Qué haría un agarre de esa mano ahora (sin hacerlo). False si no le toca al cinturón.</summary>
        private bool Resolve(bool right, out BeltAction action, out int slot)
        {
            action = BeltAction.None;
            slot = -1;
            if (visual == null || !visual.Root.gameObject.activeSelf || input.Gate != InputGate.Full || !placed) return false;
            if (held[right ? 1 : 0] != Held.None) return false;
            Transform hand = interactor.VrHandTransform(right);
            if (hand == null) return false;
            Vector3 p = hand.position;
            bool holdsMain = interactor.MainItem != null && interactor.VrMainIsRight == right;
            bool holdsOther = interactor.VrHandHoldsOther(right);
            // cinturon24: con la herramienta en la mano, primero la funda libre más cercana (a la mano o a la herramienta).
            if (holdsMain && !holdsOther)
            {
                int drop = DropSlot(p);
                if (drop >= 0) { action = BeltAction.Stow; slot = drop; return true; }
            }

            int nearest = VrBeltMath.Nearest(p, slotWorld, slotUsable, SlotTotal, VrBeltMath.GrabRadius);
            if (nearest >= InkBase)
            {
                // Frascos, grimorio y notita: con la mano libre (la pluma va en la otra para mojarla).
                if (!holdsMain && !holdsOther)
                {
                    action = nearest == BookIndex ? BeltAction.Book : nearest == NoteIndex ? BeltAction.Note : BeltAction.Flask;
                    slot = nearest;
                    return true;
                }
                // Con la mano ocupada no cuentan: que no tapen la funda de al lado (guardar la herramienta).
                nearest = VrBeltMath.Nearest(p, slotWorld, slotUsable, Hotbar, VrBeltMath.GrabRadius);
            }
            bool nearBelt = VrBeltMath.Nearest(p, slotWorld, slotUsable, Hotbar, VrBeltMath.StowRadius) >= 0;
            bool slotHasItem = nearest >= 0 && interactor.HotbarItem(nearest) != null;
            switch (VrBeltMath.Decide(nearest, slotHasItem, holdsMain, interactor.HeldSlot, holdsOther, nearBelt))
            {
                case VrBeltMath.GrabAction.Equip: action = BeltAction.Equip; slot = nearest; return true;
                case VrBeltMath.GrabAction.Stow: action = BeltAction.Stow; slot = interactor.HeldSlot; return true;
                default: return false;
            }
        }

        private void Perform(bool right, BeltAction action, int slot)
        {
            HandType hand = right ? HandType.Right : HandType.Left;
            switch (action)
            {
                case BeltAction.Equip:
                    interactor.EquipSlotInHand(slot, right);
                    Haptics.Pulse(hand, 0.5f, 0.06f);
                    break;
                case BeltAction.Stow:
                    if (slot >= 0) interactor.StowMainToSlot(slot);
                    else interactor.StowMainToSlot();
                    Haptics.Pulse(hand, 0.35f, 0.05f);
                    break;
                case BeltAction.Flask:
                    TakeFlask(right, (InkKind)(slot - InkBase));
                    Haptics.Pulse(hand, 0.4f, 0.05f);
                    break;
                case BeltAction.Book:
                    Grimoire book = Grimoire.Instance;
                    if (book == null) return;
                    book.HoldInHand(interactor.VrHandTransform(right));
                    held[right ? 1 : 0] = Held.Book;
                    Haptics.Pulse(hand, 0.4f, 0.06f);
                    break;
                case BeltAction.Note:
                    TakeNote(right);
                    Haptics.Pulse(hand, 0.35f, 0.05f);
                    break;
            }
        }

        private void TakeFlask(bool right, InkKind kind)
        {
            held[right ? 1 : 0] = Held.Flask;
            flaskHand = right ? 1 : 0;
            flaskKind = kind;
            visual.SetFlask(InkKinds, FlaskLevel(kind), InkKindInfo.Color(kind));
            visual.HeldFlask.gameObject.SetActive(true);
            if (inkSupply != null) inkSupply.Cartridges.SetActive(kind);
            nextDipAt = 0f;
            dirty = true;
            Hud.Notify("inkinfo", $"Frasco de tinta {InkKindInfo.DisplayName(kind)}: mojá la punta de la pluma", 2.5f);
        }

        private void TakeNote(bool right)
        {
            held[right ? 1 : 0] = Held.Note;
            noteHand = right ? 1 : 0;
            if (noteCard == null)
            {
                noteCard = VrCard.Create(FindFirstObjectByType<UIDocument>(), "VrBeltNoteCard", NoteCardPixelsWide, NoteCardPixelsHigh, NoteCardWidth);
                if (noteCard != null)
                {
                    // El título ya viene en el texto de vr-manos.
                    var text = new Label(VrControlsPanel.HandGestureNote) { enableRichText = true, pickingMode = PickingMode.Ignore };
                    text.AddToClassList("vrcard-column");
                    noteCard.Card.Add(text);
                }
            }
            if (noteCard != null) noteCard.Visible = true;
            dirty = true;
        }

        /// <summary>La tarjeta de gestos queda arriba de la mano que la sostiene, de frente a los ojos.</summary>
        private void PlaceNoteCard(Transform head)
        {
            if (noteCard == null) return;
            Transform hand = interactor.VrHandTransform(noteHand == 1);
            if (hand == null) return;
            Vector3 toHead = head.position - hand.position;
            toHead.y = 0f;
            Vector3 forward = toHead.sqrMagnitude > 1e-4f ? -toHead.normalized : head.forward;
            Vector3 center = hand.position + Vector3.up * NoteCardUp + forward * NoteCardForward;
            // El +Z de la tarjeta se aleja de los ojos (VrCard).
            noteCard.Transform.SetPositionAndRotation(center, Quaternion.LookRotation(center - head.position, Vector3.up));
        }

        private void ReleaseHeld(bool right)
        {
            int h = right ? 1 : 0;
            Held what = held[h];
            held[h] = Held.None;
            switch (what)
            {
                case Held.Flask:
                    flaskHand = -1;
                    visual.HeldFlask.gameObject.SetActive(false);
                    dirty = true;
                    return;
                case Held.Note:
                    // Vuelve sola al cinturón.
                    noteHand = -1;
                    if (noteCard != null) noteCard.Visible = false;
                    dirty = true;
                    return;
                case Held.Book:
                    Grimoire book = Grimoire.Instance;
                    if (book == null || !book.IsInHand) return;
                    Transform hand = interactor.VrHandTransform(right);
                    // Soltado junto a la cintura: vuelve al cinturón (se cierra). Si no, queda flotando abierto.
                    bool atBelt = hand != null && (hand.position - slotWorld[BookIndex]).sqrMagnitude <= VrBeltMath.StowRadius * VrBeltMath.StowRadius;
                    book.ReleaseFromHand(atBelt);
                    return;
            }
        }

        /// <summary>Frasco en una mano y la pluma en la otra: la punta cerca de la boca del frasco recarga (un uso de cartucho).</summary>
        private void UpdateFlask()
        {
            if (flaskHand < 0 || Time.unscaledTime < nextDipAt) return;
            GameObject main = interactor.MainItem;
            if (!ReferenceEquals(main, cachedMain))
            {
                cachedMain = main;
                cachedUser = main != null ? main.GetComponent<IInkUser>() : null;
                cachedRenderers = main != null ? main.GetComponentsInChildren<Renderer>() : null; // solo al cambiar de herramienta
            }
            if (cachedUser == null || !cachedUser.UsesInk || cachedRenderers == null) return;
            if (cachedUser.Ink.Missing <= 0.001f && cachedUser.LoadedInk == flaskKind) return;
            Vector3 mouth = visual.HeldFlask.position + Vector3.up * (VrBeltVisual.FlaskHeight * 0.5f);
            const float r2 = DipRadius * DipRadius;
            for (int i = 0; i < cachedRenderers.Length; i++)
            {
                Renderer r = cachedRenderers[i];
                if (r == null || !r.enabled || r.bounds.SqrDistance(mouth) > r2) continue;
                nextDipAt = Time.unscaledTime + DipCooldown;
                if (inkSupply == null || !inkSupply.Cartridges.SetActive(flaskKind))
                {
                    Hud.Notify("inkinfo", "Ese frasco ya no tiene tinta", 2f);
                    return;
                }
                if (interactor.TryReloadFromCartridge()) Haptics.Pulse(flaskHand == 1 ? HandType.Right : HandType.Left, 0.3f, 0.08f);
                return;
            }
        }

        /// <summary>
        /// Se resalta lo que haría el agarre de cada mano (la misma cuenta que al apretarlo): la funda a sacar o, con la herramienta
        /// en la mano, la funda donde se guarda. Se agranda, se aclara, se enciende su aro y la mano vibra al llegar. Si no se
        /// resalta nada, el agarre no es del cinturón.
        /// </summary>
        private void UpdateHover()
        {
            int ghost = -1;
            for (int h = 0; h < 2; h++)
            {
                bool right = h == 1;
                int next = -1;
                if (Resolve(right, out BeltAction action, out int slot))
                {
                    next = action == BeltAction.Equip ? VrBeltMath.HoverSlot(VrBeltMath.GrabAction.Equip, slot, interactor.HeldSlot)
                        : action == BeltAction.Stow ? (slot >= 0 ? slot : VrBeltMath.HoverSlot(VrBeltMath.GrabAction.Stow, slot, interactor.HeldSlot))
                        : slot;
                    // Con el agarre apretado, guardar sería al soltarlo: solo si la mano ya se había alejado (si no, no se promete nada).
                    if (action == BeltAction.Stow && VrGrabInput.Held(input, right) && !armed[h]) next = -1;
                    if (action == BeltAction.Stow && next >= 0) ghost = next;
                }
                if (next == hover[h]) continue;
                int previous = hover[h];
                hover[h] = next;
                ApplyHover(previous);
                ApplyHover(next);
                if (next < 0) continue;
                Haptics.Pulse(right ? HandType.Right : HandType.Left, HoverPulse, HoverPulseTime);
                if (next == NoteIndex) Hud.Notify("vrbelt", "Cerrá la mano: los gestos", 1.5f);
            }
            // cinturon24: el fantasma de la herramienta en la funda donde se guardaría.
            visual.ShowGhost(ghost, ghost >= 0 ? interactor.MainItem : null);
        }

        /// <summary>
        /// cinturon24: funda libre más cercana para guardar lo de la mano principal (a la mano o a la herramienta, la menor).
        /// La propia de la herramienta cuenta como libre. -1 si no hay ninguna a menos de <see cref="VrBeltMath.DropRadius"/>.
        /// </summary>
        private int DropSlot(Vector3 hand)
        {
            GameObject tool = interactor.MainItem;
            if (tool == null) return -1;
            for (int i = 0; i < Hotbar; i++) hotbarFree[i] = slotUsable[i] && interactor.HotbarItem(i) == null;
            return VrBeltMath.DropSlot(hand, tool.transform.position, slotWorld, hotbarFree, Hotbar, interactor.HeldSlot);
        }

        /// <summary>
        /// cinturon24: la mano que tiene la herramienta queda «armada» (soltar el agarre la guarda) cuando se aleja del cinturón; se
        /// desarma al cambiar de herramienta o al dejar de tenerla. Así, sacarla y soltar el agarre ahí mismo no la vuelve a guardar.
        /// </summary>
        private void UpdateArming(bool right)
        {
            int h = right ? 1 : 0;
            GameObject tool = interactor.MainItem != null && interactor.VrMainIsRight == right ? interactor.MainItem : null;
            if (tool != armedTool[h]) { armedTool[h] = tool; armed[h] = false; }
            if (tool == null || !placed) return;
            Transform hand = interactor.VrHandTransform(right);
            if (hand != null) armed[h] = VrBeltMath.Arm(armed[h], VrBeltMath.NearestDistance(hand.position, slotWorld, Hotbar));
        }

        private void ApplyHover(int slot)
        {
            if (slot < 0) return;
            bool on = hover[0] == slot || hover[1] == slot;
            float s = on ? HoverScale : 1f;
            visual.Pivots[slot].localScale = new Vector3(s, s, s);
            GameObject ring = visual.HoverRings[slot];
            if (ring != null && ring.activeSelf != on) ring.SetActive(on);
            if (slot < Hotbar)
                // cinturon21b: un solo cuero; la vacía se nota por la etiqueta sin miniatura.
                visual.Pouches[slot].sharedMaterial.color = on ? Color.Lerp(VrBeltVisual.Leather, Color.white, HoverLighten) : VrBeltVisual.Leather;
            else if (slot == BookIndex)
                visual.BookCoverRenderer.sharedMaterial.color = on ? Color.Lerp(BookCover, Color.white, HoverLighten) : BookCover;
        }
    }
}
