using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// Ajuste «Follaje y pasto»: deja de dibujar el pasto (GrassChunk y sus cabezas de flor), los arbustos y los manchones de flores que
    /// quedan más lejos que la distancia elegida. El pasto son mallas estáticas de 20 m (MapDetails.BuildGrass) sin densidad que se pueda
    /// cambiar en runtime, así que el ajuste es de alcance. Usa <see cref="Renderer.forceRenderingOff"/>, que no pisa el
    /// <see cref="Renderer.enabled"/> que usan otros sistemas (follaje que arde, reacciones). Revisa unos cientos por cuadro, sin
    /// allocations; con «Todo» lo muestra todo y se apaga. Lo crea y lo maneja <see cref="GraphicsQualityApplier"/>.
    /// rendimiento26 (W4 / V7): «Densidad de matas y flores» además deja de dibujar una parte fija de los arbustos y manchones de flores
    /// (siempre los mismos, por un hash del índice: sin parpadeo). Los trozos de pasto no se ralean: son mallas de 20 m y quedarían peladas.
    /// </summary>
    public sealed class GraphicsQualityFoliage : MonoBehaviour
    {
        /// <summary>Raíces del follaje bajo «Map» (las arma el MapBuilder).</summary>
        private static readonly string[] Roots = { "Grass", "Bushes", "Flowers", "BushGroups" };
        private const int ChecksPerFrame = 256;

        private static GraphicsQualityFoliage instance;
        private static float maxDistance;
        private static float density = 1f;
        private static readonly List<Renderer> Found = new List<Renderer>(512);

        private readonly List<Renderer> renderers = new List<Renderer>(1024);
        private Bounds[] bounds = new Bounds[0];
        private bool[] hidden = new bool[0];
        private bool[] thinnable = new bool[0];
        private int cursor;
        private bool collected;

        /// <summary>[Harness] Mallas de follaje que maneja y cuántas están ocultas ahora.</summary>
        public static int Tracked => instance != null ? instance.renderers.Count : 0;
        public static int Hidden
        {
            get
            {
                if (instance == null) return 0;
                int n = 0;
                for (int i = 0; i < instance.hidden.Length; i++) if (instance.hidden[i]) n++;
                return n;
            }
        }

        /// <summary>Hasta dónde se dibuja el follaje (m); 0 = todo.</summary>
        public static void SetDistance(float distance) => SetFoliage(distance, density);

        /// <summary>Hasta dónde se dibuja el follaje (m; 0 = todo) y qué parte de los arbustos y flores (1 = todos).</summary>
        public static void SetFoliage(float distance, float bushDensity)
        {
            maxDistance = distance;
            density = bushDensity;
            if (!Application.isPlaying) return;
            if (instance == null)
            {
                if (distance <= 0f && bushDensity >= 1f) return;   // nunca se ocultó nada
                var go = new GameObject("FollajePorDistancia");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<GraphicsQualityFoliage>();
            }
            instance.enabled = true;
        }

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            collected = false;
            enabled = true;
        }

        private void Collect()
        {
            collected = true;
            renderers.Clear();
            int grassCount = 0;
            for (int r = 0; r < Roots.Length; r++)
            {
                // rendimiento26: GetComponentsInChildren vacía la lista que recibe; antes cada raíz pisaba a la anterior y solo quedaban
                // los grupos de arbustos (el pasto, los arbustos sueltos y las flores no se ocultaban por distancia).
                GameObject root = GameObject.Find(Roots[r]);
                if (root != null)
                {
                    root.GetComponentsInChildren(true, Found);
                    renderers.AddRange(Found);
                    Found.Clear();
                }
                if (r == 0) grassCount = renderers.Count;
            }
            bounds = new Bounds[renderers.Count];
            hidden = new bool[renderers.Count];
            thinnable = new bool[renderers.Count];
            for (int i = 0; i < renderers.Count; i++)
            {
                bounds[i] = renderers[i].bounds;
                hidden[i] = renderers[i].forceRenderingOff;
                thinnable[i] = i >= grassCount;
            }
            cursor = 0;
        }

        private void Update()
        {
            if (!collected) Collect();
            if (maxDistance <= 0f && density >= 1f)
            {
                ShowAll();
                enabled = false;
                return;
            }
            Camera cam = Camera.main;
            int count = renderers.Count;
            if (cam == null || count == 0) return;
            Vector3 eye = cam.transform.position;
            int checks = Mathf.Min(ChecksPerFrame, count);
            for (int k = 0; k < checks; k++)
            {
                if (cursor >= count) cursor = 0;
                int i = cursor++;
                bool hide = GraphicsOptions.FoliageHidden(bounds[i].SqrDistance(eye), maxDistance) ||
                    (thinnable[i] && GraphicsOptions.GrassThinned(i, density));
                if (hide == hidden[i]) continue;
                Renderer r = renderers[i];
                if (r == null) continue;
                r.forceRenderingOff = hide;
                hidden[i] = hide;
            }
        }

        private void ShowAll()
        {
            for (int i = 0; i < renderers.Count; i++)
            {
                if (!hidden[i]) continue;
                if (renderers[i] != null) renderers[i].forceRenderingOff = false;
                hidden[i] = false;
            }
        }
    }
}
