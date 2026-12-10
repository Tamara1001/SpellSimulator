using UnityEngine;
using SpellSimulator.Rendering;
using SpellSimulator.Player;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Escombros reutilizables (FISICAS_PLAN D6): cubos con Rigidbody que se crean una sola vez y se reciclan. Una pieza quieta se
    /// congela (kinematica, deja de costar fisica), al final de su vida se encoge y vuelve al pool. Si no hay lugar se recicla la mas
    /// vieja. Tope segun plataforma (<see cref="DebrisBudget.Capacity"/>) y tope global con las demas fuentes de escombros
    /// (<see cref="TotalWithPhysics"/>): con el global lleno recicla su pieza mas vieja aunque tenga lugar. Las piezas van a la capa
    /// <see cref="DebrisLayer"/>. Sin Instantiate/Destroy en caliente ni GC por frame.
    /// Se vacia con el reinicio del mundo.
    /// </summary>
    public static class DebrisPool
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private const float RestSpeedSqr = 0.02f;

        private static Runner runner;
        private static Transform[] pieces;
        private static Rigidbody[] bodies;
        private static Renderer[] renderers;
        private static Vector3[] baseScales;
        private static float[] ages;
        private static float[] resting;
        private static int capacity;
        private static MaterialPropertyBlock block;

        /// <summary>Piezas vivas (para el harness y las estadisticas).</summary>
        public static int ActiveCount { get; private set; }
        public static int Capacity => capacity;

        /// <summary>
        /// Escombros con física de todas las fuentes (pool, piezas sueltas de props rotos y rocas): lo que mira el tope global
        /// (<see cref="DebrisBudget.GlobalCapacity"/>, optimización fase B).
        /// </summary>
        public static int TotalWithPhysics => ActiveCount + FracturedProp.DynamicCount + Output.RockSpell.LiveCount;

        /// <summary>Tope global: el ajuste «Escombros a la vez» (rendimiento26; antes, 80 en el visor y 160 en PC, que siguen siendo los de Medio).</summary>
        public static int GlobalCapacity => Rendering.GraphicsQuality.Profile.DebrisCapacity;

        /// <summary>
        /// Saca una pieza del pool, la ubica y la devuelve lista para recibir fuerzas. Null si el pool no puede existir (capacidad 0).
        /// </summary>
        public static Rigidbody Spawn(Vector3 position, Quaternion rotation, Vector3 scale, Material material, Color color, float mass)
        {
            Ensure();
            bool recycle = DebrisBudget.MustRecycle(ActiveCount, TotalWithPhysics, GlobalCapacity);
            int slot = DebrisBudget.PickSlot(ages, capacity, recycle);
            if (slot < 0) return null;
            if (pieces[slot] == null) Create(slot);
            else if (ages[slot] < 0f) ActiveCount++;

            Transform t = pieces[slot];
            Rigidbody rb = bodies[slot];
            rb.isKinematic = false;
            t.SetPositionAndRotation(position, rotation);
            t.localScale = scale;
            baseScales[slot] = scale;
            rb.position = position;
            rb.rotation = rotation;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.mass = Mathf.Max(mass, 0.05f);
            renderers[slot].sharedMaterial = material != null ? material : RuntimeMaterials.SharedLit; // sin material propio: el por defecto de CreatePrimitive sale magenta en Quest (KI-178)
            block.SetColor(BaseColorId, color);
            renderers[slot].SetPropertyBlock(block);
            ages[slot] = 0f;
            resting[slot] = 0f;
            t.gameObject.SetActive(true);
            rb.WakeUp();
            return rb;
        }

        /// <summary>Devuelve todas las piezas al pool (reinicio del mundo, laboratorio).</summary>
        public static void ClearAll()
        {
            if (pieces == null) return;
            for (int i = 0; i < capacity; i++) Release(i);
        }

        private static void Ensure()
        {
            if (runner != null) return;
            // Primera vez o la escena se descargo (las piezas eran hijas del runner y se fueron con el).
            capacity = DebrisBudget.Capacity(PlatformDetector.IsVR);
            pieces = new Transform[capacity];
            bodies = new Rigidbody[capacity];
            renderers = new Renderer[capacity];
            baseScales = new Vector3[capacity];
            ages = new float[capacity];
            resting = new float[capacity];
            for (int i = 0; i < capacity; i++) ages[i] = -1f;
            block ??= new MaterialPropertyBlock();
            ActiveCount = 0;
            runner = new GameObject("DebrisPool").AddComponent<Runner>();
        }

        private static void Create(int slot)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Escombro";
            DebrisLayer.Assign(go); // fase B: no choca con lienzos, herramientas ni el cuerpo visual
            go.transform.SetParent(runner.transform, false);
            pieces[slot] = go.transform;
            renderers[slot] = go.GetComponent<Renderer>();
            bodies[slot] = go.AddComponent<Rigidbody>();
            bodies[slot].interpolation = RigidbodyInterpolation.None;
            ActiveCount++;
        }

        private static void Release(int slot)
        {
            if (ages[slot] < 0f) return;
            ages[slot] = -1f;
            ActiveCount--;
            if (pieces[slot] != null) pieces[slot].gameObject.SetActive(false);
        }

        private static void Tick(float dt)
        {
            for (int i = 0; i < capacity; i++)
            {
                if (ages[i] < 0f) continue;
                if (pieces[i] == null) { ages[i] = -1f; ActiveCount--; continue; }
                ages[i] += dt;
                Rigidbody rb = bodies[i];
                if (!rb.isKinematic)
                    resting[i] = rb.IsSleeping() || rb.linearVelocity.sqrMagnitude < RestSpeedSqr ? resting[i] + dt : 0f;

                switch (DebrisBudget.PhaseOf(ages[i], resting[i]))
                {
                    case DebrisBudget.Phase.Frozen:
                        if (!rb.isKinematic) rb.isKinematic = true;
                        break;
                    case DebrisBudget.Phase.Fading:
                        if (!rb.isKinematic) rb.isKinematic = true;
                        pieces[i].localScale = baseScales[i] * DebrisBudget.FadeScale(ages[i]);
                        break;
                    case DebrisBudget.Phase.Free:
                        Release(i);
                        break;
                }
            }
        }

        /// <summary>Avanza las piezas y escucha el reinicio. Lo crea el pool la primera vez que se usa.</summary>
        private sealed class Runner : MonoBehaviour
        {
            private void OnEnable() => MagicWorld.WorldReset += ClearAll;
            private void OnDisable() => MagicWorld.WorldReset -= ClearAll;
            private void Update() => Tick(Time.deltaTime);

            private void OnDestroy()
            {
                if (runner == this) runner = null;
            }
        }
    }
}
