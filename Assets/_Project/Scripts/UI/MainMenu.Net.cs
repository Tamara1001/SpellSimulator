using UnityEngine;
using UnityEngine.UIElements;
using SpellSimulator.Net;

namespace SpellSimulator.UI
{
    /// <summary>
    /// Parte multijugador del menu principal (F1 de MULTIPLAYER_PLAN): hoja con el nombre, "Crear sala" (muestra el codigo para compartir)
    /// y "Unirse" con un codigo. Al conectar entra directo al juego. Si ya hay sala, la hoja ofrece salir de ella.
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
            // Sin codigo: se une a la sala abierta mas nueva. En el Quest el campo del codigo no tiene teclado, asi que es la forma de entrar.
            bool newest = string.IsNullOrWhiteSpace(netCode.value);
            SaveName();
            NetSession s = NetSession.Instance;
            s.Changed -= RefreshNetView; s.Changed += RefreshNetView;
            netStarted = true;
            if (newest) netStatus.text = "Buscando la sala abierta más nueva…";
            bool ok = newest ? await s.JoinNewestAsync() : await s.JoinAsync(netCode.value);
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
