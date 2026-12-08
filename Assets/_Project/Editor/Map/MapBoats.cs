using UnityEngine;
using SpellSimulator.World;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Barquitos del lago (Tamara 2026-12-07: «barquitos para agua», juguete sin objetivo): cuatro botes de madera con vela de papel
    /// flotando frente al laboratorio del lago. Flotan por <see cref="Reactions.WaterVolume"/> (perfil Madera, flotacion 1,6), el viento y el
    /// chorro de agua los empujan, se enderezan solos (<see cref="BoatKeel"/>), arden con fuego y el reinicio los devuelve a su lugar.
    /// </summary>
    public static class MapBoats
    {
        private const string WoodProfilePath = "Assets/_Project/Data/Materials/Madera.asset";
        private const int Count = 4;
        private const float Spacing = 1.6f, MinDepth = 0.5f, BoatMass = 3f;
        private static readonly Color Hull = new Color(0.55f, 0.36f, 0.22f), HullTop = new Color(0.7f, 0.5f, 0.3f);
        private static readonly Color Sail = new Color(0.96f, 0.92f, 0.8f), Mast = new Color(0.36f, 0.24f, 0.15f);
        private static readonly Color[] Stripes = { new Color(0.8f, 0.3f, 0.25f), new Color(0.25f, 0.5f, 0.75f), new Color(0.9f, 0.7f, 0.2f), new Color(0.35f, 0.62f, 0.35f) };

        public static void Build(Transform map, Material lit)
        {
            var root = new GameObject("Boats").transform;
            root.SetParent(map, false);
            Vector2 from = MapStructures.TryGetSite("WaterLab", out Vector2 lab, out _) ? lab : ValleyShape.LakeCenter + new Vector2(0f, -ValleyShape.LakeRadii.y);
            Vector2 toLake = (ValleyShape.LakeCenter - from).normalized;
            Vector2 side = new Vector2(-toLake.y, toLake.x);

            // Primer punto hacia el centro del lago con agua de al menos MinDepth: ahi va la fila de barcos (2 m mas adentro).
            Vector2 start = from;
            for (float d = 0f; d < 30f; d += 0.5f)
            {
                Vector2 p = from + toLake * d;
                if (ValleyShape.Height(p.x, p.y) < ValleyShape.WaterLevel - MinDepth) { start = p + toLake * 2f; break; }
            }

            var profile = UnityEditor.AssetDatabase.LoadAssetAtPath<Reactions.MaterialProfile>(WoodProfilePath);
            if (profile == null) Debug.LogWarning("[Barquitos] sin perfil Madera: no flotan como madera (usan la flotacion por defecto).");
            for (int i = 0; i < Count; i++)
            {
                Vector2 at = start + side * ((i - (Count - 1) * 0.5f) * Spacing) + toLake * ((i & 1) * 0.8f);
                if (ValleyShape.Height(at.x, at.y) > ValleyShape.WaterLevel - MinDepth) at += toLake * 2f;
                var mesh = MapBuilder.SaveMesh(BoatMesh(Stripes[i % Stripes.Length]).Build($"Boat_{i}"));
                var pos = new Vector3(at.x, ValleyShape.WaterLevel + 0.06f, at.y);
                var rot = Quaternion.LookRotation(new Vector3(side.x, 0f, side.y)) * Quaternion.Euler(0f, i * 23f, 0f);
                var go = MapBuilder.Place($"Boat_{i}", root, mesh, lit, pos, rot);
                var hull = go.AddComponent<BoxCollider>();
                hull.center = new Vector3(0f, 0.05f, 0f);
                hull.size = new Vector3(0.42f, 0.2f, 0.85f);
                // Un solo collider (t3fix): WaterVolume calcula la flotacion con el ultimo collider del cuerpo que entro al agua; con el de la
                // vela, el barco se hundia hasta que la vela quedaba a 5/8 bajo el agua (pivote a -1,78, apoyado en el fondo). La vela es solo malla.
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = BoatMass;
                rb.linearDamping = 0.4f;
                rb.angularDamping = 1.2f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                go.AddComponent<BoatKeel>();
                var movable = go.AddComponent<Movable>();
                var mso = new UnityEditor.SerializedObject(movable);
                mso.FindProperty("objectName").stringValue = "Barquito";
                mso.ApplyModifiedPropertiesWithoutUndo();
                if (profile != null)
                {
                    var reactive = go.AddComponent<Reactions.ElementReactive>();
                    var rso = new UnityEditor.SerializedObject(reactive);
                    rso.FindProperty("profile").objectReferenceValue = profile;
                    rso.ApplyModifiedPropertiesWithoutUndo();
                }
                go.AddComponent<Respawnable>();
            }
        }

        /// <summary>Bote chato con proa en punta (+Z), borda clara, una franja de color, mastil y vela de papel triangular.</summary>
        private static LowPolyMesh BoatMesh(Color stripe)
        {
            var b = new LowPolyMesh();
            b.Box(Matrix4x4.Translate(new Vector3(0f, 0.02f, -0.06f)), new Vector3(0.4f, 0.14f, 0.62f), Hull, HullTop);
            // Proa: cuña de dos triangulos por lado.
            Vector3 l0 = new Vector3(-0.2f, -0.05f, 0.25f), r0 = new Vector3(0.2f, -0.05f, 0.25f), l1 = new Vector3(-0.2f, 0.09f, 0.25f), r1 = new Vector3(0.2f, 0.09f, 0.25f);
            Vector3 tipLo = new Vector3(0f, -0.02f, 0.45f), tipHi = new Vector3(0f, 0.11f, 0.45f);
            b.Quad(l0, l1, tipHi, tipLo, Hull);
            b.Quad(r1, r0, tipLo, tipHi, Hull);
            b.Tri(l1, r1, tipHi, HullTop);
            b.Tri(r0, l0, tipLo, Hull);
            b.Box(Matrix4x4.Translate(new Vector3(0f, 0.065f, -0.06f)), new Vector3(0.41f, 0.03f, 0.63f), stripe);
            b.Box(Matrix4x4.Translate(new Vector3(0f, 0.4f, -0.02f)), new Vector3(0.03f, 0.62f, 0.03f), Mast);
            Vector3 foot = new Vector3(0.012f, 0.16f, -0.02f), head = new Vector3(0.012f, 0.68f, -0.02f), clew = new Vector3(0.012f, 0.18f, -0.26f);
            b.Tri(foot, head, clew, Sail);
            b.Tri(clew - Vector3.right * 0.024f, head - Vector3.right * 0.024f, foot - Vector3.right * 0.024f, Sail);
            return b;
        }
    }
}
