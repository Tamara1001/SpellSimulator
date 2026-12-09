// bolos16 — simulación de la roca del smoke en una escena de previsualización (EditorSceneManager.NewPreviewScene):
// física propia, sin Play, sin tocar Pradera (imprime al final que la escena sigue limpia). Se pega en Unity_RunCommand.
// Copia los colliders estáticos de la zona del taller de tierra, los bolos A, el papel del ejercicio 2 en su lugar nuevo,
// el muro de prueba del smoke (caja 1,6 × 1,4 × 0,42) y la roca (esfera r 0,28, 120 kg) sobre el papel de arriba;
// imita el RampKicker. Casos: centro del muro (local de Toy_Bowling), normal (0,79; −0,61) con tolerancia ±3° y ±6°.
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        var bowl = GameObject.Find("Toy_Bowling").transform;
        var pinsA = GameObject.Find("EarthPins_A").transform;
        var pinsB = GameObject.Find("EarthPins_B").transform;
        UnityEngine.Mesh pinMesh = pinsA.GetChild(0).GetComponent<MeshFilter>().sharedMesh;
        bool dirtyBefore = SceneManager.GetActiveScene().isDirty;
        foreach (var wc in new[] { new Vector2(4.2f, 4.4f), new Vector2(4.25f, 4.4f) })
            foreach (float jit in new[] { -6f, -3f, 0f, 3f, 6f })
                result.Log(Run(wc, jit, new Vector2(4.45f, 2.5f), bowl, pinsA, pinsB, pinMesh));
        result.Log("escena sucia antes " + dirtyBefore + ", despues " + SceneManager.GetActiveScene().isDirty);
    }

    static GameObject Make(string name, Scene scene)
    {
        var go = EditorUtility.CreateGameObjectWithHideFlags(name, HideFlags.HideAndDontSave);
        SceneManager.MoveGameObjectToScene(go, scene);
        return go;
    }

    static string Overlaps(PhysicsScene ps, Transform bowl, Vector3 localCenter, Vector3 half, Quaternion localRot)
    {
        var hits = new Collider[16];
        int n = ps.OverlapBox(bowl.TransformPoint(localCenter), half, hits, bowl.rotation * localRot, ~0, QueryTriggerInteraction.Ignore);
        var sb = new StringBuilder();
        for (int i = 0; i < n; i++) if (hits[i].name != "c_Terrain" && !hits[i].name.StartsWith("pin")) sb.Append(hits[i].name + " ");
        return sb.Length == 0 ? "libre" : sb.ToString();
    }

    static string Run(Vector2 wc, float jit, Vector2 bApex, Transform bowl, Transform pinsA, Transform pinsB, UnityEngine.Mesh pinMesh)
    {
        Scene scene = EditorSceneManager.NewPreviewScene();
        PhysicsScene ps = scene.GetPhysicsScene();
        var sb = new StringBuilder("muro" + wc + " " + jit.ToString("+0;-0;0") + ": ");
        try
        {
            var region = new Bounds(bowl.TransformPoint(new Vector3(5f, 0f, 4f)), new Vector3(16f, 8f, 16f));
            foreach (var col in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (!col.enabled || col.isTrigger || !col.gameObject.activeInHierarchy) continue;
                if (col.attachedRigidbody != null && !col.attachedRigidbody.isKinematic && col.attachedRigidbody.mass < 50f) continue;
                if (col.transform.IsChildOf(pinsA) || col.transform.IsChildOf(pinsB)) continue;
                if (col.name == "TutCanvas_earth_deflect") continue;
                if (col.name != "Terrain" && !col.bounds.Intersects(region)) continue;
                var go = Make("c_" + col.name, scene);
                Transform tr = col.transform;
                go.transform.SetPositionAndRotation(tr.position, tr.rotation);
                go.transform.localScale = tr.lossyScale;
                if (col is BoxCollider) { var b = (BoxCollider)col; var n = go.AddComponent<BoxCollider>(); n.center = b.center; n.size = b.size; }
                else if (col is SphereCollider) { var s = (SphereCollider)col; var n = go.AddComponent<SphereCollider>(); n.center = s.center; n.radius = s.radius; }
                else if (col is CapsuleCollider) { var k = (CapsuleCollider)col; var n = go.AddComponent<CapsuleCollider>(); n.center = k.center; n.radius = k.radius; n.height = k.height; n.direction = k.direction; }
                else if (col is MeshCollider) { var m = (MeshCollider)col; if (m.sharedMesh != null) { var n = go.AddComponent<MeshCollider>(); n.convex = m.convex; n.sharedMesh = m.sharedMesh; } }
            }
            Vector2 n0 = new Vector2(0.79f, -0.61f).normalized;
            float a = Mathf.Atan2(n0.y, n0.x) - jit * Mathf.Deg2Rad;
            Vector2 wn = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Vector2 canvas = wc + n0 * 0.9f, stand = canvas + n0 * 0.8f;
            Quaternion canvasRot = Quaternion.LookRotation(new Vector3(-n0.x, 0f, -n0.y));
            if (jit == 0f)
                sb.Append("[papel(" + canvas.x.ToString("F2") + "," + canvas.y.ToString("F2") + ") parada(" + stand.x.ToString("F2") + "," + stand.y.ToString("F2") + "): " +
                          Overlaps(ps, bowl, new Vector3(stand.x, 0.9f, stand.y), new Vector3(0.25f, 0.8f, 0.25f), Quaternion.identity) +
                          "; muro: " + Overlaps(ps, bowl, new Vector3(wc.x, 0.75f, wc.y), new Vector3(0.8f, 0.6f, 0.21f), Quaternion.LookRotation(new Vector3(n0.x, 0f, n0.y))) +
                          "; bolos B: " + Overlaps(ps, bowl, new Vector3(bApex.x, 0.35f, bApex.y - 0.26f), new Vector3(0.33f, 0.3f, 0.33f), Quaternion.identity) + "] ");
            var paperB = Make("papel2", scene);
            paperB.transform.SetPositionAndRotation(bowl.TransformPoint(new Vector3(canvas.x, 0.14f, canvas.y)), bowl.rotation * canvasRot);
            paperB.AddComponent<BoxCollider>().size = new Vector3(0.463f, 0.1f, 0.463f);
            var pins = new List<Rigidbody>(); var starts = new List<Vector3>(); var ups = new List<Vector3>(); var labels = new List<char>();
            System.Action<Vector3, Quaternion, char> addPin = (pos, rot, label) =>
            {
                var go = Make("pin", scene);
                go.transform.SetPositionAndRotation(pos, rot);
                var mc = go.AddComponent<MeshCollider>(); mc.convex = true; mc.sharedMesh = pinMesh;
                var rb = go.AddComponent<Rigidbody>(); rb.mass = 1.5f; rb.centerOfMass = new Vector3(0f, 0.13f, 0f); rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                pins.Add(rb); starts.Add(pos); ups.Add(rot * Vector3.up); labels.Add(label);
            };
            foreach (Transform p in pinsA) addPin(p.position, p.rotation, 'A');
            Quaternion g = bowl.rotation * Quaternion.LookRotation(Vector3.back);
            Vector3 apex = bowl.TransformPoint(new Vector3(bApex.x, 0f, bApex.y));
            for (int row = 0; row < 3; row++)
                for (int i = 0; i <= row; i++)
                {
                    Vector3 w = apex + g * new Vector3((i - row * 0.5f) * 0.26f, 0f, row * 0.26f);
                    w.y = Ground(ps, w) + 0.005f;
                    addPin(w, g, 'B');
                }
            var wall = Make("wall", scene);
            Vector3 at = bowl.TransformPoint(new Vector3(wc.x, 0f, wc.y));
            at.y = Ground(ps, at) + 0.6f;
            wall.transform.SetPositionAndRotation(at, bowl.rotation * Quaternion.LookRotation(new Vector3(wn.x, 0f, wn.y)));
            wall.AddComponent<BoxCollider>().size = new Vector3(1.6f, 1.4f, 0.42f);
            Vector3 paper = bowl.TransformPoint(new Vector3(9.1f, 0.03f, 4.4f));
            RaycastHit hit;
            float deck = ps.Raycast(paper + Vector3.up * 4f, Vector3.down, out hit, 8f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : paper.y;
            var rockGo = Make("rock", scene);
            rockGo.transform.position = new Vector3(paper.x, deck + 0.45f, paper.z);
            rockGo.AddComponent<SphereCollider>().radius = 0.28f;
            var rock = rockGo.AddComponent<Rigidbody>(); rock.mass = 120f; rock.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Vector3 kickDir = bowl.TransformDirection(Vector3.left);
            float firstB = -1f; int maxA = 0, maxB = 0, at8 = 0;
            for (int step = 1; step <= 450; step++)
            {
                Vector3 local = bowl.InverseTransformPoint(rock.position);
                if (local.x > 8.6f && local.x < 9.6f && Vector3.Dot(rock.linearVelocity, kickDir) <= 1.5f) rock.AddForce(kickDir * 3f, ForceMode.Acceleration);
                ps.Simulate(0.02f);
                if (step % 10 != 0) continue;
                int ca = 0, cb = 0;
                for (int i = 0; i < pins.Count; i++)
                {
                    if (Vector3.Angle(pins[i].transform.up, ups[i]) < 40f && Vector3.Distance(pins[i].position, starts[i]) < 0.35f) continue;
                    if (labels[i] == 'A') ca++; else cb++;
                }
                if (cb > 0 && firstB < 0f) firstB = step * 0.02f;
                maxA = Mathf.Max(maxA, ca); maxB = Mathf.Max(maxB, cb);
                if (step == 400) at8 = cb;
            }
            Vector3 end = bowl.InverseTransformPoint(rock.position);
            sb.Append("A " + maxA + ", B " + maxB + "/6 (1o " + firstB.ToString("F1") + "s, a los 8 s " + at8 + "), roca termina (" + end.x.ToString("F2") + "," + end.z.ToString("F2") + ")");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
        return sb.ToString();
    }

    static float Ground(PhysicsScene ps, Vector3 p)
    {
        RaycastHit h;
        return ps.Raycast(p + Vector3.up * 3f, Vector3.down, out h, 8f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : p.y;
    }
}
