using System;
using System.Collections.Generic;
using System.Text;
using SpellSimulator.Core;
using SpellSimulator.Interfaces;
using SpellSimulator.Learning;
using SpellSimulator.UI;
using TMPro;
using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] UI pegada a lo que describe, en vez de un panel delante de la cara (bug A de la build del 2026-12-07):
    /// <list type="bullet">
    /// <item><b>Pista junto a lo apuntado:</b> en la punta del rayo, un poco hacia los ojos, «[ícono del agarre] Agarrar» (las pistas de
    /// <see cref="PlayerInteractor.HoverHints"/> pasadas a botones del mando). Crece con la distancia para verse siempre igual.</item>
    /// <item><b>Cartel de cada mano:</b> al costado de afuera del mando. La mano principal dice la herramienta (nombre, tinta, tamaño);
    /// la otra, lo que sostiene. Abajo, los renglones de la chuleta de controles que todavía no se aprendieron
    /// (<see cref="ControlHintMath.BuildRows"/>, Docs/CONTROLES_ARRANQUE_PLAN.md). Se ve solo si la mano está a la vista.</item>
    /// </list>
    /// El HUD de UI Toolkit deja de dibujar en VR la pista del centro y el panel de contexto (HudController). Se crea solo al cargar
    /// la primera escena, junto con <see cref="ControlHintTracker"/>; en PC no dibuja nada. Por frame solo mueve; los textos se rearman
    /// cuando cambia lo que dicen.
    /// </summary>
    public sealed class VrWorldHud : MonoBehaviour
    {
        // avisos25: tamaños que llegan a 0,9° de altura de x a su distancia de lectura (VrTextMath; antes 0,14 y 0,13).
        private const float HintFont = VrTextMath.HintFont, CardFont = VrTextMath.HandCardFont;
        private const float LowInk = 0.2f;
        private const float DrawingAlpha = 0.35f;
        private const float FindPeriod = 1f;

        private static VrWorldHud instance;
        private static readonly Func<PlayerAction, bool> Learned = a => ControlHintProgress.IsLearned(a);

        private PlayerInteractor interactor;
        private PlayerInputReader input;
        private float findTimer;
        private VrWorldLabel hint;
        private readonly Hand[] hands = new Hand[2];
        private readonly List<SheetRow> rows = new List<SheetRow>(ControlHintMath.MaxRows);
        private readonly StringBuilder sb = new StringBuilder(256);
        private bool built;
        // paneles24: rectángulos ya ocupados en la vista (tarjetas de muñeca y palma, carteles puestos), de más a menos prioridad.
        private readonly Rect[] taken = new Rect[16];
        private int takenCount;
        private const int HandCardOrder = 2, HintOrder = 3;

        /// <summary>Lo que muestra cada cartel de mano (para rearmar el texto solo si cambia).</summary>
        private sealed class Hand
        {
            public VrWorldLabel Card;
            public GameObject Item;
            public int Ink = int.MinValue, Width = -1, RowMask = -1;
            public InkKind Kind;
            public bool Hands;
        }

        /// <summary>
        /// La UI de la muñeca / palma de esa mano está abierta (la pone vr-manos desde VrWristHotbar): el cartel de esa mano se esconde
        /// para no pisarla. Null = no se sabe (se muestra igual).
        /// </summary>
        public static Func<bool, bool> WristOpen;

        /// <summary>Texto de la pista que se ve ahora (harness), o vacío.</summary>
        public static string HintText { get; private set; } = "";
        /// <summary>Texto del cartel de cada mano que se ve ahora (harness), o vacío.</summary>
        public static string CardText(bool right) => instance != null && instance.hands[right ? 0 : 1] != null && instance.hands[right ? 0 : 1].Card.Visible
            ? instance.cardTexts[right ? 0 : 1] : "";
        private readonly string[] cardTexts = { "", "" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("VrWorldHud");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<VrWorldHud>();
            go.AddComponent<ControlHintTracker>();
        }

        private void OnEnable() => ControlHintProgress.Changed += MarkRows;
        private void OnDisable() => ControlHintProgress.Changed -= MarkRows;

        private void MarkRows()
        {
            for (int i = 0; i < hands.Length; i++) if (hands[i] != null) hands[i].RowMask = -1;
        }

        private void Build()
        {
            built = true;
            hint = new VrWorldLabel("VrHoverHint", HintFont, TextAlignmentOptions.Center, new Vector2(0.5f, 0f));
            hands[0] = new Hand { Card = new VrWorldLabel("VrHandCardR", CardFont, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f)) };
            hands[1] = new Hand { Card = new VrWorldLabel("VrHandCardL", CardFont, TextAlignmentOptions.TopRight, new Vector2(1f, 1f)) };
            hint.SetDrawOrder(HintOrder);
            hands[0].Card.SetDrawOrder(HandCardOrder);
            hands[1].Card.SetDrawOrder(HandCardOrder);
        }

        private bool Resolve()
        {
            if (interactor != null && input != null) return true;
            findTimer -= Time.unscaledDeltaTime;
            if (findTimer > 0f) return false;
            findTimer = FindPeriod;
            interactor = VrWorldHud.FindLocalInteractor();
            input = interactor != null ? interactor.GetComponent<PlayerInputReader>() : null;
            return interactor != null && input != null;
        }

        /// <summary>El PlayerInteractor del jugador local (en red hay otros jugadores en la escena); si no hay registro, el primero.</summary>
        internal static PlayerInteractor FindLocalInteractor()
        {
            IPlayerContext local = PlayerRegistry.Local;
            PlayerInteractor found = local != null && local.Root != null ? local.Root.GetComponentInChildren<PlayerInteractor>() : null;
            return found != null ? found : FindFirstObjectByType<PlayerInteractor>();
        }

        private void LateUpdate()
        {
            if (!PlatformDetector.IsVR) { if (built) HideAll(); return; }
            if (!Resolve()) { if (built) HideAll(); return; }
            Camera cam = Camera.main;
            if (cam == null) { if (built) HideAll(); return; }
            if (!built) Build();

            Grimoire book = Grimoire.Instance;
            bool hidden = MainMenu.IsActive || BookReaderUI.IsOpen || (book != null && book.IsFullscreen) || FocusMode.Active;
            if (hidden) { HideAll(); return; }

            Transform head = cam.transform;
            Vector3 eye = head.position;
            UpdateHint(eye, head.forward);

            SheetContext ctx = Context();
            UpdateHand(true, ctx, head, eye);
            UpdateHand(false, ctx, head, eye);
            Layout(head);
        }

        // ---------------------------------------------------------------- que no se pisen (paneles24)

        /// <summary>
        /// Prioridades: las tarjetas de la muñeca y la palma (barra de objetos, botones, ayuda) mandan; después el cartel de la mano
        /// derecha, el de la izquierda y por último la pista de lo apuntado. Cada uno, si pisa algo de más prioridad, se corre al costado
        /// libre más cercano (<see cref="TooltipLayoutMath.Resolve"/>) o, si no hay lugar cerca, se oculta.
        /// </summary>
        private void Layout(Transform head)
        {
            takenCount = 0;
            for (int i = 0; i < VrCard.All.Count && takenCount < taken.Length; i++)
            {
                VrCard card = VrCard.All[i];
                if (card != null && card.Visible && CardViewRect(card.Transform, head, out Rect r)) taken[takenCount++] = r;
            }
            Fit(hands[0].Card, head, false);
            Fit(hands[1].Card, head, false);
            Fit(hint, head, true);
        }

        private void Fit(VrWorldLabel label, Transform head, bool isHint)
        {
            if (label == null || !label.Visible || !label.TryViewRect(head, out Rect r, out float depth)) return;
            if (!TooltipLayoutMath.Resolve(r, taken, takenCount, TooltipLayoutMath.Gap, TooltipLayoutMath.MaxShift, out Vector2 shift))
            {
                label.SetVisible(false);
                if (isHint) HintText = "";
                return;
            }
            if (shift != Vector2.zero)
            {
                label.Nudge((head.right * shift.x + head.up * shift.y) * depth);
                r.position += shift;
            }
            if (takenCount < taken.Length) taken[takenCount++] = r;
        }

        /// <summary>Rectángulo de un cuadro (Quad de 1×1 escalado) en el plano de la vista a 1 m; false si queda detrás.</summary>
        private static bool CardViewRect(Transform quad, Transform head, out Rect view)
        {
            view = default;
            float xMin = float.PositiveInfinity, yMin = float.PositiveInfinity, xMax = float.NegativeInfinity, yMax = float.NegativeInfinity;
            for (int i = 0; i < 4; i++)
            {
                Vector3 world = quad.TransformPoint((i & 1) == 0 ? -0.5f : 0.5f, (i & 2) == 0 ? -0.5f : 0.5f, 0f);
                if (!TooltipLayoutMath.ToView(head.InverseTransformPoint(world), out Vector2 v)) return false;
                xMin = Mathf.Min(xMin, v.x); xMax = Mathf.Max(xMax, v.x);
                yMin = Mathf.Min(yMin, v.y); yMax = Mathf.Max(yMax, v.y);
            }
            view = Rect.MinMaxRect(xMin, yMin, xMax, yMax);
            return true;
        }

        // ---------------------------------------------------------------- pista junto a lo apuntado

        private void UpdateHint(Vector3 eye, Vector3 forward)
        {
            // Salen cuando el jugador se frena mirando lo mismo (ShownHoverHints, tooltips13).
            string hints = interactor.ShownHoverHints;
            if (string.IsNullOrEmpty(hints)) { hint.SetVisible(false); HintText = ""; return; }
            string text = VrWorldHudMath.ToGlyphs(hints, !PlatformDetector.HandsActive);
            if (text.Length == 0) { hint.SetVisible(false); HintText = ""; return; }
            hint.SetText(text);
            HintText = text;
            Vector3 point = interactor.HoverPoint;
            Vector3 toEye = eye - point;
            float distance = toEye.magnitude;
            float scale = VrWorldHudMath.ScaleFor(distance);
            Vector3 position = point + toEye * VrWorldHudMath.HintTowardEyes + Vector3.up * (VrWorldHudMath.HintLift * scale);
            hint.Place(position, eye, forward, scale);
            hint.SetAlpha(1f);
            hint.SetVisible(true);
        }

        // ---------------------------------------------------------------- cartel de cada mano

        private SheetContext Context()
        {
            GameObject main = interactor.MainItem;
            var ctx = new SheetContext { MainRight = input.VrMainRight };
            if (main != null)
            {
                ctx.HasTool = main.TryGetComponent(out World.PhysicalTool _);
                ctx.HasWidth = main.TryGetComponent(out IWidthSelectable w) && w.WidthCount > 1;
                ctx.InkEmpty = main.TryGetComponent(out IInkUser ink) && ink.UsesInk && ink.Ink != null && ink.Ink.IsEmpty;
                ctx.CanSwitchOrThrow = true;
            }
            else
            {
                int items = 0;
                for (int i = 0; i < interactor.SlotCount; i++) if (interactor.HotbarItem(i) != null) items++;
                ctx.CanSwitchOrThrow = items > 0;
            }
            ctx.DrewOnce = ControlHintProgress.Uses(PlayerAction.Draw, ControlHintProgress.CurrentDevice) > 0;
            return ctx;
        }

        private void UpdateHand(bool right, SheetContext ctx, Transform head, Vector3 eye)
        {
            Hand h = hands[right ? 0 : 1];
            Transform hand = interactor.VrHandTransform(right);
            bool mainHand = right == ctx.MainRight;
            // La barra de la muñeca abierta en esa mano manda: el cartel se esconde para no pisarla.
            if (hand == null || (WristOpen != null && WristOpen(right)) || !InView(hand.position, eye, head.forward))
            {
                h.Card.SetVisible(false);
                return;
            }

            GameObject item = interactor.VrHandHoldsOther(right) ? interactor.SecondaryItem : mainHand ? interactor.MainItem : null;
            bool handsMode = PlatformDetector.HandsActive;
            if (handsMode) ControlHintMath.BuildHandRows(right, ctx, Learned, rows);
            else ControlHintMath.BuildRows(right, ctx, Learned, rows);
            int mask = 0;
            for (int i = 0; i < rows.Count; i++) mask |= 1 << (int)rows[i].Action;

            int ink = -1, width = -1;
            InkKind kind = InkKind.Normal;
            IInkUser inkUser = null;
            IWidthSelectable widths = null;
            if (item != null && item.TryGetComponent(out inkUser) && inkUser.UsesInk && inkUser.Ink != null)
            {
                ink = Mathf.Clamp(Mathf.RoundToInt(inkUser.Ink.Fraction * 100f), 0, 100);
                kind = inkUser.LoadedInk;
            }
            // La goma ya no cambia de tamaño en VR (manos3): el cartel no lo muestra (width queda en -1).

            if (!ReferenceEquals(item, h.Item) || ink != h.Ink || kind != h.Kind || width != h.Width || mask != h.RowMask || handsMode != h.Hands)
            {
                h.Item = item;
                h.Ink = ink;
                h.Kind = kind;
                h.Width = width;
                h.RowMask = mask;
                h.Hands = handsMode;
                string name = null;
                if (item != null)
                {
                    IHudInfo info = item.GetComponentInParent<IHudInfo>(true);
                    name = info != null ? info.HudName : HudText.PrettyName(item.name);
                }
                string inkLine = ink < 0 ? null
                    : VrWorldHudMath.InkLine(kind == InkKind.Normal ? "Tinta" : InkKindInfo.DisplayName(kind), ink, ink < LowInk * 100f);
                string widthLine = width < 0 ? null : VrWorldHudMath.WidthLine(width, widths.WidthCount);
                string text = VrWorldHudMath.CardText(name, inkLine, widthLine, rows, sb);
                cardTexts[right ? 0 : 1] = text;
                h.Card.SetText(text);
            }
            if (cardTexts[right ? 0 : 1].Length == 0) { h.Card.SetVisible(false); return; }

            // Al costado de afuera del mando (la derecha a la derecha), un poco abajo: el aviso de botón sale arriba de la mano.
            Vector3 side = head.right;
            side.y = 0f;
            if (side.sqrMagnitude < 0.0001f) side = Vector3.right;
            side.Normalize();
            Vector3 position = hand.position + side * (right ? VrWorldHudMath.CardOutward : -VrWorldHudMath.CardOutward)
                + Vector3.down * VrWorldHudMath.CardDrop;
            h.Card.Place(position, eye, head.forward, 1f);
            // Mientras dibuja, el cartel de la herramienta se aclara para no distraer.
            h.Card.SetAlpha(mainHand && input.IsUsingTool ? DrawingAlpha : 1f);
            h.Card.SetVisible(true);
        }

        private static bool InView(Vector3 point, Vector3 eye, Vector3 forward)
        {
            Vector3 to = point - eye;
            if (to.sqrMagnitude < 0.0025f) return false;
            return Vector3.Angle(forward, to) <= VrWorldHudMath.HandViewAngle;
        }

        private void HideAll()
        {
            if (hint != null) hint.SetVisible(false);
            HintText = "";
            for (int i = 0; i < hands.Length; i++) if (hands[i] != null) hands[i].Card.SetVisible(false);
        }

        private void OnDestroy()
        {
            hint?.Destroy();
            for (int i = 0; i < hands.Length; i++) hands[i]?.Card.Destroy();
            if (instance == this) instance = null;
        }
    }
}
