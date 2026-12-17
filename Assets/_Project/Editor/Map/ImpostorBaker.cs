using System.Collections.Generic;
using System.IO;
using System.Text;
using SpellSimulator.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// impostores (KI-253): hornea el atlas de impostores de la Pradera. <b>Trabajo de GPU: solo en la PC1.</b>
    /// <list type="number">
    /// <item>Releva las firmas en la escena ya generada (<see cref="ImpostorCatalog"/>) y anota la geometría de cada plantilla.</item>
    /// <item>Abre una escena vacía (sin APV ni niebla: la luz del lugar no se mete en la foto) con un sol blanco, ambiente blanco
    /// plano y el contorno de pantalla apagado. Con <c>_ShadowTint</c> blanco, saturación 1 y sin rim, StylizedLit / StylizedFoliage
    /// devuelven su color base: así la foto es el color «de pintura» y el impostor pone la luz del momento.</item>
    /// <item>Por cada vista del hemi-octaedro saca tres fotos ortográficas con el material real: con tinta (el pase InkOutline de
    /// verdad, con el ancho de <see cref="ImpostorMath.InkTexels"/>), sin tinta y de normales (<c>Hidden/SpellSimulator/ImpostorBakeNormals</c>).
    /// La diferencia entre la primera y la segunda es la máscara de tinta.</item>
    /// <item>Guarda <c>ImpostorAlbedo.png</c> (sRGB, alfa = cobertura) y <c>ImpostorNormals.png</c> (lineal, alfa = tinta) con ASTC en
    /// Android, el material y <c>ImpostorAtlas.json</c> (qué firma va en cada lugar), vuelve a la Pradera y arma <c>Map/Impostors</c>
    /// (<see cref="ImpostorSetup"/>).</item>
    /// </list>
    /// Después de un <c>MapBuilder.Build()</c> no hace falta volver a hornear: el Build arma los impostores con el atlas que haya. Hay que
    /// rehornear solo si cambian las mallas o los materiales de los árboles o las rocas.
    /// </summary>
    public static class ImpostorBaker
    {
        public const string Folder = MapBuilder.GeneratedFolder + "/Impostors";
        public const string AlbedoPath = Folder + "/ImpostorAlbedo.png";
        public const string NormalsPath = Folder + "/ImpostorNormals.png";
        public const string MaterialPath = Folder + "/Impostor.mat";
        public const string DataPath = Folder + "/ImpostorAtlas.json";
        public const string ShaderName = "SpellSimulator/Impostor";
        public const string BakeNormalsShader = "Hidden/SpellSimulator/ImpostorBakeNormals";
        public const string ReportPath = "Logs/impostores-relevamiento.txt";

        /// <summary>Lo que queda del horneado para que el Build (o Aplicar) arme los impostores sin GPU.</summary>
        [System.Serializable]
        public sealed class AtlasData
        {
            public int frames, cell, slotsPerRow, size;
            public bool structures;
            public Slot[] slots;
        }

        [System.Serializable]
        public sealed class Slot
        {
            public string key;
            /// <summary>Centro y radio de la plantilla en el espacio de su raíz (sin escala).</summary>
            public Vector3 center;
            public float radius;
            /// <summary>Tinte (_BaseColor del follaje) con el que se horneó.</summary>
            public Color tint;
            public float inkTexels;
        }

        // ---------------------------------------------------------------- menús

        [MenuItem("SpellSimulator/Map/Impostores/Hornear y aplicar (PC1, GPU)")]
        public static void BakeMenu() => Debug.Log("[Impostores] " + BakeAndApply(false, ImpostorMath.MaxSlots));

        [MenuItem("SpellSimulator/Map/Impostores/Hornear y aplicar con estructuras (experimental, PC1)")]
        public static void BakeStructuresMenu() => Debug.Log("[Impostores] " + BakeAndApply(true, ImpostorMath.MaxSlots));

        [MenuItem("SpellSimulator/Map/Impostores/Probar con 1 malla (PC1, no toca la escena)")]
        public static void BakeOneMenu() => Debug.Log("[Impostores] " + BakeTest());

        [MenuItem("SpellSimulator/Map/Impostores/Aplicar sin hornear")]
        public static void ApplyMenu()
        {
            var map = GameObject.Find("Map");
            Debug.Log("[Impostores] " + ImpostorSetup.Apply(map != null ? map.transform : null));
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        [MenuItem("SpellSimulator/Map/Impostores/Relevar (sin GPU)")]
        public static void ReportMenu() => Debug.Log("[Impostores] " + Report(false));

        /// <summary>Para <c>-batchmode -nographics -executeMethod</c>: abre la Pradera y escribe el relevamiento (no renderiza nada).</summary>
        public static void ReportBatch()
        {
            EditorSceneManager.OpenScene(MapBuilder.ScenePath, OpenSceneMode.Single);
            Debug.Log("[Impostores] " + Report(false));
            Debug.Log("[Impostores] " + Report(true));
        }

        /// <summary>Firmas, objetos, radios, distancias de cambio, tinta y memoria del atlas, sin renderizar. Escribe <see cref="ReportPath"/>.</summary>
        public static string Report(bool structures)
        {
            var map = GameObject.Find("Map");
            if (map == null) return "sin Map en la escena";
            var all = ImpostorCatalog.Collect(map.transform, structures);
            var chosen = ImpostorCatalog.Select(all, ImpostorMath.MaxSlots);
            var sb = new StringBuilder();
            int total = 0, covered = 0;
            foreach (var g in all) total += g.Instances.Count;
            foreach (var g in chosen) covered += g.Instances.Count;
            int size = ImpostorMath.AtlasSize(chosen.Count, ImpostorMath.DefaultFrames, ImpostorMath.DefaultCell);
            sb.AppendLine($"Impostores ({(structures ? "con estructuras" : "árboles y rocas")}): {all.Count} firmas, {total} objetos; al atlas {chosen.Count} firmas, {covered} objetos.");
            sb.AppendLine($"Atlas {size}×{size}: color ASTC 6x6 {ImpostorMath.AstcBytes(size, 6, true) / 1048576f:F1} MB, normales ASTC 8x8 {ImpostorMath.AstcBytes(size, 8, true) / 1048576f:F1} MB (con mipmaps).");
            float vrMedium = ImpostorMath.StartDistance(GraphicsPlatform.Vr, 1), factor = ImpostorMath.RadiusFactor(GraphicsPlatform.Vr);
            foreach (var g in all)
            {
                float r = g.LocalRadius;
                float start = ImpostorMath.SlotStart(vrMedium, r, factor);
                sb.AppendLine($"{(chosen.Contains(g) ? "SÍ" : "no")} | {g.Instances.Count} | radio {r:F1} m | cambio Quest Medio {start:F0} m | tinta {ImpostorMath.InkTexels(r, start, ImpostorMath.DefaultCell):F1} tx | {g.Key}");
            }
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            File.WriteAllText(ReportPath, sb.ToString());
            return sb.ToString().Split('\n')[0] + " (detalle en " + ReportPath + ")";
        }

        // ---------------------------------------------------------------- horneado

        private sealed class Plan
        {
            public string Key;
            public List<(Mesh mesh, Material[] mats, Matrix4x4 local)> Parts = new List<(Mesh, Material[], Matrix4x4)>();
            public Bounds Bounds;
            public Color Tint;
            public float InkTexels;
        }

        /// <summary>Hornea el atlas desde la Pradera ya generada y arma los impostores. Devuelve el resumen.</summary>
        public static string BakeAndApply(bool structures, int maxSlots)
        {
            if (Application.isBatchMode && SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                return "sin GPU (-nographics): no se puede hornear; usar «Relevar».";
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return "cancelado";
            EditorSceneManager.OpenScene(MapBuilder.ScenePath, OpenSceneMode.Single);
            var map = GameObject.Find("Map");
            if (map == null) return "la Pradera no tiene Map: correr MapBuilder.Build() primero";
            var plans = MakePlans(ImpostorCatalog.Select(ImpostorCatalog.Collect(map.transform, structures), maxSlots));
            if (plans.Count == 0) return "no hay nada para hornear";

            var data = Render(plans, structures, AlbedoPath, NormalsPath);
            File.WriteAllText(DataPath, JsonUtility.ToJson(data, true));
            AssetDatabase.ImportAsset(DataPath);
            ConfigureTexture(AlbedoPath, true, data.size, TextureImporterFormat.ASTC_6x6);
            ConfigureTexture(NormalsPath, false, data.size, TextureImporterFormat.ASTC_8x8);
            EnsureMaterial(data);

            var scene = EditorSceneManager.OpenScene(MapBuilder.ScenePath, OpenSceneMode.Single);
            map = GameObject.Find("Map");
            string applied = ImpostorSetup.Apply(map != null ? map.transform : null);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"atlas {data.size}×{data.size} con {plans.Count} lugares. {applied}";
        }

        /// <summary>Hornea solo la firma más usada a <c>Logs/impostor_prueba_*.png</c> (para ver la foto y la tinta); no toca la escena ni el atlas.</summary>
        public static string BakeTest()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return "cancelado";
            EditorSceneManager.OpenScene(MapBuilder.ScenePath, OpenSceneMode.Single);
            var map = GameObject.Find("Map");
            if (map == null) return "la Pradera no tiene Map";
            var plans = MakePlans(ImpostorCatalog.Select(ImpostorCatalog.Collect(map.transform, false), 1));
            if (plans.Count == 0) return "no hay nada para hornear";
            var data = Render(plans, false, "Logs/impostor_prueba_color.png", "Logs/impostor_prueba_normales.png");
            EditorSceneManager.OpenScene(MapBuilder.ScenePath, OpenSceneMode.Single);
            return $"prueba: {plans[0].Key} → Logs/impostor_prueba_color.png y _normales.png ({data.size} px, tinta {plans[0].InkTexels:F1} tx)";
        }

        private static List<Plan> MakePlans(List<ImpostorCatalog.Group> groups)
        {
            var plans = new List<Plan>();
            float start = ImpostorMath.StartDistance(GraphicsPlatform.Vr, 1), factor = ImpostorMath.RadiusFactor(GraphicsPlatform.Vr);
            foreach (var g in groups)
            {
                var p = new Plan { Key = g.Key, Bounds = g.LocalBounds, Tint = g.Template.Tint };
                foreach (var part in g.Template.Parts) p.Parts.Add((part.Mesh, part.Materials, part.Local));
                float r = g.LocalRadius;
                p.InkTexels = ImpostorMath.InkTexels(r, ImpostorMath.SlotStart(start, r, factor), ImpostorMath.DefaultCell);
                plans.Add(p);
            }
            return plans;
        }

        private static readonly int ShadowTintId = Shader.PropertyToID("_ShadowTint");
        private static readonly int ShadowSaturationId = Shader.PropertyToID("_ShadowSaturation");
        private static readonly int RimId = Shader.PropertyToID("_RimStrength");
        private static readonly int TranslucencyId = Shader.PropertyToID("_Translucency");
        private static readonly int OutlineFadeId = Shader.PropertyToID("_OutlineFadeDist");
        private static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");

        /// <summary>Renderiza todas las vistas de cada plan en una escena vacía y escribe los dos PNG. Deja abierta la escena vacía.</summary>
        private static AtlasData Render(List<Plan> plans, bool structures, string albedoPath, string normalsPath)
        {
            int frames = ImpostorMath.DefaultFrames, cell = ImpostorMath.DefaultCell, ss = ImpostorMath.Supersample;
            int perRow = ImpostorMath.SlotsPerRow(plans.Count);
            int size = ImpostorMath.AtlasSize(plans.Count, frames, cell);
            int hi = cell * ss;
            var albedo = new Color32[size * size];
            var normals = new Color32[size * size];

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var savedProbe = RenderSettings.ambientProbe;
            var probe = new SphericalHarmonicsL2();
            probe.AddAmbientLight(Color.white);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.white;
            RenderSettings.ambientProbe = probe;
            RenderSettings.fog = false;
            var sun = new GameObject("BakeSun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Color.white;
            sun.intensity = 1f;
            sun.shadows = LightShadows.None;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Globales que cambian la foto: contorno de pantalla, tinta apagada por calidad, viento, fin de la tinta.
            float screenOutline = Shader.GetGlobalFloat("_OutlineStrength"), inkOff = Shader.GetGlobalFloat("_InkOutlineOff");
            Vector4 wind = Shader.GetGlobalVector("_AmbientWind"), inkFade = Shader.GetGlobalVector("_InkFadeOverride");
            Shader.SetGlobalFloat("_OutlineStrength", 0f);
            Shader.SetGlobalFloat("_InkOutlineOff", 0f);
            Shader.SetGlobalVector("_AmbientWind", Vector4.zero);
            Shader.SetGlobalVector("_InkFadeOverride", Vector4.zero);

            var camGo = new GameObject("BakeCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.aspect = 1f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.allowMSAA = false;
            cam.allowHDR = true;
            cam.enabled = false;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = false;
            camData.antialiasing = AntialiasingMode.None;
            camData.renderShadows = false;
            var rt = new RenderTexture(hi, hi, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { antiAliasing = 1 };
            rt.Create();
            cam.targetTexture = rt;
            var read = new Texture2D(hi, hi, TextureFormat.RGBAHalf, false, true);
            var normalShader = Shader.Find(BakeNormalsShader);
            var normalMats = new Dictionary<Material, Material>();

            var data = new AtlasData { frames = frames, cell = cell, slotsPerRow = perRow, size = size, structures = structures, slots = new Slot[plans.Count] };
            try
            {
                for (int s = 0; s < plans.Count; s++)
                {
                    var plan = plans[s];
                    EditorUtility.DisplayProgressBar("Impostores", plan.Key, (float)s / plans.Count);
                    var model = new GameObject("BakeModel");
                    var rends = new List<(MeshRenderer r, Material[] mats)>();
                    foreach (var (mesh, mats, local) in plan.Parts)
                    {
                        var go = new GameObject(mesh.name);
                        go.transform.SetParent(model.transform, false);
                        go.transform.SetPositionAndRotation(local.GetColumn(3), local.rotation);
                        go.transform.localScale = local.lossyScale;
                        go.AddComponent<MeshFilter>().sharedMesh = mesh;
                        var r = go.AddComponent<MeshRenderer>();
                        r.sharedMaterials = mats;
                        r.shadowCastingMode = ShadowCastingMode.Off;
                        r.receiveShadows = false;
                        r.lightProbeUsage = LightProbeUsage.Off;
                        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                        rends.Add((r, mats));
                    }
                    float radius = plan.Bounds.extents.magnitude;
                    Vector3 center = plan.Bounds.center;
                    float distance = Mathf.Max(ImpostorMath.SlotStart(ImpostorMath.StartDistance(GraphicsPlatform.Vr, 1), radius, ImpostorMath.RadiusFactor(GraphicsPlatform.Vr)), radius * 3f);
                    cam.orthographicSize = radius * ImpostorMath.Margin;
                    cam.nearClipPlane = Mathf.Max(0.05f, distance - radius * 2f);
                    cam.farClipPlane = distance + radius * 2f;
                    float inkParam = ImpostorMath.OutlineWidthParam(plan.InkTexels, hi, ss);

                    for (int row = 0; row < frames; row++)
                    for (int col = 0; col < frames; col++)
                    {
                        Vector3 d = ImpostorMath.FrameDirection(col, row, frames);
                        Vector3 hint = Mathf.Abs(d.y) > 0.999f ? Vector3.forward : Vector3.up;
                        cam.transform.SetPositionAndRotation(center + d * distance, Quaternion.LookRotation(-d, hint));

                        SetLook(rends, inkParam, null, normalShader, normalMats);
                        var withInk = Shoot(cam, rt, read);
                        SetLook(rends, 0f, null, normalShader, normalMats);
                        var plain = Shoot(cam, rt, read);
                        SetLook(rends, 0f, true, normalShader, normalMats);
                        var normal = Shoot(cam, rt, read);
                        Compose(withInk, plain, normal, hi, ss, ImpostorMath.FrameOrigin(s, col, row, perRow, frames, cell), cell, size, albedo, normals);
                    }
                    Object.DestroyImmediate(model);
                    data.slots[s] = new Slot { key = plan.Key, center = center, radius = radius, tint = plan.Tint, inkTexels = plan.InkTexels };
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                Shader.SetGlobalFloat("_OutlineStrength", screenOutline);
                Shader.SetGlobalFloat("_InkOutlineOff", inkOff);
                Shader.SetGlobalVector("_AmbientWind", wind);
                Shader.SetGlobalVector("_InkFadeOverride", inkFade);
                RenderSettings.ambientProbe = savedProbe;
                cam.targetTexture = null;
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(read);
                foreach (var m in normalMats.Values) Object.DestroyImmediate(m);
            }

            Dilate(albedo, normals, size, cell);
            Directory.CreateDirectory(Path.GetDirectoryName(albedoPath));
            WritePng(albedoPath, albedo, size);
            WritePng(normalsPath, normals, size);
            return data;
        }

        /// <summary>Pone el aspecto de una foto: con tinta (ancho &gt; 0), sin tinta (0) o normales (<paramref name="normalsPass"/>).</summary>
        private static void SetLook(List<(MeshRenderer r, Material[] mats)> rends, float inkWidth, bool? normalsPass, Shader normalShader,
            Dictionary<Material, Material> normalMats)
        {
            foreach (var (r, mats) in rends)
            {
                if (normalsPass == true)
                {
                    var swapped = new Material[mats.Length];
                    for (int i = 0; i < mats.Length; i++) swapped[i] = NormalMaterial(mats[i], normalShader, normalMats);
                    r.sharedMaterials = swapped;
                    r.SetPropertyBlock(null);
                    continue;
                }
                r.sharedMaterials = mats;
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor(ShadowTintId, Color.white);
                mpb.SetFloat(ShadowSaturationId, 1f);
                mpb.SetFloat(RimId, 0f);
                mpb.SetFloat(TranslucencyId, 0f);
                mpb.SetVector(OutlineFadeId, new Vector4(1e5f, 2e5f, 0f, 0f));
                mpb.SetFloat(OutlineWidthId, inkWidth);
                r.SetPropertyBlock(mpb);
            }
        }

        private static Material NormalMaterial(Material src, Shader shader, Dictionary<Material, Material> cache)
        {
            if (cache.TryGetValue(src, out var m)) return m;
            m = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            bool foliage = src.shader.name.Contains("Foliage");
            if (foliage && src.HasProperty("_BaseMap"))
            {
                m.SetTexture("_BaseMap", src.GetTexture("_BaseMap"));
                m.SetTextureScale("_BaseMap", src.GetTextureScale("_BaseMap"));
                m.SetTextureOffset("_BaseMap", src.GetTextureOffset("_BaseMap"));
                m.SetFloat("_Cutoff", src.HasProperty("_Cutoff") ? src.GetFloat("_Cutoff") : 0.5f);
            }
            else m.SetFloat("_Cutoff", 0f);
            m.SetFloat("_Cull", foliage ? (float)CullMode.Off : (float)CullMode.Back);
            cache[src] = m;
            return m;
        }

        private static Color[] Shoot(Camera cam, RenderTexture rt, Texture2D read)
        {
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            read.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false);
            read.Apply(false);
            RenderTexture.active = prev;
            return read.GetPixels();
        }

        /// <summary>
        /// Baja las tres fotos (lado <paramref name="hi"/>) a un cuadro de <paramref name="cell"/> y lo escribe en los atlas:
        /// color sin tinta (sin premultiplicar, sRGB) con la cobertura en alfa; normales con la tinta en alfa. Tinta = píxeles cubiertos
        /// con tinta que sin tinta están vacíos o cambian de color (casco que asoma por dentro de la silueta).
        /// </summary>
        private static void Compose(Color[] withInk, Color[] plain, Color[] normal, int hi, int ss, Vector2Int origin, int cell, int size,
            Color32[] albedo, Color32[] normals)
        {
            float inv = 1f / (ss * ss);
            for (int y = 0; y < cell; y++)
            for (int x = 0; x < cell; x++)
            {
                float cr = 0, cg = 0, cb = 0, ca = 0, nr = 0, ng = 0, nb = 0, na = 0, ink = 0;
                for (int j = 0; j < ss; j++)
                for (int i = 0; i < ss; i++)
                {
                    int k = (y * ss + j) * hi + x * ss + i;
                    Color p = plain[k], w = withInk[k], n = normal[k];
                    float a = Mathf.Clamp01(p.a);
                    cr += Mathf.Clamp01(p.r) * a; cg += Mathf.Clamp01(p.g) * a; cb += Mathf.Clamp01(p.b) * a; ca += a;
                    float an = Mathf.Clamp01(n.a);
                    nr += n.r * an; ng += n.g * an; nb += n.b * an; na += an;
                    bool covered = w.a > 0.5f;
                    bool differs = Mathf.Max(Mathf.Abs(w.r - p.r), Mathf.Max(Mathf.Abs(w.g - p.g), Mathf.Abs(w.b - p.b))) > 0.08f;
                    if (covered && (a < 0.5f || differs)) ink += 1f;
                }
                int o = (origin.y + y) * size + origin.x + x;
                if (ca > 1e-4f)
                    albedo[o] = new Color32(Gamma(cr / ca), Gamma(cg / ca), Gamma(cb / ca), Byte(ca * inv));
                else albedo[o] = new Color32(0, 0, 0, 0);
                Vector3 nn = na > 1e-4f ? new Vector3(nr / na, ng / na, nb / na) : new Vector3(0.5f, 1f, 0.5f);
                normals[o] = new Color32(Byte(nn.x), Byte(nn.y), Byte(nn.z), Byte(ink * inv));
            }
        }

        private static byte Byte(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);
        private static byte Gamma(float linear) => Byte(Mathf.LinearToGammaSpace(Mathf.Clamp01(linear)));

        /// <summary>
        /// Rellena los texeles vacíos de cada cuadro con el color de sus vecinos (4 pasadas, sin salirse del cuadro): sin esto los
        /// mipmaps mezclan el negro del fondo y la silueta se oscurece de lejos. La cobertura y la tinta no cambian.
        /// </summary>
        private static void Dilate(Color32[] albedo, Color32[] normals, int size, int cell)
        {
            var filled = new bool[size * size];
            for (int i = 0; i < filled.Length; i++) filled[i] = albedo[i].a > 0 || normals[i].a > 0;
            var next = new List<int>();
            for (int pass = 0; pass < 4; pass++)
            {
                next.Clear();
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int o = y * size + x;
                    if (filled[o]) continue;
                    int cx0 = x / cell * cell, cy0 = y / cell * cell;
                    int r = 0, g = 0, b = 0, nr = 0, ng = 0, nb = 0, n = 0;
                    for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int xx = x + dx, yy = y + dy;
                        if (xx < cx0 || yy < cy0 || xx >= cx0 + cell || yy >= cy0 + cell) continue;
                        int q = yy * size + xx;
                        if (!filled[q]) continue;
                        r += albedo[q].r; g += albedo[q].g; b += albedo[q].b;
                        nr += normals[q].r; ng += normals[q].g; nb += normals[q].b;
                        n++;
                    }
                    if (n == 0) continue;
                    albedo[o] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 0);
                    normals[o] = new Color32((byte)(nr / n), (byte)(ng / n), (byte)(nb / n), 0);
                    next.Add(o);
                }
                foreach (int o in next) filled[o] = true;
                if (next.Count == 0) break;
            }
        }

        private static void WritePng(string path, Color32[] pixels, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            tex.SetPixels32(pixels);
            tex.Apply(false);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            if (path.StartsWith("Assets/")) AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        /// <summary>Importación: sin mezclar cuadros (clamp), mipmaps que conservan la cobertura del recorte, ASTC en el visor.</summary>
        private static void ConfigureTexture(string path, bool srgb, int size, TextureImporterFormat androidFormat)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter imp)) return;
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = srgb;
            imp.alphaSource = TextureImporterAlphaSource.FromInput;
            imp.alphaIsTransparency = false;
            imp.mipmapEnabled = true;
            imp.mipMapsPreserveCoverage = srgb;
            imp.alphaTestReferenceValue = 0.5f;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.anisoLevel = 1;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.maxTextureSize = Mathf.NextPowerOfTwo(size);
            var android = imp.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = imp.maxTextureSize;
            android.format = androidFormat;
            imp.SetPlatformTextureSettings(android);
            imp.SaveAndReimport();
        }

        /// <summary>El material de los impostores, con la luz de Stylized.mat (tinte de sombra, curva) y el color de su tinta.</summary>
        public static Material EnsureMaterial(AtlasData data)
        {
            var shader = Shader.Find(ShaderName);
            if (shader == null) { Debug.LogError("[Impostores] falta el shader " + ShaderName); return null; }
            var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (m == null)
            {
                m = new Material(shader) { name = "Impostor" };
                AssetDatabase.CreateAsset(m, MaterialPath);
            }
            m.shader = shader;
            m.enableInstancing = true;
            m.SetTexture("_Albedo", AssetDatabase.LoadAssetAtPath<Texture2D>(AlbedoPath));
            m.SetTexture("_Normals", AssetDatabase.LoadAssetAtPath<Texture2D>(NormalsPath));
            m.SetFloat("_Frames", data.frames);
            m.SetFloat("_SlotsPerRow", data.slotsPerRow);
            var lit = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Stylized.mat");
            if (lit != null)
            {
                if (lit.HasProperty("_ShadowTint")) m.SetColor("_ShadowTint", lit.GetColor("_ShadowTint"));
                if (lit.HasProperty("_ShadowSaturation")) m.SetFloat("_ShadowSaturation", lit.GetFloat("_ShadowSaturation"));
                if (lit.HasProperty("_LightCurve")) m.SetFloat("_LightCurve", lit.GetFloat("_LightCurve"));
                if (lit.HasProperty("_OutlineColor")) m.SetColor("_InkColor", lit.GetColor("_OutlineColor"));
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Lee <see cref="DataPath"/>; null si no se horneó todavía.</summary>
        public static AtlasData LoadData()
        {
            if (!File.Exists(DataPath)) return null;
            var data = JsonUtility.FromJson<AtlasData>(File.ReadAllText(DataPath));
            return data != null && data.slots != null && data.slots.Length > 0 ? data : null;
        }
    }
}
