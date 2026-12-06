using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.World;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Prueba de A2 (ARTE_REWORK_PLAN): baldosas WHA (A, B y C) en el primer tramo del camino Nexo -> laboratorio, como pasos de
    /// piedra alternados a los lados del eje. Raiz "WhaTiles" con <see cref="WhaTilePath"/> (enganche para PORTALES).
    /// </summary>
    public static class MapWhaTiles
    {
        // Tramo: del Nexo (ValleyShape.Spawn) hacia el primer quiebre del camino al laboratorio.
        public static readonly Vector2 To = new Vector2(8f, -7f);
        private const float StartOffset = 1.8f;   // deja libre el centro del Nexo
        private const float EndOffset = 0.4f;
        private const float Step = 0.62f;          // un paso largo
        private const float SideOffset = 0.17f;    // zigzag a los lados del eje
        private const float Sink = 0.05f;          // la baldosa mide 0,08: asoma 3 cm sobre el piso
        private const float YawJitter = 9f;

        public static int Build(Transform map, Material material)
        {
            Physics.SyncTransforms();
            var root = new GameObject("WhaTiles").transform;
            root.SetParent(map, false);
            var meshes = new Mesh[WhaProps.Tiles.Length];
            for (int i = 0; i < meshes.Length; i++) meshes[i] = WhaProps.PropMesh(WhaProps.Tiles[i], "Wha_" + WhaProps.Tiles[i].Substring(4));

            Vector2 from = ValleyShape.Spawn;
            Vector2 dir = (To - from).normalized, side = new Vector2(-dir.y, dir.x);
            float length = Vector2.Distance(from, To) - EndOffset;
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            var renderers = new List<Renderer>();
            int n = 0;
            for (float s = StartOffset; s <= length; s += Step, n++)
            {
                Vector2 p = from + dir * s + side * (n % 2 == 0 ? SideOffset : -SideOffset);
                float jitter = (Mathf.PerlinNoise(n * 0.73f, 3.1f) - 0.5f) * 2f * YawJitter;
                var go = MapBuilder.Place($"WhaTile_{n}", root, meshes[n % meshes.Length], material, GroundAt(p) - Vector3.up * Sink,
                    Quaternion.Euler(0f, yaw + jitter + (n % 3 == 1 ? 90f : 0f), 0f));
                go.isStatic = false;   // PORTALES las enciende una por una
                renderers.Add(go.GetComponent<Renderer>());
            }
            root.gameObject.AddComponent<WhaTilePath>().Configure(renderers.ToArray());
            Debug.Log($"[Mapa] baldosas WHA: {renderers.Count} en el camino Nexo -> laboratorio");
            return renderers.Count;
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
