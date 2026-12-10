using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Core;

namespace SpellSimulator.Trailer
{
    /// <summary>
    /// Graba la partida de Tamara para el trailer (Docs/TRAILER_GUION.md), un archivo por acto. Lo crea el menú
    /// «SpellSimulator/Trailer/Grabar partida» al entrar en Play. Teclas: <b>F10</b> empieza un acto (o corta el que va y empieza el
    /// siguiente), <b>F9</b> marca un buen momento, <b>F12</b> termina el acto sin empezar otro, <b>F11</b> muestra o esconde el HUD. Al empezar cada acto esconde el HUD y los
    /// carteles de pantalla (vista limpia) y prende la cámara de tercera persona en vivo (<see cref="TrailerFollowCamera"/>). El video de
    /// cada acto lo graba el Editor (TrailerSessionCapture) al recibir <see cref="ActStarted"/>. Guarda el registro cada 20 s: si algo
    /// se cae, se pierde poco y se puede repetir solo ese acto.
    /// </summary>
    [DefaultExecutionOrder(10020)]
    public sealed class TrailerSessionRecorder : MonoBehaviour
    {
        /// <summary>Empezó un acto: ruta sin extensión (…/actoN); el Editor graba <c>_vista.mp4</c> y <c>_tercera.mp4</c> al lado.</summary>
        public static event Action<string> ActStarted;
        /// <summary>Terminó un acto (misma ruta).</summary>
        public static event Action<string> ActEnded;

        public static TrailerSessionRecorder Instance { get; private set; }
        /// <summary>Carpeta de la partida (Recordings/Partida/&lt;fecha&gt;).</summary>
        public string Folder { get; private set; }
        public bool Recording => session != null;
        public int Act { get; private set; }
        /// <summary>Imagen de la cámara de tercera persona (la graba el Editor).</summary>
        public RenderTexture FollowTexture => follow != null ? follow.Texture : null;

        private const float SaveEvery = 20f;

        private TrailerSession session;
        private string actPath;
        private float startTime, nextFrame, nextSave, nextRefresh;
        private SpellCaster caster;
        private TrailerFollowCamera follow;
        private readonly List<DrawingCanvas> canvases = new List<DrawingCanvas>();
        private readonly Dictionary<DrawingCanvas, InkState> states = new Dictionary<DrawingCanvas, InkState>();
        private DrawingCanvas active;
        private float activeUntil;
        private readonly List<(UIDocument doc, DisplayStyle was)> hiddenDocs = new List<(UIDocument, DisplayStyle)>();
        private readonly List<UnityEngine.Canvas> hiddenCanvases = new List<UnityEngine.Canvas>();

        private sealed class InkState
        {
            public int index = -1, count, lastPoints, revision = -1;
        }

