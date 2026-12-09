using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using SpellSimulator.Core;
using SpellSimulator.World.Map;

namespace SpellSimulator.World.Ambient
{
    /// <summary>
    /// Viento natural del mapa (solo visual: no empuja cuerpos ni toca el viento de los hechizos, que es de MagicField).
    /// Direccion que deambula despacio + rafagas cada <see cref="MinGustDelay"/>-<see cref="MaxGustDelay"/> s. Cada frame
    /// publica _AmbientWind para el vaiven de StylizedLit (pasto y copas) y lo leen las hojas y el polen.
    /// Se arma solo al cargar una escena con pasto o arboles (sin MapBuilder.Build): clona en runtime el material del pasto y
    /// el de las copas con _WindSway prendido (y el de las telas marcadas con AmbientCloth con _ClothFlutter) y sube una grilla de alturas del suelo (_AmbientGroundTex) para que el shader
    /// sepa cuanto sube cada vertice sobre el piso. Sin allocations por frame.
    /// </summary>
    public class AmbientWind : MonoBehaviour
    {
        public const float MinGustDelay = 8f, MaxGustDelay = 20f;
        /// <summary>Metros que se mueve la punta del pasto / de una copa de ~7 m con la rafaga media (intensidad media).</summary>
        public const float GrassSway = 0.06f, GrassHeight = 0.35f, TreeSway = 0.14f, TreeHeight = 7f;
        public const string RootName = "AmbientLife";

        private const float GroundMin = -96f, GroundCell = 1f;
        private const int GroundSize = 192;
        private static readonly Vector3 BaseDirection = new Vector3(1f, 0f, 0.35f);
        private static readonly int WindId = Shader.PropertyToID("_AmbientWind");
        private static readonly int GroundTexId = Shader.PropertyToID("_AmbientGroundTex");
        private static readonly int GroundRectId = Shader.PropertyToID("_AmbientGroundRect");
        private static readonly int SwayId = Shader.PropertyToID("_WindSway");
        private static readonly int HeightId = Shader.PropertyToID("_WindHeight");
        private static readonly int ClothId = Shader.PropertyToID("_ClothFlutter");
        private static readonly int ClothLengthId = Shader.PropertyToID("_ClothLength");
        private static readonly int ClothGapBackId = Shader.PropertyToID("_ClothGapBack");
        private static readonly int ClothGapFrontId = Shader.PropertyToID("_ClothGapFront");

        private float nextGust, gustStart, gustLength, gustStrength, clock;
        private Texture2D ground;
        private readonly List<Material> swayMaterials = new List<Material>();

        /// <summary>La instancia viva (una por escena con mapa); null si no hay.</summary>
        public static AmbientWind Current { get; private set; }

        /// <summary>Direccion actual del viento (XZ normalizada).</summary>
        public Vector3 Direction { get; private set; } = Vector3.right;
        /// <summary>Fuerza de la rafaga actual (0 = brisa, 1 = rafaga fuerte).</summary>
        public float Gust { get; private set; }
        /// <summary>Cuenta de rafagas empezadas (las capas la comparan para reaccionar a una rafaga nueva).</summary>
        public int GustCount { get; private set; }
        /// <summary>Velocidad del aire (m/s) para lo que lleva el viento: brisa 1.2, hasta ~3.5 en rafaga.</summary>
        public float Speed => 1.2f + 2.3f * Gust;
        /// <summary>Renderers de pasto y arboles a los que se les puso el material con vaiven (para el smoke).</summary>
        public int SwayRenderers { get; private set; }
        /// <summary>Telas del mapa (AmbientCloth) a las que se les puso el material que flamea (para el smoke).</summary>
        public int ClothRenderers { get; private set; }
        /// <summary>Telas con pared cerca (banderas25: su flameo no la atraviesa; para el smoke).</summary>
        public int WallLimitedCloths { get; private set; }
        /// <summary>True si la grilla de alturas del suelo esta subida.</summary>
        public bool GroundReady => ground != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            ViewerOverride = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureForScene();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => EnsureForScene();

        /// <summary>Crea el ambiente vivo si la escena tiene mapa (pasto o arboles) y todavia no lo tiene.</summary>
        public static AmbientWind EnsureForScene()
        {
            if (Current != null) return Current;
            if (GameObject.Find("Grass") == null && GameObject.Find("Trees") == null) return null;
            var go = new GameObject(RootName);
            var wind = go.AddComponent<AmbientWind>();
            go.AddComponent<AmbientMotes>();
            go.AddComponent<AmbientFloaters>();
            go.AddComponent<AmbientTileMotes>();   // ambiente 4: motitas de las baldosas brillantes
            return wind;
        }

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (Current == this) Current = null;
            Shader.SetGlobalVector(WindId, Vector4.zero);
        }

