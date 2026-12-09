using System;
using System.Collections.Generic;
using SpellSimulator.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Espejo de pie WHA (W4) con reflejo (<see cref="PlanarMirror"/>: espejo falso desde espejo18, con el cuarto reflejado que hornea
    /// <see cref="BakeReflections"/>). Pie y marco se hornean como los demás props WHA
    /// (StylizedLit + contorno de tinta); la luna pintada del FBX se reemplaza por un óvalo con el material MirrorSurface. Los
    /// brillos modelados del FBX (WHA_MirrorPaneShine) no se hornean: tapaban el reflejo (Tamara, arte-mapa4b). Lo coloca la PC1 desde el constructor del mapa (cuarto de la torre,
    /// decidido con Tamara): <c>WhaMirror.Place("WhaMirror", root, material, posición, yaw)</c>. Docs/WHA_MODELOS.md §2b.
    /// </summary>
    public static class WhaMirror
    {
        public const string Frame = "WHA_MirrorFrame", Stand = "WHA_MirrorStand";
        public const string MaterialPath = "Assets/_Project/Materials/MirrorSurface.mat";

        /// <summary>
        /// Luna de cuerpo entero (Tamara, 2026-12-08: «el espejo es muy chico… no puedo verme de cuerpo completo»; espejo18: 0,90 × 1,90 m;
        /// espejo21, Tamara: «sigue siendo chico»: 1,30 × 2,30 m desde 0,12 m, el marco de 1,49 × 2,62 m entra en la cara de 1,81 m del
        /// muro de la torre; de pie a 1,5–2 m un jugador de 1,75 m con sombrero se ve entero y con aire alrededor, también en VR): ancho y
        /// alto de la luna y altura de su borde de abajo sobre el piso. espejo22, Tamara: «está muy bajo»: la luna va de 0,25 a 2,55 m
        /// sobre las tablas (antes 0,07–2,37, y el marco casi en el piso); el marco del FBX queda de 0,17 a 2,79 m. El FBX (luna de 0,60 × 1,24 m) se escala a esto horneado en las
        /// mallas (<see cref="FrameScale"/>), sin escala en los transforms: <see cref="PlanarMirror"/> lee la medida de la malla.
        /// </summary>
        public const float PaneWidth = 1.3f, PaneHeight = 2.3f, PaneBottom = 0.25f;

        /// <summary>Altura del eje del marco sobre el piso (el pivote del FBX del marco es el centro de la luna).</summary>
        public const float AxleHeight = PaneBottom + PaneHeight * 0.5f;

        /// <summary>Altura de los pernos del pie en el FBX (el pie se escala en alto para que lleguen a <see cref="AxleHeight"/>).</summary>
        private const float StandPinHeight = 1.12f;

        /// <summary>Inclinación del marco hacia atrás (grados). Era 5°; con 2° el reflejo baja hasta los pies.</summary>
        public const float Tilt = 2f;

        /// <summary>Medidas de la caja de colisión (ancho, alto, fondo) del espejo entero (espejo21: marco de 1,49 m de ancho; espejo22: arriba a 2,79 m).</summary>
        public static readonly Vector3 ColliderSize = new Vector3(1.6f, 2.85f, 0.28f);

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

            Vector2 k = FrameScale();
            var standMesh = Bake(Stand, "Wha_MirrorStand", false, save, new Vector3(k.x, AxleHeight / StandPinHeight, 1f));
            var stand = MapBuilder.Place("Pie", root.transform, standMesh, material, root.transform.position, root.transform.rotation);
            stand.isStatic = true;

            var frameMesh = Bake(Frame, "Wha_MirrorFrame", true, save, new Vector3(k.x, k.y, 1f));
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

        /// <summary>
        /// Alto de las tablas de la planta baja sobre la base de la torre (TowerBuilder.FloorMesh y Skirting: piso 0 a 0,05 m). Hasta
        /// espejo22 la raíz del espejo iba en la base y todo quedaba 5 cm hundido en el piso.
        /// </summary>
        public const float TowerFloorTop = 0.05f;

        /// <summary>Radio del pie del espejo desde el eje de la torre (contra el muro de <see cref="TowerAngle"/>).</summary>
        public static float TowerRadius => TowerBuilder.WallRadius(TowerAngle, ColliderSize.z + TowerWallGap);

        /// <summary>Arma el espejo de la torre (<paramref name="origin"/> = base de la torre, piso de la planta baja).</summary>
        public static GameObject PlaceInTower(Transform parent, Material material, Vector3 origin)
        {
            Vector3 local = TowerBuilder.Polar(TowerRadius, TowerAngle, TowerFloorTop);
            float yaw = Mathf.Atan2(-local.x, -local.z) * Mathf.Rad2Deg;   // mira al centro: espalda contra el muro
            return Place(TowerName, parent, material, origin + local, yaw);
        }

        private static bool IsPane(string material) => material.StartsWith("WHA_MirrorPane", StringComparison.Ordinal)
                                                       && material.IndexOf("Shine", StringComparison.Ordinal) < 0;
        private static bool IsShine(string material) => material.StartsWith("WHA_MirrorPaneShine", StringComparison.Ordinal);

        /// <summary>
        /// Hornea el FBX con su pivote, escalado por eje (<paramref name="scale"/>), sin la luna pintada ni sus brillos modelados si
        /// <paramref name="dropPane"/>.
        /// </summary>
        private static Mesh Bake(string model, string meshName, bool dropPane, bool save, Vector3 scale)
        {
            var b = new LowPolyMesh();
            Matrix4x4 m = Matrix4x4.Scale(scale);
            foreach (var p in WhaProps.Load(model))
            {
                if (dropPane && (IsPane(p.Material) || IsShine(p.Material))) continue;
                b.SetDetail(WhaProps.DetailFor(p.Material, p.Color));
                Color c = p.Color; c.a = 1f;
                var v = p.Vertices;
                var t = p.Triangles;
                for (int i = 0; i < t.Length; i += 3) b.Tri(m.MultiplyPoint3x4(v[t[i]]), m.MultiplyPoint3x4(v[t[i + 1]]), m.MultiplyPoint3x4(v[t[i + 2]]), c);
            }
            b.ClearDetail();
            var mesh = b.Build(meshName);
            return save ? MapBuilder.SaveMesh(mesh) : mesh;
        }

        /// <summary>Escala (ancho, alto) que lleva la luna del FBX a <see cref="PaneWidth"/> × <see cref="PaneHeight"/>.</summary>
        public static Vector2 FrameScale()
        {
            RawPaneShape(out _, out Vector2 raw, out _);
            return new Vector2(PaneWidth * 0.5f / raw.x, PaneHeight * 0.5f / raw.y);
        }

        /// <summary>
        /// Centro (en el espacio del marco ya escalado), semiejes y cara de la luna: la de <see cref="RawPaneShape"/> por
        /// <see cref="FrameScale"/>. Semiejes = <see cref="PaneWidth"/>/2 × <see cref="PaneHeight"/>/2.
        /// </summary>
        public static void PaneShape(out Vector3 center, out Vector2 radii, out bool facesPlusZ)
        {
            RawPaneShape(out Vector3 c, out Vector2 r, out facesPlusZ);
            var k = new Vector2(PaneWidth * 0.5f / r.x, PaneHeight * 0.5f / r.y);
            center = new Vector3(c.x * k.x, c.y * k.y, c.z);
            radii = new Vector2(PaneWidth * 0.5f, PaneHeight * 0.5f);
        }

        /// <summary>
        /// Centro (en el espacio del marco del FBX), semiejes y cara de la luna pintada del FBX: la cara de adelante es la que tiene
        /// los brillos. El óvalo nuevo va <see cref="PaneGap"/> detrás de esa cara.
        /// </summary>
        private static void RawPaneShape(out Vector3 center, out Vector2 radii, out bool facesPlusZ)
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

        // ---- Cuarto reflejado del espejo falso (espejo18) ----

        /// <summary>Carpeta de las copias <c>*_Reflejo</c> de los materiales StylizedLit (una por material de origen).</summary>
        public const string ReflectionMaterialFolder = "Assets/_Project/Materials/Reflejo";

        /// <summary>Alto que se copia (m) debajo y encima del piso del espejo.</summary>
        private const float ReflectBelow = 0.3f, ReflectAbove = 4.6f;

        [MenuItem("SpellSimulator/Map/Hornear reflejo del espejo")]
        private static void BakeFromMenu()
        {
            MeshReadability.RestoreAll();   // el Build deja sin Read/Write las mallas que nadie lee en runtime (opt-mapa A8)
            string result = BakeReflections();
            Scene scene = SceneManager.GetActiveScene();
            Debug.Log("[Legibles] " + MeshReadability.Apply(scene, false));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Espejo] " + result);
        }

        /// <summary>
        /// Hornea el cuarto reflejado de cada espejo de la escena (lo llama <c>MapBuilder.Build</c> al final, antes de sacar la
        /// legibilidad, y el menu «Hornear reflejo del espejo»). Devuelve el resumen.
        /// </summary>
        public static string BakeReflections()
        {
            var summary = new System.Text.StringBuilder();
            foreach (var mirror in UnityEngine.Object.FindObjectsByType<PlanarMirror>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Collider body = mirror.GetComponentInParent<Collider>();
                Transform root = body != null ? body.transform : mirror.transform.root;
                if (summary.Length > 0) summary.Append("; ");
                summary.Append(BakeReflection(root, mirror.transform));
            }
            return summary.Length > 0 ? summary.ToString() : "no hay espejos en la escena";
        }

        /// <summary>
        /// Arma el hijo <see cref="PlanarMirror.RoomName"/> de <paramref name="root"/>: la geometria StylizedLit que hay hasta
        /// <see cref="FakeMirrorMath.ReflectRange"/> m delante de la luna <paramref name="pane"/> (sin el espejo ni lo que tiene
        /// Rigidbody), reflejada en su plano y recortada en el (lo de atras de la luna no se copia), en una sola malla con un
        /// submesh por material. Cada material va a su copia <c>*_Reflejo</c> (<see cref="MirrorMaterials.ConfigureRoomCopy"/>).
        /// El renderer queda apagado: lo prende <see cref="PlanarMirror"/> solo con el reflejo en vista.
        /// </summary>
        public static string BakeReflection(Transform root, Transform pane)
        {
            Transform old = root.Find(PlanarMirror.RoomName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

            var paneFilter = pane.GetComponent<MeshFilter>();
            Bounds paneBounds = paneFilter != null && paneFilter.sharedMesh != null ? paneFilter.sharedMesh.bounds : new Bounds();
            Vector3 center = pane.TransformPoint(new Vector3(paneBounds.center.x, paneBounds.center.y, 0f));
            Vector3 normal = pane.forward, right = pane.right;
            Vector4 plane = FakeMirrorMath.Plane(center, normal);
            float floor = root.position.y;
            var boxMin = new Vector3(-FakeMirrorMath.ReflectHalfWidth, -ReflectBelow, -0.05f);
            var boxMax = new Vector3(FakeMirrorMath.ReflectHalfWidth, ReflectAbove, FakeMirrorMath.ReflectRange + 0.2f);
            Vector3 Local(Vector3 p) => new Vector3(Vector3.Dot(p - center, right), p.y - floor, Vector3.Dot(p - center, normal));

            var stylized = Shader.Find("SpellSimulator/StylizedLit");
            var copies = new Dictionary<Material, Material>();
            var buckets = new Dictionary<Material, List<int>>();
            var order = new List<Material>();
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var tangents = new List<Vector4>();
            var colors = new List<Color>();
            var uvs = new[] { new List<Vector4>(), new List<Vector4>(), new List<Vector4>(), new List<Vector4>() };
            var clip = new ClipVertex[4];
            int sources = 0, skippedShader = 0, skippedUnreadable = 0;

            var srcVerts = new List<Vector3>();
            var srcNormals = new List<Vector3>();
            var srcTangents = new List<Vector4>();
            var srcColors = new List<Color>();
            var srcUvs = new[] { new List<Vector4>(), new List<Vector4>(), new List<Vector4>(), new List<Vector4>() };
            var tris = new List<int>();
            var world = new Vector3[3];

            foreach (var renderer in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!renderer.enabled || renderer.transform.IsChildOf(root) || renderer.GetComponentInParent<Rigidbody>() != null) continue;
                if (!BoxTouches(renderer.bounds, Local, boxMin, boxMax)) continue;
                Material[] materials = renderer.sharedMaterials;
                bool allStylized = materials.Length > 0;
                // luz24: el vidrio de los faroles (submalla transparente) no se copia, pero no saca del reflejo al resto de la malla.
                foreach (Material m in materials) if (m == null || (m.shader != stylized && !LanternGlassSetup.IsGlass(m))) allStylized = false;
                if (!allStylized) { skippedShader++; continue; }
                var filter = renderer.GetComponent<MeshFilter>();
                Mesh mesh = filter != null ? filter.sharedMesh : null;
                if (mesh == null) continue;
                if (!mesh.isReadable) { skippedUnreadable++; continue; }

                mesh.GetVertices(srcVerts);
                mesh.GetNormals(srcNormals);
                mesh.GetTangents(srcTangents);
                mesh.GetColors(srcColors);
                for (int c = 0; c < 4; c++) mesh.GetUVs(c, srcUvs[c]);
                Matrix4x4 toWorld = renderer.localToWorldMatrix;
                Matrix4x4 normalToWorld = toWorld.inverse.transpose;
                int before = verts.Count;

                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    if (mesh.GetTopology(sub) != MeshTopology.Triangles) continue;
                    Material source = materials[Mathf.Min(sub, materials.Length - 1)];
                    if (LanternGlassSetup.IsGlass(source)) continue;
                    Material copy = RoomCopy(source, copies);
                    if (!buckets.TryGetValue(copy, out List<int> indices)) { indices = new List<int>(); buckets[copy] = indices; order.Add(copy); }
                    mesh.GetTriangles(tris, sub);
                    for (int t = 0; t + 2 < tris.Count; t += 3)
                    {
                        Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), max = -min;
                        for (int k = 0; k < 3; k++)
                        {
                            world[k] = toWorld.MultiplyPoint3x4(srcVerts[tris[t + k]]);
                            Vector3 l = Local(world[k]);
                            min = Vector3.Min(min, l);
                            max = Vector3.Max(max, l);
                        }
                        if (!FakeMirrorMath.Overlaps(min, max, boxMin, boxMax)) continue;
                        int count = FakeMirrorMath.ClipFront(FakeMirrorMath.SignedDistance(plane, world[0]),
                            FakeMirrorMath.SignedDistance(plane, world[1]), FakeMirrorMath.SignedDistance(plane, world[2]), clip);
                        if (count < 3) continue;
                        int first = verts.Count;
                        for (int k = 0; k < count; k++)
                        {
                            int a = tris[t + clip[k].A], b = tris[t + clip[k].B];
                            float f = clip[k].T;
                            Vector3 p = Vector3.Lerp(world[clip[k].A], world[clip[k].B], f);
                            verts.Add(FakeMirrorMath.Reflect(plane, p));
                            Vector3 n = srcNormals.Count > 0 ? Vector3.Lerp(srcNormals[a], srcNormals[b], f) : Vector3.up;
                            normals.Add(FakeMirrorMath.ReflectDirection(plane, normalToWorld.MultiplyVector(n).normalized));
                            if (srcTangents.Count > 0)
                            {
                                Vector4 tg = Vector4.Lerp(srcTangents[a], srcTangents[b], f);
                                Vector3 d = FakeMirrorMath.ReflectDirection(plane, normalToWorld.MultiplyVector(tg).normalized);
                                tangents.Add(new Vector4(d.x, d.y, d.z, srcTangents[a].w));   // w: marca de normal suavizada (±2)
                            }
                            else tangents.Add(Vector4.zero);
                            colors.Add(srcColors.Count > 0 ? Color.Lerp(srcColors[a], srcColors[b], f) : Color.white);
                            for (int c = 0; c < 4; c++)
                                uvs[c].Add(srcUvs[c].Count > 0 ? Vector4.Lerp(srcUvs[c][a], srcUvs[c][b], f) : Vector4.zero);
                        }
                        // Abanico con las vueltas invertidas: la reflexion da vuelta el orden de los vertices.
                        for (int k = 1; k + 1 < count; k++)
                        {
                            indices.Add(first);
                            indices.Add(first + k + 1);
                            indices.Add(first + k);
                        }
                    }
                }
                if (verts.Count > before) sources++;
            }

            string name = $"{root.name}: {sources} objetos, {verts.Count / 3} triangulos aprox.";
            if (skippedShader > 0) name += $", {skippedShader} sin StylizedLit";
            if (skippedUnreadable > 0) name += $", {skippedUnreadable} sin Read/Write";
            if (verts.Count == 0) return name + " (nada que reflejar)";

            var result = new Mesh { name = $"Wha_MirrorReflection_{root.name}" };
            result.indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            result.SetVertices(verts);
            result.SetNormals(normals);
            result.SetTangents(tangents);
            result.SetColors(colors);
            for (int c = 0; c < 4; c++) result.SetUVs(c, uvs[c]);
            result.subMeshCount = order.Count;
            for (int i = 0; i < order.Count; i++) result.SetTriangles(buckets[order[i]], i, false);
            result.RecalculateBounds();
            string path = $"{MapBuilder.GeneratedFolder}/{result.name}.asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(result, path);

            var go = new GameObject(PlanarMirror.RoomName) { layer = root.gameObject.layer };
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            GameObjectUtility.SetStaticEditorFlags(go, 0);   // no entra al static batching: el espejo lo prende y apaga
            go.AddComponent<MeshFilter>().sharedMesh = result;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = order.ToArray();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            mr.allowOcclusionWhenDynamic = false;   // bake25: el cuarto reflejado esta detras del muro; el occlusion culling lo borraria
            mr.enabled = false;
            return name + $", {order.Count} materiales";
        }

        /// <summary>¿La caja <paramref name="bounds"/> (mundo) toca la caja del reflejo (en el marco de la luna)?</summary>
        private static bool BoxTouches(Bounds bounds, Func<Vector3, Vector3> local, Vector3 boxMin, Vector3 boxMax)
        {
            Vector3 c = bounds.center, e = bounds.extents;
            Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), max = -min;
            for (int i = 0; i < 8; i++)
            {
                Vector3 l = local(new Vector3((i & 1) == 0 ? c.x - e.x : c.x + e.x, (i & 2) == 0 ? c.y - e.y : c.y + e.y, (i & 4) == 0 ? c.z - e.z : c.z + e.z));
                min = Vector3.Min(min, l);
                max = Vector3.Max(max, l);
            }
            return FakeMirrorMath.Overlaps(min, max, boxMin, boxMax);
        }

        /// <summary>Copia <c>*_Reflejo</c> (asset) de un material StylizedLit, al dia con el original.</summary>
        private static Material RoomCopy(Material source, Dictionary<Material, Material> cache)
        {
            if (cache.TryGetValue(source, out Material cached)) return cached;
            if (!AssetDatabase.IsValidFolder(ReflectionMaterialFolder)) AssetDatabase.CreateFolder("Assets/_Project/Materials", "Reflejo");
            string path = $"{ReflectionMaterialFolder}/{source.name}_Reflejo.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(source) { name = source.name + "_Reflejo" };
                AssetDatabase.CreateAsset(m, path);
            }
            else
            {
                m.shader = source.shader;
                m.CopyPropertiesFromMaterial(source);
            }
            MirrorMaterials.ConfigureRoomCopy(m);
            EditorUtility.SetDirty(m);
            cache[source] = m;
            return m;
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
