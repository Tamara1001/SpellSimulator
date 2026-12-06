using UnityEngine;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Ondas chicas al pie de la cascada: cada tanto una gota "cae" en un punto al azar alrededor y deja una onda suave en
    /// el agua (WaterVolume.AddRipple). Con tope: cada onda vive ~2 s y el agua tiene 16 lugares, asi que con el
    /// intervalo por defecto la cascada usa 4-5 y deja el resto para objetos y hechizos. Sin allocations por frame.
    /// </summary>
    public class WaterfallRipples : MonoBehaviour
    {
        [SerializeField] private WaterVolume water;
        [SerializeField, Tooltip("Segundos entre ondas.")] private float interval = 0.45f;
        [SerializeField, Tooltip("Radio (m) alrededor del pie donde caen.")] private float radius = 1.8f;
        [SerializeField] private Vector2 strength = new Vector2(0.18f, 0.35f);

        private float next;

        private void Update()
        {
            if (water == null || Time.time < next) return;
            next = Time.time + interval * Random.Range(0.7f, 1.3f);
            Vector2 offset = Random.insideUnitCircle * radius;
            Vector3 at = transform.position + new Vector3(offset.x, 0f, offset.y);
            if (!water.Bounds.Contains(new Vector3(at.x, water.Bounds.center.y, at.z))) return;
            water.AddRipple(at, Random.Range(strength.x, strength.y));
        }
    }
}
