using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using SpellSimulator.EditorTools;

// Ambiente 5, cajas con caras negras en Quest. En Play (PC, ~8 s despues de entrar), sin guardar nada: tres cajas de cerca,
// del lado del sol y del lado de la sombra, en 5 variantes. Imagen cuadrada de 1440 px y 90° (densidad parecida a un ojo del
// Quest 3, asi el contorno de tinta tiene el mismo ancho en px que en el visor).
//   a_pc                      tal cual (PC_RPAsset)
//   b_quest                   con el RP asset del Quest (Mobile_RPAsset: sombra dura de 1024, una cascada, sesgos 1/1)
//   c_quest_sin_tinta         b + contorno de tinta apagado (_InkOutlineOff global)
//   d_quest_sin_sombra_recib  b + las cajas no reciben sombra
//   e_quest_sin_sombra_sol    b + el sol sin sombras
// Al final vuelve todo como estaba. Las capturas quedan en Logs/ambiente5/cajas/.
internal class CommandScript : IRunCommand
{
    static readonly string[] Crates = { "WindField_Crate_A", "EarthCrate_A", "TutorialCrate_A" };
    static readonly string[] Variants = { "a_pc", "b_quest", "c_quest_sin_tinta", "d_quest_sin_sombra_recib", "e_quest_sin_sombra_sol" };
    static readonly int InkOffId = Shader.PropertyToID("_InkOutlineOff");

    public void Execute(ExecutionResult result)
    {
        if (!EditorApplication.isPlaying) { result.LogError("correr en Play"); return; }
        string dir = "C:/Tamara/Unity/SpellSimulator/Logs/ambiente5/cajas/";
        System.IO.Directory.CreateDirectory(dir);

        var quest = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
        if (quest == null) { result.LogError("no encuentro Assets/Settings/Mobile_RPAsset.asset"); return; }
        Light sun = RenderSettings.sun;
        if (sun == null) foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sun = l; break; }

        var targets = new List<MeshRenderer>();
        var log = new System.Text.StringBuilder();
        foreach (string n in Crates)
        {
            var go = GameObject.Find(n);
            var r = go != null ? go.GetComponent<MeshRenderer>() : null;
            if (r == null) { log.Append(" | ").Append(n).Append(": NO ESTA"); continue; }
            targets.Add(r);
            var mf = r.GetComponent<MeshFilter>();
            log.Append(" | ").Append(n).Append(": malla ").Append(mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "-")
               .Append(", material ").Append(r.sharedMaterial != null ? r.sharedMaterial.name + " (" + r.sharedMaterial.shader.name + ")" : "-")
               .Append(", recibe sombra ").Append(r.receiveShadows).Append(", proyecta ").Append(r.shadowCastingMode)
               .Append(", sondas ").Append(r.lightProbeUsage);
        }
        if (targets.Count == 0) { result.LogError("ninguna caja encontrada" + log); return; }

        var rpWas = QualitySettings.renderPipeline;
        float inkWas = Shader.GetGlobalFloat(InkOffId);
        var receiveWas = new bool[targets.Count];
        for (int i = 0; i < targets.Count; i++) receiveWas[i] = targets[i].receiveShadows;
        var sunShadowsWas = sun != null ? sun.shadows : LightShadows.None;

        try
        {
            for (int v = 0; v < Variants.Length; v++)
            {
                QualitySettings.renderPipeline = v == 0 ? rpWas : quest;
                Shader.SetGlobalFloat(InkOffId, v == 2 ? 1f : inkWas);
                for (int i = 0; i < targets.Count; i++) targets[i].receiveShadows = v == 3 ? false : receiveWas[i];
                if (sun != null) sun.shadows = v == 4 ? LightShadows.None : sunShadowsWas;
                if (v == 1) log.Append(" | RP en b: ").Append(GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.name : "ninguno");

                foreach (var r in targets)
                {
                    Bounds b = r.bounds;
                    float dist = Mathf.Max(1.0f, b.size.magnitude * 1.6f);
                    Vector3 toSun = sun != null ? Vector3.ProjectOnPlane(-sun.transform.forward, Vector3.up).normalized : Vector3.forward;
                    if (toSun.sqrMagnitude < 1e-4f) toSun = Vector3.forward;
                    Vector3 side = Vector3.Cross(Vector3.up, toSun);
                    Vector3 look = b.center;
                    Vector3 lift = Vector3.up * (b.extents.y + 0.35f);
                    // Lado del sol (un poco al costado para ver dos caras) y lado de la sombra.
                    HarnessCapture.Capture($"{dir}{r.name}_sol_{Variants[v]}.png", look + (toSun + side * 0.45f).normalized * dist + lift, look, 1440, 1440, 90f);
                    HarnessCapture.Capture($"{dir}{r.name}_sombra_{Variants[v]}.png", look + (-toSun + side * 0.45f).normalized * dist + lift, look, 1440, 1440, 90f);
                }
            }
        }
        finally
        {
            QualitySettings.renderPipeline = rpWas;
            Shader.SetGlobalFloat(InkOffId, inkWas);
            for (int i = 0; i < targets.Count; i++) targets[i].receiveShadows = receiveWas[i];
            if (sun != null) sun.shadows = sunShadowsWas;
        }
        result.Log("Cajas: " + targets.Count + " cajas x 2 lados x " + Variants.Length + " variantes en " + dir
            + " | sol " + (sun != null ? sun.name + " " + sun.transform.eulerAngles : "NO ENCONTRADO") + " | RP original " + (rpWas != null ? rpWas.name : "(el de Graphics)") + log);
    }
}
