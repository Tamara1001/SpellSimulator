using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using SpellSimulator.Core;
using SpellSimulator.UI;

namespace SpellSimulator.Net
{
    /// <summary>
    /// Cartel de la sala («Sala CODIGO · N jugadores») y HUD del duelo (ronda, marcador, vidas, tinta, cuenta atras) en UI Toolkit
    /// (PVP-14). Se cuelga del <c>UIDocument</c> de la HUD, que comparte el PanelSettings con <c>VrUiPanel</c>: asi se ve igual en PC,
    /// WebGL y en el panel flotante de VR. Los textos se rearman solo cuando cambian; nada se aloca por frame.
    /// </summary>
    public sealed class NetHud : MonoBehaviour
    {
        private static readonly Color Ink = new Color(1f, 0.95f, 0.8f);

        private HudController hud;
        private VisualElement overlay, duelBox, centerBox;
        // multiplayer6: el código de sala ya no queda fijo arriba a la derecha (molestaba). Se ve en la lista (J), en el grimorio y en un aviso
        // al entrar a la sala.
        private Label headLabel, centerLabel;
        private VisualElement lifeMine, lifeRival, inkBar, inkTrack;
        private int roomPlayers = -1;
        private string roomCode = "";
        private NetDuel.HudState state;
        private int shownSignature = int.MinValue;
        private bool duelShown, centerShown, spectatorShown;
        private float shownMine = -1f, shownRival = -1f, shownInk = -1f;

        // Lista de jugadores (PC: tecla J). En VR va en el grimorio (página «Jugadores»): el panel flotante no tiene teclado.
        private const float RosterRefresh = 0.5f;
        private VisualElement rosterBox;
        private Label rosterLabel;
        private bool rosterOpen, rosterShown;
        private float rosterRefreshAt;
        private string rosterText = "";
        private readonly List<PlayerRosterEntry> roster = new List<PlayerRosterEntry>(8);

        private void OnDisable() => Detach();

        private void Detach()
        {
            if (overlay != null && overlay.parent != null) overlay.RemoveFromHierarchy();
            overlay = null;
        }

        private void Update()
        {
            NetSession s = NetSession.Exists ? NetSession.Instance : null;
            bool visible = s != null && s.IsConnected && !UI.MainMenu.IsActive;
            if (!visible)
            {
                if (overlay != null) overlay.style.display = DisplayStyle.None;
                return;
            }
            if (!EnsureBuilt()) return;
            overlay.style.display = DisplayStyle.Flex;

            int players = PlayerRegistry.Count;
            bool vr = Player.PlatformDetector.IsVR;
            if (s.JoinCode != roomCode)
            {
                roomCode = s.JoinCode;
                if (!string.IsNullOrEmpty(roomCode))
                    Player.Hud.Notify("net.room", "Sala " + RoomCodeMath.Display(roomCode) + (vr ? ".\nJugadores y código: grimorio, «Jugadores»." : ".\nJ: jugadores y código de la sala."), 6f);
                rosterRefreshAt = 0f;
            }
            if (players != roomPlayers)
            {
                roomPlayers = players;
                rosterRefreshAt = 0f; // alguien entró o salió: la lista se rearma ya
            }
            UpdateRoster(vr);

            NetDuel duel = NetDuel.Active;
            if (duel != null) duel.GetHudState(ref state); else state.Visible = false;
            SetDisplay(duelBox, ref duelShown, state.Visible);
            if (!state.Visible) return;

            if (state.Signature != shownSignature)
            {
                shownSignature = state.Signature;
                headLabel.text = state.Head;
                bool hasCenter = state.Center != null;
                if (hasCenter) centerLabel.text = state.Center;
                SetDisplay(centerBox, ref centerShown, hasCenter);
            }
            if (state.Spectator != spectatorShown)
            {
                spectatorShown = state.Spectator;
                inkTrack.style.display = state.Spectator ? DisplayStyle.None : DisplayStyle.Flex;
            }
            SetBar(lifeMine, ref shownMine, state.LifeMine);
            SetBar(lifeRival, ref shownRival, state.LifeRival);
            SetBar(inkBar, ref shownInk, state.Ink);
        }

        /// <summary>PC: J abre y cierra la lista de jugadores (no mientras se escribe un nombre en el grimorio). Se rearma cada medio segundo.</summary>
        private void UpdateRoster(bool vr)
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            Learning.Grimoire book = Learning.Grimoire.Instance;
            if (!vr && keyboard != null && keyboard.jKey.wasPressedThisFrame && (book == null || !book.IsTyping))
            {
                rosterOpen = !rosterOpen;
                rosterRefreshAt = 0f;
            }
            bool show = rosterOpen && !vr && PlayerRoster.Available;
            SetDisplay(rosterBox, ref rosterShown, show);
            if (!show || Time.unscaledTime < rosterRefreshAt) return;
            rosterRefreshAt = Time.unscaledTime + RosterRefresh;
            PlayerRoster.Fill(roster);
            string text = PlayerRoster.Header(roster.Count) + "\n" + PlayerListMath.Text(roster, false);
            if (text == rosterText) return;
            rosterText = text;
            rosterLabel.text = text;
        }

