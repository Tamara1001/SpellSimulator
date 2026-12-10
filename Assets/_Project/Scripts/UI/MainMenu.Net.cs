using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using SpellSimulator.Net;
using SpellSimulator.Player;

namespace SpellSimulator.UI
{
    /// <summary>
    /// Parte multijugador del menu principal (F1 de MULTIPLAYER_PLAN). Libro abierto de dos paginas (rediseño pedido por Tamara el
    /// 2026-12-08): a la izquierda «Crear sala» (nombre, tinta limitada, Crear sala) y a la derecha «Unirse» con las salas abiertas,
    /// que muestran solo el anfitrion y cuantos magos hay (nunca el codigo). Unirse con codigo queda plegado detras de
    /// «¿Tenés un código de sala?» (sirve para volver a una sala por Relay). Al conectar entra directo al juego; con sala, la pagina
    /// izquierda dice donde se esta y ofrece salir. Nunca se entra a una sala al azar.
    /// En VR, apuntar a un campo de texto abre el teclado del sistema del Quest (TouchScreenKeyboard; el manifest lo habilita
    /// QuestKeyboardManifest). Teclado / cruceta: arriba y abajo recorren los botones, Enter aprieta, Esc vuelve.
    /// </summary>
    public partial class MainMenu
    {
        private VisualElement netPanel, netCreate, netInRoom, codeRow;
        private Button multiplayer, netHost, netJoin, netLeave, netBack, netReconnect, codeToggle;
        private TextField netName, netCode;
        private Toggle netInk;
        private Toggle netDestructible; // destruible22: «Mundo destruible», armado por codigo debajo de «Tinta limitada»
        private Toggle netPrivate; // salas26: «Sala privada», armado por codigo debajo de «Mundo destruible»
        // optim27b: «▸ Más opciones» plegado debajo de «Sala privada», con «Jugadores» (− y +) y «Mundo vivo».
        private Button netMoreToggle, netPlayersMinus, netPlayersPlus, netPlayersValue;
        private VisualElement netMore, netPlayersRow;
        private Toggle netLiving;
        // menus28: la página izquierda desplaza (MainMenu.uxml, net-left-scroll); con «Más opciones» abierto no entraba.
        private ScrollView netLeftScroll;
        private Label netStatus, multiplayerSub, netLeftTitle, netHere, netHereSub, roomPreview;
        private float netRevealAt = -1f, netHideAt = -1f;
        private bool netBusy;
        private bool duelIntent; // la hoja se abrio desde "Modo Duelo": la sala que se cree es un duelo
        private bool netStarted; // el usuario apreto Crear sala / Unirse: al conectar se entra solo al juego
        private string currentRoom; // nombre de la sala en la que se esta (para el rotulo; nunca el codigo)
        private readonly List<Button> netOrder = new List<Button>(12);

