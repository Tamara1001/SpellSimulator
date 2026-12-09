using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Core;
using SpellSimulator.Player;
using SpellSimulator.World;

namespace SpellSimulator.Net
{
    /// <summary>
    /// Dibujo compartido (F3 de MULTIPLAYER_PLAN, 2.3): replica los TRAZOS de cada lienzo de la escena (no texturas). Cada maquina pinta al instante lo
    /// suyo (prediccion) y cada 50 ms compara la sesion de cada lienzo con lo ultimo que sincronizo: trazos nuevos, puntos agregados a un trazo en
    /// curso, trazos quitados (goma, deshacer) o lienzo borrado. Asi sirve igual para el lapiz, la goma, el trapo, las estampas y lo que rompe o
    /// limpia un lienzo, sin tocar cada herramienta. El servidor valida lo barato y reenvia a los demas; quien entra tarde recibe todos los
    /// lienzos con trazos. Los trazos se identifican por (duenio, id): dos jugadores dibujando a la vez en el mismo lienzo no chocan.
    /// Lo que llega de la red no dispara un lanzamiento: el lanzamiento lo propone quien cerro el anillo (ver <see cref="NetCast"/>); aca solo se
    /// actualiza la fase del sello (preparado, armado) de forma diferida.
    /// multiplayer22: también las calcomanías de tinta (<see cref="Inscribable"/>: dibujar o estampar sobre el piso, las paredes, las mesas y
    /// las cajas). Se crean en juego, así que antes no estaban en la lista: los demás no veían esa tinta y el hechizo de un cliente desde el piso
    /// quedaba solo en su máquina. Ahora el anfitrión les da un id (rango <see cref="FirstDecalId"/>), todos arman la suya en el mismo lugar
    /// (con un rayo a la superficie) y los trazos viajan como en cualquier lienzo. Quien entra tarde recibe las vivas antes que los trazos.
    /// </summary>
    public sealed class NetCanvasSync
    {
        // Un sello entero dibujado de golpe pasa de 1264 bytes (maximo de un mensaje Reliable): todo va fragmentado y en orden.
        private const string MOps = "sc.ops", MFull = "sc.full", MRej = "sc.rej", MDecalReq = "sc.dreq", MDecal = "sc.decal";
        /// <summary>Ids de las calcomanías (multiplayer22): rango propio, lejos de los lienzos de cuerpos creados en juego (NetWorld, desde 1000).</summary>
        public const ushort FirstDecalId = 30000, LastDecalId = 39999;
        private const float MinDecalSize = 0.1f, MaxDecalSize = 4f;
        private const int MaxDecalRecords = 64;
        private const float TickInterval = 0.05f, EvalQuiet = 0.25f;
        private const int MaxPointsPerOp = 20000;
        private const float MaxReach = 15f;

        private const byte OpAdd = 0, OpExtend = 1, OpRemove = 2, OpClear = 3;

        private struct Known { public int owner; public uint id; public int points; }

        private sealed class State
        {
            public DrawingCanvas canvas;
            public ushort id;
            public readonly List<Known> known = new List<Known>(16);
            public int lastCount = -1, lastRevision = -1, lastTotalPoints = -1;
            public float evalAt = -1f;
        }

