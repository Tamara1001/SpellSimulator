using UnityEngine;
using SpellSimulator.Reactions;
using SpellSimulator.Rendering;

namespace SpellSimulator.World
{
    /// <summary>
    /// Aro del campo de viento que cuenta (KI-204, juguete sin premio): un trigger fino en el hueco del aro anota cada cuerpo que lo
    /// atraviesa de un lado al otro; por cada pasada se enciende una cuenta mas sobre el aro (10 y vuelve a empezar) y destella una luz.
    /// El reinicio lo pone en cero. Sin allocations en juego.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public class RingCounter : MonoBehaviour
    {
        [SerializeField, Tooltip("Cuentas sobre el aro (se encienden en orden).")] private Renderer[] beads;
        [SerializeField] private Light flash;
        [SerializeField] private Color litColor = new Color(1f, 0.85f, 0.35f);

        private const int Tracked = 8;
        private readonly Collider[] inside = new Collider[Tracked];
        private readonly float[] enterSide = new float[Tracked];
        private Material offMaterial, onMaterial;
        private float flashUntil;

        public int Passes { get; private set; }

        private void Start()
        {
            if (beads != null && beads.Length > 0 && beads[0] != null) offMaterial = beads[0].sharedMaterial;
            onMaterial = RuntimeMaterials.Unlit(litColor, "RingCounterLit");
            if (flash != null) flash.enabled = false;
            Show();
        }

        private void OnEnable() => MagicWorld.WorldReset += ResetCount;
        private void OnDisable() => MagicWorld.WorldReset -= ResetCount;

        private float Side(Collider c) => Vector3.Dot(c.bounds.center - transform.position, transform.forward);

        private void OnTriggerEnter(Collider other)
        {
            if (other.attachedRigidbody == null) return;
            for (int i = 0; i < Tracked; i++)
                if (inside[i] == null) { inside[i] = other; enterSide[i] = Side(other); return; }
        }

        private void OnTriggerExit(Collider other)
        {
            for (int i = 0; i < Tracked; i++)
            {
                if (inside[i] != other) continue;
                if (WindToysMath.PassedThrough(enterSide[i], Side(other))) Count();
                inside[i] = null;
                return;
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
            for (int i = 0; i < Tracked; i++) inside[i] = null;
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
