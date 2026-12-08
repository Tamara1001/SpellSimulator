using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Normales suavizadas en el Build para las mallas low-poly que quedaban muy facetadas (suavizado13, prueba de Tamara del
    /// 2026-12-08: «las piedras»). Lo aplica <see cref="MapBuilder.SaveMesh"/> a toda malla cuyo nombre esté en <see cref="Rules"/>,
    /// con un ángulo de corte por tipo: dos caras que se tocan se ven redondeadas si sus normales difieren menos que ese ángulo, y
    /// conservan la arista si difieren más (las cajas, a 90°, siguen siendo cajas). La forma, los colores por cara y el contorno de
    /// tinta (normal suavizada aparte, en el canal tangent) no cambian: cambia solo cómo pega la luz.
    /// <para>Para sumar objetos (la lista de la PC1 en RESULTADOS_PC1.md) basta una línea en <see cref="Rules"/>.</para>
    /// </summary>
    public static class MeshSmoothing
    {
        /// <summary>Nombre de malla → ángulo de corte en grados. Si el nombre termina en «_» es prefijo; si no, nombre exacto.</summary>
        public static readonly (string Name, float Angle)[] Rules =
        {
            ("Rock_", 65f),                 // rocas sueltas de la pradera (octaedro subdividido): todas sus aristas son suaves
            ("Struct_Crag_", 75f),          // peñascos: rocas de 7 lados; los bloques (Chunk) a ~90° quedan con arista
            ("Struct_StoneCircle", 75f),    // menhires y trilito (las runas van en otra malla, Struct_StoneCircle_Runas: sin tocar)
            ("Struct_Shrine", 75f),         // santuario: rocas de piedra y escalones de bloques
            ("Struct_Cave", 60f),           // cueva: masas de roca; solo se suavizan las cumbres y facetas chicas
            ("Struct_EarthWorkshop", 60f),  // taller de piedra: rocas del frente; la madera son cajas y queda igual
            ("Tut_Earth_CrushRock", 60f),   // roca del atril de tierra (dos conos de 7 lados)
            ("WindGarden_Rock_", 65f),      // piedras para tirar del jardín de viento (piedras-flores14: ahora con forma de roca)
            ("Struct_FireField", 60f),      // campo de fuego: piedras del círculo de la fogata (la madera son cajas y queda igual)
        };

        private const float PositionQuantum = 1e4f;

        /// <summary>Mallas suavizadas desde el último <see cref="ResetCount"/> (para el log del Build).</summary>
        public static int Count { get; private set; }

        public static void ResetCount() => Count = 0;

        /// <summary>Ángulo de corte para una malla con ese nombre; 0 si no se suaviza.</summary>
        public static float AngleFor(string meshName)
        {
            if (string.IsNullOrEmpty(meshName)) return 0f;
            foreach (var (name, angle) in Rules)
            {
                bool match = name.EndsWith("_") ? meshName.StartsWith(name, System.StringComparison.Ordinal) : meshName == name;
                if (match) return angle;
            }
            return 0f;
        }

        /// <summary>Si la malla está en <see cref="Rules"/>, le pone las normales suavizadas. Idempotente (sale de las posiciones).</summary>
        public static bool Apply(Mesh mesh)
        {
            float angle = mesh != null ? AngleFor(mesh.name) : 0f;
            if (angle <= 0f) return false;
            mesh.normals = Smooth(mesh.vertices, mesh.triangles, angle);
            Count++;
            return true;
        }

        /// <summary>
        /// Normales con ángulo de corte para una malla de vértices sin compartir (LowPolyMesh: cada triángulo tiene los suyos). Cada
        /// esquina suma las normales de cara (pesadas por área) de los triángulos que tocan ese mismo punto y cuya normal difiere de
        /// la de su cara en menos de <paramref name="maxAngleDegrees"/>. Con 0 da las normales planas.
        /// </summary>
        public static Vector3[] Smooth(Vector3[] vertices, int[] triangles, float maxAngleDegrees)
        {
            int triCount = triangles.Length / 3;
            var face = new Vector3[triCount];
            var unit = new Vector3[triCount];
            var byPoint = new Dictionary<Vector3Int, List<int>>(vertices.Length);
            for (int t = 0; t < triCount; t++)
            {
                Vector3 a = vertices[triangles[t * 3]], b = vertices[triangles[t * 3 + 1]], c = vertices[triangles[t * 3 + 2]];
                face[t] = Vector3.Cross(b - a, c - a);
                unit[t] = face[t].sqrMagnitude > 1e-12f ? face[t].normalized : Vector3.zero;
                for (int k = 0; k < 3; k++)
                {
                    var key = Quantize(vertices[triangles[t * 3 + k]]);
                    if (!byPoint.TryGetValue(key, out var list)) byPoint[key] = list = new List<int>(6);
                    if (list.Count == 0 || list[list.Count - 1] != t) list.Add(t);
                }
            }
            float minDot = Mathf.Cos(Mathf.Clamp(maxAngleDegrees, 0f, 180f) * Mathf.Deg2Rad) - 1e-4f;
            var normals = new Vector3[vertices.Length];
            for (int t = 0; t < triCount; t++)
            {
                for (int k = 0; k < 3; k++)
                {
                    int vi = triangles[t * 3 + k];
                    Vector3 sum = face[t];
                    foreach (int u in byPoint[Quantize(vertices[vi])])
                        if (u != t && Vector3.Dot(unit[t], unit[u]) >= minDot) sum += face[u];
                    normals[vi] = sum.sqrMagnitude > 1e-12f ? sum.normalized : unit[t];
                }
            }
            return normals;
        }

        private static Vector3Int Quantize(Vector3 p) =>
            new Vector3Int(Mathf.RoundToInt(p.x * PositionQuantum), Mathf.RoundToInt(p.y * PositionQuantum), Mathf.RoundToInt(p.z * PositionQuantum));
    }
}
