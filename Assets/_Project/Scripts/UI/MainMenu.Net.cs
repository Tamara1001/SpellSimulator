using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using SpellSimulator.Net;
using SpellSimulator.Player;

namespace SpellSimulator.UI
{
    /// <summary>
    /// Parte multijugador del menu principal (F1 de MULTIPLAYER_PLAN): hoja con el nombre, "Crear sala" (muestra el codigo para compartir)
    /// y "Unirse" con un codigo. Al conectar entra directo al juego. Si ya hay sala, la hoja ofrece salir de ella.
    /// Buscador (Tamara, 2026-12-08): la hoja lista las salas abiertas para elegir una; nunca se entra a una sala al azar.
    /// En VR, apuntar a un campo de texto abre el teclado del sistema del Quest (TouchScreenKeyboard; el manifest lo habilita
    /// QuestKeyboardManifest).
    /// </summary>
    public partial class MainMenu
    {
        private VisualElement netPanel;
        private Button multiplayer, netHost, netJoin, netLeave, netBack, netReconnect;
        private TextField netName, netCode;
        private Toggle netInk;
        private Label netStatus, multiplayerSub;
        private float netRevealAt = -1f, netHideAt = -1f;
        private bool netBusy;
        private bool duelIntent; // la hoja se abrio desde "Modo Duelo": la sala que se cree es un duelo
        private bool netStarted; // el usuario apreto Crear sala / Unirse: al conectar se entra solo al juego

        // Buscador de salas: botones fijos que se reusan (asi el puntero de VR los encuentra en la tabla de acciones del menu).
        private const int RoomSlots = 5;
        private const float RoomRefreshSeconds = 6f;
        private Label roomsTitle;
        private Button roomsRefresh;
        private readonly Button[] roomButtons = new Button[RoomSlots];
        private readonly string[] roomIds = new string[RoomSlots];
        private bool roomsBusy;
        private float roomsRefreshAt = -1f;

        // Teclado del sistema (VR): el campo que se esta escribiendo.
        private TouchScreenKeyboard keyboard;
        private TextField keyboardField;

        private void BindNet()
        {
            netPanel = menu.Q("net-panel");
            multiplayer = menu.Q<Button>("multiplayer");
            multiplayerSub = menu.Q<Label>("multiplayer-sub");
            netHost = menu.Q<Button>("net-host");
            netJoin = menu.Q<Button>("net-join");
            netLeave = menu.Q<Button>("net-leave");
            netBack = menu.Q<Button>("net-back");
            netReconnect = menu.Q<Button>("net-reconnect");
            netName = menu.Q<TextField>("net-name");
            netInk = menu.Q<Toggle>("net-ink");
            netCode = menu.Q<TextField>("net-code");
            netStatus = menu.Q<Label>("net-status");

            On(multiplayer, () => { duelIntent = false; OpenNet(); });
            On(netBack, CloseNet);
            if (netInk != null) netInk.RegisterValueChangedCallback(e => NetCast.CoopInk = e.newValue);
            On(netHost, HostClicked);
            On(netJoin, JoinClicked);
            On(netLeave, LeaveClicked);
            On(netReconnect, ReconnectClicked);
            menu.Q("net-backdrop").RegisterCallback<ClickEvent>(_ => CloseNet());
            netCode.RegisterValueChangedCallback(e =>
            {
                string up = e.newValue.ToUpperInvariant();
                if (up != e.newValue) netCode.SetValueWithoutNotify(up);
            });
            foreach (var b in new[] { netHost, netJoin, netLeave, netBack, netReconnect })
                b.RegisterCallback<PointerEnterEvent>(_ => { if (b.enabledSelf) b.Focus(); });
            BuildRoomList();
            // VR: el puntero manda PointerDown al campo; ahi se abre el teclado del sistema (en el Quest no aparece solo).
            netName.RegisterCallback<PointerDownEvent>(_ => OpenKeyboard(netName), TrickleDown.TrickleDown);
            netCode.RegisterCallback<PointerDownEvent>(_ => OpenKeyboard(netCode), TrickleDown.TrickleDown);
        }

