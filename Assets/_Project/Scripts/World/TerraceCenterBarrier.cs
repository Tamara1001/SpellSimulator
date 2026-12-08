using UnityEngine;
using SpellSimulator.World.Map;

namespace SpellSimulator.World
{
    /// <summary>
    /// Barrera de luz en el hueco de la baranda interior de la terraza: tapa el paso al disco central de cristal hasta que el jugador
    /// se agacho y salto (Tamara, 2026-12-07). Al abrirse, los barrotes se hunden en el piso y un aro de luz sube y se abre; el collider
    /// se apaga en el acto. Cerrar es instantaneo (rearme del tutorial). La maneja <see cref="TowerTutorial"/>; la arma Editor/Map/MapTutorial.
    /// </summary>
    public class TerraceCenterBarrier : MonoBehaviour
    {
        /// <summary>Altura (m) que sube el aro de luz al abrirse y cuanto se agranda.</summary>
        public const float RingRise = 2.2f, RingGrow = 1.6f;

        [SerializeField, Tooltip("Barrotes de luz (malla con la base en y = 0: se hunden escalando Y).")]
        private Transform bars;
        [SerializeField, Tooltip("Aro de luz que sube al abrirse (apagado en reposo).")]
        private Transform ring;
        [SerializeField, Tooltip("Collider que tapa el paso.")]
        private Collider block;

        private bool open;
        private float t = 1f;

        public bool IsOpen => open;
        /// <summary>Esta en plena apertura (el efecto todavia corre).</summary>
        public bool Opening => open && t < 1f;

        /// <summary>Lo llama el generador del mapa.</summary>
        public void Configure(Transform barsT, Transform ringT, Collider blockCollider)
        {
            bars = barsT;
            ring = ringT;
            block = blockCollider;
            open = false;
            t = 1f;
            enabled = false;
        }

        /// <summary>Abre (con el efecto si <paramref name="animate"/>) o cierra al instante.</summary>
        public void SetOpen(bool value, bool animate)
        {
            // Con efecto, solo si cambia; sin efecto (rearme) siempre deja el estado final, aunque un efecto haya quedado a medias.
            if (value == open && animate) return;
            open = value;
            if (block != null) block.enabled = !value;
            if (!value || !animate)
            {
                t = 1f;
                enabled = false;
                if (bars != null) { bars.localScale = Vector3.one; bars.gameObject.SetActive(!value); }
                if (ring != null) ring.gameObject.SetActive(false);
                return;
            }
            t = 0f;
            enabled = true;
            if (bars != null) bars.gameObject.SetActive(true);
            if (ring != null) ring.gameObject.SetActive(true);
            Pose(0f);
        }

        private void Update()
        {
            t += Time.deltaTime / TerraceRules.CenterOpenSeconds;
            Pose(TerraceRules.CenterOpenEase(t));
            if (t < 1f) return;
            enabled = false;
            if (bars != null) { bars.localScale = Vector3.one; bars.gameObject.SetActive(false); }
            if (ring != null) ring.gameObject.SetActive(false);
        }

        private void Pose(float e)
        {
            if (bars != null) bars.localScale = new Vector3(1f, Mathf.Max(0.001f, 1f - e), 1f);
            if (ring == null) return;
            ring.localPosition = new Vector3(0f, e * RingRise, 0f);
            float s = 1f + e * RingGrow, thin = Mathf.Max(0.001f, 1f - e);
            ring.localScale = new Vector3(s, thin, s);
        }
    }
}
