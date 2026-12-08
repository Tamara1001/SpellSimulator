using System;
using SpellSimulator.World;
using UnityEditor;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Espejo de pie WHA (W4) con reflejo real (<see cref="PlanarMirror"/>). Pie y marco se hornean como los demás props WHA
    /// (StylizedLit + contorno de tinta); la luna pintada del FBX se reemplaza por un óvalo con el material MirrorSurface. Los
    /// brillos modelados del FBX (WHA_MirrorPaneShine) no se hornean: tapaban el reflejo (Tamara, arte-mapa4b). Lo coloca la PC1 desde el constructor del mapa (cuarto de la torre,
    /// decidido con Tamara): <c>WhaMirror.Place("WhaMirror", root, material, posición, yaw)</c>. Docs/WHA_MODELOS.md §2b.
    /// </summary>
    public static class WhaMirror
    {
        public const string Frame = "WHA_MirrorFrame", Stand = "WHA_MirrorStand";
        public const string MaterialPath = "Assets/_Project/Materials/MirrorSurface.mat";

        /// <summary>Altura del eje del marco sobre el piso (pivote del FBX del marco).</summary>
        public const float AxleHeight = 1.12f;

        /// <summary>Inclinación del marco hacia atrás (grados), como en el render aprobado.</summary>
        public const float Tilt = 5f;

        /// <summary>Medidas de la caja de colisión (ancho, alto, fondo) del espejo entero.</summary>
        public static readonly Vector3 ColliderSize = new Vector3(0.84f, 1.86f, 0.28f);

        private const int PaneSegments = 48;
        private const float PaneGap = 0.002f;   // la luna nueva queda 2 mm detrás de la cara de la pintada

        /// <summary>
        /// Arma el espejo con la base en <paramref name="position"/> mirando hacia <paramref name="yaw"/> (la luna mira a +Z local).
        /// <paramref name="material"/>: el StylizedLit del mapa. Con <paramref name="save"/> = false las mallas no se guardan como
        /// asset (vista previa en Play).
        /// </summary>
        public static GameObject Place(string name, Transform parent, Material material, Vector3 position, float yaw, bool save = true)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var box = root.AddComponent<BoxCollider>();
            box.size = ColliderSize;
            box.center = new Vector3(0f, ColliderSize.y * 0.5f, 0f);

            var standMesh = Bake(Stand, "Wha_MirrorStand", false, save);
            var stand = MapBuilder.Place("Pie", root.transform, standMesh, material, root.transform.position, root.transform.rotation);
            stand.isStatic = true;

            var frameMesh = Bake(Frame, "Wha_MirrorFrame", true, save);
            var frame = new GameObject("Marco");
            frame.transform.SetParent(root.transform, false);
            frame.transform.localPosition = new Vector3(0f, AxleHeight, 0f);
            frame.transform.localRotation = Quaternion.Euler(-Tilt, 0f, 0f);
            frame.AddComponent<MeshFilter>().sharedMesh = frameMesh;
            frame.AddComponent<MeshRenderer>().sharedMaterial = material;

            PaneShape(out Vector3 center, out Vector2 radii, out bool facesPlusZ);
            var pane = new GameObject("Luna");
            pane.transform.SetParent(frame.transform, false);
            pane.transform.localPosition = center;
            pane.transform.localRotation = facesPlusZ ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
            pane.AddComponent<MeshFilter>().sharedMesh = PaneMesh(radii, save);
            var mr = pane.AddComponent<MeshRenderer>();
            mr.sharedMaterial = EnsureMaterial();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pane.AddComponent<PlanarMirror>();
            return root;
        }

        /// <summary>
        /// Lugar en la torre: planta baja, al este de la puerta (270°). Arte-mapa3 (Tamara: «tiene que ir apoyado en una pared»): ya no
        /// queda exento en el pasillo. Va contra la cara del muro de 288° (la que sigue a la puerta: sin ventana ni rampa; ahí colgaba el
        /// contrapeso, que se sacó), con la espalda al muro y mirando al centro; quien entra lo ve a su derecha. La caja del pie queda a
        /// 10 cm del zócalo y el marco, inclinado <see cref="Tilt"/>°, casi toca la pared arriba.
        /// </summary>
        public const float TowerAngle = 288f;
        /// <summary>Lugar libre entre la caja del pie y el muro (zócalo de 10 cm + 10 cm).</summary>
        public const float TowerWallGap = 0.2f;
        public const string TowerName = "WhaMirror";

        /// <summary>Radio del pie del espejo desde el eje de la torre (contra el muro de <see cref="TowerAngle"/>).</summary>
        public static float TowerRadius => TowerBuilder.WallRadius(TowerAngle, ColliderSize.z + TowerWallGap);

        /// <summary>Arma el espejo de la torre (<paramref name="origin"/> = base de la torre, piso de la planta baja).</summary>
        public static GameObject PlaceInTower(Transform parent, Material material, Vector3 origin)
        {
            Vector3 local = TowerBuilder.Polar(TowerRadius, TowerAngle, 0f);
            float yaw = Mathf.Atan2(-local.x, -local.z) * Mathf.Rad2Deg;   // mira al centro: espalda contra el muro
            return Place(TowerName, parent, material, origin + local, yaw);
        }

        private static bool IsPane(string material) => material.StartsWith("WHA_MirrorPane", StringComparison.Ordinal)
                                                       && material.IndexOf("Shine", StringComparison.Ordinal) < 0;
        private static bool IsShine(string material) => material.StartsWith("WHA_MirrorPaneShine", StringComparison.Ordinal);

        /// <summary>Hornea el FBX con su pivote (sin la luna pintada ni sus brillos modelados si <paramref name="dropPane"/>).</summary>
        private static Mesh Bake(string model, string meshName, bool dropPane, bool save)
        {
            var b = new LowPolyMesh();
            foreach (var p in WhaProps.Load(model))
            {
                if (dropPane && (IsPane(p.Material) || IsShine(p.Material))) continue;
                b.SetDetail(WhaProps.DetailFor(p.Material, p.Color));
                Color c = p.Color; c.a = 1f;
                var v = p.Vertices;
                var t = p.Triangles;
                for (int i = 0; i < t.Length; i += 3) b.Tri(v[t[i]], v[t[i + 1]], v[t[i + 2]], c);
            }
            b.ClearDetail();
            var mesh = b.Build(meshName);
            return save ? MapBuilder.SaveMesh(mesh) : mesh;
        }

        /// <summary>
        /// Centro (en el espacio del marco), semiejes y cara de la luna pintada del FBX: la cara de adelante es la que tiene los
        /// brillos. El óvalo nuevo va <see cref="PaneGap"/> detrás de esa cara.
        /// </summary>
        public static void PaneShape(out Vector3 center, out Vector2 radii, out bool facesPlusZ)
        {
            Bounds pane = default, shine = default;
            bool hasPane = false, hasShine = false;
            foreach (var p in WhaProps.Load(Frame))
            {
                bool isPane = IsPane(p.Material);
                bool isShine = !isPane && p.Material.StartsWith("WHA_MirrorPaneShine", StringComparison.Ordinal);
                if (!isPane && !isShine) continue;
                foreach (int i in p.Triangles)
                {
                    if (isPane) { if (!hasPane) { pane = new Bounds(p.Vertices[i], Vector3.zero); hasPane = true; } else pane.Encapsulate(p.Vertices[i]); }
                    else { if (!hasShine) { shine = new Bounds(p.Vertices[i], Vector3.zero); hasShine = true; } else shine.Encapsulate(p.Vertices[i]); }
                }
            }
            if (!hasPane) throw new InvalidOperationException($"[WhaMirror] {Frame} no tiene la luna WHA_MirrorPane");
            facesPlusZ = !hasShine || shine.center.z >= pane.center.z;
            float face = facesPlusZ ? pane.max.z - PaneGap : pane.min.z + PaneGap;
            center = new Vector3(pane.center.x, pane.center.y, face);
            radii = new Vector2(pane.extents.x, pane.extents.y);
        }

        /// <summary>Óvalo plano en XY que mira a +Z, con uv de 0 a 1 en su caja (el shader usa uv.y para el degradé pintado).</summary>
        public static Mesh PaneMesh(Vector2 radii, bool save)
        {
            var verts = new Vector3[PaneSegments + 1];
            var uvs = new Vector2[PaneSegments + 1];
            var tris = new int[PaneSegments * 3];
            verts[0] = Vector3.zero;
            uvs[0] = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < PaneSegments; i++)
            {
                float a = i * Mathf.PI * 2f / PaneSegments;
                float cx = Mathf.Cos(a), cy = Mathf.Sin(a);
                verts[i + 1] = new Vector3(cx * radii.x, cy * radii.y, 0f);
                uvs[i + 1] = new Vector2(0.5f + cx * 0.5f, 0.5f + cy * 0.5f);
                // Unity: cara delantera en sentido horario vista desde adelante. Mirando hacia -Z la X se ve espejada, así
                // que el ángulo creciente (antihorario en XY) se ve horario.
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 1;
                tris[i * 3 + 2] = (i + 1) % PaneSegments + 1;
            }
            var mesh = new Mesh { name = "Wha_MirrorPane", vertices = verts, uv = uvs, triangles = tris };
            var normals = new Vector3[verts.Length];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.forward;
            mesh.normals = normals;
            mesh.RecalculateBounds();
            return save ? MapBuilder.SaveMesh(mesh) : mesh;
        }

        /// <summary>Material de la luna (se crea la primera vez).</summary>
        public static Material EnsureMaterial()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (m != null) return m;
            var shader = Shader.Find("SpellSimulator/MirrorSurface");
            if (shader == null) throw new InvalidOperationException("[WhaMirror] falta el shader SpellSimulator/MirrorSurface");
            m = new Material(shader) { name = "MirrorSurface" };
            AssetDatabase.CreateAsset(m, MaterialPath);
            return m;
        }
    }
}
