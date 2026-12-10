using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Core;
using SpellSimulator.Input.Tools;
using SpellSimulator.Player;
using SpellSimulator.Trailer;

namespace SpellSimulator.EditorTools.Trailer
{
    /// <summary>
    /// Autoprueba del grabador de partida (Docs/TRAILER_GUION.md): entra a Play como «Grabar partida», juega sola un acto corto (camina
    /// hasta un lienzo, dibuja con la pluma de verdad, lanza, se da vuelta y se va), lo guarda y lo repite con dos fantasmas (uno en el
    /// mismo lugar, otro corrido y girado). Compara pose, trazos y lanzamientos del fantasma con lo grabado y saca capturas de los dos
    /// momentos clave. Resultado en <c>Logs/partida-prueba.txt</c> (PASS/FAIL en la primera línea) y capturas al lado del acto.
    /// </summary>
    [InitializeOnLoad]
    public static class TrailerSessionSelfTest
    {
        private const string KeyOn = "TrailerSessionSelfTest.On";
        private const float Warmup = 4f, WalkEnd = 4f, DrawEnd = 10f, CastAt = 11f, TurnEnd = 15f, ActEnd = 17f;
        public static readonly string LogPath = Path.Combine(TrailerRecorder.ProjectRoot, "Logs", "partida-prueba.txt");

        private static float t0 = -1f, ghostT0 = -1f;
        private static DrawingCanvas canvas;
        private static PenTool pen;
        private static Vector3 near, far, normal;
        private static int stage, shots;
        private static TrailerSession recorded;
        private static string actPath;
        private static TrailerActor ghostSame, ghostMoved;
        private static readonly StringBuilder log = new StringBuilder();
        private static bool failed;
        private static float worstPos;
        private static readonly List<float> checks = new List<float> { 2f, 8f, 12f, 16f };

        static TrailerSessionSelfTest()
        {
            EditorApplication.playModeStateChanged += c =>
            {
                if (c == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(KeyOn, false)) { Reset(); EditorApplication.update += Tick; }
                if (c == PlayModeStateChange.ExitingPlayMode) EditorApplication.update -= Tick;
            };
        }

        [MenuItem("SpellSimulator/Trailer/Probar grabador de partida")]
        public static void Run()
        {
            File.WriteAllText(LogPath, "RUNNING\n");
            SessionState.SetBool(KeyOn, true);
            SessionState.SetString(TrailerSessionCapture.KeyFolder,
                Path.Combine(TrailerRecorder.ProjectRoot, "Recordings", "Partida", "prueba-" + DateTime.Now.ToString("yyyyMMdd-HHmm")));
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            EditorApplication.isPlaying = true;
        }

        private static void Reset()
        {
            t0 = Time.time; ghostT0 = -1f; stage = 0; shots = 0; failed = false; worstPos = 0f; canvas = null;
            cast = false; drawnStroke = -1; drawnPoint = 0;
            checks.Clear(); checks.AddRange(new[] { 2f, 8f, 12f, 16f });
            log.Clear();
        }

        private static void Line(string s, bool fail = false)
        {
            log.AppendLine(s);
            if (fail) failed = true;
            Debug.Log("[PartidaPrueba] " + s);
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            try { Step(Time.time - t0 - Warmup); }
            catch (Exception e) { Line("FAIL excepción: " + e, true); Finish(); }
        }