        // Buscador de salas: tarjetas fijas que se reusan (asi el puntero de VR las encuentra en la tabla de acciones del menu).
        private const int RoomSlots = 5;
        private const float RoomRefreshSeconds = 6f;
        private Label roomsTitle, roomsEmpty;
        private Button roomsRefresh;
        private readonly Button[] roomButtons = new Button[RoomSlots];
        private readonly Label[] roomInitials = new Label[RoomSlots], roomHosts = new Label[RoomSlots];
        private readonly Label[] roomCounts = new Label[RoomSlots], roomNouns = new Label[RoomSlots];
        private readonly string[] roomIds = new string[RoomSlots], roomNames = new string[RoomSlots];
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
            netCreate = netPanel.Q("net-create");
            netInRoom = netPanel.Q("net-inroom");
            netLeftTitle = netPanel.Q<Label>("net-left-title");
            netHere = netPanel.Q<Label>("net-here");
            netHereSub = netPanel.Q<Label>("net-here-sub");
            roomPreview = netPanel.Q<Label>("net-room-preview");
            netHost = netPanel.Q<Button>("net-host");
            netJoin = netPanel.Q<Button>("net-join");
            netLeave = netPanel.Q<Button>("net-leave");
            netBack = netPanel.Q<Button>("net-back");
            netReconnect = netPanel.Q<Button>("net-reconnect");
            codeToggle = netPanel.Q<Button>("net-code-toggle");
            codeRow = netPanel.Q("net-code-row");
            netName = netPanel.Q<TextField>("net-name");
            netInk = netPanel.Q<Toggle>("net-ink");
            netCode = netPanel.Q<TextField>("net-code");
            netStatus = netPanel.Q<Label>("net-status");
            roomsTitle = netPanel.Q<Label>("net-rooms-title");
            roomsEmpty = netPanel.Q<Label>("net-rooms-empty");
            roomsRefresh = netPanel.Q<Button>("net-rooms-refresh");
            netLeftScroll = netPanel.Q<ScrollView>("net-left-scroll");
            if (netLeftScroll != null)
            {
                // Lo enfocado (teclado, cruceta o el stick del visor) se trae a la vista: en VR se llega a todo sin arrastrar.
                netLeftScroll.RegisterCallback<FocusInEvent>(e => ScrollIntoView(netLeftScroll, e.target as VisualElement));
            }

            On(multiplayer, () => { duelIntent = false; OpenNet(); });
            On(netBack, CloseNet);
            if (netInk != null) netInk.RegisterValueChangedCallback(e => NetCast.CoopInk = e.newValue);
            BuildDestructibleOption();
            BuildPrivateOption();
            BuildMoreOptions();
            On(netHost, HostClicked);
            On(netJoin, JoinClicked);
            On(netLeave, LeaveClicked);
            On(netReconnect, ReconnectClicked);
            On(roomsRefresh, RefreshRooms);
            On(codeToggle, ToggleCodeRow);
            menu.Q("net-backdrop").RegisterCallback<ClickEvent>(_ => CloseNet());
            netCode.RegisterValueChangedCallback(e =>
            {
                string up = RoomCodeMath.Normalize(e.newValue); // salas26: sin espacios, guiones ni minúsculas
                if (up != e.newValue) netCode.SetValueWithoutNotify(up);
            });
            netCode.maxLength = RoomCodeMath.MaxTyped;
            netName.RegisterValueChangedCallback(e => UpdateRoomPreview(e.newValue));
            foreach (var b in new[] { netHost, netJoin, netLeave, netBack, netReconnect, roomsRefresh, codeToggle, netMoreToggle, netPlayersMinus, netPlayersValue, netPlayersPlus })
                HoverFocus(b);
            BuildRoomCards(netPanel.Q("net-rooms"));
            ShowCodeRow(false);
            // VR: el puntero manda PointerDown al campo; ahi se abre el teclado del sistema (en el Quest no aparece solo).
            netName.RegisterCallback<PointerDownEvent>(_ => OpenKeyboard(netName), TrickleDown.TrickleDown);
            netCode.RegisterCallback<PointerDownEvent>(_ => OpenKeyboard(netCode), TrickleDown.TrickleDown);
        }

        private void HoverFocus(Button b)
        {
            if (b == null) return;
            b.RegisterCallback<PointerEnterEvent>(_ => { if (b.enabledInHierarchy) b.Focus(); });
            b.RegisterCallback<PointerLeaveEvent>(_ => { if (menu.focusController?.focusedElement == b) b.Blur(); });
        }

