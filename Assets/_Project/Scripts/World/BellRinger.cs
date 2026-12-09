using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Campana colgada de la torre (KI-205, Tamara: «joints también dentro de la torre»): la campana cuelga de una articulacion y adentro
    /// tiene un badajo con su propia articulacion. Cuando el viento, el agua o un golpe la hamacan, el badajo pega contra la pollera y
    /// suena (un sonido de campana de Kenney, con volumen segun el golpe). Va en el badajo y en la campana. Sin allocations.
    /// </summary>
    [DisallowMultipleComponent]
    public class BellRinger : MonoBehaviour
    {
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip[] clips;
        [SerializeField] private float minSpeed = 0.6f, fullSpeed = 3f, cooldown = 0.18f;
        [SerializeField, Tooltip("Rango de pitch al azar de cada toque.")] private Vector2 pitch = new Vector2(0.92f, 1.08f);

        private float lastRing = -10f;
        private int next;

        public int Rings { get; private set; }

        private void OnCollisionEnter(Collision collision)
        {
            float speed = collision.relativeVelocity.magnitude;
            if (!BellMath.ShouldRing(speed, minSpeed, Time.time, lastRing, cooldown)) return;
            Ring(BellMath.Volume(speed, minSpeed, fullSpeed));
        }

        /// <summary>Hace sonar la campana (tambien lo usa el smoke).</summary>
        public void Ring(float volume)
        {
            lastRing = Time.time;
            Rings++;
            if (source == null || clips == null || clips.Length == 0) return;
            next = (next + 1) % clips.Length;
            source.pitch = Random.Range(pitch.x, pitch.y);   // audio21: pitch al azar (antes fijo por clip: con un solo clip sonaba siempre igual)
            source.PlayOneShot(clips[next], Mathf.Clamp01(volume) * Audio.AudioDirector.EffectsScale);   // audio20: slider de Efectos
        }
    }
}
