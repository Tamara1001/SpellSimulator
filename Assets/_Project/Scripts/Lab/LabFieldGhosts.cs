using UnityEngine;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Laboratorio 20 (L20c): «fantasmas» del campo (<see cref="LabGhostMath"/>). Una flecha en el piso, donde aparece el viento
    /// (girada con «Viento: dirección», larga según «Viento: velocidad»), y un aro donde prende el fuego (del tamaño de «Fuego:
    /// radio de semilla»). Se ven antes de agregar viento o fuego y brillan un momento con cada cambio. El brillo va por
    /// MaterialPropertyBlock; la pose solo cambia cuando cambia una variable. Sin allocations por frame.
    /// </summary>
    public class LabFieldGhosts : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private const float Lift = 0.03f;

        [SerializeField] private Transform windAnchor, fireAnchor;
        [SerializeField, Tooltip("Flecha (largo 1 m en +Z, se escala en Z).")]
        private Transform windArrow;
        [SerializeField, Tooltip("Aro (radio 1 m, se escala en X/Z).")]
        private Transform fireRing;
        [SerializeField] private Renderer windRenderer, fireRenderer;

        private MaterialPropertyBlock block;
        private LabParameters bound;
        private System.Action<LabVariableId, float, float> onChanged;
        private float windChanged = -10f, fireChanged = -10f;
        private float shownWind = -1f, shownFire = -1f;

        /// <summary>Largo actual de la flecha (m) y radio del aro (m), para el harness.</summary>
        public float WindLength => windArrow != null ? windArrow.localScale.z : 0f;
        public float FireRadius => fireRing != null ? fireRing.localScale.x : 0f;

        /// <summary>Lo llama el generador de escena (Editor) después de AddComponent.</summary>
        public void Configure(Transform windAnchor, Transform fireAnchor, Transform windArrow, Transform fireRing, Renderer windRenderer, Renderer fireRenderer)
        {
            this.windAnchor = windAnchor;
            this.fireAnchor = fireAnchor;
            this.windArrow = windArrow;
            this.fireRing = fireRing;
            this.windRenderer = windRenderer;
            this.fireRenderer = fireRenderer;
        }

        private void Awake() => block = new MaterialPropertyBlock();

        private void OnDestroy()
        {
            if (bound != null && onChanged != null) bound.ValueChanged -= onChanged;
        }

        private void Update()
        {
            if (bound == null && LabParameters.Current != null)
            {
                bound = LabParameters.Current;
                onChanged ??= OnChanged;
                bound.ValueChanged += onChanged;
                Apply();
            }
            float now = Time.unscaledTime;
            SetGlow(windRenderer, LabGhostMath.Glow(now - windChanged), ref shownWind);
            SetGlow(fireRenderer, LabGhostMath.Glow(now - fireChanged), ref shownFire);
        }

        private void OnChanged(LabVariableId id, float before, float after)
        {
            if (id == LabVariableId.WindYaw || id == LabVariableId.WindSpeed) windChanged = Time.unscaledTime;
            else if (id == LabVariableId.FireSeedRadius) fireChanged = Time.unscaledTime;
            else return;
            Apply();
        }

        /// <summary>Vuelve a poner la flecha y el aro según las variables actuales.</summary>
        public void Apply()
        {
            LabParameters p = bound != null ? bound : LabParameters.Current;
            if (p == null) return;
            if (windArrow != null && windAnchor != null)
            {
                windArrow.SetPositionAndRotation(windAnchor.position + Vector3.up * Lift, Quaternion.Euler(0f, p.Get(LabVariableId.WindYaw), 0f));
                windArrow.localScale = new Vector3(1f, 1f, LabGhostMath.WindLength(p.Get(LabVariableId.WindSpeed)));
            }
            if (fireRing != null && fireAnchor != null)
            {
                fireRing.position = fireAnchor.position + Vector3.up * Lift;
                float r = Mathf.Max(0.1f, p.Get(LabVariableId.FireSeedRadius));
                fireRing.localScale = new Vector3(r, 1f, r);
            }
        }

        private void SetGlow(Renderer r, float glow, ref float shown)
        {
            if (r == null || Mathf.Abs(glow - shown) < 1e-3f) return;
            shown = glow;
            block.SetColor(BaseColorId, new Color(glow, glow, glow, 1f));
            r.SetPropertyBlock(block);
        }
    }
}