        // Claves de los lienzos al cargar la escena (antes de cualquier Start): lo creado despues no entra a la lista.
        private static readonly Dictionary<int, string> sceneCanvasKeys = new Dictionary<int, string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void SnapshotSceneCanvases()
        {
            sceneCanvasKeys.Clear();
            foreach (var c in Object.FindObjectsByType<DrawingCanvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c != null && Eligible(c)) sceneCanvasKeys[c.GetInstanceID()] = NetBodyMath.PathKey(c.transform);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => sceneCanvasKeys.Clear();

        /// <summary>Las hojas del grimorio son locales (no se comparten).</summary>
        private static bool Eligible(DrawingCanvas c) => c.GetComponentInParent<Learning.Grimoire>() == null;

        private readonly NetworkManager nm;
        private readonly bool isServer;
        private readonly List<State> states = new List<State>(64);
        private readonly Dictionary<ushort, State> byId = new Dictionary<ushort, State>(64);
        private readonly Dictionary<DrawingCanvas, State> byCanvas = new Dictionary<DrawingCanvas, State>(64);
        private SpellCaster caster;
        private uint fingerprint;
        private bool mismatch;
        private float tickTimer;
        private readonly List<byte[]> scratchBytes = new List<byte[]>(8);
        // Reutilizados en cada tick y cada mensaje (antes se alocaban: listas, la copia del tramo y los arreglos de lectura).
        private readonly List<Known> scratchRemoved = new List<Known>(8);
        private readonly List<(byte type, Stroke stroke, int from, Known key)> scratchOps = new List<(byte type, Stroke stroke, int from, Known key)>(8);
        private readonly Stroke scratchExtend = new Stroke();
        private readonly List<ulong> scratchTargets = new List<ulong>(8);
        private byte[] scratchRaw = new byte[1024];
        private byte[] scratchStroke = new byte[1024];

        // Calcomanías (multiplayer22).
        private struct DecalRecord { public Vector3 position; public Quaternion rotation; public float size; }
        private readonly Dictionary<InscribedDecal, ushort> decalIds = new Dictionary<InscribedDecal, ushort>(16);
        private readonly Dictionary<ushort, InscribedDecal> pendingDecals = new Dictionary<ushort, InscribedDecal>(8); // cliente: pedidas, sin id todavía
        private readonly Dictionary<ushort, DecalRecord> decalRecords = new Dictionary<ushort, DecalRecord>(16);      // anfitrión: vivas, para quien entra tarde
        private readonly RaycastHit[] decalHits = new RaycastHit[8];
        private ushort nextDecalId = FirstDecalId;
        private ushort nextDecalRequest = 1;
        private Inscribable anySurface;

        /// <summary>Log de cada operación de dibujo (mandar y recibir). Solo para depurar: cuesta mucho en el Quest y en builds.</summary>
        public static bool VerboseLog;

        [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private static void Trace(string format, object a, object b, object c)
        {
            Debug.LogFormat(format, a, b, c); // quien llama ya miró VerboseLog (así no se arman los argumentos)
        }

        /// <summary>Agranda (si hace falta) un búfer reutilizable para leer <paramref name="len"/> bytes.</summary>
        private static byte[] Ensure(ref byte[] buffer, int len)
        {
            if (buffer.Length < len) buffer = new byte[Mathf.NextPowerOfTwo(len)];
            return buffer;
        }

        public int CanvasCount => states.Count;
        public bool Mismatch => mismatch;

        public NetCanvasSync(NetworkManager manager)
        {
            nm = manager;
            isServer = manager.IsServer;
        }

        /// <summary>Arma la lista de lienzos (mismo orden en todas las maquinas), fija el duenio de los trazos nuevos y registra los mensajes.</summary>
        public void Begin()
        {
            caster = Object.FindFirstObjectByType<SpellCaster>();
            var keyed = new List<KeyValuePair<string, DrawingCanvas>>(sceneCanvasKeys.Count);
            foreach (var c in Object.FindObjectsByType<DrawingCanvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (c == null) continue;
                if (!sceneCanvasKeys.TryGetValue(c.GetInstanceID(), out string key))
                {
                    if (sceneCanvasKeys.Count > 0 || !Eligible(c)) continue;
                    key = NetBodyMath.PathKey(c.transform);
                }
                keyed.Add(new KeyValuePair<string, DrawingCanvas>(key, c));
            }
            keyed.Sort((a, b) => NetBodyMath.CompareKeys(a.Key, b.Key));
            var keys = new List<string>(keyed.Count);
            for (int i = 0; i < keyed.Count && i < ushort.MaxValue; i++)
            {
                keys.Add(keyed[i].Key);
                var s = new State { canvas = keyed[i].Value, id = (ushort)i };
                states.Add(s);
                byId[s.id] = s;
                byCanvas[s.canvas] = s;
                s.canvas.Session.SetOwnerForNewStrokes(PlayerRegistry.LocalOwnerId);
                SnapshotKnown(s); // lo que ya hay al empezar es de todos (no se envia: cada maquina lo tiene de la escena)
            }
            fingerprint = NetBodyMath.Fingerprint(keys);
            var cm = nm.CustomMessagingManager;
            cm.RegisterNamedMessageHandler(MOps, OnOps);
            cm.RegisterNamedMessageHandler(MFull, OnFull);
            cm.RegisterNamedMessageHandler(MRej, OnRejected);
            cm.RegisterNamedMessageHandler(MDecalReq, OnDecalRequest);
            cm.RegisterNamedMessageHandler(MDecal, OnDecal);
            Inscribable.DecalCreated += OnDecalCreated;
            Inscribable.DecalRemoved += OnDecalRemoved;
        }

        public void End()
        {
            if (nm != null && nm.CustomMessagingManager != null)
            {
                var cm = nm.CustomMessagingManager;
                cm.UnregisterNamedMessageHandler(MOps); cm.UnregisterNamedMessageHandler(MFull); cm.UnregisterNamedMessageHandler(MRej);
                cm.UnregisterNamedMessageHandler(MDecalReq); cm.UnregisterNamedMessageHandler(MDecal);
            }
            Inscribable.DecalCreated -= OnDecalCreated;
            Inscribable.DecalRemoved -= OnDecalRemoved;
            decalIds.Clear(); pendingDecals.Clear(); decalRecords.Clear();
            foreach (var s in states) if (s.canvas != null) s.canvas.Session.SetOwnerForNewStrokes(0);
            states.Clear(); byId.Clear(); byCanvas.Clear();
        }

        /// <summary>El id de cliente local se conoce tarde (al conectar): se actualiza el duenio de los trazos nuevos.</summary>
        public void RefreshOwner()
        {
            int me = PlayerRegistry.LocalOwnerId;
            foreach (var s in states) if (s.canvas != null) s.canvas.Session.SetOwnerForNewStrokes(me);
        }

        /// <summary>Registra el lienzo de un cuerpo creado en juego (clon de suministro, papel reciclado) con un id que ambas maquinas calculan igual.</summary>
        public void RegisterDynamic(DrawingCanvas canvas, ushort cid) => RegisterDynamic(canvas, cid, false);

        /// <param name="sendExisting">True: los trazos que ya tiene se mandan como nuevos (calcomanía propia que se dibujó mientras esperaba su id).</param>
        private void RegisterDynamic(DrawingCanvas canvas, ushort cid, bool sendExisting)
        {
            if (canvas == null || byId.ContainsKey(cid)) return;
            var s = new State { canvas = canvas, id = cid };
            states.Add(s);
            byId[cid] = s;
            byCanvas[canvas] = s;
            canvas.Session.SetOwnerForNewStrokes(PlayerRegistry.LocalOwnerId);
            if (!sendExisting) SnapshotKnown(s); // si no, known vacío y marcas en -1: el próximo tick manda todo lo suyo
        }

        public void UnregisterDynamic(ushort cid)
        {
            if (!byId.TryGetValue(cid, out State s)) return;
            states.Remove(s);
            byId.Remove(cid);
            if (s.canvas != null) byCanvas.Remove(s.canvas);
        }

        public bool TryGetId(DrawingCanvas canvas, out ushort id)
        {
            if (canvas != null && byCanvas.TryGetValue(canvas, out State s)) { id = s.id; return true; }
            id = 0;
            return false;
        }

        public bool TryFindByName(string objectName, out DrawingCanvas canvas)
        {
            foreach (var s in states)
                if (s.canvas != null && s.canvas.name == objectName) { canvas = s.canvas; return true; }
            canvas = null;
            return false;
        }

        public DrawingCanvas CanvasById(ushort id) => byId.TryGetValue(id, out State s) ? s.canvas : null;

        // ---------------------------------------------------------------- bucle

        public void Tick(float dt)
        {
            if (mismatch) return;
            float now = Time.unscaledTime;
            tickTimer += dt;
            if (tickTimer >= TickInterval)
            {
                tickTimer = 0f;
                for (int i = 0; i < states.Count; i++) SendLocalChanges(states[i]);
            }
            // lo que llego de la red se evalua (fase del sello) cuando se calma
            for (int i = 0; i < states.Count; i++)
            {
                State s = states[i];
                if (s.evalAt < 0f || now < s.evalAt) continue;
                s.evalAt = -1f;
                if (s.canvas != null && caster != null && s.canvas.isActiveAndEnabled) caster.OnSealEdited(s.canvas);
            }
        }

        // ---------------------------------------------------------------- local -> red

        private static bool SameKey(Known k, Stroke s) => k.owner == s.OwnerId && k.id == s.StrokeId;

        private void SnapshotKnown(State s)
        {
            s.known.Clear();
            var strokes = s.canvas.Session.Strokes;
            for (int i = 0; i < strokes.Count; i++) s.known.Add(new Known { owner = strokes[i].OwnerId, id = strokes[i].StrokeId, points = strokes[i].Points.Count });
            RememberTrackers(s);
        }

        private static void RememberTrackers(State s)
        {
            var session = s.canvas.Session;
            s.lastCount = session.Strokes.Count;
            s.lastRevision = session.Revision;
            s.lastTotalPoints = TotalPoints(session);
        }

        private static bool LooksChanged(State s)
        {
            var session = s.canvas.Session;
            int count = session.Strokes.Count;
            if (count != s.lastCount || session.Revision != s.lastRevision) return true;
            // Todos los trazos, no solo el último: si el trazo de otro jugador llegó después del mío, el mío ya no es la cola y sus puntos
            // nuevos no se mandaban hasta que cambiara otra cosa.
            return TotalPoints(session) != s.lastTotalPoints;
        }

        private static int TotalPoints(DrawingSession session)
        {
            int total = 0;
            var strokes = session.Strokes;
            for (int i = 0; i < strokes.Count; i++) total += strokes[i].Points.Count;
            return total;
        }

        private void SendLocalChanges(State s)
        {
            if (s.canvas == null || !LooksChanged(s)) return;
            var strokes = s.canvas.Session.Strokes;

            // Calcula las operaciones comparando con lo ultimo sincronizado.
            var removed = scratchRemoved;
            removed.Clear();
            for (int i = 0; i < s.known.Count; i++)
            {
                bool found = false;
                for (int j = 0; j < strokes.Count && !found; j++) found = SameKey(s.known[i], strokes[j]);
                if (!found) removed.Add(s.known[i]);
            }
            bool clearAll = strokes.Count == 0 && s.known.Count > 0;

            var ops = scratchOps;
            ops.Clear();
            if (clearAll) ops.Add((OpClear, null, 0, default));
            else foreach (var k in removed) ops.Add((OpRemove, null, 0, k));
            for (int j = 0; j < strokes.Count; j++)
            {
                Stroke st = strokes[j];
                int idx = -1;
                for (int i = 0; i < s.known.Count; i++) if (SameKey(s.known[i], st)) { idx = i; break; }
                if (idx < 0) ops.Add((OpAdd, st, 0, default));
                else if (st.Points.Count > s.known[idx].points) ops.Add((OpExtend, st, s.known[idx].points, default));
            }

            if (ops.Count > 0) SendOps(s, ops);
            ops.Clear(); // no retener trazos borrados hasta el próximo cambio
            SnapshotKnown(s);
        }

        private void SendOps(State s, List<(byte type, Stroke stroke, int from, Known key)> ops)
        {
            if (VerboseLog) Trace("[NetCanvas] envio {0} operaciones de {1} (id {2})", ops.Count, s.canvas.name, s.id);
            // Primero se codifican los trazos para saber el tamano del mensaje.
            scratchBytes.Clear();
            int size = 2 + 2;
            foreach (var op in ops)
            {
                size += 1;
                if (op.type == OpAdd || op.type == OpExtend)
                {
                    Stroke send = op.stroke;
                    if (op.type == OpExtend)
                    {
                        send = scratchExtend;
                        send.Width = op.stroke.Width; send.Ink = op.stroke.Ink; send.OwnerId = op.stroke.OwnerId; send.StrokeId = op.stroke.StrokeId;
                        send.Points.Clear();
                        for (int i = op.from; i < op.stroke.Points.Count; i++) send.Points.Add(op.stroke.Points[i]);
                        size += 4;
                    }
                    byte[] bytes = StrokeCodec.Encode(send);
                    scratchBytes.Add(bytes);
                    size += 4 + bytes.Length;
                }
                else if (op.type == OpRemove) size += 8;
            }
            using (var w = new FastBufferWriter(size + 8, Allocator.Temp))
            {
                w.WriteValueSafe(s.id);
                w.WriteValueSafe((ushort)ops.Count);
                int b = 0;
                foreach (var op in ops)
                {
                    w.WriteValueSafe(op.type);
                    if (op.type == OpAdd || op.type == OpExtend)
                    {
                        if (op.type == OpExtend) w.WriteValueSafe(op.from);
                        byte[] bytes = scratchBytes[b++];
                        w.WriteValueSafe(bytes.Length);
                        w.WriteBytesSafe(bytes);
                    }
                    else if (op.type == OpRemove) { w.WriteValueSafe(op.key.owner); w.WriteValueSafe(op.key.id); }
                }
                if (isServer) nm.CustomMessagingManager.SendNamedMessageToAll(MOps, w, NetworkDelivery.ReliableFragmentedSequenced);
                else nm.CustomMessagingManager.SendNamedMessage(MOps, NetworkManager.ServerClientId, w, NetworkDelivery.ReliableFragmentedSequenced);
            }
        }

        // ---------------------------------------------------------------- red -> local

        private void OnOps(ulong sender, FastBufferReader r)
        {
            if (mismatch) return;
            if (!isServer) { ProcessOps(sender, r, null, 0); return; }
            if (NetWorld.Active != null && !NetWorld.Active.Limiter.Allow(sender, NetChannel.Strokes, Time.unscaledTime)) return;
            // El servidor lee el mensaje entero a un búfer (para reenviarlo tal cual) y lo procesa desde una copia.
            int rawLen = r.Length - r.Position;
            byte[] raw = Ensure(ref scratchRaw, rawLen);
            r.ReadBytesSafe(ref raw, rawLen);
            using (var copy = new FastBufferReader(raw, Allocator.Temp, rawLen)) ProcessOps(sender, copy, raw, rawLen);
        }

        private void ProcessOps(ulong sender, FastBufferReader r, byte[] raw, int rawLen)
        {
            r.ReadValueSafe(out ushort cid);
            if (!byId.TryGetValue(cid, out State s) || s.canvas == null) return;
            r.ReadValueSafe(out ushort count);
            if (VerboseLog) Trace("[NetCanvas] llegan {0} operaciones de {1} para {2}", count, sender, s.canvas.name);

            if (isServer && !ValidateSender(sender, s.canvas))
            {
                SendRejectAll(sender, s, r, count);
                return;
            }
            ApplyOps(s, r, count, isServer ? (int)sender : -1, out bool ok);
            if (!ok) return;
            if (isServer && raw != null) Relay(sender, raw, rawLen);
        }

        private bool ValidateSender(ulong sender, DrawingCanvas canvas)
        {
            IPlayerContext p = PlayerRegistry.ById((int)sender);
            if (p == null || p.Root == null) return true; // sin avatar todavia: no se puede medir
            return Vector3.Distance(p.Root.position, canvas.WorldCenter) <= MaxReach;
        }

        private void Relay(ulong sender, byte[] raw, int rawLen)
        {
            var targets = scratchTargets;
            targets.Clear();
            var ids = nm.ConnectedClientsIds;
            for (int i = 0; i < ids.Count; i++) if (ids[i] != NetworkManager.ServerClientId && ids[i] != sender) targets.Add(ids[i]);
            if (targets.Count == 0) return;
            using (var w = new FastBufferWriter(rawLen + 4, Allocator.Temp))
            {
                w.WriteBytesSafe(raw, rawLen);
                nm.CustomMessagingManager.SendNamedMessage(MOps, targets, w, NetworkDelivery.ReliableFragmentedSequenced);
            }
        }

        private void SendRejectAll(ulong sender, State s, FastBufferReader r, ushort count)
        {
            // Se leen las operaciones para saber que trazos rechazar (los nuevos); los quitados no hace falta deshacerlos.
            for (int i = 0; i < count; i++)
            {
                r.ReadValueSafe(out byte type);
                if (type == OpAdd || type == OpExtend)
                {
                    if (type == OpExtend) r.ReadValueSafe(out int _);
                    r.ReadValueSafe(out int len);
                    if (len < 0 || len > 1 << 20) return;
                    byte[] bytes = Ensure(ref scratchStroke, len);
                    r.ReadBytesSafe(ref bytes, len);
                    Stroke st = StrokeCodec.Decode(bytes);
                    if (st == null) continue;
                    using (var w = new FastBufferWriter(2 + 4 + 4, Allocator.Temp))
                    {
                        w.WriteValueSafe(s.id); w.WriteValueSafe(st.OwnerId); w.WriteValueSafe(st.StrokeId);
                        nm.CustomMessagingManager.SendNamedMessage(MRej, sender, w, NetworkDelivery.Reliable);
                    }
                }
                else if (type == OpRemove) { r.ReadValueSafe(out int _); r.ReadValueSafe(out uint _); }
            }
        }

        private void OnRejected(ulong sender, FastBufferReader r)
        {
            r.ReadValueSafe(out ushort cid);
            r.ReadValueSafe(out int owner);
            r.ReadValueSafe(out uint id);
            if (!byId.TryGetValue(cid, out State s) || s.canvas == null) return;
            var strokes = s.canvas.Session.Strokes;
            for (int i = strokes.Count - 1; i >= 0; i--)
                if (strokes[i].OwnerId == owner && strokes[i].StrokeId == id) { strokes.RemoveAt(i); s.canvas.Session.MarkChanged(); }
            SnapshotKnown(s);
            RedrawOrMark(s.canvas);
            s.evalAt = Time.unscaledTime + EvalQuiet;
        }

        /// <param name="senderOwner">En el servidor, el dueño que manda (id de cliente = OwnerId de sus trazos); -1 en los clientes.</param>
        private void ApplyOps(State s, FastBufferReader r, ushort count, int senderOwner, out bool ok)
        {
            ok = true;
            DrawingCanvas canvas = s.canvas;
            var session = canvas.Session;
            bool redraw = false;
            // Si lo local ya estaba mandado, después de aplicar lo remoto se toman las marcas de nuevo: si no, el próximo tick corre el diff
            // entero sin nada que mandar (H11). Si había cambios locales pendientes, se dejan: el diff los tiene que encontrar.
            bool synced = !LooksChanged(s);
            for (int n = 0; n < count; n++)
            {
                r.ReadValueSafe(out byte type);
                switch (type)
                {
                    case OpClear:
                        session.Clear();
                        s.known.Clear();
                        redraw = true;
                        break;
                    case OpRemove:
                    {
                        r.ReadValueSafe(out int owner); r.ReadValueSafe(out uint id);
                        for (int i = session.Strokes.Count - 1; i >= 0; i--)
                            if (session.Strokes[i].OwnerId == owner && session.Strokes[i].StrokeId == id) { session.Strokes.RemoveAt(i); session.MarkChanged(); }
                        for (int i = s.known.Count - 1; i >= 0; i--) if (s.known[i].owner == owner && s.known[i].id == id) s.known.RemoveAt(i);
                        redraw = true;
                        break;
                    }
                    case OpAdd:
                    case OpExtend:
                    {
                        int from = 0;
                        if (type == OpExtend) r.ReadValueSafe(out from);
                        r.ReadValueSafe(out int len);
                        if (len < 0 || len > 1 << 20) { ok = false; return; }
                        byte[] bytes = Ensure(ref scratchStroke, len);
                        r.ReadBytesSafe(ref bytes, len);
                        Stroke st = StrokeCodec.Decode(bytes);
                        if (st == null || st.Points.Count > MaxPointsPerOp) break;
                        if (type == OpAdd) ApplyAdd(s, st, ref redraw);
                        // Cada jugador alarga solo sus trazos: un alargue con otro dueño se descarta (no se mezclan los puntos de dos jugadores).
                        else if (senderOwner < 0 || st.OwnerId == senderOwner) ApplyExtend(s, st, from);
                        else { Debug.LogWarning($"[NetCanvas] {senderOwner} quiso alargar un trazo de {st.OwnerId}: se descarta el mensaje"); ok = false; return; }
                        break;
                    }
                    default: ok = false; return;
                }
            }
            if (redraw) RedrawOrMark(canvas);
            if (synced) RememberTrackers(s);
            s.evalAt = Time.unscaledTime + EvalQuiet;
        }

        /// <summary>
        /// Agrega un trazo que viene de la red CONSERVANDO su duenio: AddStroke le pone el duenio local a los que traen duenio 0 (los del anfitrion),
        /// y eso los haria pasar por trazos propios nuevos.
        /// </summary>
        private static void AddRemote(DrawingSession session, Stroke st)
        {
            int previous = session.OwnerForNewStrokes;
            session.SetOwnerForNewStrokes(0);
            session.AddStroke(st);
            session.SetOwnerForNewStrokes(previous);
        }

        private static bool CanDraw(DrawingCanvas c) => c != null && c.isActiveAndEnabled && c.GetRenderTexture() != null;

        /// <summary>
        /// multiplayer22: pinta ahora o, si el lienzo está apagado o sin textura (papel guardado, recién creado), lo marca para redibujarlo
        /// entero al prenderse. Antes esos trazos quedaban en la sesión pero no se veían.
        /// </summary>
        private static void RedrawOrMark(DrawingCanvas c)
        {
            if (c == null) return;
            if (CanDraw(c)) c.Redraw();
            else c.MarkStale();
        }

        private void ApplyAdd(State s, Stroke st, ref bool redraw)
        {
            var session = s.canvas.Session;
            foreach (var existing in session.Strokes) if (existing.OwnerId == st.OwnerId && existing.StrokeId == st.StrokeId) return; // ya estaba
            AddRemote(session, st);
            s.known.Add(new Known { owner = st.OwnerId, id = st.StrokeId, points = st.Points.Count });
            if (CanDraw(s.canvas)) s.canvas.DrawRange(st.Points, 0, st.Width); // un solo cambio de RenderTexture (H9)
            else s.canvas.MarkStale();
        }

        private void ApplyExtend(State s, Stroke part, int from)
        {
            var strokes = s.canvas.Session.Strokes;
            for (int i = 0; i < strokes.Count; i++)
            {
                Stroke st = strokes[i];
                if (st.OwnerId != part.OwnerId || st.StrokeId != part.StrokeId) continue;
                if (st.Points.Count != from) return; // se perdio algo: la proxima instantanea lo arregla
                for (int p = 0; p < part.Points.Count; p++) st.Points.Add(part.Points[p]);
                // Desde el último punto de ESTE trazo (no del último que pintó el lienzo, que puede ser de otro jugador), todo junto (H9).
                if (CanDraw(s.canvas)) s.canvas.DrawRange(st.Points, from, st.Width);
                else s.canvas.MarkStale();
                for (int k = 0; k < s.known.Count; k++)
                    if (s.known[k].owner == st.OwnerId && s.known[k].id == st.StrokeId) { var kk = s.known[k]; kk.points = st.Points.Count; s.known[k] = kk; }
                return;
            }
        }

        // ---------------------------------------------------------------- entrada tardia

        /// <summary>Servidor: manda a un cliente nuevo todos los lienzos que tienen trazos.</summary>
        public void SendFull(ulong clientId)
        {
            // Primero las calcomanías vivas (mismo canal, en orden): cuando lleguen los trazos, el lienzo ya existe allá.
            foreach (var kv in decalRecords) SendDecal(kv.Key, ulong.MaxValue, 0, kv.Value, clientId);
            var blobs = new List<KeyValuePair<ushort, byte[]>>();
            int size = 4 + 2;
            foreach (var s in states)
            {
                if (s.canvas == null || s.canvas.Session.IsEmpty) continue;
                byte[] bytes = StrokeCodec.EncodeSession(s.canvas.Session);
                blobs.Add(new KeyValuePair<ushort, byte[]>(s.id, bytes));
                size += 2 + 4 + bytes.Length;
            }
            using (var w = new FastBufferWriter(size + 8, Allocator.Temp))
            {
                w.WriteValueSafe(fingerprint);
                w.WriteValueSafe((ushort)blobs.Count);
                foreach (var kv in blobs)
                {
                    w.WriteValueSafe(kv.Key);
                    w.WriteValueSafe(kv.Value.Length);
                    w.WriteBytesSafe(kv.Value);
                }
                nm.CustomMessagingManager.SendNamedMessage(MFull, clientId, w, NetworkDelivery.ReliableFragmentedSequenced);
            }
        }

        private void OnFull(ulong sender, FastBufferReader r)
        {
            if (isServer) return;
            r.ReadValueSafe(out uint remote);
            if (remote != fingerprint)
            {
                mismatch = true;
                Debug.LogError($"[NetCanvas] Los lienzos del anfitrion son distintos de los tuyos (huella {remote:X8} contra {fingerprint:X8}): el dibujo compartido queda apagado.");
                // multiplayer22: antes solo quedaba en el log y parecía que «no se ve la tinta de los demás».
                Hud.Notify("net.canvasmismatch", "Tu versión del juego no coincide con la del anfitrión: no vas a ver la tinta de los demás.", 8f);
                return;
            }
            r.ReadValueSafe(out ushort count);
            for (int i = 0; i < count; i++)
            {
                r.ReadValueSafe(out ushort cid);
                r.ReadValueSafe(out int len);
                var bytes = new byte[len];
                r.ReadBytesSafe(ref bytes, len);
                if (!byId.TryGetValue(cid, out State s) || s.canvas == null) continue;
                DrawingSession decoded = StrokeCodec.DecodeSession(bytes);
                if (decoded == null) continue;
                s.canvas.Session.Clear();
                foreach (var st in decoded.Strokes) AddRemote(s.canvas.Session, st);
                RedrawOrMark(s.canvas);
                SnapshotKnown(s);
                s.evalAt = Time.unscaledTime + EvalQuiet;
            }
        }

        // ---------------------------------------------------------------- calcomanías (multiplayer22)

        /// <summary>
        /// Se creó una calcomanía en esta máquina. Anfitrión: le da id, la registra y la anuncia. Cliente: la pide al anfitrión (con un número de
        /// pedido); los trazos que haga mientras tanto se mandan cuando llega el id.
        /// </summary>
        private void OnDecalCreated(InscribedDecal decal)
        {
            if (decal == null || decal.Canvas == null || decalIds.ContainsKey(decal)) return;
            DecalRecord rec = RecordOf(decal);
            if (isServer)
            {
                ushort id = AllocateDecalId();
                RegisterDynamic(decal.Canvas, id, false);
                decalIds[decal] = id;
                Remember(id, rec);
                SendDecal(id, NetworkManager.ServerClientId, 0, rec, null);
                return;
            }
            // Los trazos que haga antes de tener id ya salen con mi dueño (si no, quedarían con el 0 del anfitrión y él rechazaría sus alargues).
            decal.Canvas.Session.SetOwnerForNewStrokes(PlayerRegistry.LocalOwnerId);
            ushort req = nextDecalRequest++;
            if (nextDecalRequest == 0) nextDecalRequest = 1;
            pendingDecals[req] = decal;
            using (var w = new FastBufferWriter(48, Allocator.Temp))
            {
                w.WriteValueSafe(req);
                w.WriteValueSafe(rec.position);
                w.WriteValueSafe(rec.rotation);
                w.WriteValueSafe(rec.size);
                nm.CustomMessagingManager.SendNamedMessage(MDecalReq, NetworkManager.ServerClientId, w, NetworkDelivery.ReliableFragmentedSequenced);
            }
        }

        /// <summary>Una calcomanía se destruyó en esta máquina: sale de la lista (cada máquina descarta las suyas; lo que llegue para ella se ignora).</summary>
        private void OnDecalRemoved(InscribedDecal decal)
        {
            if ((object)decal == null) return;
            if (decalIds.TryGetValue(decal, out ushort id))
            {
                decalIds.Remove(decal);
                UnregisterDynamic(id);
                decalRecords.Remove(id);
            }
            ushort pending = 0;
            foreach (var kv in pendingDecals) if ((object)kv.Value == (object)decal) { pending = kv.Key; break; }
            if (pending != 0) pendingDecals.Remove(pending);
        }

        /// <summary>Anfitrión: un cliente pide una calcomanía. Se valida lo barato, se arma la del anfitrión y se anuncia a todos con su id.</summary>
        private void OnDecalRequest(ulong sender, FastBufferReader r)
        {
            if (!isServer) return;
            r.ReadValueSafe(out ushort req);
            r.ReadValueSafe(out Vector3 position);
            r.ReadValueSafe(out Quaternion rotation);
            r.ReadValueSafe(out float size);
            if (!(size >= MinDecalSize && size <= MaxDecalSize) || !IsFinite(position) || decalRecords.Count >= MaxDecalRecords) return;
            IPlayerContext p = PlayerRegistry.ById((int)sender);
            if (p != null && p.Root != null && Vector3.Distance(p.Root.position, position) > MaxReach) return;
            var rec = new DecalRecord { position = position, rotation = Normalized(rotation), size = size };
            InscribedDecal decal = BuildDecal(rec);
            if (decal == null) return;
            ushort id = AllocateDecalId();
            RegisterDynamic(decal.Canvas, id, false);
            decalIds[decal] = id;
            Remember(id, rec);
            SendDecal(id, sender, req, rec, null);
        }

        /// <summary>
        /// Cliente: el anfitrión anunció una calcomanía. Si es la que pedí, la mía toma ese id (y manda lo que ya dibujé); si no, armo una igual.
        /// </summary>
        private void OnDecal(ulong sender, FastBufferReader r)
        {
            if (isServer) return;
            r.ReadValueSafe(out ushort id);
            r.ReadValueSafe(out ulong owner);
            r.ReadValueSafe(out ushort req);
            r.ReadValueSafe(out Vector3 position);
            r.ReadValueSafe(out Quaternion rotation);
            r.ReadValueSafe(out float size);
            if (byId.ContainsKey(id)) return;
            if (owner == nm.LocalClientId && req != 0 && pendingDecals.TryGetValue(req, out InscribedDecal mine))
            {
                pendingDecals.Remove(req);
                if (mine == null || mine.Canvas == null) return; // se descartó mientras esperaba
                RegisterDynamic(mine.Canvas, id, true);
                decalIds[mine] = id;
                return;
            }
            if (owner == nm.LocalClientId) return; // la mía, ya descartada
            InscribedDecal decal = BuildDecal(new DecalRecord { position = position, rotation = Normalized(rotation), size = size });
            if (decal == null) return;
            RegisterDynamic(decal.Canvas, id, false);
            decalIds[decal] = id;
        }

        private void SendDecal(ushort id, ulong owner, ushort req, DecalRecord rec, ulong? only)
        {
            using (var w = new FastBufferWriter(56, Allocator.Temp))
            {
                w.WriteValueSafe(id);
                w.WriteValueSafe(owner);
                w.WriteValueSafe(req);
                w.WriteValueSafe(rec.position);
                w.WriteValueSafe(rec.rotation);
                w.WriteValueSafe(rec.size);
                if (only.HasValue) nm.CustomMessagingManager.SendNamedMessage(MDecal, only.Value, w, NetworkDelivery.ReliableFragmentedSequenced);
                else
                {
                    scratchTargets.Clear();
                    foreach (ulong c in nm.ConnectedClientsIds) if (c != NetworkManager.ServerClientId) scratchTargets.Add(c);
                    if (scratchTargets.Count > 0) nm.CustomMessagingManager.SendNamedMessage(MDecal, scratchTargets, w, NetworkDelivery.ReliableFragmentedSequenced);
                }
            }
        }

        /// <summary>Arma una calcomanía venida de la red: busca con un rayo la superficie que tiene detrás (para pegarse a ella) y no la vuelve a anunciar.</summary>
        private InscribedDecal BuildDecal(DecalRecord rec)
        {
            Collider collider = FindSurface(rec.position, rec.rotation, out Inscribable surface);
            if (surface == null)
            {
                if (anySurface == null) anySurface = Object.FindFirstObjectByType<Inscribable>();
                surface = anySurface;
            }
            if (surface == null) return null;
            DrawingCanvas canvas;
            Inscribable.SuppressDecalEvents = true;
            try { canvas = surface.CreateDecalAt(rec.position, rec.rotation, rec.size, collider); }
            finally { Inscribable.SuppressDecalEvents = false; }
            return canvas != null ? canvas.GetComponent<InscribedDecal>() : null;
        }

        /// <summary>Superficie dibujable detrás de la calcomanía: su frente apunta a la superficie (está 6 mm afuera).</summary>
        private Collider FindSurface(Vector3 position, Quaternion rotation, out Inscribable surface)
        {
            surface = null;
            Vector3 into = rotation * Vector3.forward;
            int n = Physics.RaycastNonAlloc(position - into * 0.05f, into, decalHits, 0.2f, ~0, QueryTriggerInteraction.Ignore);
            Collider best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                Collider c = decalHits[i].collider;
                if (c == null || decalHits[i].distance >= bestDistance) continue;
                Inscribable ins = c.GetComponentInParent<Inscribable>();
                if (ins == null) continue;
                best = c; surface = ins; bestDistance = decalHits[i].distance;
            }
            return best;
        }

        private ushort AllocateDecalId()
        {
            for (int tries = 0; tries <= LastDecalId - FirstDecalId; tries++)
            {
                ushort id = nextDecalId;
                nextDecalId = nextDecalId >= LastDecalId ? FirstDecalId : (ushort)(nextDecalId + 1);
                if (!byId.ContainsKey(id)) return id;
            }
            return nextDecalId;
        }

        private void Remember(ushort id, DecalRecord rec)
        {
            if (decalRecords.Count < MaxDecalRecords) decalRecords[id] = rec;
        }

        private static DecalRecord RecordOf(InscribedDecal decal)
        {
            Transform t = decal.transform;
            return new DecalRecord { position = t.position, rotation = t.rotation, size = t.localScale.x };
        }

        private static bool IsFinite(Vector3 v) => !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) || float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z));

        private static Quaternion Normalized(Quaternion q)
        {
            float m = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            return m > 1e-4f && !float.IsNaN(m) ? new Quaternion(q.x / m, q.y / m, q.z / m, q.w / m) : Quaternion.identity;
        }

        /// <summary>Calcomanías registradas en red en esta máquina (pruebas y diagnóstico).</summary>
        public int DecalCount => decalIds.Count;

        // ---------------------------------------------------------------- consulta (pruebas)

        /// <summary>Una cadena con la cantidad de trazos y de puntos de cada lienzo que tiene dibujo: sirve para comparar lo que ve cada maquina.</summary>
        public string Describe()
        {
            var sb = new System.Text.StringBuilder(256);
            foreach (var s in states)
            {
                if (s.canvas == null || s.canvas.Session.IsEmpty) continue;
                int points = 0;
                foreach (var st in s.canvas.Session.Strokes) points += st.Points.Count;
                sb.Append(s.id).Append(':').Append(s.canvas.Session.Strokes.Count).Append('/').Append(points).Append(';');
            }
            return sb.ToString();
        }
    }
}