        private void Awake()
        {
            BuildGround();
            ApplySway();
            Direction = AmbientWindMath.Direction(0f, BaseDirection, 25f, 90f);
            nextGust = Time.time + Random.Range(3f, 6f);
            gustLength = 1f;
            gustStart = -10f;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < swayMaterials.Count; i++) if (swayMaterials[i] != null) Destroy(swayMaterials[i]);
            swayMaterials.Clear();
            if (ground != null) Destroy(ground);
        }

        private void Update()
        {
            float now = Time.time;
            if (now >= nextGust)
            {
                gustStart = now;
                gustLength = Random.Range(3f, 6f);
                gustStrength = Random.Range(0.6f, 1f);
                nextGust = now + gustLength + AmbientWindMath.NextGustDelay(Random.value, MinGustDelay, MaxGustDelay);
                GustCount++;
                var leaves = AmbientLeaves.Current;
                Transform viewer = Viewer();
                if (leaves != null && viewer != null) leaves.Gust(viewer.position);
            }
            Gust = AmbientWindMath.GustEnvelope((now - gustStart) / gustLength) * gustStrength;
            Direction = AmbientWindMath.Direction(now, BaseDirection, 25f, 90f);
            clock += Time.deltaTime * (1f + 1.5f * Gust);
            Shader.SetGlobalVector(WindId, new Vector4(Direction.x, Gust, Direction.z, clock));
        }

        /// <summary>Adelanta la proxima rafaga a este frame (capturas y harness).</summary>
        public void ForceGust() => nextGust = Time.time;

        /// <summary>Punto de vista forzado (capturas del harness: ver el ambiente de una zona sin mover al jugador). Null = el jugador.</summary>
        public static Transform ViewerOverride { get; set; }

        /// <summary>Cabeza del jugador local (o la camara principal si no hay registro).</summary>
        public static Transform Viewer()
        {
            if (ViewerOverride != null) return ViewerOverride;
            var local = PlayerRegistry.Local;
            if (local != null && local.IsAlive && local.Head != null) return local.Head;
            var cam = Camera.main;
            return cam != null ? cam.transform : null;
        }

        /// <summary>Grilla de alturas del suelo (ValleyShape.Height, 1 m por texel, half) para el vaiven del shader.</summary>
        private void BuildGround()
        {
            var heights = new ushort[GroundSize * GroundSize];
            for (int z = 0; z < GroundSize; z++)
            for (int x = 0; x < GroundSize; x++)
            {
                float wx = GroundMin + (x + 0.5f) * GroundCell, wz = GroundMin + (z + 0.5f) * GroundCell;
                heights[z * GroundSize + x] = Mathf.FloatToHalf(ValleyShape.Height(wx, wz));
            }
            ground = new Texture2D(GroundSize, GroundSize, TextureFormat.RHalf, false, true)
            {
                name = "AmbientGround",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            ground.SetPixelData(heights, 0);
            ground.Apply(false, true);
            float size = GroundSize * GroundCell;
            Shader.SetGlobalTexture(GroundTexId, ground);
            Shader.SetGlobalVector(GroundRectId, new Vector4(GroundMin, GroundMin, 1f / size, 1f / size));
        }

        /// <summary>Pone el material con vaiven al pasto (todo) y a las copas de los arboles (submalla 1).</summary>
        private void ApplySway()
        {
            var clones = new Dictionary<Material, Material>();
            int count = 0;
            var grass = GameObject.Find("Grass");
            if (grass != null)
            {
                foreach (var r in grass.GetComponentsInChildren<MeshRenderer>())
                {
                    var src = r.sharedMaterial;
                    if (src == null || !src.HasProperty(SwayId)) continue;
                    r.sharedMaterial = SwayClone(clones, src, GrassSway, GrassHeight);
                    count++;
                }
            }
            var trees = GameObject.Find("Trees");
            if (trees != null)
            {
                foreach (var r in trees.GetComponentsInChildren<MeshRenderer>())
                {
                    var mats = r.sharedMaterials;
                    if (mats.Length < 2 || mats[1] == null || !mats[1].HasProperty(SwayId)) continue;
                    mats[1] = SwayClone(clones, mats[1], TreeSway, TreeHeight);
                    r.sharedMaterials = mats;
                    count++;
                }
            }
            SwayRenderers = count;

            // Telas que flamean (las marca el Build con AmbientCloth; tambien las apagadas, como el Glow de los estandartes).
            // banderas25: cada tela mide su pared (MeasureWall) y el clon lleva ese aire: las del mismo material, tipo y aire (al cm) lo comparten.
            Physics.SyncTransforms();
            var clothClones = new Dictionary<(Material, AmbientCloth.Kind, float, float), Material>();
            int cloths = 0;
            WallLimitedCloths = 0;
            foreach (var cloth in FindObjectsByType<AmbientCloth>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var r = cloth.GetComponent<MeshRenderer>();
                var src = r != null ? r.sharedMaterial : null;
                if (src == null || !src.HasProperty(ClothId)) continue;
                cloth.MeasureWall();
                if (cloth.GapBack < ClothWallMath.FreeGap || cloth.GapFront < ClothWallMath.FreeGap) WallLimitedCloths++;
                var key = (src, cloth.ClothKind, cloth.GapBack, cloth.GapFront);
                if (!clothClones.TryGetValue(key, out var m))
                {
                    Vector2 f = AmbientCloth.Flutter(cloth.ClothKind);
                    m = new Material(src) { name = src.name + " (tela)" };
                    m.SetFloat(ClothId, f.x);
                    m.SetFloat(ClothLengthId, f.y);
                    m.SetFloat(ClothGapBackId, cloth.GapBack);
                    m.SetFloat(ClothGapFrontId, cloth.GapFront);
                    clothClones[key] = m;
                    swayMaterials.Add(m);
                }
                r.sharedMaterial = m;
                cloths++;
            }
            ClothRenderers = cloths;
        }

        private Material SwayClone(Dictionary<Material, Material> clones, Material src, float sway, float height)
        {
            if (clones.TryGetValue(src, out var m)) return m;
            m = new Material(src) { name = src.name + " (viento)" };
            m.SetFloat(SwayId, sway);
            m.SetFloat(HeightId, height);
            clones[src] = m;
            swayMaterials.Add(m);
            return m;
        }
    }
}
