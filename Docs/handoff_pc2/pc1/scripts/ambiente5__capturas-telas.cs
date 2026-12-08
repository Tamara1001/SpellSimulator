using UnityEngine;
using UnityEditor;
using SpellSimulator.EditorTools;
using SpellSimulator.World.Ambient;

// Ambiente 5, banderines y estandartes. En Play (PC, ~8 s despues de entrar), sin guardar nada. Fija el reloj del viento
// (_AmbientWind) en 3 momentos y saca cada estandarte de frente y de costado (de costado se ve si el emblema y las franjas se
// despegan de la tela). Se corre ANTES de instalar (sale "antes_") y despues de resegmentar (sale "despues_"): lo decide
// mirando si las mallas ya estan cortadas en filas de 0,1 m. Capturas en Logs/ambiente5/telas/.
internal class CommandScript : IRunCommand
{
    static readonly string[] Targets = { "TowerBanner_0", "ArchiveBanner_2", "FieldBanner_WindField" };
    static readonly int WindId = Shader.PropertyToID("_AmbientWind");
    static readonly float[] Clock = { 0.0f, 0.55f, 1.3f };

    static bool Sliced(Mesh m)
    {
        var p = m.vertices;
        var t = m.triangles;
        for (int i = 0; i < t.Length; i += 3)
        {
            float lo = Mathf.Min(p[t[i]].y, Mathf.Min(p[t[i + 1]].y, p[t[i + 2]].y)), hi = Mathf.Max(p[t[i]].y, Mathf.Max(p[t[i + 1]].y, p[t[i + 2]].y));
            if (Mathf.Ceil((lo + 1e-4f) / 0.1f) * 0.1f < hi - 1e-4f) return false;
        }
        return true;
    }

    public void Execute(ExecutionResult result)
    {
        if (!EditorApplication.isPlaying) { result.LogError("correr en Play"); return; }
        string dir = "C:/Tamara/Unity/SpellSimulator/Logs/ambiente5/telas/";
        System.IO.Directory.CreateDirectory(dir);
        Vector4 windWas = Shader.GetGlobalVector(WindId);
        var log = new System.Text.StringBuilder();
        string stage = null;
        try
        {
            foreach (string n in Targets)
            {
                var go = GameObject.Find(n);
                if (go == null) { log.Append(" | ").Append(n).Append(": NO ESTA"); continue; }
                // El estandarte de campo es el mastil: la tela es su hijo "Cloth" (y el Glow, apagado hasta leer el libro).
                var cloth = go.GetComponent<AmbientCloth>() != null ? go.transform : go.transform.Find("Cloth");
                if (cloth == null) { log.Append(" | ").Append(n).Append(": sin AmbientCloth"); continue; }
                var mf = cloth.GetComponent<MeshFilter>();
                var mr = cloth.GetComponent<MeshRenderer>();
                bool sliced = Sliced(mf.sharedMesh);
                stage = stage ?? (sliced ? "despues_" : "antes_");
                log.Append(" | ").Append(n).Append(": tris ").Append(mf.sharedMesh.triangles.Length / 3).Append(sliced ? " (cortada)" : " (sin cortar)")
                   .Append(", flameo ").Append(mr.sharedMaterial.HasProperty("_ClothFlutter") ? mr.sharedMaterial.GetFloat("_ClothFlutter").ToString("0.00") : "-");
                Bounds b = mr.bounds;
                float dist = Mathf.Max(1.2f, b.size.y * 1.4f);
                Vector3 face = cloth.forward, right = cloth.right;
                for (int k = 0; k < Clock.Length; k++)
                {
                    // Viento de costado y rafaga media, con el reloj fijo (AmbientWind lo vuelve a poner en el proximo frame).
                    Vector2 dir2 = new Vector2(right.x, right.z).normalized;
                    Shader.SetGlobalVector(WindId, new Vector4(dir2.x, 0.6f, dir2.y, Clock[k]));
                    HarnessCapture.Capture($"{dir}{stage}{n}_frente_t{k}.png", b.center + face * dist, b.center, 1100, 1100, 60f);
                    HarnessCapture.Capture($"{dir}{stage}{n}_costado_t{k}.png", b.center + (right * 0.92f + face * 0.4f).normalized * dist, b.center, 1100, 1100, 60f);
                }
            }
        }
        finally
        {
            Shader.SetGlobalVector(WindId, windWas);
        }
        result.Log("Telas (" + (stage ?? "?") + "): capturas en " + dir + log);
    }
}