        /// <summary>Arma en la hoja, debajo de «Crear sala», el titulo «Salas abiertas», «Buscar salas» y los botones de las salas.</summary>
        private void BuildRoomList()
        {
            VisualElement sheet = netHost != null ? netHost.parent : null;
            if (sheet == null) return;
            int at = sheet.IndexOf(netHost) + 1;
            roomsTitle = new Label("Salas abiertas");
            roomsTitle.AddToClassList("mm-net-or");
            sheet.Insert(at++, roomsTitle);
            for (int i = 0; i < RoomSlots; i++)
            {
                int slot = i;
                var b = new Button { name = "net-room-" + i, text = "" };
                b.AddToClassList("mm-back");
                b.AddToClassList("mm-net-action");
                b.style.display = DisplayStyle.None;
                b.RegisterCallback<PointerEnterEvent>(_ => { if (b.enabledSelf) b.Focus(); });
                On(b, () => RoomClicked(slot));
                sheet.Insert(at++, b);
                roomButtons[i] = b;
            }
            roomsRefresh = new Button { name = "net-rooms-refresh", text = "Buscar salas" };
            roomsRefresh.AddToClassList("mm-back");
            roomsRefresh.AddToClassList("mm-net-action");
            roomsRefresh.RegisterCallback<PointerEnterEvent>(_ => { if (roomsRefresh.enabledSelf) roomsRefresh.Focus(); });
            On(roomsRefresh, RefreshRooms);
            sheet.Insert(at, roomsRefresh);
        }

        /// <summary>Pide la lista de salas abiertas y la muestra (la mas nueva primero). No entra a ninguna.</summary>
        private async void RefreshRooms()
        {
            if (roomsBusy || roomsTitle == null) return;
            NetSession s = NetSession.Instance;
            if (s.IsConnected || s.State == NetState.Connecting) return;
            roomsBusy = true;
            roomsTitle.text = "Buscando salas…";
            roomsRefresh.SetEnabled(false);
            List<NetSession.RoomInfo> rooms = await s.QueryRoomsAsync();
            roomsBusy = false;
            roomsRefreshAt = Time.unscaledTime + RoomRefreshSeconds;
            if (roomsTitle == null) return;
            roomsRefresh.SetEnabled(true);
            if (rooms == null) { roomsTitle.text = "No se pudo buscar salas: " + s.LastError; ShowRooms(null); return; }
            roomsTitle.text = rooms.Count == 0 ? "No hay salas abiertas. Creá una o probá de nuevo." : "Salas abiertas: elegí una";
            ShowRooms(rooms);
        }