        private static void SetDisplay(VisualElement e, ref bool shown, bool want)
        {
            if (shown == want) return;
            shown = want;
            e.style.display = want ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private static void SetBar(VisualElement fill, ref float shown, float value)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Abs(value - shown) < 0.002f) return;
            shown = value;
            fill.style.width = Length.Percent(value * 100f);
        }

        /// <summary>Arma el cartel una vez. UIDocument rehace su arbol al reactivarse: si el overlay quedo suelto se vuelve a armar.</summary>
        private bool EnsureBuilt()
        {
            if (overlay != null && overlay.parent != null) return true;
            if (hud == null) hud = FindFirstObjectByType<HudController>();
            if (hud == null) return false;
            var doc = hud.GetComponent<UIDocument>();
            VisualElement root = doc != null ? doc.rootVisualElement : null;
            if (root == null) return false;

            overlay = Box("net-hud", root);
            overlay.pickingMode = PickingMode.Ignore;
            overlay.style.position = Position.Absolute;
            overlay.style.left = 0; overlay.style.right = 0; overlay.style.top = 0; overlay.style.bottom = 0;

            rosterBox = Box("net-roster", overlay);
            rosterBox.style.position = Position.Absolute;
            rosterBox.style.right = 14; rosterBox.style.top = 10;
            rosterBox.style.backgroundColor = new Color(0.08f, 0.05f, 0.12f, 0.72f);
            rosterBox.style.paddingLeft = 10; rosterBox.style.paddingRight = 10; rosterBox.style.paddingTop = 6; rosterBox.style.paddingBottom = 6;
            rosterBox.style.borderTopLeftRadius = 6; rosterBox.style.borderTopRightRadius = 6;
            rosterBox.style.borderBottomLeftRadius = 6; rosterBox.style.borderBottomRightRadius = 6;
            rosterLabel = Text(rosterBox, 15, TextAnchor.UpperLeft);

            duelBox = Box("net-duel", overlay);
            duelBox.style.position = Position.Absolute;
            duelBox.style.left = 0; duelBox.style.right = 0; duelBox.style.top = 6;
            duelBox.style.alignItems = Align.Center;
            headLabel = Text(duelBox, 22, TextAnchor.UpperCenter);
            VisualElement bars = Box("net-bars", duelBox);
            bars.style.marginTop = 4;
            VisualElement row = Box("net-lives", bars);
            row.style.flexDirection = FlexDirection.Row;
            lifeMine = Bar(row, new Color(0.3f, 0.85f, 0.4f), 240, 14, 0, out _);
            lifeRival = Bar(row, new Color(0.9f, 0.35f, 0.3f), 240, 14, 20, out _);
            inkBar = Bar(bars, new Color(0.35f, 0.55f, 1f), 240, 8, 0, out inkTrack);
            inkTrack.style.marginTop = 4;

            centerBox = Box("net-center", overlay);
            centerBox.style.position = Position.Absolute;
            centerBox.style.left = 0; centerBox.style.right = 0; centerBox.style.top = new StyleLength(Length.Percent(28f));
            centerBox.style.alignItems = Align.Center;
            centerLabel = Text(centerBox, 64, TextAnchor.MiddleCenter);

            // Se fuerza el repintado de todo en el proximo Update.
            roomPlayers = -1; shownSignature = int.MinValue;
            duelShown = centerShown = spectatorShown = true;
            rosterShown = true; rosterText = ""; rosterRefreshAt = 0f;
            shownMine = shownRival = shownInk = -1f;
            return true;
        }

        private static VisualElement Box(string name, VisualElement parent)
        {
            var e = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
            parent.Add(e);
            return e;
        }

        private static Label Text(VisualElement parent, int size, TextAnchor anchor)
        {
            var l = new Label { pickingMode = PickingMode.Ignore };
            l.style.fontSize = size;
            l.style.unityFontStyleAndWeight = FontStyle.Bold;
            l.style.unityTextAlign = anchor;
            l.style.color = Ink;
            l.style.unityTextOutlineColor = new Color(0f, 0f, 0f, 0.85f);
            l.style.unityTextOutlineWidth = 1.5f;
            parent.Add(l);
            return l;
        }

        private static VisualElement Bar(VisualElement parent, Color color, float width, float height, float gap, out VisualElement track)
        {
            track = Box("net-bar", parent);
            track.style.width = width; track.style.height = height;
            track.style.marginLeft = gap;
            track.style.backgroundColor = new Color(0f, 0f, 0f, 0.6f);
            track.style.paddingLeft = 2; track.style.paddingRight = 2; track.style.paddingTop = 2; track.style.paddingBottom = 2;
            var fill = Box("net-fill", track);
            fill.style.height = Length.Percent(100f);
            fill.style.width = Length.Percent(100f);
            fill.style.backgroundColor = color;
            return fill;
        }
    }
}
