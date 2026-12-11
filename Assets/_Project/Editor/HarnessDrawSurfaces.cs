using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.World;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Mide dibujar sobre el suelo con la misma puntería que la pluma (<see cref="PhysicalTool.TryShootRay"/>):
    /// (1) una grilla de puntos de todo el mapa: ¿se puede EMPEZAR un trazo? y si no, qué lo tapa; (2) líneas largas
    /// que cruzan bordes de trozos del suelo: ¿el trazo se corta? y dónde (distancia al inicio, trozo, calcomanía).
    /// Menú: SpellSimulator/Harness/Run Draw Surfaces. Resultado: Logs/harness-drawsurfaces.txt.
    /// </summary>
    public static class HarnessDrawSurfaces
    {
        private const string FlagKey = "HarnessDrawSurfaces.Running";
        private const string StartFrameKey = "HarnessDrawSurfaces.StartFrame";
        private const int WarmupFrames = 90;
        private static readonly string ResultPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "harness-drawsurfaces.txt"));
        private static IEnumerator routine;

        [MenuItem("SpellSimulator/Harness/Run Draw Surfaces")]
        public static void Run()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ResultPath));
            File.WriteAllText(ResultPath, "RUNNING");
            SessionState.SetBool(FlagKey, true);
            SessionState.SetInt(StartFrameKey, -1);
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        private static void Hook() => EditorApplication.update += Tick;

        private static void Tick()
        {
            if (!SessionState.GetBool(FlagKey, false) || !EditorApplication.isPlaying) return;
            int start = SessionState.GetInt(StartFrameKey, -1);
            if (start < 0) { SessionState.SetInt(StartFrameKey, Time.frameCount); routine = null; return; }
            if (Time.frameCount - start < WarmupFrames) return;
            if (routine == null) routine = Probe();
            bool more;
            try { more = routine.MoveNext(); }
            catch (System.Exception e) { File.WriteAllText(ResultPath, "EXCEPCION " + e); more = false; }
            if (more) return;
            SessionState.SetBool(FlagKey, false);
            EditorApplication.isPlaying = false;
        }

        private static bool Ground(float x, float z, out RaycastHit hit)
        {
            return Physics.Raycast(new Vector3(x, 300f, z), Vector3.down, out hit, 600f, ~0, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Ojo a 1,7 m sobre el suelo bajo el ojo (no adentro de la loma que queda detras).</summary>
        private static Vector3 Eye(Vector3 point, Vector3 back)
        {
            Vector3 e = point + back;
            float y = Ground(e.x, e.z, out RaycastHit g) ? Mathf.Max(g.point.y, point.y) : point.y;
            return new Vector3(e.x, y + 1.7f, e.z);
        }

        private static string Tag(Collider c)
        {
            if (c == null) return "nada";
            string n = c.name.StartsWith("TerrainCol_") ? "TerrainCol" : c.name;
            return n + (c.GetComponentInParent<Inscribable>() == null ? "(sin Inscribable)" : "");
        }

        private static IEnumerator Probe()
        {
            var menu = UI.MainMenu.Instance;
            if (menu != null) menu.EnterSandbox();
            yield return null;
            int wf = Time.frameCount + 60;
            while (Time.frameCount < wf) yield return null;

            var pen = GameObject.Find("Pen")?.GetComponent<PhysicalTool>();
            var terrain = GameObject.Find("Terrain");
            if (pen == null || terrain == null) { File.WriteAllText(ResultPath, "FAIL: sin Pen o Terrain"); yield break; }
            var sb = new StringBuilder();
            var tcol = terrain.GetComponent<MeshCollider>();
            var trend = terrain.GetComponent<Renderer>();
            Bounds b = trend != null ? trend.bounds : new Bounds(Vector3.zero, new Vector3(200, 50, 200));
            sb.AppendLine($"Terreno bounds {b.min:F0} .. {b.max:F0}");

            // --- 1) grilla: se puede empezar un trazo?
            int total = 0, ok = 0, water = 0;
            var causes = new Dictionary<string, int>();
            var samples = new Dictionary<string, Vector3>();
            float waterLevel = World.Map.ValleyShape.WaterLevel;
            var good = new List<Vector3>();
            int i = 0;
            for (float x = b.min.x + 2f; x < b.max.x - 2f; x += 5f)
                for (float z = b.min.z + 2f; z < b.max.z - 2f; z += 5f)
                {
                    if (!Ground(x, z, out RaycastHit g)) continue;
                    if (g.point.y < waterLevel + 0.05f) { water++; continue; }
                    total++;
                    float a = (i++ % 8) * Mathf.PI / 4f;
                    Vector3 back = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 2.5f;
                    Vector3 eye = Eye(g.point, back);
                    var ray = new Ray(eye, (g.point - eye).normalized);
                    Inscribable.ClearAll();
                    if (pen.TryShootRay(ray, 5f, out _, out DrawingCanvas c, true) && c != null) { ok++; good.Add(g.point); continue; }
                    string cause = "tapa: ";
                    if (Physics.Raycast(ray, out RaycastHit first, 5f, ~0, QueryTriggerInteraction.Collide)) cause += Tag(first.collider) + (first.collider.isTrigger ? " [trigger]" : "");
                    else cause += "nada (fuera de alcance?)";
                    causes[cause] = causes.TryGetValue(cause, out int n) ? n + 1 : 1;
                    if (!samples.ContainsKey(cause)) samples[cause] = g.point;
                }
            sb.AppendLine($"[1] EMPEZAR trazo: {ok}/{total} ok ({water} puntos de agua omitidos)");
            foreach (var kv in causes) sb.AppendLine($"    {kv.Value,4} x {kv.Key}  (ej. {samples[kv.Key]:F1})");

            // --- 2) lineas largas
            sb.AppendLine("[2] LINEAS (12 m, paso 0,25 m, camara 2,5 m detras): distancia donde se corta / total pasos fallidos");
            int lines = 0, cut = 0;
            var rng = new System.Random(7);
            int tries = 0;
            while (lines < 40 && tries++ < 400 && good.Count > 0)
            {
                Vector3 p0 = good[rng.Next(good.Count)];
                float ang = (float)(rng.NextDouble() * Mathf.PI * 2);
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                Inscribable.ClearAll();
                int wfN = Time.frameCount + 2; while (Time.frameCount < wfN) yield return null;
                DrawingCanvas first = null;
                string firstChunk = null;
                float cutAt = -1f; string why = "";
                int failSteps = 0, steps = 0;
                string chunkAtCut = "";
                bool started = true;
                for (float d = 0f; d <= 12f; d += 0.25f)
                {
                    if (!Ground(p0.x + dir.x * d, p0.z + dir.z * d, out RaycastHit g)) break;
                    steps++;
                    string chunk = g.collider.name;
                    Vector3 eye = Eye(g.point, -dir * 2.5f);
                    var ray = new Ray(eye, (g.point - eye).normalized);
                    bool hit = pen.TryShootRay(ray, 5f, out _, out DrawingCanvas c, d == 0f, first);
                    if (d == 0f)
                    {
                        if (!hit || c == null) { started = false; break; }
                        first = c; firstChunk = chunk;
                        continue;
                    }
                    if (!hit || c != first)
                    {
                        failSteps++;
                        if (cutAt < 0f)
                        {
                            cutAt = d; chunkAtCut = chunk;
                            Vector3 dc = first != null ? first.transform.position : Vector3.zero;
                            why = $"decal a {Vector3.Distance(dc, g.point):F1} m; suelo {chunk}" + (chunk != firstChunk ? " (OTRO trozo)" : "")
                                + (hit ? " (otro lienzo)" : "");
                        }
                    }
                }
                if (!started) continue;
                lines++;
                if (cutAt >= 0f) { cut++; sb.AppendLine($"    linea {lines} desde {p0:F1} dir {ang * Mathf.Rad2Deg:F0}°: CORTA en {cutAt:F2} m, {failSteps}/{steps} pasos fallan; {why}"); }
            }
            sb.AppendLine($"[2] {cut} de {lines} lineas se cortan");

            // --- 3) mesas: tablero superior
            int tOk = 0, tTotal = 0;
            var seen = new HashSet<Transform>();
            foreach (var col in Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (col == null || col.isTrigger) continue;
                string n = col.name.ToLowerInvariant();
                Transform root = col.transform;
                bool table = n.Contains("mesa") || n.Contains("table") || n.Contains("desk") || n.Contains("bench") || n.Contains("banco");
                if (!table) continue;
                Bounds cb = col.bounds;
                if (cb.size.y > 1.2f || cb.size.x < 0.4f) continue;
                Vector3 top = new Vector3(cb.center.x, cb.max.y, cb.center.z);
                Vector3 eye = top + new Vector3(1.2f, 1.0f, 0f);
                var ray = new Ray(eye, (top - eye).normalized);
                Inscribable.ClearAll();
                int wfT = Time.frameCount + 2; while (Time.frameCount < wfT) yield return null;
                tTotal++;
                bool ok3 = pen.TryShootRay(ray, 5f, out _, out DrawingCanvas c3, true) && c3 != null;
                if (ok3) tOk++;
                else
                {
                    string cause = Physics.Raycast(ray, out RaycastHit f, 5f, ~0, QueryTriggerInteraction.Ignore) ? Tag(f.collider) : "nada";
                    sb.AppendLine($"    mesa «{col.name}» en {top:F1} (padre {col.transform.parent?.name}): NO deja; tapa {cause}");
                }
            }
            sb.AppendLine($"[3] MESAS: {tOk}/{tTotal} dejan empezar un trazo");

            // --- 4) espejo
            foreach (var m in Object.FindObjectsByType<PlanarMirror>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                Vector3 c = m.transform.position;
                Vector3 eye = c + m.transform.forward * 1.5f + Vector3.up * 0.2f;
                var ray = new Ray(eye, (c - eye).normalized);
                Inscribable.ClearAll();
                int wfM = Time.frameCount + 2; while (Time.frameCount < wfM) yield return null;
                bool okm = pen.TryShootRay(ray, 5f, out Vector2 uvm, out DrawingCanvas cm, true) && cm != null;
                string cause = Physics.Raycast(ray, out RaycastHit f, 5f, ~0, QueryTriggerInteraction.Ignore) ? Tag(f.collider) : "nada";
                sb.AppendLine($"[4] ESPEJO {m.transform.root.name}/{m.transform.parent?.parent?.name}: {(okm ? "deja dibujar" : "NO deja")}; primer golpe {cause}"
                    + (okm ? $"; decal a {Vector3.Dot(cm.transform.position - c, m.transform.forward) * 100f:F1} cm del vidrio, lado {cm.transform.lossyScale.x:F2} m" : ""));
            }
            Inscribable.ClearAll();
            File.WriteAllText(ResultPath, sb.ToString());
            Debug.Log("[DrawSurfaces] listo, ver Logs/harness-drawsurfaces.txt");
        }
    }
}