        private void ShowRooms(List<NetSession.RoomInfo> rooms)
        {
            for (int i = 0; i < RoomSlots; i++)
            {
                bool has = rooms != null && i < rooms.Count;
                roomIds[i] = has ? rooms[i].Id : null;
                if (roomButtons[i] == null) continue;
                roomButtons[i].text = has ? NetRoomPick.Label(rooms[i].Name, rooms[i].Players, rooms[i].MaxPlayers) : "";
                roomButtons[i].style.display = has ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private async void RoomClicked(int slot)
        {
            if (netBusy || slot < 0 || slot >= RoomSlots || string.IsNullOrEmpty(roomIds[slot])) return;
            SaveName();
            NetSession s = NetSession.Instance;
            s.Changed -= RefreshNetView; s.Changed += RefreshNetView;
            netStarted = true;
            bool ok = await s.JoinByIdAsync(roomIds[slot]);
            if (!ok) { netStarted = false; RefreshRooms(); }
            else if (state == State.Net) EnterGameFromNet();
        }

        /// <summary>VR: abre el teclado del sistema para ese campo (en PC el campo se escribe con el teclado de siempre).</summary>
        private void OpenKeyboard(TextField field)
        {
            if (!PlatformDetector.IsVR || field == null || !field.enabledInHierarchy || !TouchScreenKeyboard.isSupported) return;
            if (keyboard != null && keyboard.active && keyboardField == field) return;
            keyboardField = field;
            string hint = field == netCode ? "Código de la sala" : "Tu nombre";
            keyboard = TouchScreenKeyboard.Open(field.value ?? "", TouchScreenKeyboardType.ASCIICapable, false, false, false, false, hint, field.maxLength);
        }

        /// <summary>Copia lo que se escribe en el teclado del sistema al campo, y lo cierra al terminar.</summary>
        private void TickKeyboard()
        {
            if (keyboard == null || keyboardField == null) return;
            string text = keyboard.text ?? "";
            if (keyboardField.maxLength > 0 && text.Length > keyboardField.maxLength) text = text.Substring(0, keyboardField.maxLength);
            if (keyboardField == netCode) text = text.ToUpperInvariant();
            if (text != keyboardField.value) keyboardField.value = text;
            if (keyboard.status == TouchScreenKeyboard.Status.Visible) return;
            if (keyboardField == netName) SaveName();
            keyboard = null;
            keyboardField = null;
        }

        public void OpenDuel()
        {
            if (!GameFeatures.DuelEnabled) return; // apagado para la entrega
            duelIntent = true;
            OpenNet();
        }

        public void OpenNet()
        {
            if (state != State.Menu) return;
            state = State.Net;
            netHideAt = -1f;
            netName.SetValueWithoutNotify(NetSession.PlayerName);
            RefreshNetView();
            if (NetSession.Exists) NetSession.Instance.Changed += RefreshNetView;
            netPanel.RemoveFromClassList("mm-credits--hidden");
            netPanel.AddToClassList("mm-credits--fading");
            netRevealAt = Time.unscaledTime + 0.03f;
            ShowRooms(null);
            RefreshRooms();
        }

        public void CloseNet()
        {
            if (state != State.Net) return;
            state = State.Menu;
            BackSound();
            if (NetSession.Exists) NetSession.Instance.Changed -= RefreshNetView;
            netPanel.AddToClassList("mm-credits--fading");
            netHideAt = Time.unscaledTime + 0.25f;
            multiplayer.Focus();
        }

        private void HideNetNow()
        {
            if (netPanel == null) return;
            netRevealAt = netHideAt = -1f;
            if (NetSession.Exists) NetSession.Instance.Changed -= RefreshNetView;
            netPanel.AddToClassList("mm-credits--hidden");
            netPanel.RemoveFromClassList("mm-credits--fading");
        }

        /// <summary>Anima la hoja (se llama desde Update del menu).</summary>
        private void TickNet(float now)
        {
            if (netRevealAt > 0f && now >= netRevealAt) { netRevealAt = -1f; netPanel.RemoveFromClassList("mm-credits--fading"); }
            if (netHideAt > 0f && now >= netHideAt) { netHideAt = -1f; if (state != State.Net) HideNetNow(); }
            TickKeyboard();
            // Con la hoja abierta y sin sala, la lista se refresca sola cada tanto.
            if (state == State.Net && roomsRefreshAt > 0f && now >= roomsRefreshAt && !netBusy) { roomsRefreshAt = -1f; RefreshRooms(); }
        }

        private void RefreshNetView()
        {
            NetSession s = NetSession.Exists ? NetSession.Instance : null;
            bool connected = s != null && s.IsConnected;
            bool connecting = s != null && s.State == NetState.Connecting;
            netBusy = connecting;
            if (connected && netStarted && state == State.Net) { EnterGameFromNet(); return; }

            if (netInk != null) netInk.style.display = connected || duelIntent ? DisplayStyle.None : DisplayStyle.Flex;
            netHost.style.display = connected ? DisplayStyle.None : DisplayStyle.Flex;
            netJoin.style.display = connected ? DisplayStyle.None : DisplayStyle.Flex;
            netCode.style.display = connected ? DisplayStyle.None : DisplayStyle.Flex;
            if (roomsTitle != null) roomsTitle.style.display = connected ? DisplayStyle.None : DisplayStyle.Flex;
            if (roomsRefresh != null) { roomsRefresh.style.display = connected ? DisplayStyle.None : DisplayStyle.Flex; roomsRefresh.SetEnabled(!connecting && !roomsBusy); }
            if (connected) ShowRooms(null);
            for (int i = 0; i < RoomSlots; i++) if (roomButtons[i] != null) roomButtons[i].SetEnabled(!connecting);
            netName.SetEnabled(!connected && !connecting);
            netHost.SetEnabled(!connecting);
            netJoin.SetEnabled(!connecting);
            netLeave.style.display = connected ? DisplayStyle.Flex : DisplayStyle.None;
            bool canReconnect = s != null && s.CanReconnect && !connected && !connecting;
            netReconnect.style.display = canReconnect ? DisplayStyle.Flex : DisplayStyle.None;
            if (canReconnect) netReconnect.text = "Reconectar a " + s.LastJoinCode;

            if (connected)
            {
                netStatus.text = (s.IsHost ? "Sos el anfitrión. Código de la sala: " : "Estás en la sala ") + s.JoinCode;
                SetMultiplayerStatus("Sala " + s.JoinCode + " · tocá para salir");
            }
            else if (connecting) { netStatus.text = "Conectando…"; }
            else if (s != null && s.State == NetState.Failed)
            {
                netStatus.text = "No se pudo conectar: " + s.LastError;
                SetMultiplayerStatus("Sin conexión: " + s.LastError);
            }
            else
            {
                netStatus.text = duelIntent ? "Duelo 1 contra 1 al mejor de 3: creá la sala y pasale el código a tu rival." : "";
                SetMultiplayerStatus(null);
            }
        }

        /// <summary>Los botones del menu no llevan subtitulo; el de Multijugador solo aparece para avisar el estado de la sala.</summary>
        private void SetMultiplayerStatus(string text)
        {
            if (multiplayerSub == null) return;
            multiplayerSub.text = text ?? "";
            multiplayerSub.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private void SaveName() => NetSession.PlayerName = netName.value;

        private async void HostClicked()
        {
            if (netBusy) return;
            SaveName();
            NetDuel.WantDuel = duelIntent && GameFeatures.DuelEnabled;
            NetCast.CoopInk = !duelIntent && netInk != null && netInk.value;
            NetSession s = NetSession.Instance;
            s.Changed -= RefreshNetView; s.Changed += RefreshNetView;
            netStarted = true;
            bool ok = await s.HostAsync();
            if (!ok) netStarted = false;
            else if (state == State.Net) EnterGameFromNet();
        }

        private async void JoinClicked()
        {
            if (netBusy) return;
            // Nunca se entra a una sala al azar (Tamara, 2026-12-08): o el codigo, o una sala elegida de la lista.
            if (string.IsNullOrWhiteSpace(netCode.value)) { netStatus.text = "Escribí el código de la sala o elegí una de la lista."; return; }
            SaveName();
            NetSession s = NetSession.Instance;
            s.Changed -= RefreshNetView; s.Changed += RefreshNetView;
            netStarted = true;
            bool ok = await s.JoinAsync(netCode.value);
            if (!ok) netStarted = false;
            else if (state == State.Net) EnterGameFromNet();
        }

        private void LeaveClicked()
        {
            if (NetSession.Exists) NetSession.Instance.Leave();
            ResetWorldAfterNet();
        }

        private void ReconnectClicked()
        {
            if (netBusy || !NetSession.Exists) return;
            string code = NetSession.Instance.LastJoinCode;
            if (string.IsNullOrEmpty(code)) return;
            netCode.SetValueWithoutNotify(code);
            JoinClicked();
        }

        /// <summary>Al salir de una sala (o perderla) el mundo vuelve a su estado inicial: no hay guardado de partida.</summary>
        public static void ResetWorldAfterNet()
        {
            var world = Object.FindFirstObjectByType<Reactions.MagicWorld>();
            if (world != null) world.ResetWorld();
        }

        /// <summary>Se perdio la conexion (el anfitrion se fue o cerro la sala): vuelve al menu y muestra el aviso en la hoja.</summary>
        private void OnNetLost(string reason)
        {
            netStarted = false;
            ResetWorldAfterNet();
            if (state == State.Playing) ShowMenu();
            if (state == State.Menu) OpenNet();
        }

        private void EnterGameFromNet()
        {
            if (state != State.Net) return;
            netStarted = false;
            if (NetSession.Exists) NetSession.Instance.Changed -= RefreshNetView;
            HideNetNow();
            state = State.Menu;
            EnterSandbox();
        }
    }
}
