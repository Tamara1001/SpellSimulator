using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.World;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Prueba de A2 (ARTE_REWORK_PLAN): baldosas WHA en el primer tramo del camino Nexo -> laboratorio, en fila sobre el eje y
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
            for (float s = StartOffset; ; n++)
            {
                int k = n % Models.Length;
                float center = s + depth[k] * 0.5f;
                if (center + depth[k] * 0.5f > length) break;
                Vector2 p = from + dir * center;
                float jitter = (Mathf.PerlinNoise(n * 0.73f, 3.1f) - 0.5f) * 2f * YawJitter;
                var go = MapBuilder.Place($"WhaTile_{n}", root, meshes[k], material, GroundAt(p) - Vector3.up * Sink,
                    Quaternion.Euler(0f, yaw + jitter, 0f));
                go.isStatic = false;   // PORTALES las enciende una por una
                renderers.Add(go.GetComponent<Renderer>());
                s += depth[k] + Gap;
            }
            root.gameObject.AddComponent<WhaTilePath>().Configure(renderers.ToArray());
            LanternPosts(root, material, from, dir, yaw, length);
            Debug.Log($"[Mapa] baldosas WHA: {renderers.Count} en el camino Nexo -> laboratorio");
            return renderers.Count;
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
