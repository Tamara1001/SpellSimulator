using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.World;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Baldosas WHA (A2 de ARTE_REWORK_PLAN; mas tramos en KI-206): primer tramo del camino Nexo -> laboratorio, la columna torre -> Nexo ->
    /// Archivo, un arco frente a la torre y las entradas de las zonas (<see cref="Runs"/>), en fila sobre el eje de cada camino y
    /// alineadas a el. Solo las rectas (A y B; la C, de medio circulo, no va), 1,5x en planta y mas oscuras que el FBX para que
    /// se lean sobre la tierra (pedido de Tamara 2026-12-06). Raiz "WhaTiles" con <see cref="WhaTilePath"/> (enganche de PORTALES).
    /// </summary>
    public static class MapWhaTiles
    {
        // Tramo: del Nexo (ValleyShape.Spawn) hacia el primer quiebre del camino al laboratorio.
        public static readonly Vector2 To = new Vector2(8f, -7f);
        private static readonly string[] Models = { "WHA_Tile_A", "WHA_Tile_B" };
        private static readonly Vector3 Scale = new Vector3(1.5f, 1f, 1.5f);   // A: 0,75 x 0,75 m; B: 0,75 x 0,45 m (lo corto a lo largo)
        private static readonly Color Tint = new Color(0.62f, 0.6f, 0.62f);     // piedra gris oscura: contrasta con la tierra clara
        private const float StartOffset = 1.4f;   // deja libre el centro del Nexo
        private const float EndOffset = 0.4f;
        private const float Gap = 0.12f;           // junta entre baldosas
        private const float Sink = 0.05f;          // la baldosa mide 0,08: asoma 3 cm sobre el piso
        private const float YawJitter = 2.5f;      // casi derechas: siguen el camino
        // Postes de farol WHA en las dos puntas del tramo, a un costado y alternados (aprobado por Tamara 2026-12-07).
        // Sin luz propia (Quest: ya hay muchas luces adicionales); el vidrio va encendido por color HDR.
        public const float PostHeight = 2.3f;
        public const float PostSide = 0.95f;       // m al costado del eje de las baldosas

        public static int Build(Transform map, Material material)
        {
            Physics.SyncTransforms();
            var root = new GameObject("WhaTiles").transform;
            root.SetParent(map, false);
            var meshes = new Mesh[Models.Length];
            var depth = new float[Models.Length];
            for (int i = 0; i < Models.Length; i++)
            {
                meshes[i] = WhaProps.PropMesh(Models[i], "Wha_" + Models[i].Substring(4), Scale, Tint);
                depth[i] = WhaProps.GetBounds(Models[i]).size.z * Scale.z;
            }

            Vector2 from = ValleyShape.Spawn;
            Vector2 dir = (To - from).normalized;
            float length = Vector2.Distance(from, To) - EndOffset;
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            var renderers = new List<Renderer>();
            int n = 0;
            // Tramo de la prueba A2 (Nexo -> laboratorio), con sus dos postes.
            LayRun(root, meshes, depth, material, new[] { from, To }, StartOffset, EndOffset, renderers, ref n);
            int first = renderers.Count;
            // KI-206 (pedido de Tamara): mas baldosas en los caminos principales, en las entradas de las zonas y frente a la torre.
            foreach (var run in Runs)
                LayRun(root, meshes, depth, material, run.points, run.start, run.end, renderers, ref n);
            root.gameObject.AddComponent<WhaTilePath>().Configure(renderers.ToArray());
            LanternPosts(root, material, from, dir, yaw, length);
            Debug.Log($"[Mapa] baldosas WHA: {renderers.Count} ({first} en el tramo Nexo -> laboratorio, {renderers.Count - first} en caminos, entradas y torre)");
            return renderers.Count;
        }

        /// <summary>
        /// Tramos de KI-206 (polilineas en XZ, con lo que se deja libre al principio y al final). Siguen el eje de los caminos de
        /// <see cref="ValleyShape.Paths"/>: columna torre -> Nexo -> primer quiebre hacia el Archivo, un arco frente a la puerta de la torre y
        /// los ultimos metros de cada rama, donde entra a su zona. Sin postes nuevos (Quest: luces) ni baldosas sobre objetos.
        /// </summary>
        private static readonly (Vector2[] points, float start, float end)[] Runs =
        {
            // Columna: puerta de la torre (radio 6,4 desde (0, 16)) -> Nexo, y Nexo -> curva hacia el Archivo.
            (new[] { new Vector2(0f, 9.1f), new Vector2(0f, 5f), ValleyShape.Spawn }, 0f, StartOffset),
            (new[] { ValleyShape.Spawn, new Vector2(0f, -13f), new Vector2(4f, -19f) }, StartOffset, 0f),
            // Arco frente a la puerta de la torre (radio 8,3, de 135 a 225 grados de rumbo); donde cruza la columna, no se repite.
            (TowerArc(8.3f, 135f, 225f, 7), 0f, 0f),
            // Entradas de zona: los ultimos metros de cada rama, desde el borde de la zona hacia afuera.
            (new[] { new Vector2(1f, -37f), new Vector2(3.1f, -33.5f) }, 0f, 0f),              // Archivo, puerta norte
            (new[] { new Vector2(-21f, -14f), new Vector2(-16.9f, -12.2f) }, 0f, 0f),          // orilla del lago
            (new[] { new Vector2(14.2f, -7.7f), new Vector2(10f, -7.25f) }, 0f, 0f),           // laboratorio
            (new[] { new Vector2(-21.5f, -38.5f), new Vector2(-17.6f, -40.8f) }, 0f, 0f),      // campo de agua
            (new[] { new Vector2(-9f, -46f), new Vector2(-12.9f, -43.7f) }, 0f, 0f),           // Archivo, arco oeste
            (new[] { new Vector2(10.8f, -48.1f), new Vector2(9f, -46f) }, 0f, 0f),             // campo de tierra
            (new[] { new Vector2(18.7f, -37.4f), new Vector2(14.6f, -39.3f) }, 0f, 0f),        // campo de viento
            (new[] { new Vector2(-12f, -55.5f), new Vector2(-7.8f, -57f) }, 0f, 0f),           // campo de fuego (calle del bazar)
            (new[] { new Vector2(1f, 26f), new Vector2(1f, 30.5f) }, 0f, 0f),                  // torre, bajada al norte
        };

        /// <summary>Puntos de un arco alrededor de la torre (rumbo: 0 = +Z, 90 = +X).</summary>
        private static Vector2[] TowerArc(float radius, float fromDeg, float toDeg, int points)
        {
            var p = new Vector2[points];
            for (int i = 0; i < points; i++)
            {
                float a = Mathf.Lerp(fromDeg, toDeg, i / (points - 1f)) * Mathf.Deg2Rad;
                p[i] = ValleyShape.TowerCenter + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * radius;
            }
            return p;
        }

        /// <summary>
        /// Baldosas en fila sobre la polilinea <paramref name="points"/> (alternando A y B, alineadas al tramo en el que caen), dejando
        /// <paramref name="start"/> y <paramref name="end"/> m libres. Salta las que quedarian a menos de una baldosa de otra ya puesta
        /// (cruces) o encima de un objeto con collider.
        /// </summary>
        private static void LayRun(Transform root, Mesh[] meshes, float[] depth, Material material, Vector2[] points, float start, float end,
            List<Renderer> renderers, ref int n)
        {
            float total = 0f;
            for (int i = 1; i < points.Length; i++) total += Vector2.Distance(points[i - 1], points[i]);
            float length = total - end;
            for (float s = start; ; n++)
            {
                int k = n % Models.Length;
                float center = s + depth[k] * 0.5f;
                if (center + depth[k] * 0.5f > length) break;
                s += depth[k] + Gap;
                Vector2 p = PointAt(points, center, out Vector2 dir);
                if (Crowded(renderers, p) || Blocked(p)) continue;
                float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                float jitter = (Mathf.PerlinNoise(n * 0.73f, 3.1f) - 0.5f) * 2f * YawJitter;
                var go = MapBuilder.Place($"WhaTile_{n}", root, meshes[k], material, GroundAt(p) - Vector3.up * Sink,
                    Quaternion.Euler(0f, yaw + jitter, 0f));
                go.isStatic = false;   // PORTALES las enciende una por una
                renderers.Add(go.GetComponent<Renderer>());
            }
        }

        /// <summary>Punto a <paramref name="s"/> m del principio de la polilinea y direccion del tramo en el que cae.</summary>
        private static Vector2 PointAt(Vector2[] points, float s, out Vector2 dir)
        {
            for (int i = 1; i < points.Length; i++)
            {
                float d = Vector2.Distance(points[i - 1], points[i]);
                dir = (points[i] - points[i - 1]).normalized;
                if (s <= d || i == points.Length - 1) return points[i - 1] + dir * Mathf.Min(s, d);
                s -= d;
            }
            dir = Vector2.up;
            return points[0];
        }

        private static bool Crowded(List<Renderer> placed, Vector2 p)
        {
            foreach (var r in placed)
            {
                Vector3 q = r.transform.position;
                if ((new Vector2(q.x, q.z) - p).sqrMagnitude < 0.55f * 0.55f) return true;
            }
            return false;
        }

        /// <summary>Hay un collider solido (banco, cartel, roca...) entre 0,2 y 1,1 m sobre el piso donde iria la baldosa.</summary>
        private static bool Blocked(Vector2 p)
        {
            Vector3 g = GroundAt(p);
            return Physics.CheckBox(g + Vector3.up * 0.65f, new Vector3(0.36f, 0.45f, 0.36f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Un poste al inicio (a la izquierda) y otro al final (a la derecha) del tramo, con collider de cápsula.</summary>
        private static void LanternPosts(Transform root, Material material, Vector2 from, Vector2 dir, float yaw, float length)
        {
            var postMesh = MakePostMesh();
            Vector2 side = new Vector2(dir.y, -dir.x);
            Vector2[] at = { from + dir * StartOffset - side * PostSide, from + dir * length + side * PostSide };
            for (int i = 0; i < at.Length; i++)
            {
                var go = MapBuilder.Place($"WhaLanternPost_{i}", root, postMesh, material, GroundAt(at[i]), Quaternion.Euler(0f, yaw + 90f, 0f));
                go.isStatic = true;
                var col = go.AddComponent<CapsuleCollider>();
                col.radius = 0.12f;
                col.height = PostHeight;
                col.center = Vector3.up * PostHeight * 0.5f;
            }
        }

        /// <summary>Malla del poste WHA con la base en el origen y <see cref="PostHeight"/> m de alto.</summary>
        public static Mesh MakePostMesh()
        {
            var b = new LowPolyMesh();
            WhaProps.Bake(b, WhaProps.LanternPost, WhaProps.BaseFit(WhaProps.LanternPost, PostHeight, Vector3.zero, Quaternion.identity));
            return MapBuilder.SaveMesh(b.Build("Wha_LanternPost"));
        }

        /// <summary>Piso real (colliders que no son trigger); si no hay nada, el terreno de ValleyShape.</summary>
        private static Vector3 GroundAt(Vector2 p)
        {
            Vector3 fallback = MapBuilder.Ground(p.x, p.y);
            var from = new Vector3(p.x, fallback.y + 3f, p.y);
            float best = float.NegativeInfinity;
            foreach (RaycastHit hit in Physics.RaycastAll(from, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
                if (hit.point.y > fallback.y - 0.5f && hit.point.y < fallback.y + 0.5f) best = Mathf.Max(best, hit.point.y);
            if (!float.IsNegativeInfinity(best)) fallback.y = best;
            return fallback;
        }
    }
}