        public static TrailerSessionRecorder Create(string folder)
        {
            if (Instance != null) return Instance;
            var go = new GameObject("TrailerSessionRecorder");
            DontDestroyOnLoad(go);
            var r = go.AddComponent<TrailerSessionRecorder>();
            r.Folder = folder;
            return r;
        }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (session != null) EndAct();
            if (caster != null) caster.SpellCompiled -= OnSpell;
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f10Key.wasPressedThisFrame) { if (session != null) EndAct(); BeginAct(); }
                else if (kb.f12Key.wasPressedThisFrame && session != null) EndAct();
                else if (kb.f9Key.wasPressedThisFrame && session != null) AddEvent("mark", -1, 0, false, "");
                else if (kb.f11Key.wasPressedThisFrame && session != null) ToggleHud();
            }
            if (session == null) return;
            float t = Time.time - startTime;
            if (Time.time >= nextRefresh) { nextRefresh = Time.time + 1f; RefreshCanvases(); }
            IPlayerContext player = PlayerRegistry.Local;
            if (player != null && player.Head != null) TrackInk(t, player.Head.position);
            if (t >= nextFrame && player != null && player.Root != null && player.Head != null)
            {
                nextFrame = t + 1f / TrailerSessionMath.Rate;
                session.frames.Add(Frame(t, player));
            }
            if (Time.time >= nextSave) { nextSave = Time.time + SaveEvery; session.seconds = t; session.Save(actPath + ".json"); }
        }

        // ================================================================ actos

        /// <summary>Lo mismo que F10 (corta el acto que va y empieza otro); lo usa la autoprueba.</summary>
        public void StartAct() { if (session != null) EndAct(); BeginAct(); }

        /// <summary>Lo mismo que F12.</summary>
        public void StopAct() { if (session != null) EndAct(); }

        /// <summary>El registro del acto en curso (null si no graba).</summary>
        public TrailerSession Current => session;

        private void BeginAct()
        {
            Act++;
            actPath = Path.Combine(Folder, "acto" + Act);
            session = new TrailerSession { look = SpellSimulator.Player.AvatarAppearance.LocalLook() };
            startTime = Time.time;
            nextFrame = 0f;
            nextSave = Time.time + SaveEvery;
            states.Clear();
            canvases.Clear();
            active = null;
            RefreshCanvases();
            // la tinta que ya estaba no es de este acto: arranca desde lo que hay
            foreach (DrawingCanvas c in canvases) Remember(c);
            if (caster == null)
            {
                caster = FindFirstObjectByType<SpellCaster>();
                if (caster != null) caster.SpellCompiled += OnSpell;
            }
            if (follow == null) follow = TrailerFollowCamera.Create(transform);
            if (follow != null) follow.gameObject.SetActive(true);
            SetCleanView(true);
            clean = true;
            AddEvent("hud", -1, 0, false, ""); // valid = HUD visible: al empezar, escondido
            Debug.Log($"[Partida] acto {Act}: grabando ({actPath}). F10 = acto siguiente, F9 = marca, F12 = terminar.");
            ActStarted?.Invoke(actPath);
        }

        private void EndAct()
        {
            session.seconds = Time.time - startTime;
            session.Save(actPath + ".json");
            Debug.Log($"[Partida] acto {Act} guardado: {session.seconds:0} s, {session.frames.Count} cuadros, {session.ink.Count} tramos de tinta, " +
                      $"{session.events.FindAll(e => e.type == "cast").Count} hechizos, {session.events.FindAll(e => e.type == "mark").Count} marcas.");
            session = null;
            if (clean) SetCleanView(false);
            clean = false;
            if (follow != null) follow.gameObject.SetActive(false);
            ActEnded?.Invoke(actPath);
        }

        // ================================================================ pose

        private SessionFrame Frame(float t, IPlayerContext player)
        {
            Vector3 root = player.Root.position;
            Vector3 e = player.Head.rotation.eulerAngles;
            // En PC el cuerpo sigue a la cámara: el rumbo es el de la mirada y la cabeza solo cabecea.
            var f = new SessionFrame { t = t, root = root, yaw = e.y, pitch = Mathf.DeltaAngle(0f, e.x), lookYaw = 0f, canvas = -1 };
            if (active != null && Time.time <= activeUntil && states.TryGetValue(active, out InkState s) && s.index >= 0)
            {
                Quaternion inv = Quaternion.Inverse(Quaternion.Euler(0f, f.yaw, 0f));
                Vector3 center = active.UVToWorld(new Vector2(0.5f, 0.5f));
                f.canvas = s.index;
                f.canvasCenter = inv * (center - root);
                f.canvasAxisX = inv * (active.UVToWorld(new Vector2(1f, 0.5f)) - active.UVToWorld(new Vector2(0f, 0.5f))).normalized;
                f.canvasAxisY = inv * (active.UVToWorld(new Vector2(0.5f, 1f)) - active.UVToWorld(new Vector2(0.5f, 0f))).normalized;
            }
            return f;
        }

        // ================================================================ tinta y hechizos

        private void RefreshCanvases()
        {
            foreach (DrawingCanvas c in FindObjectsByType<DrawingCanvas>(FindObjectsSortMode.None))
                if (!states.ContainsKey(c)) { canvases.Add(c); Remember(c); }
        }

        private void Remember(DrawingCanvas c)
        {
            if (!states.TryGetValue(c, out InkState s)) { s = new InkState(); states[c] = s; }
            List<Stroke> strokes = c.Session.Strokes;
            s.count = strokes.Count;
            s.lastPoints = strokes.Count > 0 ? strokes[strokes.Count - 1].Count : 0;
            s.revision = c.Session.Revision;
        }

        private void TrackInk(float t, Vector3 head)
        {
            for (int i = 0; i < canvases.Count; i++)
            {
                DrawingCanvas c = canvases[i];
                if (c == null) continue;
                InkState s = states[c];
                DrawingSession d = c.Session;
                List<Stroke> strokes = d.Strokes;
                int lastPts = strokes.Count > 0 ? strokes[strokes.Count - 1].Count : 0;
                if (d.Revision == s.revision && strokes.Count == s.count && lastPts == s.lastPoints) continue;
                bool near = (c.UVToWorld(new Vector2(0.5f, 0.5f)) - head).sqrMagnitude < TrailerSessionMath.InkReach * TrailerSessionMath.InkReach;
                if (!near) { Remember(c); continue; } // se dibujó solo (vista previa, red, tutorial): no es de Tamara
                int index = IndexOf(c, s);
                if (strokes.Count < s.count) { AddEvent("trim", index, strokes.Count, false, ""); s.count = strokes.Count; s.lastPoints = strokes.Count > 0 ? strokes[strokes.Count - 1].Count : 0; }
                for (int k = Mathf.Max(0, s.count - 1); k < strokes.Count; k++)
                {
                    Stroke st = strokes[k];
                    int from = k == s.count - 1 ? Mathf.Min(s.lastPoints, st.Count) : 0;
                    if (k >= s.count) from = 0;
                    if (st.Count <= from) continue;
                    var pts = new Vector2[st.Count - from];
                    for (int p = 0; p < pts.Length; p++) pts[p] = st.Points[from + p];
                    session.ink.Add(new SessionInk { t = t, canvas = index, stroke = k, from = from, width = st.Width, points = pts });
                }
                s.count = strokes.Count;
                s.lastPoints = strokes.Count > 0 ? strokes[strokes.Count - 1].Count : 0;
                s.revision = d.Revision;
                active = c;
                activeUntil = Time.time + TrailerSessionMath.ActiveCanvasHold;
            }
        }

        private int IndexOf(DrawingCanvas c, InkState s)
        {
            if (s.index >= 0) return s.index;
            s.index = session.canvases.Count;
            session.canvases.Add(PathOf(c.transform));
            return s.index;
        }

        private void OnSpell(Compiler.SpellIR spell, DrawingCanvas canvas)
        {
            if (session == null || canvas == null || !states.TryGetValue(canvas, out InkState s)) return;
            IPlayerContext player = PlayerRegistry.Local;
            if (player != null && player.Head != null &&
                (canvas.UVToWorld(new Vector2(0.5f, 0.5f)) - player.Head.position).sqrMagnitude > TrailerSessionMath.InkReach * TrailerSessionMath.InkReach) return;
            AddEvent("cast", IndexOf(canvas, s), 0, spell.valid && spell.active, spell.element.ToString());
            active = canvas;
            activeUntil = Time.time + TrailerSessionMath.ActiveCanvasHold;
        }

        private void AddEvent(string type, int canvas, int keep, bool valid, string element)
        {
            session.events.Add(new SessionEvent { t = Time.time - startTime, type = type, canvas = canvas, keep = keep, valid = valid, element = element });
            if (type == "mark") Debug.Log($"[Partida] marca en el acto {Act} a {Time.time - startTime:0.0} s");
        }

        private static string PathOf(Transform t)
        {
            string p = t.name;
            for (Transform a = t.parent; a != null; a = a.parent) p = a.name + "/" + p;
            return p;
        }

        // ================================================================ vista limpia

        /// <summary>Esconde (o devuelve) el HUD, la mira y los carteles de pantalla; lo del mundo (carteles en las paredes) queda.</summary>
        /// <summary>F11: muestra o esconde el HUD durante el acto; el registro guarda el cambio (evento <c>hud</c>, valid = visible).</summary>
        private void ToggleHud()
        {
            clean = !clean;
            SetCleanView(clean);
            AddEvent("hud", -1, 0, !clean, "");
            Debug.Log($"[Partida] HUD {(clean ? "escondido" : "visible")} a {Time.time - startTime:0.0} s");
        }

        private bool clean;

        private void SetCleanView(bool clean)
        {
            if (clean)
            {
                hiddenDocs.Clear();
                hiddenCanvases.Clear();
                foreach (UIDocument doc in FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
                {
                    if (doc.rootVisualElement == null || doc.panelSettings == null) continue;
                    if (doc.panelSettings.targetTexture != null) continue; // un panel que se dibuja en el mundo (cartel con textura)
                    hiddenDocs.Add((doc, doc.rootVisualElement.style.display.value));
                    doc.rootVisualElement.style.display = DisplayStyle.None;
                }
                foreach (UnityEngine.Canvas c in FindObjectsByType<UnityEngine.Canvas>(FindObjectsSortMode.None))
                    if (c.enabled && c.isRootCanvas && c.renderMode != RenderMode.WorldSpace) { hiddenCanvases.Add(c); c.enabled = false; }
            }
            else
            {
                foreach (var (doc, was) in hiddenDocs) if (doc != null && doc.rootVisualElement != null) doc.rootVisualElement.style.display = was;
                foreach (UnityEngine.Canvas c in hiddenCanvases) if (c != null) c.enabled = true;
                hiddenDocs.Clear();
                hiddenCanvases.Clear();
            }
        }

        private void LateUpdate()
        {
            // el HUD se puede volver a mostrar solo (un cartel nuevo, un panel que se abre): se repasa cada segundo
            if (session != null && clean && Time.frameCount % 60 == 0) { SetCleanView(false); SetCleanView(true); }
        }
    }
}
