using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using SpellSimulator.Core;
using SpellSimulator.Player;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// Medición automática de los ajustes gráficos en el visor (Docs/BUILD_QUEST.md). Solo existe si el juego arranca con <c>-gfxbench</c>
    /// (adb): sale del menú, recorre unos lugares del mapa y en cada uno prueba una lista de configuraciones unos segundos. Escribe una línea
    /// <c>[GfxBench]</c> por prueba con los cuadros por segundo y el tiempo de placa. No guarda nada: los ajustes del jugador quedan igual.
    /// Con <c>-gfx "preset=1,Bloom=0"</c> (sin recorrido) solo fuerza esos ajustes en esta corrida.
    /// </summary>
    public sealed class GraphicsBench : MonoBehaviour
    {
        public const string BenchArg = "-gfxbench", ForceArg = "-gfx";
        private const float Settle = 1.5f, Measure = 4f;

        /// <summary>Nombre, ajustes y parte de la escena que se apaga en cada prueba; «medio» es el preset Medio.</summary>
        private static readonly string[,] Cases =
        {
            { "medio", "preset=1", "" }, { "sin-casco", "preset=1", "casco" }, { "msaa1", "preset=1", "msaa1" }, { "msaa2", "preset=1", "msaa2" },
            { "sin-luces-extra", "preset=1", "luces" }, { "sin-sombras", "preset=1,Shadows=0", "" }, { "sin-follaje", "preset=1", "follaje" },
            { "sin-chicos", "preset=1", "chicos" }, { "shader-simple", "preset=1", "simple" }, { "shader-simple-sin-casco", "preset=1", "simple,casco" },
            { "solo-suelo", "preset=1", "todo" }, { "vacio", "preset=1", "vacio" }, { "vacio-sin-post", "preset=1,Bloom=0,PostProcess=0", "vacio" },
            { "sin-post", "preset=1,Bloom=0,PostProcess=0", "" }, { "res-70", "preset=1,Resolution=0", "" }, { "medio-otra-vez", "preset=1", "" },
        };

        /// <summary>Lugares (pies) y rumbo: nexo, pradera mirando a la torre, feria y lago.</summary>
        private static readonly Vector4[] Places =
        {
            new Vector4(0f, 1.6f, -6f, 180f), new Vector4(0f, 1.6f, -30f, 0f), new Vector4(0f, 5.1f, 12.4f, 0f),
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string[] args = Environment.GetCommandLineArgs();
            int force = Array.IndexOf(args, ForceArg);
            if (force >= 0 && force + 1 < args.Length)
            {
                Force(args[force + 1]);
                Debug.Log("[GfxBench] ajustes forzados: " + args[force + 1]);
            }
            if (Array.IndexOf(args, BenchArg) < 0) return;
            var go = new GameObject("GraphicsBench");
            DontDestroyOnLoad(go);
            go.AddComponent<GraphicsBench>();
        }

        private static void Force(string spec)
        {
            int preset = GraphicsQuality.CurrentPreset;
            var choices = new int[GraphicsOptions.SettingCount];
            Parse(spec, ref preset, choices);
            GraphicsQuality.ForceForRun(preset, choices);
        }

        /// <summary>«preset=1,Bloom=0»: el preset y las opciones sueltas (lo no nombrado queda en automático; lo que no se entiende se saltea).</summary>
        public static void Parse(string spec, ref int preset, int[] choices)
        {
            for (int i = 0; i < choices.Length; i++) choices[i] = GraphicsOptions.Auto;
            foreach (string part in (spec ?? "").Split(','))
            {
                string[] kv = part.Split('=');
                if (kv.Length != 2 || !int.TryParse(kv[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)) continue;
                string key = kv[0].Trim();
                if (string.Equals(key, "preset", StringComparison.OrdinalIgnoreCase)) preset = value;
                else if (Enum.TryParse(key, true, out GraphicsSetting setting) && (int)setting < choices.Length) choices[(int)setting] = value;
            }
        }

        private IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(8f);
            GraphicsProfile mine = GraphicsQuality.Profile;
            Debug.Log($"[GfxBench] guardado: {GraphicsQuality.PresetText} (preset {GraphicsQuality.CurrentPreset}), escala {mine.RenderScale:0.00}, " +
                      $"post {mine.PostQuality}, hdr {mine.Hdr}, brillo {mine.Bloom}, sombras {mine.ShadowDistance:0} m, {mine.RefreshRate:0} Hz");
            UI.MainMenu menu = UI.MainMenu.Instance;
            if (UI.MainMenu.IsActive && menu != null) menu.EnterSandbox();
            yield return new WaitForSecondsRealtime(6f);
            var spawn = FindFirstObjectByType<PlayerSpawn>();
            var timings = new FrameTiming[1];
            for (int p = 0; p < Places.Length; p++)
            {
                if (spawn != null) spawn.PlaceAt(Places[p], Places[p].w);
                for (int c = 0; c < Cases.GetLength(0); c++)
                {
                    Force(Cases[c, 1]);
                    Strip(Cases[c, 2]);
                    yield return new WaitForSecondsRealtime(Settle);
                    int frames = 0, gpuFrames = 0;
                    double gpu = 0, cpu = 0;
                    float start = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - start < Measure)
                    {
                        yield return null;
                        frames++;
                        FrameTimingManager.CaptureFrameTimings();
                        if (FrameTimingManager.GetLatestTimings(1, timings) == 0) continue;
                        gpu += timings[0].gpuFrameTime; cpu += timings[0].cpuMainThreadFrameTime; gpuFrames++;
                    }
                    float fps = frames / (Time.realtimeSinceStartup - start);
                    int n = Mathf.Max(1, gpuFrames);
                    Vector3 at = PlayerRegistry.Local?.Root != null ? PlayerRegistry.Local.Root.position : Vector3.zero;
                    Debug.Log($"[GfxBench] lugar {p} {Cases[c, 0]}: {fps:0.0} fps, placa {gpu / n:0.0} ms, hilo principal {cpu / n:0.0} ms, en {at}");
                }
            }
            Strip("");
            Debug.Log("[GfxBench] FIN");
        }

        // ---------------------------------------------------------------- apagar partes de la escena

        private const string LitShader = "SpellSimulator/StylizedLit", InkPass = "SRPDefaultUnlit";
        private readonly List<Renderer> hidden = new List<Renderer>();
        private readonly List<Material> lit = new List<Material>();
        private readonly HashSet<Material> inkless = new HashSet<Material>(); // los que ya venían sin contorno
        private Shader litShader;
        private int savedMask, savedLights;
        private bool saved;

        /// <summary>Deja todo como estaba y apaga lo pedido (solo en esta corrida de medición).</summary>
        private void Strip(string what)
        {
            Camera cam = Camera.main;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (!saved)
            {
                saved = true;
                if (cam != null) savedMask = cam.cullingMask;
                if (urp != null) savedLights = urp.maxAdditionalLightsCount;
                foreach (Material m in Resources.FindObjectsOfTypeAll<Material>())
                    if (m != null && m.shader != null && m.shader.name == LitShader) { lit.Add(m); litShader = m.shader; if (!m.GetShaderPassEnabled(InkPass)) inkless.Add(m); }
            }
            foreach (Renderer r in hidden) if (r != null) r.enabled = true;
            hidden.Clear();
            if (cam != null) cam.cullingMask = savedMask;
            if (urp != null) urp.maxAdditionalLightsCount = savedLights;
            foreach (Material m in lit)
            {
                if (m == null) continue;
                if (m.shader != litShader) m.shader = litShader;
                m.SetShaderPassEnabled(InkPass, !inkless.Contains(m));
            }
            foreach (string part in what.Split(','))
            {
                switch (part)
                {
                    case "casco": foreach (Material m in lit) if (m != null) m.SetShaderPassEnabled(InkPass, false); break;
                    case "msaa1": if (urp != null) urp.msaaSampleCount = 1; break;
                    case "msaa2": if (urp != null) urp.msaaSampleCount = 2; break;
                    case "luces": if (urp != null) urp.maxAdditionalLightsCount = 0; break;
                    case "simple":
                        Shader unlit = RuntimeMaterials.Unlit(Color.gray).shader;
                        foreach (Material m in lit) if (m != null) m.shader = unlit;
                        break;
                    case "follaje": Hide(r => r.sharedMaterial != null && r.sharedMaterial.shader.name.EndsWith("Foliage", StringComparison.Ordinal)); break;
                    case "chicos": Hide(r => r.bounds.size.magnitude < 0.8f); break;
                    case "todo": Hide(r => r.name != "Terrain"); break;
                    case "vacio": if (cam != null) cam.cullingMask = 0; break;
                }
            }
        }

        private void Hide(Predicate<Renderer> match)
        {
            foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if (r.enabled && match(r)) { r.enabled = false; hidden.Add(r); }
        }
    }
}
