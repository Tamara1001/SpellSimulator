using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Compiler;
using SpellSimulator.Core;
using SpellSimulator.Lab;
using SpellSimulator.Reactions;
using SpellSimulator.World;
using SpellSimulator.World.Map;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Prueba en masa de los ejercicios de los carteles (Data: <see cref="TutorialChallenges"/>) y de la torre-tutorial: en Play, para cada
    /// ejercicio y cada variante (pulso tembloroso, glifos chicos, anillo abierto, papel girado/inclinado/corrido) para al jugador donde se
    /// pararia, pone el lienzo (el papel del banco del laboratorio o el lienzo fijo del sitio), dibuja el sello con LabSealSynth, lanza con
    /// SpellCaster.Cast y mide el entorno (cajas movidas, en el lago, blancos encendidos, muro roto...). Informe en Logs/harness-tutorials.txt
    /// con el % de exito por ejercicio; «sencillo» = TutorialChallenges.PassRate. Tambien lista que sitios no ofrecen lienzo.
    /// Uso: HarnessTutorials.Run("filtro", quick) y leer el archivo hasta que no diga RUNNING. Filtro = prefijo de id ("water", "tower"...).
    /// </summary>
    public static class HarnessTutorials
    {
        private const string FlagKey = "HarnessTutorials.Running", FilterKey = "HarnessTutorials.Filter", QuickKey = "HarnessTutorials.Quick";
        private static readonly string ResultPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "harness-tutorials.txt"));
        private static IEnumerator routine;
        private static readonly StringBuilder report = new StringBuilder();
        private static int startFrame = -1;

        [MenuItem("SpellSimulator/Harness/Run Tutorial Challenges")]
        public static void RunAll() => Run("", false);

        [MenuItem("SpellSimulator/Harness/Run Tutorial Challenges (rapido)")]
        public static void RunQuick() => Run("", true);

        public static void Run(string filter, bool quick)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ResultPath));
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            File.WriteAllText(ResultPath, "RUNNING");
            SessionState.SetBool(FlagKey, true);
            SessionState.SetString(FilterKey, filter ?? "");
            SessionState.SetBool(QuickKey, quick);
            startFrame = -1;
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        private static void Hook() => EditorApplication.update += Tick;

        private static void Tick()
        {
            if (routine != null)
            {
                if (EditorApplication.isPaused) EditorApplication.isPaused = false;   // un error con «Error Pause» no frena la corrida
                bool more;
                try { more = routine.MoveNext(); }
                catch (System.Exception e) { report.AppendLine("EXCEPCION " + e); more = false; }
                if (!more)
                {
                    routine = null;
                    MeshBreaker.Broke -= OnBroke;
                    File.WriteAllText(ResultPath, "DONE\n" + report);
                    EditorApplication.isPlaying = false;
                }
                else File.WriteAllText(ResultPath, "RUNNING\n" + report);
                return;
            }
            if (!SessionState.GetBool(FlagKey, false) || !EditorApplication.isPlaying) return;
            if (startFrame < 0) { startFrame = Time.frameCount; return; }
            if (Time.frameCount - startFrame < 90) return;
            SessionState.SetBool(FlagKey, false);
            report.Clear();
            MeshBreaker.Broke += OnBroke;
            routine = Main(SessionState.GetString(FilterKey, ""), SessionState.GetBool(QuickKey, false));
        }

        // ---------------------------------------------------------------- escenario resuelto en el mundo

        /// <summary>Un ejercicio ya ubicado en el mundo (los del catalogo se resuelven desde su sitio; los de la torre, desde su geometria).</summary>
        private sealed class Setup
        {
            public string Id, Sign, Sigil, SignId;
            public int SignCount;
            public float SignAngle;
            public string DrawRecipe;
            public DrawingCanvas FixedCanvas;
            public Rigidbody Easel;
            public bool Flat, Anchored;
            public Vector3 CanvasAt, Aim, StandAt, AimPoint;
            public ChallengeGoal Goal;
            public System.Func<bool> Custom;   // objetivo propio (torre): si no es null manda sobre Goal
            public string CustomLabel;
            public List<Transform> Targets = new List<Transform>();
            /// <summary>Nombre de cada blanco (para volver a encontrarlo si un ejercicio anterior lo destruyo y se rehizo).</summary>
            public List<string> TargetNames = new List<string>();
            public List<string> Missing = new List<string>();
            public Vector3 RingCenter, RingNormal;
            public float Wait;
            public System.Action Before;
        }

        private static readonly FieldInfo PlanField = typeof(Output.MagicField).GetField("plan", BindingFlags.NonPublic | BindingFlags.Instance);

        // Papel de prueba: el del banco, o un clon de reserva si un hechizo lo rompe (el cristal cristaliza y parte lo que toca).
        private static DrawingCanvas paper;
        private static GameObject paperSpare;

        private static DrawingCanvas Paper()
        {
            if (paper != null) return paper;
            if (paperSpare == null) return null;
            var go = Object.Instantiate(paperSpare);
            go.name = "HarnessPaper";
            go.SetActive(true);
            paper = go.GetComponent<DrawingCanvas>();
            return paper;
        }

        private static bool broke;
        private static Vector3 brokeAt;
        private static void OnBroke(Vector3 at, float radius) { broke = true; brokeAt = at; }

        private const float AttemptTimeoutSeconds = 60f;

        private static IEnumerator Main(string filter, bool quick)
        {
            var bench = Object.FindFirstObjectByType<LabSealBench>();
            var caster = Object.FindFirstObjectByType<SpellCaster>();
            var world = Object.FindFirstObjectByType<MagicWorld>();
            var player = GameObject.Find("Player");
            if (bench == null || caster == null || player == null) { report.AppendLine("falta el banco del laboratorio, el SpellCaster o el Player"); yield break; }
            typeof(LabSealBench).GetMethod("EnsureReady", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(bench, null);
            paper = bench.Canvas;
            if (paper != null) { paperSpare = Object.Instantiate(paper.gameObject); paperSpare.name = "HarnessPaperSpare"; paperSpare.SetActive(false); }
            var variants = TutorialChallenges.Variants(quick);
            report.AppendLine($"Ejercicios de tutoriales ({System.DateTime.Now:yyyy-MM-dd HH:mm}) — {variants.Count} variantes por ejercicio, sencillo = {TutorialChallenges.PassRate:P0}");
            report.AppendLine();

            var setups = new List<Setup>();
            foreach (var c in TutorialChallenges.All) setups.Add(Resolve(c));
            setups.AddRange(TowerSetups());
            // Pose inicial de todos los blancos, para devolverlos entre corrida y corrida.
            var home = new Dictionary<Rigidbody, (Vector3, Quaternion)>();
            foreach (var s in setups) RefreshTargets(s);
            foreach (var s in setups)
            {
                foreach (var tr in s.Targets) { var rb = tr != null ? tr.GetComponent<Rigidbody>() : null; if (rb != null) home[rb] = (rb.position, rb.rotation); }
                if (s.Easel != null) home[s.Easel] = (s.Easel.position, s.Easel.rotation);
            }

            var summary = new StringBuilder();
            foreach (var s in setups)
            {
                if (!string.IsNullOrEmpty(filter) && !s.Id.StartsWith(filter)) continue;
                report.AppendLine($"== {s.Id}  ({s.Sign}: {s.Sigil}{(s.SignId != null ? $" + {s.SignCount}x {s.SignId}" : "")}, {(s.FixedCanvas != null ? "lienzo fijo " + s.FixedCanvas.name : s.Flat ? "papel acostado" : "papel parado")})");
                if (s.Missing.Count > 0) report.AppendLine("   FALTA en la escena: " + string.Join(", ", s.Missing));
                if (bench.GlyphTemplate(s.Sigil) == null || (s.SignId != null && bench.GlyphTemplate(s.SignId) == null))
                {
                    report.AppendLine("   glifo desconocido: no se puede dibujar");
                    summary.AppendLine($"{s.Id,-18} --   glifo desconocido");
                    continue;
                }
                int passed = 0, counted = 0;
                bool idealOk = false;
                foreach (var v in variants)
                {
                    bool ok = false;
                    string detail = "";
                    // Tope por intento: si algo queda esperando para siempre (paso en archive.spike, 2026-12-07), se anota y se sigue.
                    float deadline = Time.realtimeSinceStartup + AttemptTimeoutSeconds;
                    bool timedOut = false;
                    foreach (var step in Attempt(s, v, bench, caster, world, player, home, r => { ok = r.ok; detail = r.detail; }))
                    {
                        if (Time.realtimeSinceStartup > deadline) { timedOut = true; break; }
                        yield return step;
                    }
                    if (timedOut) { ok = false; detail = $"TIEMPO AGOTADO (> {AttemptTimeoutSeconds:0} s)"; }
                    if (!v.Informative) { counted++; if (ok) passed++; }
                    if (v.Label == "ideal") idealOk = ok;
                    report.AppendLine($"   {(ok ? "OK  " : "MAL ")} {v.Label,-20} {(v.Informative ? "(informativa) " : "")}{detail}");
                }
                bool easy = TutorialChallenges.Easy(passed, counted, idealOk);
                string line = $"{s.Id,-18} {passed,2}/{counted}  {(easy ? "sencillo" : idealOk ? "DIFICIL" : "NO SALE")}";
                report.AppendLine("   => " + line);
                summary.AppendLine(line);
            }
            report.AppendLine();
            report.AppendLine("== Lienzos por sitio (radio 9 m: fijos, papeles sueltos, bandejas)");
            foreach (string site in new[] { TutorialChallenges.EarthSite, TutorialChallenges.WaterSite, TutorialChallenges.FireSite, TutorialChallenges.WindSite, "Struct_Archive" })
                report.AppendLine("   " + CanvasCensus(site));
            report.AppendLine();
            report.AppendLine("== Resumen");
            report.Append(summary);
            world?.ResetWorld();
        }

        // ---------------------------------------------------------------- una corrida

        private static IEnumerable Attempt(Setup s, ChallengeVariant v, LabSealBench bench, SpellCaster caster, MagicWorld world, GameObject player,
            Dictionary<Rigidbody, (Vector3, Quaternion)> home, System.Action<(bool ok, string detail)> done)
        {
            world?.ResetWorld();
            foreach (var r in ElementReactive.All) if (r != null) r.ResetState();
            foreach (var pair in home) Restore(pair.Key, pair.Value.Item1, pair.Value.Item2);
            s.Before?.Invoke();
            foreach (var w in Wait(0.6f)) yield return w;

            // Lienzo: el fijo del sitio o el papel del banco, puesto con el desvio de la variante.
            DrawingCanvas canvas = s.FixedCanvas != null ? s.FixedCanvas : Paper();
            if (canvas == null) { done((false, "sin papel de prueba")); yield break; }
            Vector3 aim = s.Aim.normalized;
            Vector3 standAt = s.StandAt;
            if (s.FixedCanvas == null)
            {
                Quaternion frame = Quaternion.LookRotation(aim, Mathf.Abs(aim.y) > 0.9f ? Vector3.forward : Vector3.up);
                // Papel «anclado» = lienzo fijo del plan: no se gira ni se corre; el que se corre es el jugador (abajo).
                Quaternion tilt = s.Anchored ? Quaternion.identity : Quaternion.AngleAxis(v.YawDeg, Vector3.up) * Quaternion.AngleAxis(v.PitchDeg, frame * Vector3.right);
                Vector3 offset = s.Anchored ? Vector3.zero : frame * v.Offset;
                Vector3 center = s.CanvasAt + offset;
                Vector3 normal = tilt * aim;
                var rb = canvas.GetComponent<Rigidbody>();
                if (rb != null) { if (!rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; } rb.isKinematic = true; }
                Transform t = canvas.transform;
                t.rotation = Quaternion.FromToRotation(canvas.FaceNormal, -normal) * t.rotation;   // tinta hacia quien dibuja
                t.position = center - t.rotation * canvas.CenterOffsetLocalScaled;
                standAt += offset;
                if (s.Anchored)
                {
                    Vector3 facing = Flat(s.CanvasAt - s.StandAt);
                    if (facing.sqrMagnitude < 1e-6f) facing = Vector3.forward;
                    standAt += Quaternion.LookRotation(facing) * new Vector3(v.Offset.x, 0f, v.Offset.z);
                }
            }
            else if (s.Easel != null)
            {
                // Caballete movible: quien dibuja lo gira hacia el blanco mas cercano (con el desvio de la variante) y se para detras del lienzo.
                Vector3 c0 = canvas.transform.position;
                Vector3 goal = s.Targets.Count > 0 ? Nearest(s.Targets, c0) : c0 + aim;
                Vector3 want = Quaternion.AngleAxis(v.YawDeg, Vector3.up) * Flat(goal - c0);
                Vector3 now = Flat(canvas.EmissionNormal(canvas.transform.position - Flat(-s.Easel.transform.forward)));   // hacia donde dispara hoy
                Quaternion turn = Quaternion.FromToRotation(now, want);
                Vector3 pivot = s.Easel.position;
                Quaternion rot = turn * s.Easel.rotation;
                s.Easel.isKinematic = true;
                s.Easel.position = pivot; s.Easel.rotation = rot;
                s.Easel.transform.SetPositionAndRotation(pivot, rot);
                Physics.SyncTransforms();
                yield return null;   // un cuadro: el lienzo acoplado sigue al caballete
                s.Easel.isKinematic = false;
                aim = want;
                Vector3 c1 = canvas.transform.position;
                standAt = c1 - want * 1.0f + Quaternion.LookRotation(want) * new Vector3(v.Offset.x, 0f, v.Offset.z);
                standAt.y = GroundY(standAt + Vector3.up * 0.5f);
            }
            else
            {
                // Lienzo fijo: el que se corre es el jugador (un paso al costado o atras).
                standAt += Quaternion.LookRotation(Flat(aim)) * new Vector3(v.Offset.x, 0f, v.Offset.z);
            }
            PlacePlayer(player, standAt, canvas.transform.position);
            Physics.SyncTransforms();
            yield return null;

            // Para un papel con tinta por su cara (no AwayFromViewer), el jugador lo da vuelta (F) si sale para su lado.
            Transform head = PlayerRegistry.Local != null ? PlayerRegistry.Local.Head : null;
            PlaceHead(head, standAt, canvas.transform.position);
            Vector3 viewer = head != null ? head.position : standAt + Vector3.up * 1.6f;
            // Un lienzo fijo o de caballete se deja como esta (su sentido lo decide el juego o su boton de invertir).
            if (s.FixedCanvas == null)
            {
                canvas.SetInkSign(1);
                if (Vector3.Dot(canvas.EmissionNormal(viewer), aim) < 0f) canvas.SetInkSign(-1);
            }
            Vector3 emission = canvas.EmissionNormal(viewer);

            Draw(canvas, s, v, bench);
            var bodies0 = Object.FindObjectsByType<ExpiringBody>(FindObjectsSortMode.None);
            int bodiesBefore = bodies0.Length;
            int crystalsBefore = Object.FindObjectsByType<CrystalTimedVisual>(FindObjectsSortMode.None).Length;
            var oldBodies = new HashSet<ExpiringBody>(bodies0);
            float rockSpeed = 0f;
            bool burningAtCast = s.Goal == ChallengeGoal.FireOut && s.Targets.Count > 0 && s.Targets[0] != null
                && s.Targets[0].GetComponentInChildren<ElementReactive>() is ElementReactive er0 && er0.State.Burning;
            int grassBefore = GrassFire.Current != null ? GrassFire.Current.BurningCells : 0;
            // Piso que se hunde (info8-suelo): el crater cae ADELANTE del papel acostado (SealFrame.Outward: el borde de arriba del dibujo,
            // lejos de quien dibuja), no debajo (el papel queda en el borde levantado). Se mide en 5 puntos de esa linea, antes y despues.
            bool sinking = s.Goal == ChallengeGoal.GroundSunk && SoftGround.Instance != null;
            Vector3 sinkDir = Flat(canvas.transform.up);
            if (sinkDir.sqrMagnitude < 1e-4f) sinkDir = Flat(canvas.transform.position - standAt);
            sinkDir = sinkDir.sqrMagnitude > 1e-4f ? sinkDir.normalized : Vector3.forward;
            var sinkBefore = new float[SinkSamples];
            for (int k = 0; k < SinkSamples; k++) sinkBefore[k] = sinking ? SoftGround.Instance.OffsetAt(SinkPoint(canvas.transform.position, sinkDir, k)) : 0f;
            Vector3 digAt = canvas.transform.position + sinkDir * 1.5f;
            bool canDig = sinking && SoftGround.Instance.CanDig(digAt, 1.5f);
            var start = new List<Vector3>();
            RefreshTargets(s);
            foreach (var tr in s.Targets) start.Add(tr != null ? Pos(tr) : Vector3.zero);
            broke = false;

            PlaceHead(head, standAt, canvas.transform.position);
            float headOff = head != null ? Vector3.Distance(Flat2(head.position), Flat2(standAt)) : -1f;
            SpellIR spell = caster.Cast(canvas);
            string cast = spell.valid ? $"{spell.element}{(spell.active ? "" : " (inactivo)")}" : "INVALIDO";

            bool hit = false, through = false, burning = false;
            var burnNames = new List<string>();
            var ringCounter = s.Goal == ChallengeGoal.TargetThroughRing ? Object.FindFirstObjectByType<RingCounter>() : null;   // tutoext30: el contador real del aro (su hueco) manda sobre la geometria del harness
            int ringPassesBefore = ringCounter != null ? ringCounter.Passes : 0;
            float maxLift = 0f, maxSpeed = 0f;
            string shot = null, field = null, ringTrail = "";
            var last = new List<Vector3>(start);
            float t0 = Time.time;
            while (Time.time - t0 < s.Wait)
            {
                for (int i = 0; i < s.Targets.Count; i++)
                {
                    var tr = s.Targets[i];
                    if (tr == null) continue;
                    Vector3 p = Pos(tr);
                    maxLift = Mathf.Max(maxLift, p.y - start[i].y);
                    if (tr.TryGetComponent(out Rigidbody trb)) maxSpeed = Mathf.Max(maxSpeed, trb.linearVelocity.magnitude);
                    if (s.Goal == ChallengeGoal.TargetThroughRing && CrossesRing(last[i], p, s.RingCenter, s.RingNormal)) through = true;
                    if (s.Goal == ChallengeGoal.TargetThroughRing) ringTrail = $"fin {(p - s.RingCenter).ToString("0.00")} del centro del aro (fuera de plano: {Vector3.Dot(p - s.RingCenter, s.RingNormal):0.00} m)";
                    var reactive = tr.GetComponentInChildren<ElementReactive>();
                    if (reactive != null && reactive.State.Burning) { burning = true; if (!burnNames.Contains(tr.name)) burnNames.Add(tr.name); }
                    last[i] = p;
                }
                if (s.Custom != null && s.Custom()) hit = true;
                if (s.Goal == ChallengeGoal.RockThrown)
                    foreach (var body in Object.FindObjectsByType<ExpiringBody>(FindObjectsSortMode.None))
                        if (!oldBodies.Contains(body) && body.TryGetComponent(out Rigidbody brb)) rockSpeed = Mathf.Max(rockSpeed, brb.linearVelocity.magnitude);
                if (shot == null && v.Label == "ideal" && Time.time - t0 > 1.2f) shot = Snap(s, standAt, canvas.transform.position, aim);
                if (field == null && Time.time - t0 > 0.9f)
                {
                    field = "sin campo";
                    foreach (var f in Output.MagicField.Active)
                        if (f != null)
                        {
                            var plan = PlanField?.GetValue(f) as SpellPlan;
                            string planText = plan != null ? $"plan {plan.Primitives}/{plan.Mode}, " : "";
                            field = $"{planText}campo desde {Vector3.Distance(f.Frame.Origin, canvas.transform.position):0.0} m del lienzo, dir a {Vector3.Angle(f.MainDirection, aim):0}° del blanco, largo {f.ConeLength:0.0} m, escala {f.Frame.Scale:0.00} (alcance del golpe {f.Frame.Scale * 3f:0.0} m), aplastar {f.CrushPower:0.0}, dir local al lienzo (der {Vector3.Dot(f.MainDirection, canvas.transform.right):0.00}, arriba {Vector3.Dot(f.MainDirection, canvas.transform.up):0.00}, normal {Vector3.Dot(f.MainDirection, f.Frame.Normal):0.00})";
                            float bestOff = float.MaxValue, bestAlong = 0f;
                            foreach (var tr in s.Targets)
                            {
                                if (tr == null) continue;
                                Vector3 o = Pos(tr) - f.Frame.Origin;
                                float along = Vector3.Dot(o, f.MainDirection), off = (o - f.MainDirection * along).magnitude;
                                if (off < bestOff) { bestOff = off; bestAlong = along; }
                            }
                            if (s.Targets.Count > 0) field += $", origen {f.Frame.Origin.ToString("0.00")} dir {f.MainDirection.ToString("0.00")} a {Vector3.Angle(f.MainDirection, Pos(s.Targets[0]) - f.Frame.Origin):0}° del primer blanco ({Pos(s.Targets[0]).ToString("0.00")})";
                            if (s.Targets.Count > 0) field += $", blanco mas cerca del eje: a {bestAlong:0.0} m por el eje y {bestOff:0.0} m de costado";
                            break;
                        }
                }
                yield return null;
            }

            bool ok;
            string what;
            if (s.Custom != null) { ok = hit; what = hit ? s.CustomLabel : "NO: " + s.CustomLabel; }
            else switch (s.Goal)
            {
                case ChallengeGoal.EarthBody:
                    int now = Object.FindObjectsByType<ExpiringBody>(FindObjectsSortMode.None).Length;
                    ok = now > bodiesBefore; what = $"cuerpos de tierra {bodiesBefore}->{now}"; break;
                case ChallengeGoal.CrystalBody:
                    int crystalsNow = Object.FindObjectsByType<CrystalTimedVisual>(FindObjectsSortMode.None).Length;
                    ok = crystalsNow > crystalsBefore; what = $"cristales {crystalsBefore}->{crystalsNow}"; break;
                case ChallengeGoal.RockFloats:
                    ok = RockFloating(out what); break;
                case ChallengeGoal.TargetsMoved:
                    float moved = MaxMoved(s.Targets, start);
                    ok = moved >= TutorialChallenges.MoveThreshold; what = $"blanco mas movido {moved:0.00} m"; break;
                case ChallengeGoal.TargetsInWater:
                    int wet = InWater(s.Targets);
                    ok = wet > 0; what = $"{wet} blanco(s) en el agua, el mas movido {MaxMoved(s.Targets, start):0.00} m"; break;
                case ChallengeGoal.TargetsBurning:
                    ok = burning; what = burning ? "se prendio: " + string.Join(", ", burnNames) : "ningun blanco se prendio"; break;
                case ChallengeGoal.FireNear:
                    int grass = GrassFire.Current != null ? GrassFire.Current.BurningCells : 0;
                    bool near = BurningNear(canvas.transform.position, 6f);
                    ok = grass > grassBefore || near; what = $"pasto ardiendo {grassBefore}->{grass}, objetos cerca {(near ? "si" : "no")}"; break;
                case ChallengeGoal.TargetsLifted:
                    ok = maxLift >= TutorialChallenges.LiftThreshold; what = $"elevacion maxima {maxLift:0.00} m"; break;
                case ChallengeGoal.TargetThroughRing:
                    through |= ringCounter != null && ringCounter.Passes > ringPassesBefore;
                    ok = through; what = through ? "una caja paso por el aro" : $"{ringTrail}; ninguna paso (la mas movida {MaxMoved(s.Targets, start):0.00} m, subio {maxLift:0.00} m)"; break;
                case ChallengeGoal.LampLit:
                    bool lamp = spell.valid && spell.element == ElementType.Light && LightCatchRules.Hits(canvas.transform.position, emission, s.AimPoint);
                    ok = lamp; what = $"luz {(spell.valid ? spell.element.ToString() : "-")}, lampara a {Vector3.Angle(emission, s.AimPoint - canvas.transform.position):0}° de la salida (max {LightCatchRules.MaxAngle:0})"; break;
                case ChallengeGoal.FireOut:
                    bool still = s.Targets.Count > 0 && s.Targets[0] != null && s.Targets[0].GetComponentInChildren<ElementReactive>() is ElementReactive er1 && er1.State.Burning;
                    ok = burningAtCast && !still; what = !burningAtCast ? "el blanco no estaba prendido (falta ElementReactive?)" : still ? "sigue prendido" : "se apago"; break;
                case ChallengeGoal.RockThrown:
                    ok = rockSpeed >= TutorialChallenges.ThrowSpeed; what = $"roca nueva a {rockSpeed:0.0} m/s (min {TutorialChallenges.ThrowSpeed:0})"; break;
                case ChallengeGoal.WallBroken:
                    bool targetBroke = false;
                    foreach (var tr in s.Targets) if (tr != null && tr.TryGetComponent(out Breakable brk) && brk.IsBroken) targetBroke = true;
                    // Con blanco, cuenta solo el blanco (info8: un corte en la pared del edificio de al lado no es el ejercicio).
                    ok = s.Targets.Count > 0 ? targetBroke : broke;
                    what = ok ? (s.Targets.Count > 0 ? "rompio el blanco" : $"rompio a {Vector3.Distance(brokeAt, s.CanvasAt):0.0} m del papel") : broke ? "rompio otra cosa, no el blanco" : "no rompio nada"; break;
                case ChallengeGoal.TargetsBroken:
                    int shattered = 0;
                    foreach (var tr in s.Targets)
                        if (tr == null || !tr.gameObject.activeInHierarchy || (tr.TryGetComponent(out ElementReactive er2) && er2.State.Broken)) shattered++;
                    ok = shattered > 0; what = ok ? $"{shattered} blanco(s) roto(s)" : "el blanco sigue entero";
                    foreach (var tr in s.Targets)
                        if (tr != null && tr.TryGetComponent(out ElementReactive er3))
                            what += $" [integridad {er3.State.Integrity:0.00}, perfil {(er3.Profile != null ? er3.Profile.name : "NINGUNO")}, rb {(tr.TryGetComponent(out Rigidbody rb3) ? rb3.mass + " kg" : "-")}]";
                    break;
                case ChallengeGoal.GroundSunk:
                    if (SoftGround.Instance == null) { ok = false; what = "no hay suelo blando (SoftGround) en la escena"; break; }
                    float drop = 0f; int dropAt = 0;
                    for (int k = 0; k < SinkSamples; k++)
                    {
                        float d = SoftGround.Instance.OffsetAt(SinkPoint(canvas.transform.position, sinkDir, k)) - sinkBefore[k];
                        if (d < drop) { drop = d; dropAt = k; }
                    }
                    ok = drop <= -TutorialChallenges.SinkDepth;
                    what = $"el suelo bajo {-drop:0.00} m a {SinkDistance(dropAt):0.0} m delante del papel (min {TutorialChallenges.SinkDepth:0.0}), CanDig a 1,5 m {(canDig ? "si" : "NO: algo fijo cerca o fuera del pasto")}"; break;
                default: ok = false; what = "?"; break;
            }
            float aimErr = Vector3.Angle(emission, aim);
            done((ok && spell.valid, $"[{cast}, emision a {aimErr:0}° del blanco, cabeza a {headOff:0.0} m del puesto; {field}] {what}{(s.Targets.Count > 0 ? $", vel. max {maxSpeed:0.0} m/s" : "")}{(shot != null ? "  captura: " + shot : "")}"));
        }

        // ---------------------------------------------------------------- dibujo

        /// <summary>Dibuja el sello del ejercicio en el lienzo con las torpezas de la variante (LabSealSynth, como el banco).</summary>
        private static void Draw(DrawingCanvas canvas, Setup s, ChallengeVariant v, LabSealBench bench)
        {
            LabSealSpec spec = LabSealSpec.Default();
            spec.recipeId = null;
            spec.sigilId = s.Sigil;
            spec.signId = s.SignId;
            spec.signCount = s.SignId != null ? s.SignCount : 0;
            spec.baseAngleDeg = s.SignAngle;
            spec.tremor = v.Tremor;
            spec.sigilScale = v.SigilScale;
            spec.signLength = v.SignLength;
            spec.ringGapDeg = v.RingGapDeg;
            spec.seed = v.Seed;
            List<List<Vector2>> strokes = !string.IsNullOrEmpty(s.DrawRecipe) ? bench.RecipeStrokes(s.DrawRecipe) : LabSealSynth.Build(spec, bench.GlyphTemplate);
            canvas.Clear();
            Vector2 iso = canvas.UvToIsotropic;
            foreach (var points in strokes)
            {
                for (int i = 0; i < points.Count; i++) points[i] = LabSealBenchMath.SquareToCanvasUv(points[i], iso);
                canvas.Session.AddStroke(new Stroke(points));
            }
            canvas.Redraw();
        }

        // ---------------------------------------------------------------- resolver ejercicios

        private static Setup Resolve(TutorialChallenge c)
        {
            var s = new Setup
            {
                Id = c.Id, Sign = c.Sign, Sigil = c.Sigil, SignId = c.SignId, SignCount = c.SignCount, SignAngle = c.SignAngle, DrawRecipe = c.DrawFromRecipe ? c.Recipe : null,
                Flat = c.Canvas == ChallengeCanvas.PaperFlat, Goal = c.Goal, Wait = c.Wait, Anchored = c.Anchored && c.Canvas != ChallengeCanvas.Fixed,
            };
            var site = GameObject.Find(c.Site);
            if (site == null) { s.Missing.Add(c.Site); return s; }
            Transform t = site.transform;
            Vector3 At(Vector3 local) { Vector3 p = t.TransformPoint(new Vector3(local.x, 0f, local.z)); p.y = GroundY(p) + local.y; return p; }
            s.CanvasAt = At(c.CanvasAt);
            s.StandAt = At(c.StandAt);
            s.Aim = c.Aim == Vector3.up ? Vector3.up : t.TransformDirection(c.Aim).normalized;
            s.AimPoint = s.CanvasAt + t.TransformVector(c.AimPoint - c.CanvasAt);   // relativo al lienzo: el suelo bajo la lampara puede ser un estante
            if (c.Canvas == ChallengeCanvas.Fixed)
            {
                var go = GameObject.Find(c.FixedCanvas);
                s.FixedCanvas = go != null ? go.GetComponentInChildren<DrawingCanvas>() : null;
                if (s.FixedCanvas == null) s.Missing.Add(c.FixedCanvas);
                else
                {
                    s.CanvasAt = s.FixedCanvas.transform.position;
                    s.Aim = t.forward;
                    if (!string.IsNullOrEmpty(c.Easel))
                    {
                        var easel = GameObject.Find(c.Easel);
                        s.Easel = easel != null ? easel.GetComponent<Rigidbody>() : null;
                        if (s.Easel == null) s.Missing.Add(c.Easel);
                    }
                }
            }
            foreach (string name in c.Targets)
            {
                var go = GameObject.Find(name);
                // El bloque rompible del Archivo lo arma el Build de los atriles; antes de eso se crea aca (en Play) para poder medir.
                if (go == null && name == TutorialChallenges.ArchiveCrushBlock)
                    go = MapTutorialStations.EnsureCrushBlock(t, t.GetComponentInChildren<MeshRenderer>()?.sharedMaterial);
                // Blancos de romper del Taller (info8): igual, se arman en Play si el Build todavia no los trajo.
                if (go == null && name == TutorialChallenges.EarthCrushRock)
                    go = MapTutorialStations.EnsureEarthCrushRock(t, t.GetComponentInChildren<MeshRenderer>()?.sharedMaterial);
                if (go == null && name == TutorialChallenges.EarthCrushWall)
                    go = MapTutorialStations.EnsureEarthCrushWall(t, t.GetComponentInChildren<MeshRenderer>()?.sharedMaterial);
                if (go == null) s.Missing.Add(name); else s.Targets.Add(go.transform);
            }
            // Preparacion del plan (TUTORIALES_PLAN): cajas livianas, la caja sobre el lienzo acostado y el blanco que arranca prendido.
            if (c.TargetMass > 0f || c.TargetOnCanvas || c.Goal == ChallengeGoal.FireOut)
            {
                var targets = s.Targets;
                Vector3 canvasAt = s.CanvasAt;
                float mass = c.TargetMass;
                bool onCanvas = c.TargetOnCanvas, ignite = c.Goal == ChallengeGoal.FireOut;
                s.Before = () =>
                {
                    foreach (var tr in targets)
                        if (mass > 0f && tr != null && tr.TryGetComponent(out Rigidbody mrb)) mrb.mass = mass;
                    if (onCanvas && targets.Count > 0 && targets[0] != null && targets[0].TryGetComponent(out Rigidbody crb))
                    {
                        var col = targets[0].GetComponentInChildren<Collider>();
                        float half = col != null ? col.bounds.extents.y : 0.15f;
                        Vector3 p = canvasAt + Vector3.up * (half + 0.04f);
                        Restore(crb, p, Quaternion.Euler(0f, crb.rotation.eulerAngles.y, 0f));
                    }
                    if (ignite && targets.Count > 0 && targets[0] != null)
                    {
                        var reactive = targets[0].GetComponentInChildren<ElementReactive>();
                        if (reactive != null) { var st = reactive.State; st.Burning = true; reactive.NetApply(st, false); }
                    }
                };
            }
            if (c.Goal == ChallengeGoal.TargetThroughRing)
            {
                // Aro del campo de viento (MapStructures.WindField.WfRing*): centro sobre el terreno mas alto de sus patas.
                float legX = MapStructures.WfRingRadius + 0.12f;
                Vector3 g = t.TransformPoint(new Vector3(0f, 0f, MapStructures.WfRingZ));
                g.y = Mathf.Max(TerrainY(t.TransformPoint(new Vector3(-legX, 0f, MapStructures.WfRingZ))), TerrainY(t.TransformPoint(new Vector3(legX, 0f, MapStructures.WfRingZ)))) + MapStructures.WfRingCenter;
                s.RingCenter = g;
                s.RingNormal = t.forward;
                if (c.Canvas != ChallengeCanvas.Fixed) s.Aim = (g - s.CanvasAt).normalized;   // el papel apunta al aro
            }
            else if (c.Canvas == ChallengeCanvas.PaperUpright && c.Aim == Vector3.forward && s.Targets.Count > 0)
            {
                // Quien dibuja apunta el papel al blanco mas cercano (no al horizonte: el viento a la altura del pecho pasa por encima de una caja).
                Vector3 best = Pos(s.Targets[0]);
                foreach (var tr in s.Targets) if ((Pos(tr) - s.CanvasAt).sqrMagnitude < (best - s.CanvasAt).sqrMagnitude) best = Pos(tr);
                s.Aim = (best - s.CanvasAt).normalized;
            }
            // Atriles de practica (MapTutorialStations): si el lienzo real ya esta en la escena se usa ese (fijo); si no, el papel con el
            // MISMO apunte que va a tener el atril (el del primer ejercicio de la estacion).
            string station = TutorialChallenges.StationOf(c);
            if (station != null)
            {
                var first = TutorialChallenges.StationPages(station)[0];
                var real = GameObject.Find(TutorialChallenges.CanvasName(station));
                var dc = real != null ? real.GetComponent<DrawingCanvas>() : null;
                if (dc != null)
                {
                    s.FixedCanvas = dc;
                    s.Easel = null;
                    s.Anchored = false;
                    s.CanvasAt = dc.transform.position;
                    s.Aim = MapTutorialStations.AimOf(first, dc.transform.position);
                }
                else if (c.Canvas == ChallengeCanvas.PaperUpright) s.Aim = MapTutorialStations.AimOf(first, s.CanvasAt);
            }
            return s;
        }

        /// <summary>La torre: pestillo de la puerta (viento). La cortina del piso 1 es por guion (pisos22); el contrapeso y la piedra se sacaron (arte-mapa3 y 4b).</summary>
        private static IEnumerable<Setup> TowerSetups()
        {
            var tutorial = TowerTutorial.Instance;
            if (tutorial == null) yield break;
            Vector3 o = tutorial.transform.position;
            Vector3 Polar(float r, float a, float y) => o + new Vector3(r * Mathf.Cos(a * Mathf.Deg2Rad), y, r * Mathf.Sin(a * Mathf.Deg2Rad));
            var props = tutorial.transform.Find(MapTutorial.PropsName);
            if (props == null) yield break;
            var latches = props.Find(MapTutorial.DoorLatchesName);
            var bar = latches?.Find("DoorLatch_Bar")?.GetComponent<TutorialCloth>();
            const float dist = 1.3f;

            // pisos22: la cortina del piso 1 (ClothName) es por guion: ni el viento ni un golpe la abren, solo el primer hechizo lanzado en el
            // atril 7 (World.TutorialFloorGuide). Ya no hay escenario de viento para ella.

            Vector3 barC = Polar(TowerBuilder.WallRadius(MapTutorial.LatchAngle, 0.12f) - MapTutorial.LatchGap, MapTutorial.LatchAngle, 1.5f);
            Vector3 barIn = barC - o; barIn.y = 0f; barIn.Normalize();
            if (bar != null)
                yield return Tower("tower.latch", "puerta: pestillo", "wind-directs-air", "column", 2, 0f, barC, barIn, dist, () => bar.IsOpen, "el pestillo cede", tutorial);
        }

        private static Setup Tower(string id, string sign, string sigil, string signId, int count, float angle, Vector3 target, Vector3 dir, float dist,
            System.Func<bool> done, string label, TowerTutorial tutorial)
        {
            Vector3 canvasAt = target - dir * dist;
            Vector3 stand = canvasAt - Flat(dir) * 1.0f;
            stand.y = GroundY(stand + Vector3.up * 0.5f);
            return new Setup
            {
                Id = id, Sign = sign, Sigil = sigil, SignId = signId, SignCount = count, SignAngle = angle,
                CanvasAt = canvasAt, Aim = dir, StandAt = stand, Custom = done, CustomLabel = label, Wait = 4f,
                Before = () => tutorial.Begin(),
            };
        }

        // ---------------------------------------------------------------- medidas

        private static float MaxMoved(List<Transform> targets, List<Vector3> start)
        {
            float max = 0f;
            for (int i = 0; i < targets.Count; i++)
                if (targets[i] != null) max = Mathf.Max(max, Vector3.Distance(Pos(targets[i]), start[i]));
            return max;
        }

        private static int InWater(List<Transform> targets)
        {
            int n = 0;
            foreach (var tr in targets)
            {
                if (tr == null) continue;
                Vector3 p = Pos(tr);
                // Una caja que flota no queda bajo la superficie: cuenta si esta sobre un volumen de agua y a la altura del agua (+35 cm).
                bool wet = p.y < ValleyShape.WaterLevel;
                foreach (var w in WaterVolume.All)
                {
                    if (w == null) continue;
                    Bounds b = w.Bounds;
                    if (p.x >= b.min.x && p.x <= b.max.x && p.z >= b.min.z && p.z <= b.max.z && p.y <= w.SurfaceY + 0.35f) wet = true;
                }
                if (wet) n++;
            }
            return n;
        }

        private static bool BurningNear(Vector3 p, float radius)
        {
            foreach (var r in ElementReactive.All)
                if (r != null && r.State.Burning && (r.transform.position - p).sqrMagnitude <= radius * radius) return true;
            return false;
        }

        private static bool RockFloating(out string what)
        {
            foreach (var body in Object.FindObjectsByType<ExpiringBody>(FindObjectsSortMode.None))
            {
                var rb = body.GetComponent<Rigidbody>();
                if (rb == null) continue;
                float above = rb.position.y - GroundY(rb.position + Vector3.up * 0.2f);
                if (above > 0.5f && rb.linearVelocity.magnitude < 1f) { what = $"roca flotando a {above:0.0} m"; return true; }
            }
            what = "ninguna roca flotando";
            return false;
        }

        private static bool CrossesRing(Vector3 a, Vector3 b, Vector3 center, Vector3 normal)
        {
            float da = Vector3.Dot(a - center, normal), db = Vector3.Dot(b - center, normal);
            if (da > 0f == db > 0f || Mathf.Approximately(da, db)) return false;
            Vector3 p = Vector3.Lerp(a, b, da / (da - db));
            return (p - center).magnitude <= MapStructures.WfRingRadius;
        }

        private static string CanvasCensus(string siteName)
        {
            var site = GameObject.Find(siteName);
            if (site == null) return $"{siteName}: no esta en la escena";
            Vector3 c = site.transform.position;
            int fixedCount = 0, loose = 0;
            foreach (var canvas in Object.FindObjectsByType<DrawingCanvas>(FindObjectsSortMode.None))
            {
                if ((canvas.transform.position - c).sqrMagnitude > 81f) continue;
                if (canvas.GetComponentInParent<Rigidbody>() != null && !canvas.GetComponentInParent<Rigidbody>().isKinematic) loose++; else fixedCount++;
            }
            int trays = 0;
            foreach (var supply in Object.FindObjectsByType<SupplyPoint>(FindObjectsSortMode.None))
                if ((supply.transform.position - c).sqrMagnitude <= 81f) trays++;
            return $"{siteName,-22} fijos {fixedCount}, papeles sueltos {loose}, puntos de reposicion {trays}{(fixedCount + loose + trays == 0 ? "  <- SIN LIENZO" : "")}";
        }

        // ---------------------------------------------------------------- utilidades

        /// <summary>
        /// Vuelve a buscar por nombre los blancos destruidos (un ejercicio anterior los rompio o se rehicieron); la primera vez anota los
        /// nombres. Un blanco que no aparece queda null y se saltea (no corta la corrida).
        /// </summary>
        private static void RefreshTargets(Setup s)
        {
            if (s.TargetNames.Count != s.Targets.Count)
            {
                s.TargetNames.Clear();
                foreach (var tr in s.Targets) s.TargetNames.Add(tr != null ? tr.name : null);
            }
            for (int i = 0; i < s.Targets.Count; i++)
            {
                if (s.Targets[i] != null || string.IsNullOrEmpty(s.TargetNames[i])) continue;
                var go = GameObject.Find(s.TargetNames[i]);
                if (go != null) s.Targets[i] = go.transform;
            }
        }

        // ---- piso que se hunde (info8-suelo): puntos a 0,5 / 1 / 1,5 / 2 / 2,5 m delante del papel acostado
        private const int SinkSamples = 5;
        private static float SinkDistance(int k) => 0.5f * (k + 1);
        private static Vector3 SinkPoint(Vector3 paper, Vector3 dir, int k) => paper + dir * SinkDistance(k);

        /// <summary>Centro de un blanco: el de masa si es un cuerpo, el de sus renderers si es estatico.</summary>
        private static Vector3 Pos(Transform t)
        {
            if (t == null) return Vector3.zero;   // destruido (MissingReference cortaba la corrida en toy.bridge, tanda 3 de PC2)
            var rb = t.GetComponent<Rigidbody>();
            if (rb != null) return rb.worldCenterOfMass;
            var r = t.GetComponentInChildren<Renderer>();
            return r != null ? r.bounds.center : t.position;
        }

        /// <summary>Captura desde atras y arriba del jugador mirando hacia el blanco (Logs/tutorials/&lt;id&gt;.png).</summary>
        private static string Snap(Setup s, Vector3 stand, Vector3 canvasAt, Vector3 aim)
        {
            Vector3 fwd = Flat(aim.y > 0.9f ? canvasAt - stand : aim);
            Vector3 eye = stand - fwd * 2.5f + Vector3.up * 3.2f;
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "tutorials", s.Id + ".png"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            try { HarnessCapture.Capture(path, eye, canvasAt + fwd * 3f); } catch (System.Exception e) { return "error " + e.Message; }
            return "Logs/tutorials/" + s.Id + ".png";
        }

        private static void Restore(Rigidbody rb, Vector3 position, Quaternion rotation)
        {
            if (rb == null) return;
            bool kin = rb.isKinematic;
            rb.isKinematic = true;
            rb.position = position;
            rb.rotation = rotation;
            rb.transform.SetPositionAndRotation(position, rotation);
            if (!kin) { rb.isKinematic = false; rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        }

        /// <summary>Para al jugador local en el puesto (pies), mirando al lienzo. Su cuerpo queda quieto: la cabeza decide hacia donde sale un papel.</summary>
        private static void PlacePlayer(GameObject fallback, Vector3 feet, Vector3 lookAt)
        {
            var ctx = PlayerRegistry.Local;
            Transform root = ctx != null && ctx.Root != null ? ctx.Root : fallback.transform;
            var cc = root.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            Vector3 look = Flat(lookAt - feet);
            Quaternion rot = Quaternion.LookRotation(look.sqrMagnitude > 1e-4f ? look : Vector3.forward);
            Vector3 at = feet + Vector3.up * 0.05f;
            if (root.TryGetComponent(out Rigidbody rb))
            {
                if (!rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
                rb.position = at;
                rb.rotation = rot;
            }
            root.SetPositionAndRotation(at, rot);
            if (cc != null) cc.enabled = true;
            Physics.SyncTransforms();
        }

        /// <summary>
        /// La camara del PC no es hija del cuerpo (lo sigue aparte): al teletransportar queda lejos. Se la pone a la altura de los ojos (1,6 m)
        /// mirando al lienzo, que es donde la tendria quien dibuja; es la que decide hacia donde sale un papel (EmissionSide.AwayFromViewer).
        /// </summary>
        private static void PlaceHead(Transform head, Vector3 feet, Vector3 lookAt)
        {
            if (head == null) return;
            Vector3 eye = feet + Vector3.up * EyeHeight;
            head.SetPositionAndRotation(eye, Quaternion.LookRotation((lookAt - eye).sqrMagnitude > 1e-4f ? lookAt - eye : Vector3.forward));
        }

        private const float EyeHeight = 1.6f;

        private static Vector2 Flat2(Vector3 v) => new Vector2(v.x, v.z);

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }

        private static float TerrainY(Vector3 p)
        {
            var terrain = Terrain.activeTerrain;
            return terrain != null ? terrain.SampleHeight(p) + terrain.transform.position.y : GroundY(p);
        }

        private static Vector3 Nearest(List<Transform> targets, Vector3 from)
        {
            Vector3 best = from + Vector3.one * 1e4f;
            foreach (var tr in targets) if (tr != null && (Pos(tr) - from).sqrMagnitude < (best - from).sqrMagnitude) best = Pos(tr);
            return best;
        }

        /// <summary>Altura del piso firme (colliders estaticos, sin triggers) bajo un punto; el del terreno si no hay nada.</summary>
        private static float GroundY(Vector3 p)
        {
            float best = float.NegativeInfinity;
            foreach (var hit in Physics.RaycastAll(p + Vector3.up * 3f, Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.rigidbody != null && !hit.rigidbody.isKinematic) continue;
                if (hit.collider.GetComponentInParent<CharacterController>() != null) continue;
                if (hit.collider.name == "Col_Post" || hit.collider.GetComponentInParent<DrawingCanvas>() != null) continue;   // atriles de practica
                if (hit.point.y > best) best = hit.point.y;
            }
            if (!float.IsNegativeInfinity(best)) return best;
            var terrain = Terrain.activeTerrain;
            return terrain != null ? terrain.SampleHeight(p) + terrain.transform.position.y : p.y;
        }

        private static IEnumerable Wait(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end) yield return null;
        }
    }
}
