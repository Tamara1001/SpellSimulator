using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Player;
using SpellSimulator.World;
using SpellSimulator.World.Map;

namespace SpellSimulator.Net
{
    /// <summary>
    /// inicio27: kit inicial en una sala con el tutorial salteado (<see cref="StarterKitRules"/>): una pluma y un tintero en el inventario,
    /// no en la mano, en PC, WEB y VR. Lo dispara <see cref="PlayerSpawn.Started"/>. El tintero es un cartucho local. La pluma la crea el
    /// anfitrión (clon de la plantilla del pincel común, replicado como los del suministro) y le avisa a quien la pidió. Ese jugador la agarra
    /// por el flujo de siempre (el anfitrión confirma el agarre) y la guarda. El anfitrión se da la suya igual, sin mensajes. Al irse un
    /// jugador, su pluma desaparece si nadie la tiene; al cerrar la sala, todas. Mensajes con nombre, sin NetworkObject.
    /// </summary>
    public sealed class NetStarterKit
    {
        private const string MRequest = "kit.req", MPen = "kit.pen";

        private readonly NetworkManager nm;
        private readonly NetWorld world;
        private readonly bool isServer;

        // Servidor: la pluma de cada jugador y cuántos pedidos le atendió.
        private readonly Dictionary<ulong, GameObject> pens = new Dictionary<ulong, GameObject>(4);
        private readonly Dictionary<ulong, int> grants = new Dictionary<ulong, int>(4);

        // Este jugador: pedido en curso y pluma por agarrar.
        private bool waiting;
        private int sent;
        private float sentAt;
        private ushort penId;
        private float penSince = -1f;
        private PlayerSpawn spawn;
        private bool checkPlace;
        private float checkPlaceSince;

        public NetStarterKit(NetworkManager manager, NetWorld owner)
        {
            nm = manager;
            world = owner;
            isServer = manager.IsServer;
        }

        public void Begin()
        {
            var cm = nm.CustomMessagingManager;
            if (isServer) cm.RegisterNamedMessageHandler(MRequest, OnRequest);
            else cm.RegisterNamedMessageHandler(MPen, OnPen);
            PlayerSpawn.Started += OnStarted;
        }

        public void End()
        {
            PlayerSpawn.Started -= OnStarted;
            if (nm != null && nm.CustomMessagingManager != null)
            {
                nm.CustomMessagingManager.UnregisterNamedMessageHandler(MRequest);
                nm.CustomMessagingManager.UnregisterNamedMessageHandler(MPen);
            }
            // Cerrar la sala: las plumas del kit no quedan sueltas en el modo Libre (en un cliente, sus copias ya las borra NetWorld).
            foreach (var pair in pens) if (pair.Value != null) Object.Destroy(pair.Value);
            pens.Clear();
            grants.Clear();
            waiting = false;
            penId = 0;
            penSince = -1f;
            checkPlace = false;
        }

        // ---------------------------------------------------------------- este jugador

        private void OnStarted(PlayerSpawn who, bool skipped)
        {
            spawn = who;
            if (!StarterKitRules.Wanted(NetSession.InRoom, skipped)) return;
            GiveCartridge(who);
            // Cliente que apareció antes de conocer su id: se revisa su lugar del nexo cuando llegue (ver Tick).
            checkPlace = !isServer && who != null && who.NexusPlacedAs >= 0;
            checkPlaceSince = Time.unscaledTime;
            if (isServer)
            {
                GameObject pen = ServerPenFor(NetworkManager.ServerClientId, out _);
                if (pen != null && world.TryGetBodyOf(pen, out NetBody body)) { penId = body.Id; penSince = Time.unscaledTime; }
                return;
            }
            sent = 0;
            SendRequest();
        }

        private static void GiveCartridge(PlayerSpawn who)
        {
            InkSupply supply = who != null && who.TryGetComponent(out InkSupply own) ? own : Object.FindFirstObjectByType<InkSupply>();
            if (supply == null) return;
            int missing = StarterKitRules.MissingCartridges(supply.Cartridges.CartridgeCount(StarterKitRules.CartridgeKind));
            for (int i = 0; i < missing; i++) supply.Cartridges.TryAdd(StarterKitRules.CartridgeKind);
        }

        private void SendRequest()
        {
            waiting = true;
            sent++;
            sentAt = Time.unscaledTime;
            using (var w = new FastBufferWriter(1, Allocator.Temp))
            {
                w.WriteValueSafe((byte)1);
                nm.CustomMessagingManager.SendNamedMessage(MRequest, NetworkManager.ServerClientId, w, NetworkDelivery.Reliable);
            }
        }

        private void OnPen(ulong sender, FastBufferReader r)
        {
            if (isServer || sender != NetworkManager.ServerClientId) return;
            r.ReadValueSafe(out ushort id);
            if (!waiting && penId == id) return;
            waiting = false;
            penId = id;
            penSince = Time.unscaledTime;
        }

