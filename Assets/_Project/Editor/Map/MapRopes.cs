using UnityEngine;
using SpellSimulator.World;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Sogas y articulaciones del mapa (KI-205, aprobado por Tamara el 2026-12-07): por ahora el puente colgante sobre el arroyo de
    /// la cascada. Los postes son malla estatica; las tablas las arma <see cref="RopeBridge"/> en Play (cinematicas desde puente25: se hamacan
    /// con una curva calculada; una roca pesada corta una y el reinicio las rearma).
    /// </summary>
    public static class MapRopes
    {
        /// <summary>Fraccion del tramo WaterfallBase → RiverEnd donde cruza el puente.</summary>
        public const float BridgeT = 0.55f;
        /// <summary>
        /// Distancia (m) del eje del arroyo a cada anclaje. puente25: era el ancho del arroyo + 1,5 m y los anclajes caian en la barranca
        /// (suelo a −0,8 m): el tablero quedaba a 0,66 m del agua y el medio, con la caida de 0,35 m y lo que cedia la cadena, la tocaba.
        /// Con + 3 m los anclajes quedan arriba de la barranca (suelo ~0,15 m, 1,45 m sobre el agua).
        /// </summary>
        public const float BridgeHalfSpan = ValleyShape.RiverHalfWidth + 3f;
        // puente25: la caida de reposo es la flecha chica de BridgeSwayMath (antes 0,35 m).
        // smoke29: 1,3 m (antes 1,1): el jugador mide 1,0 m de diametro (capsula de radio 0,5) y entre los parantes y las barandas quedaban 1,10 m: se trababa
        // antes de la primera tabla (puente25).
        private const float DeckWidth = 1.1f, PlankDepth = 0.5f, Gap = 0.04f, Thickness = 0.07f, RailHeight = 0.85f, Sag = BridgeSwayMath.RestSag;

        private static readonly Color Rope = new Color(0.78f, 0.66f, 0.45f);

        public static void Build(Transform map, Material lit)
        {
            var root = new GameObject("Ropes").transform;
            root.SetParent(map, false);
            BridgeLine(out Vector2 center, out _);
            ClearVegetation(map, new Vector3(center.x, 0f, center.y), BridgeHalfSpan + 1.5f);
            HangingBridge(root, lit);
        }

        /// <summary>Saca pinos y rocas que caen sobre el puente o sus postes (copia de MapStructures.ClearVegetation, con margen por la copa).</summary>
        private static void ClearVegetation(Transform map, Vector3 center, float radius)
        {
            foreach (string group in new[] { "Trees", "Rocks" })
            {
                var g = map.Find(group);
                if (g == null) continue;
                for (int i = g.childCount - 1; i >= 0; i--)
                {
                    var c = g.GetChild(i);
                    float reach = radius + (group == "Rocks" ? c.localScale.x : 2f);
                    float dx = c.position.x - center.x, dz = c.position.z - center.z;
                    if (dx * dx + dz * dz < reach * reach) Object.DestroyImmediate(c.gameObject);
                }
            }
        }

        /// <summary>Centro del puente y direccion de cruce (perpendicular al arroyo), en el plano XZ.</summary>
        public static void BridgeLine(out Vector2 center, out Vector2 across)
        {
            Vector2 a = ValleyShape.WaterfallBase, b = ValleyShape.RiverEnd;
            center = Vector2.Lerp(a, b, BridgeT);
            Vector2 dir = (b - a).normalized;
            across = new Vector2(-dir.y, dir.x);
        }

        private static void HangingBridge(Transform root, Material lit)
        {
            BridgeLine(out Vector2 center, out Vector2 across);
            Vector2 endA = center - across * BridgeHalfSpan, endB = center + across * BridgeHalfSpan;
            Vector3 groundA = MapBuilder.Ground(endA.x, endA.y), groundB = MapBuilder.Ground(endB.x, endB.y);
            // Tablero a la altura de la orilla mas alta (+15 cm), asi los dos extremos salen del piso y el medio cuelga sobre el agua.
            // puente25: y nunca tan bajo que lo mas hundido (caida de reposo + hundimiento maximo) quede a menos de 0,8 m del agua.
            float deckY = BridgeSwayMath.DeckHeight(groundA.y, groundB.y, ValleyShape.WaterLevel, Sag);
            Vector3 mid = new Vector3(center.x, deckY, center.y);
            Quaternion rot = Quaternion.LookRotation(new Vector3(across.x, 0f, across.y), Vector3.up);

            var t = new GameObject("RopeBridge_Arroyo").transform;
            t.SetParent(root, false);
            t.SetPositionAndRotation(mid, rot);

            // Postes y escalon de cada orilla (estaticos, con colision).
            var posts = new LowPolyMesh();
            foreach (float end in new[] { -1f, 1f })
            {
                float z = end * BridgeHalfSpan;
                Vector3 g = t.InverseTransformPoint(end < 0f ? groundA : groundB);
                float baseY = Mathf.Min(g.y, 0f) - 0.3f;
                // Escalon de llegada: del piso al tablero.
                Vector3 stepSize = new Vector3(DeckWidth + 0.5f, -baseY, 0.9f);
                Vector3 stepCenter = new Vector3(0f, baseY * 0.5f, z + end * 0.45f);
                posts.Box(Matrix4x4.Translate(stepCenter), stepSize, MapStructures.WoodB, MapStructures.Plank);
                AddCollider(t, $"RopeBridge_Step_{(end < 0f ? "A" : "B")}", stepCenter, stepSize);
                foreach (float side in new[] { -1f, 1f })
                {
                    float height = RailHeight + 0.35f - baseY;
                    Vector3 c = new Vector3(side * (DeckWidth * 0.5f + 0.12f), baseY + height * 0.5f, z + end * 0.1f);
                    Vector3 size = new Vector3(0.16f, height, 0.16f);
                    posts.Box(Matrix4x4.Translate(c), size, MapStructures.WoodA, MapStructures.WoodB);
                    AddCollider(t, $"RopeBridge_Post_{(end < 0f ? "A" : "B")}{(side < 0f ? "L" : "R")}", c, size);
                }
            }
            var postMesh = MapBuilder.SaveMesh(posts.Build("RopeBridge_Posts"));
            MapBuilder.Place("RopeBridge_Posts", t, postMesh, lit, t.position, t.rotation);

            // Malla de una tabla (la usa RopeBridge para cada eslabon): tablero, dos parantes al frente y dos tramos de baranda de soga.
            Vector3 a = new Vector3(0f, 0f, -BridgeHalfSpan), b = new Vector3(0f, 0f, BridgeHalfSpan);
            int n = RopeMath.PlankCount(BridgeHalfSpan * 2f, PlankDepth);
            float length = RopeMath.PlankLength(a, b, n, Gap);
            var plank = new LowPolyMesh();
            plank.Box(Matrix4x4.identity, new Vector3(DeckWidth, Thickness, length), MapStructures.WoodA, MapStructures.Plank);
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * (DeckWidth * 0.5f + 0.03f);
                plank.Box(Matrix4x4.Translate(new Vector3(x, RailHeight * 0.5f, length * 0.5f - 0.03f)), new Vector3(0.05f, RailHeight, 0.05f), MapStructures.WoodB);
                plank.Box(Matrix4x4.Translate(new Vector3(x, RailHeight, 0f)), new Vector3(0.035f, 0.035f, length + Gap), Rope);
                plank.Box(Matrix4x4.Translate(new Vector3(x, Thickness * 0.5f + 0.02f, 0f)), new Vector3(0.03f, 0.03f, length + Gap), Rope);
            }
            var plankMesh = MapBuilder.SaveMesh(plank.Build("RopeBridge_Plank"));

            var bridge = t.gameObject.AddComponent<RopeBridge>();
            var so = new UnityEditor.SerializedObject(bridge);
            so.FindProperty("anchorA").vector3Value = a;
            so.FindProperty("anchorB").vector3Value = b;
            so.FindProperty("sag").floatValue = Sag;
            so.FindProperty("width").floatValue = DeckWidth;
            so.FindProperty("plankDepth").floatValue = PlankDepth;
            so.FindProperty("gap").floatValue = Gap;
            so.FindProperty("thickness").floatValue = Thickness;
            so.FindProperty("railHeight").floatValue = RailHeight;
            so.FindProperty("plankMesh").objectReferenceValue = plankMesh;
            so.FindProperty("plankMaterial").objectReferenceValue = lit;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddCollider(Transform parent, string name, Vector3 localCenter, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localCenter;
            go.AddComponent<BoxCollider>().size = size;
        }
    }
}