        /// <summary>
        /// Tarjetas de sala: medallon con la inicial del anfitrion, su nombre y, a la derecha, cuantos magos hay («1/4»).
        /// Los hijos no se apuntan: el clic (y el rayo de VR) cae en el boton.
        /// </summary>
        private void BuildRoomCards(VisualElement box)
        {
            if (box == null) return;
            for (int i = 0; i < RoomSlots; i++)
            {
                int slot = i;
                var b = new Button { name = "net-room-" + i, text = "" };
                b.AddToClassList("mm-room");
                roomInitials[i] = AddLabel(b, "mm-room-initial");
                var who = new VisualElement { pickingMode = PickingMode.Ignore };
                who.AddToClassList("mm-room-who");
                roomHosts[i] = AddLabel(who, "mm-room-host");
                AddLabel(who, "mm-room-role").text = "anfitrión";
                b.Add(who);
                var count = new VisualElement { pickingMode = PickingMode.Ignore };
                count.AddToClassList("mm-room-count");
                roomCounts[i] = AddLabel(count, "mm-room-count-num");
                roomNouns[i] = AddLabel(count, "mm-room-count-noun");
                b.Add(count);
                b.style.display = DisplayStyle.None;
                HoverFocus(b);
                On(b, () => RoomClicked(slot));
                box.Add(b);
                roomButtons[i] = b;
            }
        }

        private static Label AddLabel(VisualElement parent, string cls)
        {
            var l = new Label { pickingMode = PickingMode.Ignore };
            l.AddToClassList(cls);
            parent.Add(l);
            return l;
        }

        private void UpdateRoomPreview(string playerName)
        {
            if (roomPreview != null) roomPreview.text = "Tu sala se va a llamar «" + NetRoomPick.RoomName(playerName) + "»";
        }

        private void ToggleCodeRow() => ShowCodeRow(codeRow == null || codeRow.style.display == DisplayStyle.None);

        private void ShowCodeRow(bool show)
        {
            if (codeRow == null) return;
            codeRow.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (codeToggle != null) codeToggle.text = show ? "Ocultar el código" : "¿Tenés un código de sala?";
            if (show) netCode.schedule.Execute(() => netCode.Focus()).StartingIn(30);
        }

        /// <summary>Pide la lista de salas abiertas y la muestra (la mas nueva primero). No entra a ninguna.</summary>
        private async void RefreshRooms()
        {
            if (roomsBusy || roomsTitle == null) return;
            NetSession s = NetSession.Instance;
            if (s.IsConnected || s.State == NetState.Connecting) return;
            roomsBusy = true;
            roomsTitle.text = MainMenuRoomText.ListTitle(0, true, null);
            roomsRefresh.SetEnabled(false);
            List<NetSession.RoomInfo> rooms = await s.QueryRoomsAsync();
            roomsBusy = false;
            roomsRefreshAt = Time.unscaledTime + RoomRefreshSeconds;
            if (roomsTitle == null) return;
            roomsRefresh.SetEnabled(true);
            roomsTitle.text = MainMenuRoomText.ListTitle(rooms != null ? rooms.Count : 0, false, rooms == null ? s.LastError ?? "" : null);
            ShowRooms(rooms);
        }

