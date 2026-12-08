using UnityEngine;
using UnityEditor;
using SpellSimulator.EditorTools;
using SpellSimulator.Reactions;
using SpellSimulator.World.Map;

// fisica-suelo1, en Play (una sola corrida): hunde un cráter de golpe de tierra y otro más chico al lado en el pasto abierto junto al
// campo de tierra, saca 2 capturas (cerca y lejos) a Docs/Capturas/fisicas_suelo1_*.png y deja el suelo plano otra vez.
internal class CommandScript : IRunCommand
{
    static Vector3 G(float x, float z, float up) => new Vector3(x, ValleyShape.Height(x, z) + up, z);

    public void Execute(ExecutionResult result)
    {
        var soft = SoftGround.Instance;
        if (soft == null) { result.Log("no hay SoftGround: ¿está en Play con el mapa cargado?"); return; }
        string dir = "C:/Tamara/Unity/SpellSimulator/Docs/Capturas/";
        Vector2 open = Signposts.EarthFieldCenter + new Vector2(9.75f, 7.25f);
        bool a = SoftGround.Crater(G(open.x, open.y, 0f), GroundMarks.CraterRadius(1.4f), GroundMarks.CraterDepth(1.4f));
        bool b = SoftGround.Crater(G(open.x + 2.6f, open.y - 1.2f, 0f), GroundMarks.CraterRadius(0.8f), GroundMarks.CraterDepth(0.8f));
        HarnessCapture.Capture(dir + "fisicas_suelo1_cerca.png", G(open.x - 3.2f, open.y - 3.4f, 2.1f), G(open.x + 0.8f, open.y, -0.3f), 1280, 720, 55f);
        HarnessCapture.Capture(dir + "fisicas_suelo1_lejos.png", G(open.x - 11f, open.y - 9f, 4.5f), G(open.x + 1f, open.y, 0f), 1280, 720, 55f);
        float depth = soft.OffsetAt(G(open.x, open.y, 0f));
        soft.RestoreAll();
        result.Log($"cráteres {a}/{b}, hondura en el centro {depth:F2} m, trozos finos usados antes de aplanar; capturas en {dir}fisicas_suelo1_*.png");
    }
}
