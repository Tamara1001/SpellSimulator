using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Sonda de la estacion de viento: en Play lanza un hechizo de viento sobre la pizarra de la torre y mide cuanto se
    /// movieron las hojas, plumas y banderines en 4 s. Resultado en Logs/harness-windprobe.txt. Uso por MCP: HarnessWindProbe.Run().
    /// </summary>
    public static class HarnessWindProbe
    {
        private const string FlagKey = "HarnessWindProbe.State";
        private static readonly string ResultPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "harness-windprobe.txt"));
        private static Vector3[] start;
        private static Rigidbody[] tracked;
        private static string[] names;
        private static float castTime;
        private static string castInfo = "";

        public static void Run()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ResultPath));
            File.WriteAllText(ResultPath, "RUNNING");
            EditorSceneManagerSave();
            SessionState.SetInt(FlagKey, 1);
            EditorApplication.isPlaying = true;
        }

        private static void EditorSceneManagerSave() => UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();

        [InitializeOnLoadMethod]
        private static void Hook() => EditorApplication.update += Tick;

        private static void Tick()
        {
            int state = SessionState.GetInt(FlagKey, 0);
            if (state == 0 || !EditorApplication.isPlaying) return;
            if (state == 1)
            {
                if (Time.frameCount < 60) return;
                // El lienzo se elige por nombre (EditorPrefs HarnessWindProbe.Canvas; por defecto la pizarra de la torre del vigia, que NO es
                // cuadrada). Se miden todos los cuerpos sueltos a menos de 30 m de el: la estacion vieja (WindSheet_, Feather_, Pennant_) ya no
                // esta tras el rework del mapa.
                string canvasName = EditorPrefs.GetString("HarnessWindProbe.Canvas", "Slate_Watchtower");
                var board = GameObject.Find(canvasName);
                var canvas = board != null ? board.GetComponent<SpellSimulator.Canvas.DrawingCanvas>() : null;
                if (canvas == null) { Finish("FAIL sin lienzo " + canvasName); return; }
                var list = new System.Collections.Generic.List<string>();
                var bodies = new System.Collections.Generic.List<Rigidbody>();
                foreach (var rb in Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (!rb.isKinematic && (rb.position - board.transform.position).sqrMagnitude < 900f) { list.Add(rb.name); bodies.Add(rb); }
                names = list.ToArray();
                tracked = bodies.ToArray();
                start = new Vector3[names.Length];
                for (int i = 0; i < names.Length; i++) start[i] = tracked[i].position;
                var iso = canvas.UvToIsotropic;
                var spell = HarnessSeals.Cast(canvasName, "wind-directs-air", ("column", 270f), ("column", 90f));
                castInfo = $"lienzo={canvasName} {iso.x:0.00}x{iso.y:0.00} hechizo valido={spell.valid} elemento={spell.element} direccion={spell.direction}";
                castTime = Time.time;
                SessionState.SetInt(FlagKey, 2);
            }
            else if (state == 2 && Time.time - castTime > 4f)
            {
                var sb = new StringBuilder("RESULT " + castInfo + "\n");
                int moved = 0;
                var lines = new System.Collections.Generic.List<(float d, string text)>();
                for (int i = 0; i < names.Length; i++)
                {
                    if (tracked[i] == null) { lines.Add((99f, $"{names[i]}: desaparecio")); continue; }
                    float d = Vector3.Distance(start[i], tracked[i].position);
                    if (d > 0.05f) moved++;
                    lines.Add((d, $"{names[i]}: movio {d:0.00} m"));
                }
                lines.Sort((x, y) => y.d.CompareTo(x.d));
                sb.AppendLine($"cuerpos sueltos cerca: {names.Length}, movidos mas de 5 cm: {moved}");
                for (int i = 0; i < lines.Count && i < 25; i++) sb.AppendLine(lines[i].text);
                Finish(sb.ToString());
            }
        }

        private static void Finish(string text)
        {
            SessionState.SetInt(FlagKey, 0);
            File.WriteAllText(ResultPath, text);
            EditorApplication.isPlaying = false;
        }
    }
}