        private static void Step(float t)
        {
            if (t < 0f) return;
            TrailerSessionRecorder rec = TrailerSessionRecorder.Instance;
            IPlayerContext player = PlayerRegistry.Local;
            PlayerSpawn spawn = UnityEngine.Object.FindFirstObjectByType<PlayerSpawn>();
            if (stage == 0)
            {
                if (rec == null || player == null || spawn == null) { if (t > 20f) { Line("FAIL sin grabador o sin jugador", true); Finish(); } return; }
                if (SpellSimulator.UI.MainMenu.IsActive)
                {
                    if (SpellSimulator.UI.MainMenu.Instance != null) SpellSimulator.UI.MainMenu.Instance.EnterSandbox();
                    t0 = Time.time - Warmup + 2f; // dos segundos para que entre a Libre
                    return;
                }
                canvas = NearestCanvas(player.Head.position);
                if (canvas == null) { Line("FAIL no hay lienzo", true); Finish(); return; }
                Vector3 c = canvas.UVToWorld(new Vector2(0.5f, 0.5f));
                Vector3 ax = canvas.UVToWorld(new Vector2(1f, 0.5f)) - canvas.UVToWorld(new Vector2(0f, 0.5f));
                Vector3 ay = canvas.UVToWorld(new Vector2(0.5f, 1f)) - canvas.UVToWorld(new Vector2(0.5f, 0f));
                normal = Vector3.ProjectOnPlane(Vector3.Cross(ax, ay), Vector3.up).normalized;
                if (normal.sqrMagnitude < 0.5f) normal = Vector3.forward;
                PlayerMovement movement = UnityEngine.Object.FindFirstObjectByType<PlayerMovement>();
                float feet = movement != null ? movement.FeetOffset : 0.9f;
                near = OnGround(c + normal * 1.1f, feet);
                far = OnGround(c + normal * 4.5f, feet);
                Line($"lienzo {canvas.name} en {c}");
                rec.StartAct();
                actPath = Path.Combine(rec.Folder, "acto" + rec.Act);
                pen = new PenTool(8f);
                t0 = Time.time - Warmup; // el acto empieza ahora
                stage = 1;
                return;
            }
            float faceYaw = Quaternion.LookRotation(-normal).eulerAngles.y;
            if (stage == 1) // caminar hasta el lienzo, dibujar, lanzar, darse vuelta e irse
            {
                if (t < WalkEnd) spawn.PlaceAt(Vector3.Lerp(far, near, t / WalkEnd), faceYaw);
                else if (t < DrawEnd)
                {
                    spawn.PlaceAt(near, faceYaw);
                    Draw((t - WalkEnd) / (DrawEnd - WalkEnd));
                }
                else if (t < CastAt) { pen.OnPointerUp(); spawn.PlaceAt(near, faceYaw); }
                else if (t < TurnEnd)
                {
                    if (stage == 1 && !cast) { cast = true; FindCaster()?.Cast(canvas, player); Shot("grabado_lanza"); }
                    float u = (t - CastAt) / (TurnEnd - CastAt);
                    spawn.PlaceAt(Vector3.Lerp(near, far, u), faceYaw + 180f * u);
                }
                else if (t < ActEnd) spawn.PlaceAt(far, faceYaw + 180f);
                else
                {
                    rec.StopAct();
                    recorded = TrailerSession.Load(actPath + ".json");
                    CheckRecording();
                    SpawnGhosts(spawn, faceYaw);
                    stage = 2;
                }
                if (t >= 8f && shots == 0) { shots = 1; Shot("grabado_dibuja"); CamShot("grabado_lienzo", canvas.UVToWorld(new Vector2(0.5f, 0.5f)), near + Vector3.Cross(Vector3.up, normal) * 1.6f + Vector3.up * 0.6f); }
                return;
            }
            if (stage == 2) CheckGhosts(spawn);
        }

        private static bool cast;
        private static int drawnStroke = -1, drawnPoint;

        /// <summary>Un círculo y una raya, con la pluma de verdad (como el mouse).</summary>
        private static void Draw(float u)
        {
            const int circle = 90, line = 30;
            int target = Mathf.FloorToInt(Mathf.Clamp01(u) * (circle + line));
            while (drawnPoint < target)
            {
                int i = drawnPoint++;
                bool inCircle = i < circle;
                Vector2 uv = inCircle
                    ? new Vector2(0.5f + 0.3f * Mathf.Cos(i / (float)(circle - 1) * Mathf.PI * 2f), 0.5f + 0.3f * Mathf.Sin(i / (float)(circle - 1) * Mathf.PI * 2f))
                    : Vector2.Lerp(new Vector2(0.35f, 0.5f), new Vector2(0.65f, 0.5f), (i - circle) / (float)(line - 1));
                int stroke = inCircle ? 0 : 1;
                if (stroke != drawnStroke) { if (drawnStroke >= 0) pen.OnPointerUp(); pen.OnPointerDown(uv, canvas); drawnStroke = stroke; }
                else pen.OnPointerDrag(uv, canvas);
            }
        }

        private static SpellCaster FindCaster() => UnityEngine.Object.FindFirstObjectByType<SpellCaster>();

        private static DrawingCanvas NearestCanvas(Vector3 from)
        {
            DrawingCanvas best = null;
            float bestD = float.MaxValue;
            foreach (DrawingCanvas c in UnityEngine.Object.FindObjectsByType<DrawingCanvas>(FindObjectsSortMode.None))
            {
                if (!c.isActiveAndEnabled || c.GetComponentInParent<TrailerActor>() != null) continue;
                float d = (c.UVToWorld(new Vector2(0.5f, 0.5f)) - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = c; }
            }
            return best;
        }

        private static void CheckRecording()
        {
            if (recorded == null) { Line("FAIL no se guardó el acto " + actPath, true); return; }
            int casts = recorded.events.FindAll(e => e.type == "cast").Count;
            int points = 0;
            foreach (SessionInk i in recorded.ink) points += i.points.Length;
            int withCanvas = recorded.frames.FindAll(f => f.canvas >= 0).Count;
            Line($"grabado: {recorded.seconds:0.0} s, {recorded.frames.Count} cuadros ({withCanvas} con lienzo), {recorded.ink.Count} tramos / {points} puntos, {casts} lanzamientos");
            if (recorded.frames.Count < recorded.seconds * 8f) Line($"FAIL pocos cuadros de pose ({recorded.frames.Count / Mathf.Max(1f, recorded.seconds):0} por segundo)", true);
            if (points < 100) Line("FAIL faltan puntos de tinta (se dibujaron ~118)", true);
            if (casts != 1) Line("FAIL se esperaba 1 lanzamiento", true);
            if (recorded.HudVisibleAt(1f)) Line("FAIL el registro no dice que el HUD arrancó escondido", true);
            if (withCanvas < 40) Line("FAIL el lienzo no quedó como «el que usa» mientras dibujaba", true);
            foreach (string ext in new[] { "_vista.mp4", "_tercera.mp4" })
                Line(File.Exists(actPath + ext) ? $"video {ext} OK ({new FileInfo(actPath + ext).Length / 1024} KB)" : $"FAIL falta el video {ext}", !File.Exists(actPath + ext));
        }

