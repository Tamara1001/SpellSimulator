using System;
using UnityEngine;

// Capturas antes/después de la tanda arte-mapa 4 (terraza de cristal). En edición, sin guardar nada. Pegar como `Code` de Unity_RunCommand.
// Sufijo: "antes" sin instalar; "despues" tras el Build. Además del registro de la terraza (cristal, piezas, compuerta, lo más bajo de lo colgado),
// saca 6 vistas: desde el spawn (90°), desde la abertura de la compuerta (308°), de cerca del cristal, la araña y los faroles desde abajo,
// desde el piso 2 mirando arriba (el cristal desde abajo) y de afuera desde lo alto.
internal class CommandScript : IRunCommand
{
    const string Sufijo = "antes";
    const string Dir = "Docs/Capturas/arte_mapa4/";

    public void Execute(ExecutionResult result)
    {
        System.IO.Directory.CreateDirectory(Dir);
        var capture = Type.GetType("SpellSimulator.EditorTools.HarnessCapture, SpellSimulator.Editor").GetMethod("Capture");
        void Shot(string name, Vector3 from, Vector3 at, float fov) =>
            result.Log("captura: " + capture.Invoke(null, new object[] { $"{Dir}terraza_{name}_{Sufijo}.png", from, at, 1280, 720, fov, -1 }));

        var tower = GameObject.Find("Tower");
        if (tower == null) { result.LogError("sin Tower"); return; }
        Transform tr = tower.transform;
        const float Y = 15f;   // TowerBuilder.TerraceY
        Vector3 L(float r, float deg, float y) => tr.TransformPoint(new Vector3(r * Mathf.Cos(deg * Mathf.Deg2Rad), y, r * Mathf.Sin(deg * Mathf.Deg2Rad)));

        // Registro: lo que hay en la terraza.
        var glass = tr.Find("TerraceGlass");
        if (glass != null)
        {
            result.Log($"cristal: collider {glass.GetComponent<Collider>()?.GetType().Name}, ElementReactive {glass.GetComponent("ElementReactive") != null}, " +
                       $"ImpactBreakable {glass.GetComponent("ImpactBreakable") != null}, AudioSource {glass.GetComponent<AudioSource>() != null}");
            // ¿Se camina encima? Rayo desde arriba en el centro y a 2 m.
            foreach (float r in new[] { 0f, 2f, 3.6f })
                if (Physics.Raycast(L(r, 45f, Y + 2f), Vector3.down, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore))
                    result.Log($"  piso a r {r}: {hit.collider.name} y {hit.point.y - tr.position.y:F3}");
        }
        else result.Log("sin TerraceGlass (antes de instalar)");
        var gate = GameObject.Find("TerraceCenterGate");
        result.Log(gate != null ? $"barrera del centro (altura5): {gate.transform.parent.name}" : "sin TerraceCenterGate (apagada fuera del tutorial o sin altura5)");
        // Lo más bajo de lo que cuelga (tiene que quedar sobre 2,8 m de la terraza).
        foreach (var name in new[] { "Terrace_Lanterns", "Terrace_Chandelier", "Terrace_Pennants" })
        {
            var t = tr.Find(name);
            if (t == null) continue;
            var rend = t.GetComponent<Renderer>();
            result.Log($"{name}: abajo a {rend.bounds.min.y - tr.position.y - Y:F2} m de la terraza, {t.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3} tris");
        }

        // TutorialActive está apagado en la escena: se prende un momento para fotografiar la compuerta.
        var tutorial = GameObject.Find("TowerTutorial");
        var active = tutorial != null ? tutorial.transform.Find("TutorialActive") : null;
        bool wasActive = active != null && active.gameObject.activeSelf;
        try
        {
            if (active != null) active.gameObject.SetActive(true);
            Shot("spawn", L(6.6f, 90f, Y + 1.6f), L(0f, 0f, Y + 0.6f), 75f);
            Shot("compuerta", L(5.6f, 290f, Y + 1.6f), L(3.6f, 308f, Y + 0.6f), 70f);
        }
        finally
        {
            if (active != null) active.gameObject.SetActive(wasActive);
        }
        Shot("cristal", L(4.6f, 200f, Y + 1.9f), L(1.0f, 30f, Y), 65f);
        Shot("arana_faroles", L(5.0f, 250f, Y + 1.2f), L(0.5f, 60f, Y + 3.1f), 75f);
        Shot("desde_piso2", L(2.5f, 250f, 10f + 1.2f), L(0f, 0f, Y + 1.5f), 80f);
        Shot("afuera_alto", L(14f, 120f, Y + 8f), L(0f, 0f, Y + 1f), 55f);
    }
}
