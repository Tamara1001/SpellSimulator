using UnityEngine;
using SpellSimulator.World;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Juguetes de fisica de las zonas (KI-203/204, Tamara 2026-12-07: «zonas para experimentar», sin objetivo ni premio).
    /// Por ahora: la rampa de troncos del taller de piedra (un muro de tierra la frena o desvia).
    /// </summary>
    public static class MapToys
    {
        // Rampa de troncos, en el espacio local del taller de piedra (+Z = hacia el muro de practica, +X = derecha mirando al muro).
        private const float ChuteZ = 4.4f, ChuteTopX = 8.6f, ChuteFootX = 5.2f, ChuteTopY = 1.4f, ChuteWidth = 1.4f;

        public static void Build(Transform map, Material lit)
        {
            var root = new GameObject("Toys").transform;
            root.SetParent(map, false);
            if (MapStructures.TryGetSite("EarthWorkshop", out Vector2 site, out Vector2 front)) LogChute(root, lit, site, front);
            else Debug.LogWarning("[Juguetes] falta el sitio «EarthWorkshop»: no se arma la rampa de troncos.");
            if (MapStructures.TryGetSite("FireField", out Vector2 fire, out Vector2 fireFront)) Campfire(root, lit, fire, fireFront);
            else Debug.LogWarning("[Juguetes] falta el sitio «FireField»: no se arma la fogata.");
        }

        // Fogata: en el pozo de la fogata del campo de fuego (MapStructures.FireField, «2. Fogata apagada», local (0, -2)).
        private const float PitX = 0f, PitZ = -2.0f;
        private const string TreeProfilePath = "Assets/_Project/Data/Materials/Arbol.asset", PaperProfilePath = "Assets/_Project/Data/Materials/Papel.asset";
        private static readonly Color Paper = new Color(0.95f, 0.86f, 0.62f), PaperRim = new Color(0.78f, 0.36f, 0.22f);

        private static void Campfire(Transform root, Material lit, Vector2 site, Vector2 front)
        {
            var t = new GameObject("Toy_Campfire").transform;
            t.SetParent(root, false);
            t.SetPositionAndRotation(MapBuilder.Ground(site.x, site.y), Quaternion.LookRotation(new Vector3(front.x, 0f, front.y)));
            Vector3 pit = new Vector3(PitX, Rel(t, PitX, PitZ), PitZ);

            // Leña en tipi: es lo que arde (madera de arbol: no se rompe al consumirse; Campfire la repone).
            var logs = new LowPolyMesh();
            for (int k = 0; k < 5; k++)
            {
                Quaternion around = Quaternion.Euler(0f, 30f + 72f * k, 0f);
                Vector3 c = around * Vector3.forward * 0.17f + Vector3.up * 0.2f;
                logs.Box(Matrix4x4.TRS(c, around * Quaternion.Euler(35f, 0f, 0f), Vector3.one), new Vector3(0.1f, 0.1f, 0.62f),
                    (k & 1) == 0 ? MapStructures.WoodB : MapStructures.WoodA, MapStructures.Plank);
            }
            var go = MapBuilder.Place("Campfire_Logs", t, MapBuilder.SaveMesh(logs.Build("Campfire_Logs")), lit, t.TransformPoint(pit), t.rotation);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.22f, 0f);
            col.size = new Vector3(0.6f, 0.44f, 0.6f);
            var tree = UnityEditor.AssetDatabase.LoadAssetAtPath<Reactions.MaterialProfile>(TreeProfilePath);
            var reactive = go.AddComponent<Reactions.ElementReactive>();
            var rso = new UnityEditor.SerializedObject(reactive);
            rso.FindProperty("profile").objectReferenceValue = tree;
            rso.ApplyModifiedPropertiesWithoutUndo();
            go.AddComponent<Reactions.Campfire>();

            // Tres farolitos de papel sobre la mesa del campo (local (3, -2.9), tablero a 0,82 m): sobre la fogata encendida suben y flotan.
            var paper = UnityEditor.AssetDatabase.LoadAssetAtPath<Reactions.MaterialProfile>(PaperProfilePath);
            for (int i = 0; i < 3; i++)
            {
                var lantern = new LowPolyMesh();
                lantern.Frustum(Matrix4x4.identity, 0.11f, 0.14f, 0f, 0.26f, 8, Paper, true, false);
                lantern.Frustum(Matrix4x4.identity, 0.115f, 0.115f, 0f, 0.025f, 8, PaperRim, false, false);
                // Entre el tintero (x 2,45) y la bandeja de papeles (3,45; -2,9): dos adelante y uno atras (limpieza-atriles, 2026-12-07).
                float lx = i == 2 ? 2.94f : 2.8f + i * 0.28f, lz = i == 2 ? -3.12f : -2.75f;
                float tmin = Mathf.Min(Mathf.Min(Rel(t, 2.2f, -3.25f), Rel(t, 3.8f, -3.25f)), Mathf.Min(Rel(t, 2.2f, -2.55f), Rel(t, 3.8f, -2.55f)));
                Vector3 at = t.TransformPoint(new Vector3(lx, tmin + 0.83f, lz));
                var l = MapBuilder.Place($"Campfire_Lantern_{i}", t, MapBuilder.SaveMesh(lantern.Build($"Campfire_Lantern_{i}")), lit, at, t.rotation);
                var lc = l.AddComponent<BoxCollider>();
                lc.center = new Vector3(0f, 0.13f, 0f);
                lc.size = new Vector3(0.26f, 0.26f, 0.26f);
                var rb = l.AddComponent<Rigidbody>();
                rb.mass = 0.15f;
                rb.linearDamping = 1.6f;
                rb.angularDamping = 0.8f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                var movable = l.AddComponent<Movable>();
                var mso = new UnityEditor.SerializedObject(movable);
                mso.FindProperty("objectName").stringValue = "Farolito de papel";
                mso.ApplyModifiedPropertiesWithoutUndo();
                if (paper != null)
                {
                    var pr = l.AddComponent<Reactions.ElementReactive>();
                    var pso = new UnityEditor.SerializedObject(pr);
                    pso.FindProperty("profile").objectReferenceValue = paper;
                    pso.ApplyModifiedPropertiesWithoutUndo();
                }
                l.AddComponent<Respawnable>();
            }
        }

        private static float Rel(Transform t, float x, float z)
        {
            Vector3 w = t.TransformPoint(new Vector3(x, 0f, z));
            return ValleyShape.Height(w.x, w.z) - t.position.y;
        }

        private static void LogChute(Transform root, Material lit, Vector2 site, Vector2 front)
        {
            var t = new GameObject("Toy_LogChute").transform;
            t.SetParent(root, false);
            t.SetPositionAndRotation(MapBuilder.Ground(site.x, site.y), Quaternion.LookRotation(new Vector3(front.x, 0f, front.y)));

            float footY = Rel(t, ChuteFootX, ChuteZ), topGround = Rel(t, ChuteTopX, ChuteZ);
            float topY = Mathf.Max(footY, topGround) + ChuteTopY;
            Vector3 foot = new Vector3(ChuteFootX, footY, ChuteZ), top = new Vector3(ChuteTopX, topY, ChuteZ);
            Vector3 run = top - foot;
            float length = run.magnitude;
            Quaternion tilt = Quaternion.FromToRotation(Vector3.right, run / length);
            Vector3 mid = (foot + top) * 0.5f;

            var b = new LowPolyMesh();
            const float thick = 0.12f;
            Vector3 deckCenter = mid + tilt * new Vector3(0f, -thick * 0.5f, 0f);
            b.Box(Matrix4x4.TRS(deckCenter, tilt, Vector3.one), new Vector3(length, thick, ChuteWidth), MapStructures.WoodB, MapStructures.Plank);
            Collider(t, "Toy_LogChute_Deck", deckCenter, tilt, new Vector3(length, thick, ChuteWidth));
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 c = mid + tilt * new Vector3(0f, 0.15f, side * (ChuteWidth * 0.5f + 0.05f));
                b.Box(Matrix4x4.TRS(c, tilt, Vector3.one), new Vector3(length, 0.3f, 0.1f), MapStructures.WoodA);
                Collider(t, $"Toy_LogChute_Rail_{(side < 0f ? "L" : "R")}", c, tilt, new Vector3(length, 0.3f, 0.1f));
            }
            // Plataforma de arriba (donde aparece el tronco), con tope atras, y patas hasta el piso.
            Vector3 deckTop = new Vector3(ChuteTopX + 0.55f, topY - thick * 0.5f, ChuteZ);
            b.Box(Matrix4x4.Translate(deckTop), new Vector3(1.1f, thick, ChuteWidth + 0.2f), MapStructures.WoodB, MapStructures.Plank);
            Collider(t, "Toy_LogChute_Top", deckTop, Quaternion.identity, new Vector3(1.1f, thick, ChuteWidth + 0.2f));
            Vector3 stop = new Vector3(ChuteTopX + 1.15f, topY + 0.25f, ChuteZ);
            b.Box(Matrix4x4.Translate(stop), new Vector3(0.1f, 0.5f, ChuteWidth + 0.2f), MapStructures.WoodA);
            Collider(t, "Toy_LogChute_Stop", stop, Quaternion.identity, new Vector3(0.1f, 0.5f, ChuteWidth + 0.2f));
            foreach (float lx in new[] { ChuteTopX + 1.05f, ChuteTopX + 0.05f, (ChuteTopX + ChuteFootX) * 0.5f })
                foreach (float lz in new[] { ChuteZ - ChuteWidth * 0.5f, ChuteZ + ChuteWidth * 0.5f })
                {
                    float g = Rel(t, lx, lz);
                    float y = lx >= ChuteTopX ? topY - thick : Mathf.Lerp(footY, topY, (lx - ChuteFootX) / (ChuteTopX - ChuteFootX)) - thick;
                    if (y - g < 0.1f) continue;
                    b.Box(Matrix4x4.Translate(new Vector3(lx, (g + y) * 0.5f - 0.1f, lz)), new Vector3(0.12f, y - g + 0.2f, 0.12f), MapStructures.WoodA);
                }
            var mesh = MapBuilder.SaveMesh(b.Build("Toy_LogChute"));
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = lit;

            // Tronco: cilindro a lo largo de X con anillos claros en las puntas.
            var log = new LowPolyMesh();
            var alongX = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 90f));
            log.Frustum(alongX, 0.22f, 0.22f, -0.5f, 0.5f, 8, MapStructures.WoodA, true, true);
            var logMesh = MapBuilder.SaveMesh(log.Build("Toy_Log"));

            var feeder = t.gameObject.AddComponent<RollingFeeder>();
            var so = new UnityEditor.SerializedObject(feeder);
            so.FindProperty("releaseLocal").vector3Value = new Vector3(ChuteTopX + 0.45f, topY + 0.3f, ChuteZ);
            so.FindProperty("rollLocal").vector3Value = Vector3.left;
            so.FindProperty("logMesh").objectReferenceValue = logMesh;
            so.FindProperty("logMaterial").objectReferenceValue = lit;
            so.ApplyModifiedPropertiesWithoutUndo();

            CanvasDesigns.Sign(t, lit, "Sign_LogChute", t.TransformPoint(new Vector3(ChuteFootX - 0.6f, 0f, ChuteZ + 1.6f)), -t.right,
                "Rampa de troncos", "Cada tanto baja un tronco.\nLevantá un <b>muro de piedra</b>\n(tierra + dos columnas)\npara frenarlo o desviarlo.");
        }

        private static void Collider(Transform parent, string name, Vector3 localCenter, Quaternion localRot, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localCenter;
            go.transform.localRotation = localRot;
            go.AddComponent<BoxCollider>().size = size;
        }
    }
}