        private static void SpawnGhosts(PlayerSpawn spawn, float faceYaw)
        {
            string rel = Path.GetRelativePath(Path.Combine(TrailerRecorder.ProjectRoot, "Recordings"), actPath).Replace('\\', '/');
            var same = new TrailerActorSpec { name = "FantasmaMismo", replay = rel, replayVariant = 1 };
            Vector3 side = Vector3.Cross(Vector3.up, normal) * 5f;
            var moved = new TrailerActorSpec
            {
                name = "FantasmaCorrido", replay = rel, replayVariant = 2, replayTurn = 90f,
                start = new[] { far.x + side.x, far.y, far.z + side.z },
            };
            ghostSame = TrailerActor.Create(same, TrailerActor.FirstOwnerId, Vector3.zero, null);
            ghostMoved = TrailerActor.Create(moved, TrailerActor.FirstOwnerId + 1, Vector3.zero, null);
            // el jugador se corre a un costado a mirar a los fantasmas
            Vector3 watch = near + normal * 2f + Vector3.Cross(Vector3.up, normal) * 3f;
            spawn.PlaceAt(watch, Quaternion.LookRotation(near - watch).eulerAngles.y);
            ghostT0 = Time.time;
            Line("fantasmas creados (" + rel + ")");
        }

        private static void CheckGhosts(PlayerSpawn spawn)
        {
            float gt = Time.time - ghostT0;
            if (checks.Count > 0 && gt >= checks[0])
            {
                float at = checks[0];
                checks.RemoveAt(0);
                SessionFrame f = TrailerSessionMath.Sample(recorded.frames, gt);
                float d = Vector3.Distance(Flat(ghostSame.transform.position), Flat(f.root));
                worstPos = Mathf.Max(worstPos, d);
                int strokes = ghostSame.Canvas != null ? ghostSame.Canvas.Session.Strokes.Count : -1;
                Line($"fantasma a {gt:0.0} s: {d:0.00} m de lo grabado, {strokes} trazos en su papel, {ghostSame.Casts} lanzamientos; corrido en {ghostMoved.transform.position}");
                if (at == 8f) { GhostShot(ghostSame, "fantasma_dibuja"); GhostShot(ghostMoved, "corrido_dibuja"); }
                if (at == 12f) { GhostShot(ghostSame, "fantasma_lanza"); GhostShot(ghostMoved, "corrido_lanza"); }
            }
            if (gt > ActEnd + 1f)
            {
                if (worstPos > 0.35f) Line($"FAIL el fantasma se aparta {worstPos:0.00} m de la pose grabada", true);
                if (ghostSame.Casts != 1 || ghostMoved.Casts != 1) Line($"FAIL lanzamientos del fantasma: {ghostSame.Casts} y {ghostMoved.Casts} (se esperaba 1)", true);
                Finish();
            }
        }

        private static Vector3 OnGround(Vector3 p, float feet)
        {
            if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 10f, ~LayerMask.GetMask("Player", "LocalAvatar", "Canvas"), QueryTriggerInteraction.Ignore))
                p.y = hit.point.y + feet + 0.02f;
            return p;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private static void Shot(string name)
        {
            string file = actPath + "_" + name + ".png";
            ScreenCapture.CaptureScreenshot(file);
            Line("captura " + Path.GetFileName(file));
        }

        /// <summary>Foto del fantasma de tres cuartos, de frente y al costado, mirando entre su cara y su papel.</summary>
        private static void GhostShot(TrailerActor ghost, string name)
        {
            Transform g = ghost.transform;
            Vector3 target = ghost.Canvas != null ? Vector3.Lerp(ghost.Canvas.UVToWorld(new Vector2(0.5f, 0.5f)), ghost.Head.position, 0.4f) : ghost.Head.position;
            CamShot(name, target, g.position + g.rotation * new Vector3(1.7f, 0.9f, 1.9f));
        }

        /// <summary>Foto desde una cámara propia (la del jugador mira a cualquier lado durante la prueba).</summary>
        private static void CamShot(string name, Vector3 target, Vector3 eye)
        {
            Camera main = Camera.main;
            var go = new GameObject("CamaraPrueba");
            var cam = go.AddComponent<Camera>();
            if (main != null) cam.CopyFrom(main);
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.05f;
            go.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(actPath + "_" + name + ".png", tex.EncodeToPNG());
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(go);
            Line("captura " + name);
        }

        private static void Finish()
        {
            EditorApplication.update -= Tick;
            SessionState.EraseBool(KeyOn);
            File.WriteAllText(LogPath, (failed ? "FAIL" : "PASS") + "\n" + log);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = false;
        }
    }
}
