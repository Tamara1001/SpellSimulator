using SpellSimulator.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpellSimulator.World.Companion
{
    /// <summary>
    /// Pone un Brushbuddy junto al jugador local cuando se carga el mapa del modo Libre. Se arma por código desde
    /// el FBX de Resources (cuerpo físico + cerebro + rig), así no hace falta tocar la escena ni un prefab.
    /// Se apaga con <c>PlayerPrefs libre.brushbuddy.on = 0</c>.
    /// </summary>
    public class BrushbuddySpawner : MonoBehaviour
    {
        public const string ModelPath = "WHA/WHA_Brushbuddy";
        public const string PrefKey = "libre.brushbuddy.on";
        private const string LibreScene = "Pradera";
        private const string BodyName = "WHA_Brushbuddy", InkName = "WHA_Brushbuddy_Tinta";
        private const float BodyRadius = 0.07f, BodyLength = 1f;

        /// <summary>El Brushbuddy actual (o null).</summary>
        public static Brushbuddy Current { get; private set; }

        /// <summary>
        /// Se armó un gusano: (raíz, esCopia). esCopia = la copia de red del gusano de otro jugador (<see cref="BrushbuddyPuppet"/>, sin cerebro ni
        /// física). Para agregarle cosas sin tocar este archivo (el sombrerito, <see cref="IBuddyLook"/>).
        /// </summary>
        public static event System.Action<GameObject, bool> Spawned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            Spawned = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != LibreScene || PlayerPrefs.GetInt(PrefKey, 1) == 0) return;
            if (FindAnyObjectByType<BrushbuddySpawner>() != null) return;
            var go = new GameObject("BrushbuddySpawner");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<BrushbuddySpawner>();
        }

        private void Update()
        {
            if (Current != null) { enabled = false; return; }
            IPlayerContext player = PlayerRegistry.Local;
            if (player == null || player.Root == null) return;
            Current = Spawn();
            if (Current != null) Current.TeleportBehindPlayer();
            enabled = false;
        }

        /// <summary>Arma un Brushbuddy completo en el origen (devuelve null si falta el modelo).</summary>
        public static Brushbuddy Spawn()
        {
            GameObject go = Build(false);
            return go != null ? go.GetComponent<Brushbuddy>() : null;
        }

        /// <summary>
        /// Copia del gusano de OTRO jugador en red: mismo modelo y rig, sin cerebro, física ni colisión (la mueve <see cref="BrushbuddyPuppet"/>
        /// con lo que manda el dueño). Null si falta el modelo.
        /// </summary>
        public static BrushbuddyPuppet SpawnPuppet()
        {
            GameObject go = Build(true);
            return go != null ? go.GetComponent<BrushbuddyPuppet>() : null;
        }

        private static GameObject Build(bool puppet)
        {
            var model = Resources.Load<GameObject>(ModelPath);
            if (model == null) { Debug.LogWarning($"[Brushbuddy] No encuentro Resources/{ModelPath}"); return null; }

            var rootGo = new GameObject(puppet ? "BrushbuddyRemoto" : "Brushbuddy");
            var visual = Instantiate(model, rootGo.transform);
            visual.name = "Visual";
            var animator = visual.GetComponent<Animator>();
            if (animator != null) animator.enabled = false;   // los huesos los mueve el código

            // Alinear el modelo: la cabeza hacia +Z de la raíz y la panza en y = 0.
            Transform head = FindDeep(visual.transform, "Head"), tail = FindDeep(visual.transform, "Spine_0");
            if (head != null && tail != null)
            {
                Vector3 dir = head.position - tail.position; dir.y = 0f;
                if (dir.sqrMagnitude > 1e-6f)
                    visual.transform.rotation = Quaternion.FromToRotation(dir.normalized, Vector3.forward) * visual.transform.rotation;
            }
            // El casco de tinta no proyecta ni recibe sombra (si no, deja todo el cuerpo a oscuras).
            Transform ink = FindDeep(visual.transform, InkName);
            if (ink != null && ink.TryGetComponent(out Renderer inkRenderer))
            {
                inkRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                inkRenderer.receiveShadows = false;
            }
            // Los huesos los mueve el código y la caja de culling del FBX es la de la pose de reposo: con la cabeza levantada o
            // enroscado en el aire puede quedar afuera de la vista y el cuerpo se apaga de golpe (KI-160). Malla chica: sale barato.
            foreach (var skinned in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                skinned.updateWhenOffscreen = true;
            // Se apoya en el piso según el cuerpo, no según el casco.
            Transform skin = FindDeep(visual.transform, BodyName);
            var rend = skin != null && skin.TryGetComponent(out Renderer bodyRenderer)
                ? bodyRenderer
                : visual.GetComponentInChildren<Renderer>();
            if (rend != null)
            {
                Bounds b = rend.bounds;
                visual.transform.position += new Vector3(-b.center.x, -b.min.y, -b.center.z);
            }

            if (puppet)
            {
                rootGo.AddComponent<BrushbuddyPuppet>();
                var puppetRig = rootGo.AddComponent<BrushbuddyRig>();
                puppetRig.Bind(visual.transform);
                Spawned?.Invoke(rootGo, true);
                return rootGo;
            }

            var col = rootGo.AddComponent<CapsuleCollider>();
            col.direction = 2;
            // Medidas de la tercera vuelta del modelo (1,03 m; Docs/WHA_MODELOS.md §2).
            col.radius = BodyRadius;
            col.height = BodyLength;
            col.center = new Vector3(0f, BodyRadius + 0.005f, 0f);
            var mat = new PhysicsMaterial("Brushbuddy") { dynamicFriction = 0.3f, staticFriction = 0.3f, bounciness = 0.15f };
            col.sharedMaterial = mat;

            rootGo.AddComponent<Rigidbody>();
            rootGo.AddComponent<Brushbuddy>();
            var rig = rootGo.AddComponent<BrushbuddyRig>();
            rig.Bind(visual.transform);
            Spawned?.Invoke(rootGo, false);
            return rootGo;
        }

        private static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                Transform r = FindDeep(t.GetChild(i), name);
                if (r != null) return r;
            }
            return null;
        }

        private void OnDestroy()
        {
            if (Current != null && Current.gameObject.scene == gameObject.scene) Current = null;
        }
    }
}