        private void ShowRooms(List<NetSession.RoomInfo> rooms)
        {
            int shown = 0;
            for (int i = 0; i < RoomSlots; i++)
            {
                bool has = rooms != null && i < rooms.Count;
                roomIds[i] = has ? rooms[i].Id : null;
                roomNames[i] = has ? rooms[i].Name : null;
                if (roomButtons[i] == null) continue;
                if (has)
                {
                    string host = MainMenuRoomText.HostOf(rooms[i].Name);
                    roomInitials[i].text = MainMenuRoomText.Initial(host);
                    roomHosts[i].text = host;
                    roomCounts[i].text = MainMenuRoomText.Count(rooms[i].Players, rooms[i].MaxPlayers);
                    roomNouns[i].text = MainMenuRoomText.CountNoun(rooms[i].Players) + (rooms[i].OtherVersion ? " · otra versión" : "");
                    shown++;
                }
                roomButtons[i].SetEnabled(!has || !rooms[i].OtherVersion); // otra versión de red: el anfitrión la rechazaría
                roomButtons[i].style.display = has ? DisplayStyle.Flex : DisplayStyle.None;
            }
            if (roomsEmpty != null) roomsEmpty.style.display = shown == 0 && rooms != null ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private async void RoomClicked(int slot)
        {
            if (netBusy || slot < 0 || slot >= RoomSlots || string.IsNullOrEmpty(roomIds[slot])) return;
            SaveName();
            NetSession s = NetSession.Instance;
            s.Changed -= RefreshNetView; s.Changed += RefreshNetView;
            netStarted = true;
            currentRoom = roomNames[slot];
            RoomFreshStart.BeforeConnect(); // inicio27: nada del modo Libre pasa a la sala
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
            string hint = field == netCode ? "Código de la sala (" + RoomCodeMath.Length + " letras y números)" : "Tu nombre";
            keyboard = TouchScreenKeyboard.Open(field.value ?? "", TouchScreenKeyboardType.ASCIICapable, false, false, false, false, hint, field.maxLength);
        }

        /// <summary>Copia lo que se escribe en el teclado del sistema al campo, y lo cierra al terminar.</summary>
        private void TickKeyboard()
        {
            if (keyboard == null || keyboardField == null) return;
            string text = keyboard.text ?? "";
            if (keyboardField.maxLength > 0 && text.Length > keyboardField.maxLength) text = text.Substring(0, keyboardField.maxLength);
            if (keyboardField == netCode) text = RoomCodeMath.Normalize(text);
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
            UpdateRoomPreview(NetSession.PlayerName);
            ShowCodeRow(false);
            RefreshNetView();
            if (netLeftScroll != null) netLeftScroll.scrollOffset = Vector2.zero;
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
            if (keyboard != null) { keyboard.active = false; keyboard = null; keyboardField = null; }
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

        private static void Show(VisualElement e, bool on)
        {
            if (e != null) e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>
        /// destruible22: opcion «Mundo destruible» al crear la sala, con el mismo formato que «Tinta limitada». Es la misma preferencia
        /// que la fila de Ajustes; la decide el anfitrion y se replica a los clientes (NetEffectsSync).
        /// </summary>
        private void BuildDestructibleOption()
        {
            VisualElement inkOption = netInk != null ? netInk.parent : null;
            VisualElement block = inkOption != null ? inkOption.parent : null;
            if (block == null) return;
            var option = new VisualElement();
            option.AddToClassList("mm-net-option");
            netDestructible = new Toggle("Mundo destruible") { name = "net-destructible", value = Core.DestructibleWorld.Saved };
            netDestructible.AddToClassList("mm-net-toggle");
            var note = new Label("Paredes, muebles y vidrios se rompen en pedazos. Apagado, nada se parte.");
            note.AddToClassList("mm-net-note");
            option.Add(netDestructible);
            option.Add(note);
            block.Insert(block.IndexOf(inkOption) + 1, option);
            netDestructible.RegisterValueChangedCallback(e =>
            {
                if (!Core.DestructibleWorld.TrySet(e.newValue)) netDestructible.SetValueWithoutNotify(Core.DestructibleWorld.On);
            });
        }

        /// <summary>
        /// salas26: opción «Sala privada» al crear la sala, con el mismo formato que «Tinta limitada». La sala privada no aparece en el
        /// buscador: se entra solo con el código, que el anfitrión ve en «Tu sala» y en el botón de Multijugador del menú de pausa.
        /// </summary>
        private void BuildPrivateOption()
        {
            VisualElement after = netDestructible != null ? netDestructible.parent : netInk != null ? netInk.parent : null;
            VisualElement block = after != null ? after.parent : null;
            if (block == null) return;
            var option = new VisualElement();
            option.AddToClassList("mm-net-option");
            netPrivate = new Toggle("Sala privada") { name = "net-private", value = false };
            netPrivate.AddToClassList("mm-net-toggle");
            var note = new Label("No aparece en la lista: entra solo quien tenga el código. Lo vas a ver acá y en la pausa.");
            note.AddToClassList("mm-net-note");
            option.Add(netPrivate);
            option.Add(note);
            block.Insert(block.IndexOf(after) + 1, option);
        }

        /// <summary>
        /// optim27b: «▸ Más opciones» plegado debajo de «Sala privada» (para que el libro no crezca), con el mismo formato de tarjeta.
        /// Adentro: «Jugadores» con − y + (las pastillas de Ajustes, 2 a 4) y «Mundo vivo». Las dos se guardan en PlayerPrefs
        /// (<see cref="Core.RoomRules"/>) y valen para las salas que crea este jugador.
        /// </summary>
        private void BuildMoreOptions()
        {
            VisualElement after = netPrivate != null ? netPrivate.parent : netDestructible != null ? netDestructible.parent : null;
            VisualElement block = after != null ? after.parent : null;
            if (block == null) return;
            var option = new VisualElement();
            option.AddToClassList("mm-net-option");
            netMoreToggle = new Button { name = "net-more-toggle", text = Core.RoomRules.MoreOptionsLabel(false) };
            netMoreToggle.AddToClassList("mm-net-link");
            netMoreToggle.style.alignSelf = Align.FlexStart;
            option.Add(netMoreToggle);
            On(netMoreToggle, () => ShowMoreOptions(netMore.style.display == DisplayStyle.None));

            netMore = new VisualElement { name = "net-more" };
            // menus28: separado del enlace y sin encogerse (antes las filas se encimaban con el texto de la tarjeta).
            netMore.style.marginTop = 8;
            netMore.style.flexShrink = 0;
            // Jugadores: fila «nombre ... [−] valor [+]» como las de Ajustes (MainMenuSettings.uss, cargada en el menú).
            netPlayersRow = new VisualElement();
            var row = new VisualElement();
            row.AddToClassList("ms-row");
            var name = new Label("Jugadores");
            name.AddToClassList("ms-row-name");
            row.Add(name);
            var box = new VisualElement();
            box.AddToClassList("ms-value-box");
            netPlayersMinus = NetStepButton("−", "ms-step", -1);
            netPlayersValue = NetStepButton(Core.RoomRules.PlayersLabel(Core.RoomRules.SavedMaxPlayers), "ms-value", 1);
            netPlayersValue.style.minWidth = 70;
            netPlayersPlus = NetStepButton("+", "ms-step", 1);
            box.Add(netPlayersMinus);
            box.Add(netPlayersValue);
            box.Add(netPlayersPlus);
            row.Add(box);
            netPlayersRow.Add(row);
            var playersNote = new Label("Con un visor de anfitrión, mejor 2 o 3.");
            playersNote.AddToClassList("mm-net-note");
            playersNote.style.marginLeft = 0; // la fila «Jugadores» no tiene casilla: la nota va alineada al nombre
            netPlayersRow.Add(playersNote);
            netMore.Add(netPlayersRow);

            netLiving = new Toggle("Mundo vivo") { name = "net-living", value = Core.RoomRules.SavedLivingWorld };
            netLiving.AddToClassList("mm-net-toggle");
            netLiving.style.marginTop = 12;
            var livingNote = new Label("El fuego se propaga y lo quemado rebrota. Apagado: más liviano.");
            livingNote.AddToClassList("mm-net-note");
            netMore.Add(netLiving);
            netMore.Add(livingNote);
            netLiving.RegisterValueChangedCallback(e =>
            {
                if (!Core.RoomRules.TrySetLivingWorld(e.newValue)) netLiving.SetValueWithoutNotify(Core.RoomRules.SavedLivingWorld);
            });

            option.Add(netMore);
            block.Insert(block.IndexOf(after) + 1, option);
            ShowMoreOptions(false);
        }

        /// <summary>optim27b: botón de la fila «Jugadores»: − baja, el valor y + suben (hasta 4, sin dar la vuelta).</summary>
        private Button NetStepButton(string text, string extraClass, int dir)
        {
            var b = new Button { text = text };
            b.AddToClassList("mm-back");
            b.AddToClassList(extraClass);
            On(b, () =>
            {
                Core.RoomRules.SetMaxPlayers(Core.RoomRules.StepPlayers(Core.RoomRules.SavedMaxPlayers, dir));
                if (netPlayersValue != null) netPlayersValue.text = Core.RoomRules.PlayersLabel(Core.RoomRules.SavedMaxPlayers);
            });
            return b;
        }

        private void ShowMoreOptions(bool show)
        {
            if (netMore == null) return;
            Show(netMore, show);
            netMoreToggle.text = Core.RoomRules.MoreOptionsLabel(show);
            // menus28: al abrirlo, se desplaza la página para que se vea entero (después del layout, cuando ya tiene alto).
            if (show && netLeftScroll != null) netLeftScroll.schedule.Execute(() => ScrollIntoView(netLeftScroll, netMore)).StartingIn(30);
        }

        private void RefreshNetView()
        {
            NetSession s = NetSession.Exists ? NetSession.Instance : null;
            bool connected = s != null && s.IsConnected;
            bool connecting = s != null && s.State == NetState.Connecting;
            netBusy = connecting;
            if (connected && netStarted && state == State.Net) { EnterGameFromNet(); return; }

            // Pagina izquierda: crear, o donde se esta.
            Show(netCreate, !connected);
            Show(netInRoom, connected);
            Show(netInk != null ? netInk.parent : null, !connected && !duelIntent);
            if (netDestructible != null)
            {
                Show(netDestructible.parent, !connected);
                netDestructible.SetValueWithoutNotify(Core.DestructibleWorld.Saved);
            }
            if (netPrivate != null) Show(netPrivate.parent, !connected);
            if (netMoreToggle != null)
            {
                Show(netMoreToggle.parent, !connected);
                Show(netPlayersRow, !duelIntent); // el duelo es de a dos: no se elige
                if (connected) ShowMoreOptions(false);
                netLiving.SetValueWithoutNotify(Core.RoomRules.SavedLivingWorld);
                netPlayersValue.text = Core.RoomRules.PlayersLabel(Core.RoomRules.SavedMaxPlayers);
            }
            if (netLeftTitle != null) netLeftTitle.text = connected ? "Tu sala" : duelIntent ? "Crear duelo" : "Crear sala";
            netName.SetEnabled(!connected && !connecting);
            netHost.SetEnabled(!connecting);
            netHost.text = connecting ? "Conectando…" : duelIntent ? "Crear duelo" : "Crear sala";
            bool canReconnect = s != null && s.CanReconnect && !connected && !connecting;
            Show(netReconnect, canReconnect);

            // Pagina derecha: la lista (y el codigo plegado) solo sin sala.
            Show(roomsRefresh, !connected);
            Show(netPanel.Q("net-rooms"), !connected);
            Show(codeToggle != null ? codeToggle.parent : null, !connected);
            if (roomsRefresh != null) roomsRefresh.SetEnabled(!connecting && !roomsBusy);
            netJoin.SetEnabled(!connecting);
            for (int i = 0; i < RoomSlots; i++) if (roomButtons[i] != null) roomButtons[i].SetEnabled(!connecting);
            if (connected)
            {
                ShowRooms(null);
                if (roomsTitle != null) roomsTitle.text = "Ya estás en una sala: salí para unirte a otra.";
            }

            string room = !string.IsNullOrEmpty(currentRoom) ? currentRoom : s != null && s.IsHost ? NetRoomPick.RoomName(NetSession.PlayerName) : null;
            if (connected)
            {
                bool hidden = s.IsHost && s.IsPrivateRoom;
                string code = RoomCodeMath.Display(s.JoinCode);
                if (netHere != null) netHere.text = s.IsHost ? (hidden ? "Sos el anfitrión · sala privada" : "Sos el anfitrión")
                    : room != null ? "Estás en la sala de " + MainMenuRoomText.HostOf(room) : "Estás en una sala";
                // salas26: el anfitrión ve el código para dictarlo (en la privada es la única forma de entrar).
                if (netHereSub != null) netHereSub.text = !s.IsHost ? "Al salir, el mundo vuelve a su estado inicial."
                    : hidden ? RoomCodeMath.HostLine(s.JoinCode, true)
                    : "Tu sala aparece en la lista de los demás como «" + MainMenuRoomText.HostOf(room) + "»." + (code.Length > 0 ? " Código: " + code : "");
                netStatus.text = "";
                // El botón de Multijugador del menú (también en la pausa) lleva el código de la sala privada.
                SetMultiplayerStatus(hidden && code.Length > 0 ? "Sala privada · código " + code + " · tocá para salir"
                    : room != null ? "En la sala de " + MainMenuRoomText.HostOf(room) + " · tocá para salir" : "En una sala · tocá para salir");
            }
            else if (connecting) { netStatus.text = "Conectando…"; }
            else if (s != null && s.State == NetState.Failed)
            {
                netStatus.text = "No se pudo conectar: " + s.LastError;
                SetMultiplayerStatus("Sin conexión: " + s.LastError);
            }
            else
            {
                netStatus.text = duelIntent ? "Duelo 1 contra 1 al mejor de 3." : "";
                SetMultiplayerStatus(null);
            }
            Show(netStatus, !string.IsNullOrEmpty(netStatus.text));
            RebuildNetOrder();
        }

        /// <summary>Botones del libro en el orden de lectura (izquierda y despues derecha), solo los visibles.</summary>
        private void RebuildNetOrder()
        {
            netOrder.Clear();
            AddIfShown(netMoreToggle);
            AddIfShown(netPlayersMinus);
            AddIfShown(netPlayersValue);
            AddIfShown(netPlayersPlus);
            AddIfShown(netHost);
            AddIfShown(netLeave);
            AddIfShown(netReconnect);
            for (int i = 0; i < RoomSlots; i++) AddIfShown(roomButtons[i]);
            AddIfShown(roomsRefresh);
            AddIfShown(codeToggle);
            AddIfShown(netJoin);
            AddIfShown(netBack);
        }

        private void AddIfShown(Button b)
        {
            if (b == null) return;
            for (VisualElement e = b; e != null && e != netPanel; e = e.parent)
                if (e.style.display == DisplayStyle.None) return;
            netOrder.Add(b);
        }

        /// <summary>Teclado / cruceta en el libro: arriba y abajo recorren los botones, Enter aprieta. Escribiendo en un campo, solo Esc.</summary>
        private void HandleNetKeys(bool back, bool submit, int move)
        {
            if (back) { CloseNet(); return; }
            Focusable f = menu.focusController?.focusedElement;
            if (f is TextField || (f is VisualElement fe && fe.GetFirstAncestorOfType<TextField>() != null))
            {
                // Enter en el nombre crea la sala; en el codigo, se une.
                Keyboard k = Keyboard.current;
                bool enter = k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame);
                if (enter && IsInside(f, netCode)) JoinClicked();
                else if (enter && IsInside(f, netName)) HostClicked();
                return;
            }
            if (f is Toggle t && submit) { t.value = !t.value; return; }
            RebuildNetOrder();
            if (netOrder.Count == 0) return;
            int i = f is Button b ? netOrder.IndexOf(b) : -1;
            if (move != 0)
            {
                i = i < 0 ? 0 : (i + move + netOrder.Count) % netOrder.Count;
                netOrder[i].Focus();
                HoverSound();
            }
            else if (submit)
            {
                if (i >= 0) { Press(netOrder[i]); TryActivate(netOrder[i]); }
                else netOrder[0].Focus();
            }
        }

        private static bool IsInside(Focusable f, VisualElement container)
        {
            for (VisualElement e = f as VisualElement; e != null; e = e.parent) if (e == container) return true;
            return false;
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
            currentRoom = NetRoomPick.RoomName(NetSession.PlayerName);
            RoomFreshStart.BeforeConnect(); // inicio27: la sala se abre con el mundo inicial, sin lo que se tenía en el modo Libre
            // optim27b: el máximo de «Más opciones» (2 a 4); el duelo sigue con el de siempre.
            int maxPlayers = duelIntent ? NetSession.MaxPlayersCoop : Core.RoomRules.SavedMaxPlayers;
            bool ok = await s.HostAsync(maxPlayers, netPrivate != null && netPrivate.value);
            if (!ok) netStarted = false;
            else if (state == State.Net) EnterGameFromNet();
        }

        private async void JoinClicked()
        {
            if (netBusy) return;
            // Nunca se entra a una sala al azar (Tamara, 2026-12-08): o el codigo, o una sala elegida de la lista.
            if (string.IsNullOrWhiteSpace(netCode.value))
            {
                netStatus.text = "Elegí una sala de la lista o escribí su código.";
                Show(netStatus, true);
                ShowCodeRow(true);
                return;
            }
            // salas26: lo que seguro está mal (muy corto) se avisa sin consultar al servicio.
            string problem = RoomCodeMath.Problem(netCode.value);
            if (problem != null)
            {
                netStatus.text = problem;
                Show(netStatus, true);
                ShowCodeRow(true);
                return;
            }
            SaveName();
            NetSession s = NetSession.Instance;
            s.Changed -= RefreshNetView; s.Changed += RefreshNetView;
            netStarted = true;
            currentRoom = null;
            RoomFreshStart.BeforeConnect(); // inicio27: nada del modo Libre pasa a la sala
            bool ok = await s.JoinAsync(netCode.value);
            if (!ok) netStarted = false;
            else if (state == State.Net) EnterGameFromNet();
        }

        private void LeaveClicked()
        {
            if (NetSession.Exists) NetSession.Instance.Leave();
            currentRoom = null;
            StartCoroutine(RoomFreshStart.AfterLeave()); // inicio27: cuando la sesión ya se cerró del todo
        }

        private void ReconnectClicked()
        {
            if (netBusy || !NetSession.Exists) return;
            string code = NetSession.Instance.LastJoinCode;
            if (string.IsNullOrEmpty(code)) return;
            string room = currentRoom;
            netCode.SetValueWithoutNotify(code);
            JoinClicked();
            currentRoom = room; // es la misma sala de antes
        }

        /// <summary>
        /// Al salir de una sala (o perderla) el mundo vuelve a su estado inicial: no hay guardado de partida. inicio27: el menú usa
        /// <see cref="RoomFreshStart.AfterLeave"/>, que además espera a que se cierre la sesión y vacía manos y cartuchos.
        /// </summary>
        public static void ResetWorldAfterNet()
        {
            var world = Object.FindFirstObjectByType<Reactions.MagicWorld>();
            if (world != null) world.ResetWorld();
        }

        /// <summary>Se perdio la conexion (el anfitrion se fue o cerro la sala): vuelve al menu y muestra el aviso en la hoja.</summary>
        private void OnNetLost(string reason)
        {
            netStarted = false;
            StartCoroutine(RoomFreshStart.AfterLeave()); // inicio27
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
            // mpbarrido25: en una sala no se ofrece el tutorial (sus objetos son compartidos); «Volver al juego» va directo.
            tutorialAsked = true;
            // En PC, cada jugador aparece en su lugar del nexo y el tutorial queda salteado (puerta destrabada).
            // inicio27: en VR también se lo pone en el nexo de la sala y quieto (antes seguía donde había quedado en la partida anterior);
            // EnterSandbox le pregunta por el tutorial, como siempre en VR (KI-190), y al elegir PlayerSpawn.Begin lo ubica.
            // El kit inicial (pluma y tintero guardados) lo da NetStarterKit cuando PlayerSpawn.Begin arranca con el tutorial salteado.
            try
            {
                PlayerSpawn spawn = FindFirstObjectByType<PlayerSpawn>();
                if (spawn != null)
                {
                    if (PlatformDetector.IsVR && bound) spawn.HoldAtNexus();
                    else spawn.Begin(true);
                }
            }
            catch (System.Exception e) { Debug.LogException(e, this); }
            finally { EnterSandbox(); }
        }
    }
}
