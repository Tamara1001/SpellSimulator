using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Interfaces;
using SpellSimulator.Learning;
using SpellSimulator.Rendering;
using SpellSimulator.UI;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Cinturón de inventario: ranuras alrededor de la cintura que siguen al CUERPO (rumbo de la cabeza suavizado, sin el
    /// cabeceo; altura = <see cref="VrBeltMath.HeightRatio"/> de la altura de ojos). Adelante, las 3 ranuras de la barra con la
    /// miniatura de su objeto (<see cref="ItemIcons"/>); en la cadera derecha un frasco por clase de tinta con cartuchos; en la
    /// izquierda, el grimorio. Con el Agarre junto a una ranura: el objeto pasa a esa mano (que queda como principal); con la
    /// herramienta en la mano, el Agarre junto a la cintura la guarda en su ranura. El frasco se sostiene con el Agarre: mojar la
    /// punta de la pluma en él gasta un uso de cartucho de esa clase (como R en PC). El grimorio se abre en la mano y al soltarlo
    /// queda flotando (o se cierra si se suelta junto a la cintura). Resaltado y vibración al acercar la mano.
    /// Es otra cosa que <see cref="World.Belt"/> (el objeto del mundo que permite llevar las tres tintas): si está equipado, las
    /// ranuras se ven de cuero. Reglas puras en <see cref="VrBeltMath"/>. Sin allocations por cuadro (todo se arma al empezar y la
    /// apariencia se refresca solo por eventos).
    /// </summary>
    public class VrInventoryBelt : MonoBehaviour
    {
        private const int Hotbar = VrBeltMath.HotbarSlots;
        private const int InkKinds = 3;
        private const int InkBase = Hotbar;
        private const int BookIndex = InkBase + InkKinds;
        private const int SlotTotal = BookIndex + 1;

        private const float HolderSize = 0.085f, IconSize = 0.075f, IconLift = 0.04f;
        private const float FlaskWidth = 0.042f, FlaskHalfHeight = 0.03f;
        /// <summary>Distancia (m) de la boca del frasco a la pluma que cuenta como mojarla, y espera entre recargas.</summary>
        private const float DipRadius = 0.05f, DipCooldown = 1f;
        /// <summary>Ranura al alcance: se agranda, se aclara y la mano vibra (en Quest el 1,25 y el pulso de 0,15 casi no se notaban).</summary>
        private const float HoverScale = 1.4f, HoverLighten = 0.45f, HoverPulse = 0.3f, HoverPulseTime = 0.05f;
        /// <summary>Sin cuerpo con collider: altura de ojos supuesta (m), la del personaje de VR.</summary>
        private const float DefaultEyeHeight = 1.65f;

        private static readonly Color Leather = new Color(0.42f, 0.27f, 0.16f);
        private static readonly Color Cloth = new Color(0.66f, 0.6f, 0.5f);
        private static readonly Color Empty = new Color(0.4f, 0.37f, 0.33f);
        private static readonly Color Gold = new Color(0.87f, 0.67f, 0.31f);
        private static readonly Color BookCover = new Color(0.45f, 0.16f, 0.14f);

        private enum Held { None, Flask, Book }
        private enum BeltAction { None, Equip, Stow, Flask, Book }

        private PlayerInteractor interactor;
        private PlayerInputReader input;
        private InkSupply inkSupply;
        private Collider bodyCollider;

        private Transform root;
        private readonly Transform[] pivots = new Transform[SlotTotal];
        private readonly Vector3[] slotWorld = new Vector3[SlotTotal];
        private readonly bool[] slotUsable = new bool[SlotTotal];
        private readonly Renderer[] holders = new Renderer[Hotbar];
        private readonly Color[] holderColors = new Color[Hotbar];
        private readonly Transform[] icons = new Transform[Hotbar];
        private readonly Material[] iconMaterials = new Material[Hotbar];
        private readonly List<Object> owned = new List<Object>(24);
        private GameObject bookVisual;
        private Transform flaskProp;
        private Renderer flaskPropRenderer;

        private float yaw;
        private bool placed;
        private bool dirty = true;
        private int claimedFrame = -1;
        private readonly int[] hover = { -1, -1 };
        private readonly Held[] held = new Held[2];
        private InkKind flaskKind;
        private int flaskHand = -1;
        private float nextDipAt;
        private GameObject cachedMain;
        private IInkUser cachedUser;
        private Renderer[] cachedRenderers;

        public void Init(PlayerInteractor owner, PlayerInputReader reader, InkSupply supply)
        {
            interactor = owner;
            input = reader;
            inkSupply = supply;
            bodyCollider = owner.GetComponent<Collider>();
            Build();
            interactor.InventoryChanged += MarkDirty;
            if (inkSupply != null) inkSupply.Cartridges.Changed += MarkDirty;
            Grimoire.Opened += MarkDirty;
            Grimoire.Closed += MarkDirty;
        }

        private void OnDestroy()
        {
            if (interactor != null) interactor.InventoryChanged -= MarkDirty;
            if (inkSupply != null) inkSupply.Cartridges.Changed -= MarkDirty;
            Grimoire.Opened -= MarkDirty;
            Grimoire.Closed -= MarkDirty;
            if (root != null) Destroy(root.gameObject);
            if (flaskProp != null) Destroy(flaskProp.gameObject);
            for (int i = 0; i < owned.Count; i++) if (owned[i] != null) Destroy(owned[i]);
        }

        private void MarkDirty() => dirty = true;

        /// <summary>
        /// True si el Agarre de este cuadro es del cinturón (ya actuó o actuaría). Lo consulta el interactor antes de agarrar con el
        /// rayo; no depende del orden de ejecución entre los dos componentes.
        /// </summary>
        public bool ClaimsGrip()
        {
            if (claimedFrame == Time.frameCount) return true;
            if (input == null) return false;
            return (VrGrabInput.Down(input, false) && Resolve(false, out _, out _)) || (VrGrabInput.Down(input, true) && Resolve(true, out _, out _));
        }

        /// <summary>[VR manos] True si un Agarre de esa mano haria algo en el cinturon.</summary>
        public bool CanGrab(bool right) => input != null && Resolve(right, out _, out _);

        /// <summary>[VR manos] La yema del indice toca un frasco (del cinturon o sostenido con la otra mano): gasta un uso.</summary>
        public bool TryDipFinger(bool right, Vector3 tip, out InkKind kind)
        {
            kind = default;
            if (root == null || !root.gameObject.activeSelf || !placed || inkSupply == null || Time.unscaledTime < nextDipAt) return false;
            const float r2 = DipRadius * DipRadius;
            Vector3 mouth = Vector3.up * FlaskHalfHeight;
            int found = -1;
            if (flaskHand >= 0 && flaskHand != (right ? 1 : 0) && (tip - flaskProp.position - mouth).sqrMagnitude <= r2) found = (int)flaskKind;
            for (int k = 0; k < InkKinds && found < 0; k++)
                if (slotUsable[InkBase + k] && (tip - slotWorld[InkBase + k] - mouth).sqrMagnitude <= r2) found = k;
            if (found < 0) return false;
            nextDipAt = Time.unscaledTime + DipCooldown;
            return inkSupply.Cartridges.SetActive((InkKind)found) && inkSupply.Cartridges.TryUse(out kind);
        }

        // ---------------------------------------------------------------- armado

        private void Build()
        {
            root = new GameObject("VrInventoryBelt").transform;
            for (int i = 0; i < Hotbar; i++)
            {
                Transform pivot = Pivot(i, "Slot" + (i + 1), VrBeltMath.HotbarAngle(i), 0f);
                GameObject holder = Primitive(PrimitiveType.Cylinder, pivot, new Vector3(HolderSize, 0.004f, HolderSize), Cloth);
                // Disco casi horizontal, apenas inclinado hacia afuera: se ve de arriba al bajar la vista.
                holder.transform.localRotation = Quaternion.Euler(25f, 0f, 0f);
                holders[i] = holder.GetComponent<Renderer>();
                holderColors[i] = Cloth;

                GameObject icon = GameObject.CreatePrimitive(PrimitiveType.Quad);
                icon.name = "Icon" + (i + 1);
                RemoveCollider(icon);
                icon.transform.SetParent(root, false);
                icon.transform.localScale = Vector3.one * IconSize;
                var material = new Material(Shader.Find("Sprites/Default")) { name = "VrBeltIcon" };
                owned.Add(material);
                var rend = icon.GetComponent<Renderer>();
                rend.sharedMaterial = material;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
                icons[i] = icon.transform;
                iconMaterials[i] = material;
                slotUsable[i] = true;
            }
            for (int k = 0; k < InkKinds; k++)
            {
                Transform pivot = Pivot(InkBase + k, "Ink" + k, VrBeltMath.InkAngle(k), 0f);
                Primitive(PrimitiveType.Cylinder, pivot, new Vector3(FlaskWidth, FlaskHalfHeight, FlaskWidth), InkKindInfo.Color((InkKind)k));
                Primitive(PrimitiveType.Cylinder, pivot, new Vector3(FlaskWidth * 0.45f, 0.008f, FlaskWidth * 0.45f), Leather)
                    .transform.localPosition = new Vector3(0f, FlaskHalfHeight + 0.006f, 0f); // corcho
            }
            Transform bookPivot = Pivot(BookIndex, "Book", VrBeltMath.BookAngle, VrBeltMath.BookDrop);
            bookVisual = new GameObject("BookVisual");
            bookVisual.transform.SetParent(bookPivot, false);
            Primitive(PrimitiveType.Cube, bookVisual.transform, new Vector3(0.10f, 0.13f, 0.03f), BookCover);
            Primitive(PrimitiveType.Cube, bookVisual.transform, new Vector3(0.012f, 0.03f, 0.036f), Gold)
                .transform.localPosition = new Vector3(0.05f, 0f, 0f); // broche

            GameObject flask = Primitive(PrimitiveType.Cylinder, null, new Vector3(FlaskWidth, FlaskHalfHeight, FlaskWidth), Color.white);
            flask.name = "VrHeldFlask";
            flaskProp = flask.transform;
            flaskPropRenderer = flask.GetComponent<Renderer>();
            flask.SetActive(false);
        }

        private Transform Pivot(int index, string name, float angle, float drop)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(root, false);
            pivot.localPosition = VrBeltMath.SlotOffset(angle, drop);
            pivot.localRotation = Quaternion.Euler(0f, angle, 0f);
            pivots[index] = pivot;
            return pivot;
        }

        /// <summary>Primitiva sin collider (no estorba a la física ni al rayo) con material propio del color pedido.</summary>
        private GameObject Primitive(PrimitiveType type, Transform parent, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            RemoveCollider(go);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localScale = scale;
            var rend = go.GetComponent<Renderer>();
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // Material propio de Resources: el por defecto de CreatePrimitive sale magenta en la build de Quest (KI-178).
            Material material = RuntimeMaterials.Lit(color, "VrBelt");
            rend.sharedMaterial = material;
            owned.Add(material);
            return go;
        }

        private static void RemoveCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col == null) return;
            col.enabled = false;
            Destroy(col);
        }

        // ---------------------------------------------------------------- cuadro

        private void Update()
        {
            if (!PlatformDetector.IsVR || interactor == null || input == null || root == null) return;
            HandleHand(false);
            HandleHand(true);
            UpdateFlask();
            UpdateHover();
        }

        private void LateUpdate()
        {
            if (!PlatformDetector.IsVR || root == null) return;
            bool visible = input != null && input.Gate == InputGate.Full && !MainMenu.IsActive;
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            if (!visible) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            if (dirty) Refresh();

            Transform head = cam.transform;
            float headYaw = VrBeltMath.BodyYaw(head.forward, head.up);
            yaw = placed ? VrBeltMath.FollowYaw(yaw, headYaw, Time.unscaledDeltaTime) : headYaw;
            placed = true;
            Quaternion bodyRotation = Quaternion.Euler(0f, yaw, 0f);
            float feet = bodyCollider != null && bodyCollider.enabled ? bodyCollider.bounds.min.y : head.position.y - DefaultEyeHeight;
            // Anclado al cuello, no a los ojos: al bajar la vista para buscar una ranura el cinturón no se corre adelante ni abajo.
            root.SetPositionAndRotation(VrBeltMath.WaistCenter(head.position, head.rotation, feet), bodyRotation);

            for (int i = 0; i < SlotTotal; i++) slotWorld[i] = pivots[i].position;
            for (int i = 0; i < Hotbar; i++)
            {
                Vector3 p = slotWorld[i] + Vector3.up * IconLift;
                Vector3 away = p - head.position;
                if (away.sqrMagnitude < 1e-4f) continue;
                icons[i].SetPositionAndRotation(p, Quaternion.LookRotation(away, Vector3.up));
            }
            if (flaskHand >= 0)
            {
                Transform hand = interactor.VrHandTransform(flaskHand == 1);
                if (hand != null) flaskProp.SetPositionAndRotation(hand.position + Vector3.up * 0.02f, Quaternion.identity);
            }
        }

        /// <summary>Apariencia de las ranuras: solo cuando cambia el inventario, los cartuchos o el grimorio (eventos).</summary>
        private void Refresh()
        {
            dirty = false;
            bool belt = interactor.HasBelt;
            int heldSlot = interactor.HeldSlot;
            for (int i = 0; i < Hotbar; i++)
            {
                GameObject item = interactor.HotbarItem(i);
                Texture icon = item != null ? ItemIcons.Get(item) : null;
                iconMaterials[i].mainTexture = icon;
                IHudInfo info = item != null && icon == null ? item.GetComponentInParent<IHudInfo>(true) : null;
                iconMaterials[i].color = info != null ? info.HudColor : Color.white;
                // Lo que esta en la mano no se ve en la ranura (la ranura queda dorada: es de ahi).
                icons[i].gameObject.SetActive(item != null && heldSlot != i);
                holderColors[i] = heldSlot == i ? Gold : item == null ? Empty : belt ? Leather : Cloth;
                ApplyHoverScale(i);
            }

            int order = 0;
            for (int k = 0; k < InkKinds; k++)
            {
                bool has = inkSupply != null && inkSupply.Cartridges.CartridgeCount((InkKind)k) > 0;
                // El frasco que se sostiene no se ve en el cinturon.
                bool inHand = flaskHand >= 0 && (int)flaskKind == k;
                slotUsable[InkBase + k] = has && !inHand;
                Transform pivot = pivots[InkBase + k];
                pivot.gameObject.SetActive(has && !inHand);
                if (!has) continue;
                float angle = VrBeltMath.InkAngle(order++);
                pivot.localPosition = VrBeltMath.SlotOffset(angle);
                pivot.localRotation = Quaternion.Euler(0f, angle, 0f);
            }

            Grimoire book = Grimoire.Instance;
            slotUsable[BookIndex] = book != null;
            bookVisual.SetActive(book != null && !book.IsOpen);
        }

        // ---------------------------------------------------------------- Agarre

        private void HandleHand(bool right)
        {
            int h = right ? 1 : 0;
            if (held[h] != Held.None)
            {
                // Gatillo con mandos, gesto de agarre con manos (agarre17: el mismo boton para el mundo y el cinturon).
                bool up = VrGrabInput.Up(input, right);
                bool lost = input.Gate == InputGate.Full && !VrGrabInput.Held(input, right);
                if (up || lost) ReleaseHeld(right);
                return;
            }
            bool down = VrGrabInput.Down(input, right);
            if (!down) return;
            if (!Resolve(right, out BeltAction action, out int slot)) { ExplainRefusal(right); return; }
            claimedFrame = Time.frameCount;
            Perform(right, action, slot);
        }

        /// <summary>
        /// Agarre junto a un frasco o al grimorio con esa mano ocupada: no hace nada (la pluma va en la otra mano), pero se dice por
        /// qué; si no, parece que el cinturón no anda.
        /// </summary>
        private void ExplainRefusal(bool right)
        {
            if (root == null || !root.gameObject.activeSelf || !placed || input.Gate != InputGate.Full || held[right ? 1 : 0] != Held.None) return;
            Transform hand = interactor.VrHandTransform(right);
            if (hand == null) return;
            int nearest = VrBeltMath.Nearest(hand.position, slotWorld, slotUsable, SlotTotal, VrBeltMath.GrabRadius);
            if (nearest < InkBase) return;
            bool busy = (interactor.MainItem != null && interactor.VrMainIsRight == right) || interactor.VrHandHoldsOther(right);
            if (busy) Hud.Notify("vrbelt", nearest == BookIndex ? "El grimorio se saca con la mano libre" : "El frasco se saca con la mano libre (la pluma va en la otra)", 2f);
        }

        /// <summary>Qué haría un Agarre de esa mano ahora (sin hacerlo). False si no le toca al cinturón.</summary>
        private bool Resolve(bool right, out BeltAction action, out int slot)
        {
            action = BeltAction.None;
            slot = -1;
            if (root == null || !root.gameObject.activeSelf || input.Gate != InputGate.Full || !placed) return false;
            if (held[right ? 1 : 0] != Held.None) return false;
            Transform hand = interactor.VrHandTransform(right);
            if (hand == null) return false;
            Vector3 p = hand.position;
            bool holdsMain = interactor.MainItem != null && interactor.VrMainIsRight == right;
            bool holdsOther = interactor.VrHandHoldsOther(right);

            int nearest = VrBeltMath.Nearest(p, slotWorld, slotUsable, SlotTotal, VrBeltMath.GrabRadius);
            if (nearest >= InkBase)
            {
                // Frascos y grimorio: con la mano libre (la pluma va en la otra para mojarla).
                if (!holdsMain && !holdsOther)
                {
                    action = nearest == BookIndex ? BeltAction.Book : BeltAction.Flask;
                    slot = nearest;
                    return true;
                }
                // Con la mano ocupada el frasco no cuenta: que no tape la ranura de al lado (guardar la herramienta).
                nearest = VrBeltMath.Nearest(p, slotWorld, slotUsable, Hotbar, VrBeltMath.GrabRadius);
            }
            bool nearBelt = VrBeltMath.Nearest(p, slotWorld, slotUsable, Hotbar, VrBeltMath.StowRadius) >= 0;
            bool slotHasItem = nearest >= 0 && interactor.HotbarItem(nearest) != null;
            switch (VrBeltMath.Decide(nearest, slotHasItem, holdsMain, interactor.HeldSlot, holdsOther, nearBelt))
            {
                case VrBeltMath.GrabAction.Equip: action = BeltAction.Equip; slot = nearest; return true;
                case VrBeltMath.GrabAction.Stow: action = BeltAction.Stow; return true;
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
                    interactor.StowMainToSlot();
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
            }
        }

        private void TakeFlask(bool right, InkKind kind)
        {
            held[right ? 1 : 0] = Held.Flask;
            flaskHand = right ? 1 : 0;
            flaskKind = kind;
            flaskPropRenderer.sharedMaterial.color = InkKindInfo.Color(kind);
            flaskProp.gameObject.SetActive(true);
            if (inkSupply != null) inkSupply.Cartridges.SetActive(kind);
            nextDipAt = 0f;
            dirty = true;
            Hud.Notify("inkinfo", $"Frasco de tinta {InkKindInfo.DisplayName(kind)}: mojá la punta de la pluma", 2.5f);
        }

        private void ReleaseHeld(bool right)
        {
            int h = right ? 1 : 0;
            Held what = held[h];
            held[h] = Held.None;
            if (what == Held.Flask)
            {
                flaskHand = -1;
                flaskProp.gameObject.SetActive(false);
                dirty = true;
                return;
            }
            if (what != Held.Book) return;
            Grimoire book = Grimoire.Instance;
            if (book == null || !book.IsInHand) return;
            Transform hand = interactor.VrHandTransform(right);
            // Soltado junto a la cintura: vuelve al cinturon (se cierra). Si no, queda flotando abierto.
            bool atBelt = hand != null && (hand.position - slotWorld[BookIndex]).sqrMagnitude <= VrBeltMath.StowRadius * VrBeltMath.StowRadius;
            book.ReleaseFromHand(atBelt);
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
            Vector3 mouth = flaskProp.position + Vector3.up * FlaskHalfHeight;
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
        /// Se resalta lo que haría el Agarre de cada mano (la misma cuenta que al apretarlo): la ranura a sacar o, con la herramienta
        /// en la mano, la ranura donde se guarda. Se agranda, se aclara y la mano vibra al llegar. Si no se resalta nada, el Agarre
        /// no es del cinturón.
        /// </summary>
        private void UpdateHover()
        {
            for (int h = 0; h < 2; h++)
            {
                bool right = h == 1;
                int next = -1;
                if (Resolve(right, out BeltAction action, out int slot))
                    next = action == BeltAction.Equip ? VrBeltMath.HoverSlot(VrBeltMath.GrabAction.Equip, slot, interactor.HeldSlot)
                        : action == BeltAction.Stow ? VrBeltMath.HoverSlot(VrBeltMath.GrabAction.Stow, slot, interactor.HeldSlot)
                        : slot;
                if (next == hover[h]) continue;
                int previous = hover[h];
                hover[h] = next;
                ApplyHoverScale(previous);
                ApplyHoverScale(next);
                if (next >= 0) Haptics.Pulse(right ? HandType.Right : HandType.Left, HoverPulse, HoverPulseTime);
            }
        }

        private void ApplyHoverScale(int slot)
        {
            if (slot < 0) return;
            bool on = hover[0] == slot || hover[1] == slot;
            float s = on ? HoverScale : 1f;
            pivots[slot].localScale = new Vector3(s, s, s);
            if (slot >= Hotbar) return;
            icons[slot].localScale = Vector3.one * (IconSize * s);
            holders[slot].sharedMaterial.color = on ? Color.Lerp(holderColors[slot], Color.white, HoverLighten) : holderColors[slot];
        }
    }
}
