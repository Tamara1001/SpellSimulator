using UnityEngine;

// webgl-marcos: en edición (sin Play), lista las mallas de la torre con color de vértice por encima de 1 (brillos HDR) cerca de la
// terraza. Son las que sin tonemapping (WebGL en Media, el visor) se recortaban a violeta saturado. Pegar como `Code` de Unity_RunCommand.
// Esperado: «Tutorial_BarrierCage» (las rejas de luz sobre las almenas), quizás también los brillos del tutorial.
// Sin System.Reflection; no guarda nada.
internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        var tower = GameObject.Find("Tower");
        if (tower == null) { result.LogError("sin Tower"); return; }
        float terraceY = tower.transform.position.y + 15f;   // TowerBuilder.TerraceY
        int found = 0;
        foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var mesh = f.sharedMesh;
            var r = f.GetComponent<MeshRenderer>();
            if (mesh == null || r == null || !mesh.isReadable) continue;
            Bounds b = r.bounds;
            if (b.max.y < terraceY - 1f || Vector2.Distance(new Vector2(b.center.x, b.center.z), new Vector2(tower.transform.position.x, tower.transform.position.z)) > 20f) continue;
            float max = 0f;
            foreach (var c in mesh.colors) max = Mathf.Max(max, Mathf.Max(c.r, Mathf.Max(c.g, c.b)));
            if (max <= 1.001f) continue;
            found++;
            string shader = r.sharedMaterial != null ? r.sharedMaterial.shader.name : "-";
            result.Log($"{f.name} (malla {mesh.name}): color de vértice hasta {max:F2}, shader {shader}, activo {f.gameObject.activeInHierarchy}");
        }
        result.Log($"mallas con brillo HDR cerca de la terraza: {found}");
    }
}
