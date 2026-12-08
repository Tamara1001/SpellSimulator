using UnityEngine;
using SpellSimulator.Reactions;
using SpellSimulator.Rendering;

namespace SpellSimulator.World
{
    /// <summary>
    /// Aro del campo de viento que cuenta (KI-204, juguete sin premio): anota cada cuerpo que atraviesa el hueco del aro de un lado al otro;
    /// por cada pasada se enciende una cuenta mas sobre el aro (10 y vuelve a empezar) y destella una luz. El reinicio lo pone en cero.
    /// fisica-t3fix2: en la tanda 4 una sonda cruzo el aro y los eventos del trigger no contaron. Ahora no depende de ellos: en cada paso de
    /// fisica consulta (OverlapBox) una caja del tamaño del hueco y 0,8 m de hondo (alcanza para lo que vuela rapido) y compara de que
    /// lado estaba cada cuerpo al entrar y al salir. El BoxCollider (trigger) solo da la medida del hueco. Sin allocations en juego.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public class RingCounter : MonoBehaviour
    {
        [SerializeField, Tooltip("Cuentas sobre el aro (se encienden en orden).")] private Renderer[] beads;
        [SerializeField] private Light flash;
        [SerializeField] private Color litColor = new Color(1f, 0.85f, 0.35f);

        private const int Tracked = 8;
        /// <summary>Hondura minima de la caja que se consulta (m): un cuerpo a 15 m/s avanza 0,3 m por paso.</summary>
        private const float MinDepth = 0.8f;
        private readonly Collider[] hits = new Collider[24];
        private readonly Rigidbody[] tracked = new Rigidbody[Tracked];
        private readonly float[] enterSide = new float[Tracked];
        private readonly bool[] seen = new bool[Tracked];
        private BoxCollider hole;
        private Material offMaterial, onMaterial;
        private float flashUntil;

        public int Passes { get; private set; }

        private void Awake() => hole = GetComponent<BoxCollider>();

        private void Start()
        {
            if (beads != null && beads.Length > 0 && beads[0] != null) offMaterial = beads[0].sharedMaterial;
            onMaterial = RuntimeMaterials.Unlit(litColor, "RingCounterLit");
            if (flash != null) flash.enabled = false;
            Show();
        }

        private void OnEnable() => MagicWorld.WorldReset += ResetCount;
        private void OnDisable() => MagicWorld.WorldReset -= ResetCount;

        private float Side(Rigidbody rb) => Vector3.Dot(rb.worldCenterOfMass - transform.position, transform.forward);

        private void FixedUpdate()
        {
            if (hole == null) return;
            Vector3 size = hole.size;
            Vector3 half = new Vector3(size.x * 0.5f, size.y * 0.5f, Mathf.Max(size.z, MinDepth) * 0.5f);
            int n = Physics.OverlapBoxNonAlloc(transform.TransformPoint(hole.center), half, hits, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int k = 0; k < Tracked; k++) seen[k] = false;
            for (int i = 0; i < n; i++)
            {
                Rigidbody rb = hits[i].attachedRigidbody;
                if (rb == null || rb.isKinematic) continue;
                int slot = -1, free = -1;
                for (int k = 0; k < Tracked; k++)
                {
                    if (tracked[k] == rb) { slot = k; break; }
                    if (free < 0 && tracked[k] == null) free = k;
                }
                if (slot < 0)
                {
                    if (free < 0) continue;
                    slot = free;
                    tracked[slot] = rb;
                    enterSide[slot] = Side(rb);
                }
                seen[slot] = true;
            }
            for (int k = 0; k < Tracked; k++)
            {
                if (seen[k] || tracked[k] == null) continue;
                if (WindToysMath.PassedThrough(enterSide[k], Side(tracked[k]))) Count();
                tracked[k] = null;
            }
        }

        /// <summary>Anota una pasada (tambien lo usa el smoke).</summary>
        public void Count()
        {
            Passes++;
            Show();
            if (flash != null) { flash.enabled = true; flashUntil = Time.time + 0.35f; }
        }

        private void Update()
        {
            if (flash != null && flash.enabled && Time.time >= flashUntil) flash.enabled = false;
        }

        private void ResetCount()
        {
            Passes = 0;
            for (int i = 0; i < Tracked; i++) tracked[i] = null;
            Show();
        }

        private void Show()
        {
            if (beads == null) return;
            int lit = WindToysMath.LitBeads(Passes, beads.Length);
            for (int i = 0; i < beads.Length; i++)
                if (beads[i] != null) beads[i].sharedMaterial = i < lit ? onMaterial : offMaterial;
        }
    }
}
