using UnityEngine;
using UnityEditor;
using SpellSimulator.EditorTools;

// Ambiente 7, FUERA de Play, con Pradera abierta. Tres fotos: una caja grande y una chica de cerca (desde arriba, como se ven en
// el visor) y TowerBanner_0 de costado con viento fuerte fijo (flameo x3 por MaterialPropertyBlock y _AmbientWind global, solo para
// la foto: al final vuelve todo como estaba). La primera vez saca antes_*, despues despues_* (si ya esta antes_caja_grande.png).
// Compila antes de instalar (no usa nada de la tanda). Capturas en Logs/ambiente7/.
internal class CommandScript : IRunCommand
{
    static readonly int FlutterId = Shader.PropertyToID("_ClothFlutter"), LengthId = Shader.PropertyToID("_ClothLength"), WindId = Shader.PropertyToID("_AmbientWind");

    public void Execute(ExecutionResult result)
    {
        if (EditorApplication.isPlaying) { result.LogError("correr fuera de Play"); return; }
        string dir = "C:/Tamara/Unity/SpellSimulator/Logs/ambiente7/";
        System.IO.Directory.CreateDirectory(dir);
        string stage = System.IO.File.Exists(dir + "antes_caja_grande.png") ? "despues_" : "antes_";
        var log = new System.Text.StringBuilder(stage);

        foreach (var (mesh, file) in new[] { ("Prop_BigBox", "caja_grande"), ("Prop_SmallBox", "caja_chica") })
        {
            MeshRenderer crate = null;
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                if (mf.sharedMesh != null && mf.sharedMesh.name == mesh && mf.TryGetComponent(out crate)) break;
            if (crate == null) { log.Append(" | ").Append(mesh).Append(": NO HAY"); continue; }
            Bounds b = crate.bounds;
            // Tres cuartos desde arriba (ojos a ~1,6 m de una caja en el piso): se ven la tapa, dos costados, la diagonal y los zunchos.
            Vector3 eye = b.center + (crate.transform.forward + crate.transform.right * 0.8f).normalized * (b.size.magnitude * 1.3f) + Vector3.up * b.size.magnitude;
            HarnessCapture.Capture($"{dir}{stage}{file}.png", eye, b.center, 1280, 1280, 50f);
            log.Append(" | ").Append(file).Append(": ").Append(crate.name).Append(" en ").Append(b.center);
        }

        var banner = GameObject.Find("TowerBanner_0");
        var r = banner != null ? banner.GetComponent<MeshRenderer>() : null;
        if (r == null) log.Append(" | TowerBanner_0: NO ESTA");
        else
        {
            Vector4 windWas = Shader.GetGlobalVector(WindId);
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            var blockWas = new MaterialPropertyBlock();
            r.GetPropertyBlock(blockWas);
            try
            {
                Transform t = banner.transform;
                Vector3 n = t.forward;   // la tela mira a +Z local: el viento de frente la empuja y ondula
                Shader.SetGlobalVector(WindId, new Vector4(n.x, 0.9f, n.z, 1.7f));
                block.SetFloat(FlutterId, 0.3f);
                block.SetFloat(LengthId, 1.4f);
                r.SetPropertyBlock(block);
                Vector3 mid = t.TransformPoint(new Vector3(0f, -1.0f, 0f));
                // De costado y un poco de frente: el emblema y las franjas tienen que seguir la curva de la tela, no atravesarla.
                HarnessCapture.Capture($"{dir}{stage}estandarte.png", mid + t.right * 2.6f + t.forward * 0.9f, mid, 1280, 1280, 50f);
                log.Append(" | estandarte: ").Append(t.parent != null ? t.parent.name : "-").Append("/").Append(banner.name).Append(" en ").Append(t.position)
                   .Append(", malla ").Append(banner.GetComponent<MeshFilter>().sharedMesh.name).Append(" (").Append(banner.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3).Append(" tris)");
            }
            finally
            {
                Shader.SetGlobalVector(WindId, windWas);
                r.SetPropertyBlock(blockWas.isEmpty ? null : blockWas);
            }
        }
        result.Log("Capturas en " + dir + ": " + log);
    }
}
