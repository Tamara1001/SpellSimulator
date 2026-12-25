using System;
using System.Collections.Generic;
using UnityEngine;

// Capturas del resplandor de E7 (InteractHint, estilo A): correr EN PLAY con Unity_RunCommand (Title «Capturas E7»), ya instalado InteractHint.
// Arranca el tutorial (TowerTutorial.Begin), y para cada piso fuerza InteractHint.DebugFloor, recalcula y saca hasta 3 capturas desde el
// centro de la torre mirando a lo que brilla: Docs/Capturas/informacion/E7_hint_piso<N>_<objeto>.png. Al final deja DebugFloor en -1.
// Los tipos del proyecto van por Type.GetType (HARNESS.md: así no depende de las referencias del RunCommand).
internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        Type hintType = Type.GetType("SpellSimulator.World.InteractHint, SpellSimulator.Runtime");
        Type towerType = Type.GetType("SpellSimulator.World.TowerTutorial, SpellSimulator.Runtime");
        Type capType = Type.GetType("SpellSimulator.EditorTools.HarnessCapture, SpellSimulator.Editor");
        if (hintType == null || towerType == null || capType == null) { result.LogError("Falta InteractHint, TowerTutorial o HarnessCapture"); return; }
        var tower = (MonoBehaviour)towerType.GetProperty("Instance").GetValue(null);
        var hint = hintType.GetProperty("Instance").GetValue(null);
        if (tower == null || hint == null) { result.LogError("Sin TowerTutorial o InteractHint en la escena: ¿está en Play?"); return; }

        towerType.GetMethod("Begin").Invoke(tower, null);
        hintType.GetMethod("Gather").Invoke(hint, null);
        hintType.GetMethod("Rearm").Invoke(hint, null);
        var capture = capType.GetMethod("Capture");
        var shown = new List<GameObject>();
        Vector3 axis = tower.transform.position;
        for (int floor = 2; floor >= 0; floor--)
        {
            hintType.GetField("DebugFloor").SetValue(null, floor);
            hintType.GetMethod("Refresh").Invoke(hint, new object[] { true });
            hintType.GetMethod("ShownObjects").Invoke(hint, new object[] { shown });
            result.Log($"piso {floor}: paso {hintType.GetProperty("CurrentStep").GetValue(hint)}, brillan {shown.Count}");
            for (int i = 0; i < shown.Count && i < 3; i++)
            {
                var renderers = shown[i].GetComponentsInChildren<Renderer>();
                Bounds b = renderers.Length > 0 ? renderers[0].bounds : new Bounds(shown[i].transform.position, Vector3.one * 0.3f);
                foreach (var r in renderers) b.Encapsulate(r.bounds);
                Vector3 eye = new Vector3(axis.x, b.center.y + 0.6f, axis.z);
                Vector3 toward = b.center - eye; toward.y = 0f;
                float size = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                // Desde el centro del piso, acercándose hasta ~3 veces el tamaño del objeto (sin pasar del centro).
                float back = Mathf.Clamp(size * 3f, 0.8f, toward.magnitude - 0.2f);
                Vector3 camPos = b.center - toward.normalized * back + Vector3.up * 0.4f;
                string file = $"Docs/Capturas/informacion/E7_hint_piso{floor}_{shown[i].name}.png";
                capture.Invoke(null, new object[] { file, camPos, b.center, 900, 600, 50f, -1 });
                result.Log("  " + file);
            }
        }
        hintType.GetField("DebugFloor").SetValue(null, -1);
        hintType.GetMethod("Refresh").Invoke(hint, new object[] { true });
    }
}
