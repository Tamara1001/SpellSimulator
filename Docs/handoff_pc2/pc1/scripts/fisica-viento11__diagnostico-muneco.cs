using UnityEngine;
using UnityEditor;

// fisica-viento11 (opcional, en Edit o en Play, ANTES o DESPUÉS de instalar): para cada muñeco del jardín de viento dice a qué altura
// está el terreno debajo del pivote y si las cajas del muñeco se meten en algo fijo (terreno u otro collider). Antes del arreglo se espera
// el poste tocando el terreno; después, nada. Sin reflexión ni rutas absolutas.
internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        Physics.SyncTransforms();
        foreach (string name in new[] { "WindGarden_Dummy_A", "WindGarden_Dummy_B" })
        {
            var go = GameObject.Find(name);
            if (go == null) { result.Log(name + ": no está en la escena"); continue; }
            Vector3 pivot = go.transform.position;
            string ground = "sin terreno";
            var hits = Physics.RaycastAll(pivot + Vector3.up * 2f, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                if (h.collider.transform.IsChildOf(go.transform) || h.collider.attachedRigidbody != null) continue;
                ground = $"{h.collider.name} a {(h.point.y - pivot.y) * 100f:F1} cm del pivote";
                break;
            }
            string touching = "";
            foreach (var box in go.GetComponents<BoxCollider>())
            {
                Vector3 c = box.transform.TransformPoint(box.center);
                var near = Physics.OverlapBox(c, Vector3.Scale(box.size * 0.5f, box.transform.lossyScale), box.transform.rotation, ~0, QueryTriggerInteraction.Ignore);
                foreach (var other in near)
                {
                    if (other.transform.IsChildOf(go.transform)) continue;
                    if (Physics.ComputePenetration(box, box.transform.position, box.transform.rotation, other, other.transform.position, other.transform.rotation, out _, out float depth))
                        touching += $" caja (centro {box.center.y:F2}) en {other.name} {depth * 100f:F1} cm;";
                }
            }
            result.Log($"{name}: terreno {ground}; {(touching.Length > 0 ? "se mete en:" + touching : "no toca nada fijo")}");
        }
    }
}
