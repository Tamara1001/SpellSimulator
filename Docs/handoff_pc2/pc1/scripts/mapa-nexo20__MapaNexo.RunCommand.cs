using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using SpellSimulator.World.Map;

// Tanda mapa-nexo20: capturas de los tableros del mapa (después del Build; sirve en Play o en Edit, no mueve al jugador).
// Por cada tablero de MapBoardSites pone una cámara temporal en el lugar del lector, a 1,6 m, mirando el cuadro, y guarda
// Docs/Capturas/mapa_<tablero>.png (1600×1000). Además, del tablero del Nexo: un primer plano de la leyenda con un portal
// marcado (mapa_nexo_portal.png) y otro con una zona marcada (mapa_nexo_zona.png); al final deja la selección como estaba.
// Log: "[Mapa] tableros 4/4 … info en reposo='' …".
internal class CommandScript : IRunCommand
{
    const string Dir = "Docs/Capturas/";
    const int W = 1600, H = 1000;

    static void Shot(Vector3 eye, Vector3 target, float fov, string file)
    {
        var go = new GameObject("MapaNexoCaptureCam");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 400f;
            go.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye, Vector3.up));
            var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            Directory.CreateDirectory(Dir);
            File.WriteAllBytes(Dir + file, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
        finally { Object.DestroyImmediate(go); }
    }

    // Select/SelectPortal solo cambian la marca; el texto y la barra los pone Update. Acá se fuerzan en el momento.
    static void Mark(TowerMap map, int entry)
    {
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        typeof(TowerMap).GetField("selected", flags)?.SetValue(map, entry);
        typeof(TowerMap).GetMethod("ForceShow", flags)?.Invoke(map, null);
    }

    public void Execute(ExecutionResult result)
    {
        var log = new StringBuilder("[Mapa] ");
        int found = 0;
        TowerMap nexus = null;
        foreach (MapBoardSite site in MapBoardSites.All)
        {
            GameObject board = GameObject.Find(site.ObjectName);
            if (board == null) { log.Append(site.ObjectName).Append("=FALTA "); continue; }
            found++;
            if (nexus == null) nexus = board.GetComponent<TowerMap>();
            Vector3 center = board.transform.position;
            Vector3 eye = new Vector3(site.Viewer.x, center.y, site.Viewer.y);
            // Si el lector queda muy cerca, se retrocede para que entre el cuadro entero.
            Vector3 flat = Vector3.ProjectOnPlane(eye - center, Vector3.up);
            if (flat.magnitude < 1.9f) eye = center + (flat.sqrMagnitude > 1e-4f ? flat.normalized : -board.transform.forward) * 1.9f;
            Shot(eye, center, 48f, "mapa_" + site.ObjectName + ".png");
            log.Append(site.ObjectName).Append($"=ok({center.x:F1},{center.z:F1}) ");
        }
        log.Insert(7, $"tableros {found}/{MapBoardSites.All.Length} ");

        if (nexus != null)
        {
            var info = nexus.transform.Find("Info")?.GetComponent<TMPro.TextMeshPro>();
            log.Append($"info en reposo='{(info != null ? info.text : "sin Info")}' ");
            int before = nexus.Selected;
            Transform t = nexus.transform;
            // Primer plano de la columna derecha (título, lo apuntado y la leyenda), a 0,75 m.
            Vector3 column = t.TransformPoint(new Vector3(MapProjection.ColumnX, 0f, 0f));
            Vector3 eye = column - t.forward * 0.75f;
            if (nexus.PortalCount > 0)
            {
                Mark(nexus, nexus.ZoneCount);
                Shot(eye, column, 60f, "mapa_nexo_portal.png");
                log.Append($"portal='{(info != null ? info.text.Replace("\n", " | ") : "")}' ");
            }
            Mark(nexus, 0);
            Shot(eye, column, 60f, "mapa_nexo_zona.png");
            // Primer plano del dibujo (sellos, sigilos de portal, rosa y «Estás aquí»), a 0,9 m.
            Vector3 table = t.TransformPoint(new Vector3(MapProjection.TableCenter.x, MapProjection.TableCenter.y, 0f));
            Shot(table - t.forward * 0.9f, table, 55f, "mapa_nexo_dibujo.png");
            Mark(nexus, before);
        }
        Debug.Log(log.ToString());
        result.Log(log.ToString());
    }
}