        /// <summary>Una vez por paso fijo: repite el pedido si no hubo respuesta y agarra la pluma cuando ya está su copia.</summary>
        public void Tick()
        {
            float now = Time.unscaledTime;
            if (checkPlace) CheckPlace(now);
            if (StarterKitRules.ShouldResend(waiting, now - sentAt, sent)) SendRequest();
            else if (waiting && sent >= StarterKitRules.MaxRequests && now - sentAt >= StarterKitRules.PenWaitSeconds)
            {
                waiting = false;
                Debug.LogWarning("[Kit] el anfitrión no mandó la pluma inicial");
            }
            if (penSince < 0f) return;
            NetBody body = null;
            bool hasBody = world.TryGetBodyById(penId, out body) && body != null;
            if (!StarterKitRules.CanTake(hasBody, PlayerRegistry.LocalOwnerId, nm.LocalClientId))
            {
                if (now - penSince < StarterKitRules.PenWaitSeconds) return;
                Debug.LogWarning($"[Kit] no se pudo agarrar la pluma inicial (copia {hasBody}, id {PlayerRegistry.LocalOwnerId}/{nm.LocalClientId})");
                penSince = -1f;
                return;
            }
            penSince = -1f;
            TakeAndStow(body.gameObject);
        }

        /// <summary>La agarra como si se apuntara y apretara E (avisa al anfitrión) y la guarda en su slot: queda en el inventario, no en la mano.</summary>
        private static void TakeAndStow(GameObject pen)
        {
            if (pen == null) return;
            var interactor = Object.FindFirstObjectByType<PlayerInteractor>();
            if (interactor == null) return;
            for (int i = 0; i < interactor.SlotCount; i++) if (interactor.HotbarItem(i) == pen) return; // ya la tiene
            interactor.GrabItem(pen);
            if (interactor.MainItem == pen) interactor.StowMainToSlot();
            bool kept = false;
            for (int i = 0; i < interactor.SlotCount; i++) if (interactor.HotbarItem(i) == pen) kept = true;
            if (!kept) { Debug.LogWarning("[Kit] la pluma inicial no entró en el inventario"); return; }
            Hud.Notify("kit.start", ControlHintProgress.Text("Empezás con una pluma y un tintero en el inventario (teclas 1-3).",
                "Empezás con una pluma y un tintero en el inventario: sacala del cinturón.",
                "Empezás con una pluma y un tintero en el inventario: sacala del cinturón."), 5f);
            Debug.Log("[Kit] pluma y tintero iniciales en el inventario");
        }

        /// <summary>Cliente: cuando ya sabe su id, si apareció en el lugar de otro (y no se movió), pasa al suyo.</summary>
        private void CheckPlace(float now)
        {
            if (spawn == null) { checkPlace = false; return; }
            int me = PlayerRegistry.LocalOwnerId;
            if (me != (int)nm.LocalClientId)
            {
                if (now - checkPlaceSince >= RoomEntryRules.WaitSeconds) checkPlace = false;
                return;
            }
            checkPlace = false;
            float moved = Vector3.Distance(spawn.transform.position, spawn.NexusPlacedAt);
            if (spawn.NexusPlacedAs >= 0 && StarterKitRules.ShouldReplace(spawn.NexusPlacedAs, me, moved)) spawn.PlaceAtNexus();
        }

        // ---------------------------------------------------------------- anfitrión

        private void OnRequest(ulong sender, FastBufferReader r)
        {
            if (!isServer || sender == NetworkManager.ServerClientId) return;
            GameObject pen = ServerPenFor(sender, out PenGrant grant);
            if (pen == null || !world.TryGetBodyOf(pen, out NetBody body)) return;
            using (var w = new FastBufferWriter(2, Allocator.Temp))
            {
                w.WriteValueSafe(body.Id);
                nm.CustomMessagingManager.SendNamedMessage(MPen, sender, w, NetworkDelivery.Reliable);
            }
            if (grant == PenGrant.Spawn) Debug.Log($"[Kit] pluma inicial para el jugador {sender} (cuerpo {body.Id})");
        }

        /// <summary>La pluma del kit de ese jugador: la que ya tiene viva o una nueva (null si no hay plantilla o pidió demasiadas veces).</summary>
        private GameObject ServerPenFor(ulong clientId, out PenGrant grant)
        {
            pens.TryGetValue(clientId, out GameObject live);
            grants.TryGetValue(clientId, out int granted);
            grant = StarterKitRules.Grant(live != null, granted);
            if (grant == PenGrant.Resend) return live;
            if (grant == PenGrant.Ignore) return null;
            GameObject template = CanvasRestocker.DefaultPenTemplate;
            if (template == null) { Debug.LogWarning("[Kit] no hay plantilla de pluma (restocker)"); grant = PenGrant.Ignore; return null; }
            Vector3 at = StarterKitRules.PenSpot(SpawnRules.NexusFor((int)clientId));
            GameObject pen = Object.Instantiate(template, at, Quaternion.Euler(0f, 0f, 90f));
            pen.name = template.name;
            pen.transform.localScale = template.transform.lossyScale;
            pen.SetActive(true);
            if (world.RegisterClone(pen, template, (int)clientId) == 0) { Object.Destroy(pen); grant = PenGrant.Ignore; return null; }
            pens[clientId] = pen;
            grants[clientId] = granted + 1;
            return pen;
        }

        /// <summary>Anfitrión: se fue un jugador. Su pluma del kit desaparece si nadie más la tiene (NetWorld ya soltó lo suyo).</summary>
        public void OnClientLeft(ulong clientId)
        {
            if (!isServer) return;
            grants.Remove(clientId);
            if (!pens.TryGetValue(clientId, out GameObject pen)) return;
            pens.Remove(clientId);
            if (pen == null) return;
            if (world.TryGetBodyOf(pen, out NetBody body) && body.HeldBy != Holdable.NoOwner && body.HeldBy != (int)clientId) return;
            Object.Destroy(pen);
        }
    }
}
