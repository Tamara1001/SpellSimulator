using UnityEngine;
using UnityEditor;
using SpellSimulator.Canvas;
using SpellSimulator.Output;

// atriles14 (opcional, DESPUÉS de instalar; en Edit o mejor en Play, con los lienzos acoplados): para cada lienzo de la escena dice qué
// partes reconoce como su origen (cuerpo del lienzo, sosten, atril acoplado). Esas partes no las afecta su propio hechizo. Se espera que
// cada caballete de tutorial y cada atril aparezca como sosten o atril de su lienzo, y que ningún sosten sea un edificio.
// Sin reflexión ni rutas absolutas.
internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        int total = 0, withHolder = 0;
        foreach (var canvas in Object.FindObjectsByType<DrawingCanvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            var origin = SpellOrigin.From(canvas.gameObject);
            if (origin == null) continue;
            total++;
            Transform holder = origin.Holder != null ? origin.Holder : origin.Easel;
            if (holder != null) withHolder++;
            string parts = $"cuerpo {origin.Body.name}";
            if (origin.Holder != null) parts += $", sosten {origin.Holder.name}" + (origin.Holder.GetComponent<Rigidbody>() is Rigidbody rb ? (rb.isKinematic ? " (cinemático)" : " (dinámico)") : " (fijo)");
            if (origin.Easel != null) parts += $", atril {origin.Easel.name}";
            result.Log($"{canvas.name}: {parts}");
        }
        result.Log($"{total} lienzos; {withHolder} con atril o sosten reconocido.");
    }
}
