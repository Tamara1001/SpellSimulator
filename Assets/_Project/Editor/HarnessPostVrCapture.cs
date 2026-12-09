using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.Rendering;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// [Harness] post-vr19: capturas «antes» y «después» del post-proceso y de las sombras, y una medida de cuánta sombra se ve según
    /// hacia dónde se mira. Por cada plataforma (PC, visor y WebGL emulados con GraphicsQuality.PlatformOverride y el nivel de calidad de
    /// URP), cada calidad y cada punto, mira hacia el sol, de espaldas y a los dos costados; guarda el PNG y compara la imagen con y sin
    /// sombras del sol: «sombra» = cuánto oscurece la sombra en promedio. Si en un punto la sombra de una dirección es mucho menor que la
    /// de otra, eso es lo que se ve en el juego. Variantes de diagnóstico (en PC Alta, visor Media y WebGL Media): sin bloom adaptativo,
    /// distancia de sombras ×2, bias de PC y mapa de 2048.
    /// <para>Solo usa APIs que ya estaban antes del patch: se puede aplicar solo este archivo para la tanda «antes».</para>
    /// <para>Uso: en Play, <c>HarnessPostVrCapture.Begin("antes")</c> (MCP o menú). Sin Editor abierto: Logs/tanda/capturas_post-vr19.ps1
    /// (corre <see cref="Batch"/>). Salida: Logs/tanda/capturas_post-vr19/&lt;etiqueta&gt;/ (PNG, capturas.csv, resumen.csv).</para>
    /// <para>Deja la calidad del Editor en la que estaba, pero borra los ajustes sueltos de Ajustes → Video guardados en el Editor.</para>
    /// </summary>
    [InitializeOnLoad]
    public static class HarnessPostVrCapture
    {
        private const string ScenePath = "Assets/_Project/Scenes/Pradera.unity";
        private const string PendingKey = "HarnessPostVrCapture.Pending";
        private const string BatchKey = "HarnessPostVrCapture.Batch";
        private const int Width = 1280, Height = 720;
        private const float Fov = 80f, Pitch = 12f, EyeHeight = 1.7f;
        private const float SettleSeconds = 2.2f;   // la adaptación del bloom tarda de 0,5 a 5 s; 2,2 s alcanza para el nivel medido
        private const float ShadowDelta = 0.03f;

        private static readonly string[] Directions = { "hacia_sol", "costado_der", "de_espaldas", "costado_izq" };

        private struct Config
        {
            public GraphicsPlatform Platform;
            public GraphicsQualityLevel Level;
            public string Variant;
        }

        private struct View
        {
            public string Name;
            public Vector3 Position;
        }

        private static readonly List<Config> Configs = new List<Config>();
        private static readonly List<View> Views = new List<View>();
        private static readonly StringBuilder Csv = new StringBuilder();
        private static readonly Dictionary<string, float[]> ShadowByView = new Dictionary<string, float[]>();

        private static string tag, dir;
        private static int configIndex, viewIndex, directionIndex, step;
        private static float waitUntil;
        private static int waitFrames;
        private static Camera captureCamera;
        private static RenderTexture target;
        private static Texture2D readback;
        private static float[] litLuminance;
        private static readonly List<Camera> DisabledCameras = new List<Camera>();
        private static Light sun;
        private static LightShadows sunShadows;
        private static int savedQuality;
        private static GraphicsQualityLevel savedLevel;
        private static UniversalRenderPipelineAsset variantAsset;
        private static float vDistance, vDepthBias, vNormalBias;
        private static int vResolution;
        private static bool running;

        static HarnessPostVrCapture()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode) return;
                string pending = SessionState.GetString(PendingKey, "");
                if (pending.Length == 0) return;
                SessionState.EraseString(PendingKey);
                Begin(pending);
            };
        }

        [MenuItem("SpellSimulator/Harness/Capturas post-vr19 (antes)")]
        private static void MenuBefore() => Launch("antes");

        [MenuItem("SpellSimulator/Harness/Capturas post-vr19 (despues)")]
        private static void MenuAfter() => Launch("despues");

        /// <summary>Desde fuera de Play: abre Pradera, entra en Play y corre las capturas.</summary>
        public static void Launch(string label)
        {
            if (EditorApplication.isPlaying) { Begin(label); return; }
            EditorSceneManager.OpenScene(ScenePath);
            SessionState.SetString(PendingKey, label);
            EditorApplication.isPlaying = true;
        }

        /// <summary>Para <c>-executeMethod</c>: etiqueta en <c>-captureTag</c>; al terminar cierra el Editor.</summary>
        public static void Batch()
        {
            string label = "despues";
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-captureTag") label = args[i + 1];
            SessionState.SetBool(BatchKey, true);
            Launch(label);
        }

        public static string Begin(string label)
        {
            if (running) return "Ya hay capturas en curso.";
            if (!EditorApplication.isPlaying) return "Entrá en Play (o usá Launch).";
            tag = label;
            dir = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "tanda", "capturas_post-vr19", tag);
            Directory.CreateDirectory(dir);
            BuildConfigs();
            BuildViews();
            Csv.Clear();
            Csv.AppendLine("etiqueta,plataforma,calidad,variante,punto,direccion,umbral_bloom,luz_medida,luminancia,sombra,fraccion_sombra,distancia_sombras,cascadas,bias_prof,bias_normal,mapa,hdr,post");
            ShadowByView.Clear();

            savedQuality = QualitySettings.GetQualityLevel();
            savedLevel = GraphicsQuality.Current;
            sun = FindSun();
            sunShadows = sun != null ? sun.shadows : LightShadows.None;
            CreateCamera();
            configIndex = 0;
            ApplyConfig(Configs[0]);
            viewIndex = 0;
            directionIndex = 0;
            step = 0;
            running = true;
            EditorApplication.update += Tick;
            return $"{Configs.Count} configuraciones × {Views.Count} puntos × {Directions.Length} direcciones → {dir}";
        }

        private static void BuildConfigs()
        {
            Configs.Clear();
            var platforms = new[] { GraphicsPlatform.Pc, GraphicsPlatform.Vr, GraphicsPlatform.WebGL };
            foreach (var platform in platforms)
                for (int l = 0; l <= 2; l++)
                    Configs.Add(new Config { Platform = platform, Level = (GraphicsQualityLevel)l, Variant = "base" });
            string[] variants = { "sin_adapt", "sombra_x2", "bias_pc", "mapa_2048" };
            foreach (var platform in platforms)
            {
                var level = platform == GraphicsPlatform.Pc ? GraphicsQualityLevel.High : GraphicsQualityLevel.Medium;
                foreach (string v in variants)
                {
                    if (v == "sin_adapt" && platform == GraphicsPlatform.WebGL) continue;   // WebGL no tiene adaptación
                    Configs.Add(new Config { Platform = platform, Level = level, Variant = v });
                }
            }
        }

        private static void BuildViews()
        {
            Views.Clear();
            Vector3 t = MapBuilder.TowerOrigin();
            Vector3 lake = new Vector3(ValleyShape.LakeCenter.x, t.y, ValleyShape.LakeCenter.y);
            AddOutdoor("plaza", t + new Vector3(14f, 0f, -14f), t.y);
            AddOutdoor("pradera", t + new Vector3(40f, 0f, -40f), t.y);
            AddOutdoor("lago", lake + new Vector3(0f, 0f, -ValleyShape.LakeRadii.y * 1.4f), t.y);
            Views.Add(new View { Name = "torre_pb", Position = t + new Vector3(TowerBuilder.InnerRadius * 0.4f, EyeHeight, 0f) });
        }

        private static void AddOutdoor(string name, Vector3 at, float fallbackY)
        {
            float y = fallbackY;
            if (Physics.Raycast(new Vector3(at.x, 300f, at.z), Vector3.down, out RaycastHit hit, 600f, ~0, QueryTriggerInteraction.Ignore))
                y = Mathf.Max(hit.point.y, ValleyShape.WaterLevel);
            Views.Add(new View { Name = name, Position = new Vector3(at.x, y + EyeHeight, at.z) });
        }

        private static Light FindSun()
        {
            if (RenderSettings.sun != null) return RenderSettings.sun;
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.type == LightType.Directional) return light;
            return null;
        }

        private static void CreateCamera()
        {
            DisabledCameras.Clear();
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (cam.enabled && cam.CompareTag("MainCamera")) { cam.enabled = false; DisabledCameras.Add(cam); }

            var go = new GameObject("CapturaPostVr") { tag = "MainCamera" };
            captureCamera = go.AddComponent<Camera>();
            captureCamera.fieldOfView = Fov;
            captureCamera.nearClipPlane = 0.05f;
            captureCamera.farClipPlane = 1000f;
            captureCamera.allowHDR = true;
            captureCamera.allowMSAA = true;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            target = new RenderTexture(Width, Height, 24);
            captureCamera.targetTexture = target;
            readback = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        }

        private static void ApplyConfig(Config c)
        {
            RestoreVariant();
            int quality = System.Array.IndexOf(QualitySettings.names, c.Platform == GraphicsPlatform.Pc ? "PC" : "Mobile");
            if (quality >= 0 && quality != QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(quality, true);
            GraphicsQuality.PlatformOverride = c.Platform;
            GraphicsQuality.Current = c.Level;

            var adaptive = captureCamera.GetComponent<AdaptiveBloom>();
            if (adaptive != null) adaptive.enabled = c.Variant != "sin_adapt";

            if (c.Variant == "base" || c.Variant == "sin_adapt") return;
            variantAsset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (variantAsset == null) return;
            vDistance = variantAsset.shadowDistance; vDepthBias = variantAsset.shadowDepthBias;
            vNormalBias = variantAsset.shadowNormalBias; vResolution = variantAsset.mainLightShadowmapResolution;
            if (c.Variant == "sombra_x2") variantAsset.shadowDistance = vDistance * 2f;
            if (c.Variant == "bias_pc") { variantAsset.shadowDepthBias = 0.1f; variantAsset.shadowNormalBias = 0.5f; }
            if (c.Variant == "mapa_2048") variantAsset.mainLightShadowmapResolution = 2048;
        }

        private static void RestoreVariant()
        {
            if (variantAsset == null) return;
            variantAsset.shadowDistance = vDistance; variantAsset.shadowDepthBias = vDepthBias;
            variantAsset.shadowNormalBias = vNormalBias; variantAsset.mainLightShadowmapResolution = vResolution;
            variantAsset = null;
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying || captureCamera == null) { Finish("se salió de Play"); return; }
            if (Time.realtimeSinceStartup < waitUntil) return;
            if (waitFrames > 0) { waitFrames--; return; }

            switch (step)
            {
                case 0:   // ubicar la cámara y esperar la adaptación
                    PlaceCamera();
                    var adaptive = captureCamera.GetComponent<AdaptiveBloom>();
                    if (adaptive != null) adaptive.enabled = Configs[configIndex].Variant != "sin_adapt";
                    waitUntil = Time.realtimeSinceStartup + SettleSeconds;
                    step = 1;
                    break;
                case 1:   // captura con sombras
                    litLuminance = ReadLuminance(out float mean, true);
                    lastMean = mean;
                    if (sun != null && sunShadows != LightShadows.None) sun.shadows = LightShadows.None;
                    waitFrames = 3;
                    step = 2;
                    break;
                case 2:   // misma vista sin sombras: lo que cambia es la sombra visible
                    float[] unlit = ReadLuminance(out _, false);
                    if (sun != null) sun.shadows = sunShadows;
                    WriteRow(litLuminance, unlit);
                    step = 0;
                    Advance();
                    break;
            }
        }

        private static float lastMean;

        private static void PlaceCamera()
        {
            View v = Views[viewIndex];
            Vector3 toSun = sun != null ? -sun.transform.forward : Vector3.forward;
            toSun.y = 0f;
            if (toSun.sqrMagnitude < 1e-4f) toSun = Vector3.forward;
            float yaw = Quaternion.LookRotation(toSun.normalized).eulerAngles.y + 90f * directionIndex;
            captureCamera.transform.SetPositionAndRotation(v.Position, Quaternion.Euler(Pitch, yaw, 0f));
        }

        private static float[] ReadLuminance(out float mean, bool savePng)
        {
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            readback.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            readback.Apply();
            RenderTexture.active = previous;
            Color32[] pixels = readback.GetPixels32();
            var lum = new float[pixels.Length];
            double sum = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                lum[i] = (0.2126f * pixels[i].r + 0.7152f * pixels[i].g + 0.0722f * pixels[i].b) / 255f;
                sum += lum[i];
            }
            mean = (float)(sum / pixels.Length);
            if (savePng) File.WriteAllBytes(Path.Combine(dir, FileName() + ".png"), readback.EncodeToPNG());
            return lum;
        }

        private static string FileName()
        {
            Config c = Configs[configIndex];
            return $"{Name(c.Platform)}_{c.Level}_{c.Variant}_{Views[viewIndex].Name}_{Directions[directionIndex]}";
        }

        private static string Name(GraphicsPlatform p) => p == GraphicsPlatform.Vr ? "visor" : p == GraphicsPlatform.WebGL ? "webgl" : "pc";

        private static void WriteRow(float[] lit, float[] unlit)
        {
            double dark = 0;
            int shaded = 0;
            for (int i = 0; i < lit.Length; i++)
            {
                float d = unlit[i] - lit[i];
                if (d <= 0f) continue;
                dark += d;
                if (d > ShadowDelta) shaded++;
            }
            float shadow = (float)(dark / lit.Length);
            float fraction = (float)shaded / lit.Length;

            Config c = Configs[configIndex];
            string key = $"{Name(c.Platform)},{c.Level},{c.Variant},{Views[viewIndex].Name}";
            if (!ShadowByView.TryGetValue(key, out float[] byDir)) ShadowByView[key] = byDir = new float[Directions.Length];
            byDir[directionIndex] = shadow;

            var adaptive = captureCamera.GetComponent<AdaptiveBloom>();
            bool adapting = adaptive != null && adaptive.isActiveAndEnabled && adaptive.IsApplying;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            var data = captureCamera.GetComponent<UniversalAdditionalCameraData>();
            var inv = CultureInfo.InvariantCulture;
            Csv.AppendLine(string.Join(",", tag, Name(c.Platform), c.Level, c.Variant, Views[viewIndex].Name, Directions[directionIndex],
                adapting ? adaptive.AppliedThreshold.ToString("0.###", inv) : "-",
                adapting ? adaptive.Luminance.ToString("0.###", inv) : "-",
                lastMean.ToString("0.####", inv), shadow.ToString("0.#####", inv), fraction.ToString("0.####", inv),
                urp != null ? urp.shadowDistance.ToString("0.#", inv) : "-", urp != null ? urp.shadowCascadeCount.ToString(inv) : "-",
                urp != null ? urp.shadowDepthBias.ToString("0.##", inv) : "-", urp != null ? urp.shadowNormalBias.ToString("0.##", inv) : "-",
                urp != null ? urp.mainLightShadowmapResolution.ToString(inv) : "-",
                urp != null && urp.supportsHDR ? "si" : "no", data != null && data.renderPostProcessing ? "si" : "no"));
        }

        private static void Advance()
        {
            if (++directionIndex < Directions.Length) return;
            directionIndex = 0;
            if (++viewIndex < Views.Count) return;
            viewIndex = 0;
            if (++configIndex < Configs.Count) { ApplyConfig(Configs[configIndex]); return; }
            Finish(null);
        }

        private static void Finish(string error)
        {
            EditorApplication.update -= Tick;
            running = false;
            RestoreVariant();
            if (sun != null) sun.shadows = sunShadows;
            if (Csv.Length > 0)
            {
                File.WriteAllText(Path.Combine(dir, "capturas.csv"), Csv.ToString());
                File.WriteAllText(Path.Combine(dir, "resumen.csv"), Summary());
            }
            if (EditorApplication.isPlaying)
            {
                GraphicsQuality.PlatformOverride = null;
                QualitySettings.SetQualityLevel(savedQuality, true);
                GraphicsQuality.Current = savedLevel;
            }
            if (captureCamera != null) Object.Destroy(captureCamera.gameObject);
            foreach (var cam in DisabledCameras) if (cam != null) cam.enabled = true;
            DisabledCameras.Clear();
            if (target != null) { target.Release(); Object.DestroyImmediate(target); }
            if (readback != null) Object.DestroyImmediate(readback);
            Debug.Log($"[HarnessPostVrCapture] {(error ?? "listo")}: {dir}");
            if (SessionState.GetBool(BatchKey, false))
            {
                SessionState.EraseBool(BatchKey);
                EditorApplication.isPlaying = false;
                EditorApplication.delayCall += () => EditorApplication.Exit(error == null ? 0 : 1);
            }
        }

        /// <summary>Por punto: la sombra de cada dirección y la razón mínima/máxima (1 = igual desde todos lados; cerca de 0 = desaparece).</summary>
        private static string Summary()
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder("plataforma,calidad,variante,punto," + string.Join(",", Directions) + ",min_sobre_max\n");
            foreach (var pair in ShadowByView)
            {
                float min = float.MaxValue, max = 0f;
                var cells = new string[pair.Value.Length];
                for (int i = 0; i < pair.Value.Length; i++)
                {
                    min = Mathf.Min(min, pair.Value[i]);
                    max = Mathf.Max(max, pair.Value[i]);
                    cells[i] = pair.Value[i].ToString("0.#####", inv);
                }
                sb.Append(pair.Key).Append(',').Append(string.Join(",", cells)).Append(',')
                  .Append(max > 0f ? (min / max).ToString("0.###", inv) : "-").Append('\n');
            }
            return sb.ToString();
        }
    }
}
