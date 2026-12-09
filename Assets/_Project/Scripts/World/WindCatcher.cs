using System;
using UnityEngine;
using SpellSimulator.Compiler;
using SpellSimulator.Output;

namespace SpellSimulator.World
{
    /// <summary>
    /// Juguete de viento (KI-204): toma el viento de los hechizos vivos (<see cref="MagicField.Active"/>, solo Viento) en cada una de sus
    /// «velas» y lo aplica ahí (AddForceAtPosition), con el alcance generoso de <see cref="WindCatcherMath"/>, más una brisa suave con
    /// ráfagas. Así giran molinetes y veletas, se inflan las mangas y flamean las telas aunque el chorro no pase justo por encima. Lejos del
    /// jugador no hace nada. Sin allocations.
    /// </summary>
    [DisallowMultipleComponent]
    public class WindCatcher : MonoBehaviour
    {
        [Serializable]
        public struct Sail
        {
            [Tooltip("Punto de la vela (local del cuerpo).")] public Vector3 local;
            [Tooltip("Cara de la vela (local); cero = bulto sin cara.")] public Vector3 normal;
            [Tooltip("Superficie (m²).")] public float area;
        }

        [SerializeField] private Rigidbody body;
        [SerializeField] private Sail[] sails = new Sail[0];
        [SerializeField, Tooltip("Cuánto más fuerte que el aire real (los juguetes tienen que verse responder).")] private float gain = 3f;
        [SerializeField, Tooltip("Dirección de la brisa de la zona (mundo, horizontal).")] private Vector3 breezeDirection = Vector3.forward;
        [SerializeField, Tooltip("Velocidad media de la brisa (m/s); 0 = sin brisa.")] private float breezeSpeed = 2.2f;
        [SerializeField] private float wakeDistance = 35f;
        [SerializeField, Tooltip("Aceleración máxima que el viento le da al cuerpo (m/s²), como MagicField.")] private float maxAcceleration = 45f;

        /// <summary>Distancia maxima a un jugador para que la brisa lo mueva (fase B de optimizacion), aunque la escena diga mas.</summary>
        public const float MaxWakeDistance = 15f;

        private float phase, nextCheck;
        private bool near = true;
        private Transform viewer;

        /// <summary>Para el smoke: los juguetes responden aunque el jugador esté lejos.</summary>
        public static bool IgnoreDistance;

        /// <summary>Viento de hechizo que tomó la última vez en alguna vela (m/s). Para el smoke.</summary>
        public float LastSpellWind { get; private set; }

        public void Configure(Rigidbody rb, Sail[] newSails, Vector3 breezeDir, float breeze, float newGain = 3f)
        {
            body = rb;
            sails = newSails;
            breezeDirection = breezeDir;
            breezeSpeed = breeze;
            gain = newGain;
        }

        private void Awake()
        {
            if (body == null) TryGetComponent(out body);
            phase = (GetInstanceID() & 0xFF) / 255f;
            breezeDirection.y = 0f;
            breezeDirection = breezeDirection.sqrMagnitude > 1e-6f ? breezeDirection.normalized : Vector3.forward;
        }

        private void FixedUpdate()
        {
            if (body == null || body.isKinematic || sails == null || sails.Length == 0) return;
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + 0.5f;
                // Fase B: a lo sumo 15 m (antes 35 m: los 29 juguetes quedaban despiertos con la brisa desde casi todo el mapa), medido a
                // cualquier jugador (en red el anfitrion simula tambien lo que ve otro) y, sin jugadores registrados, a la camara.
                float wake = Mathf.Min(wakeDistance, MaxWakeDistance);
                if (Core.PlayerRegistry.Count > 0) near = Core.PlayerRegistry.AnyNear(body.position, wake);
                else
                {
                    if (viewer == null && Camera.main != null) viewer = Camera.main.transform;
                    near = viewer == null || (viewer.position - body.position).sqrMagnitude < wake * wake;
                }
            }
            // Lejos solo responde si hay viento de hechizo (un chorro largo puede llegar desde mas alla de 15 m).
            if (!near && !IgnoreDistance && !AnySpellWind()) return;

            Vector3 breeze = Vector3.zero;
            if (breezeSpeed > 0f)
            {
                Vector2 b = WindCatcherMath.Breeze(Time.time, phase);
                breeze = Quaternion.Euler(0f, b.y, 0f) * breezeDirection * (breezeSpeed * b.x);
            }
            float maxForce = maxAcceleration * body.mass / sails.Length;
            float spellPeak = 0f;
            for (int i = 0; i < sails.Length; i++)
            {
                Vector3 p = transform.TransformPoint(sails[i].local);
                Vector3 spell = SpellWindAt(p);
                spellPeak = Mathf.Max(spellPeak, spell.magnitude);
                Vector3 wind = breeze + spell;
                if (wind.sqrMagnitude < 1e-4f) continue;
                Vector3 rel = wind - body.GetPointVelocity(p);
                Vector3 f = sails[i].normal.sqrMagnitude > 1e-6f
                    ? WindCatcherMath.PlateForce(rel, transform.TransformDirection(sails[i].normal).normalized, sails[i].area)
                    : WindCatcherMath.BluffForce(rel, sails[i].area);
                f = Vector3.ClampMagnitude(f * gain, maxForce);
                if (f.sqrMagnitude < 1e-8f) continue;
                if (body.IsSleeping()) body.WakeUp();
                body.AddForceAtPosition(f, p, ForceMode.Force);
            }
            LastSpellWind = spellPeak;
        }

        /// <summary>Viento (m/s) de todos los hechizos de Viento vivos en un punto, con el alcance generoso de los juguetes.</summary>
        private static bool AnySpellWind()
        {
            var fields = MagicField.Active;
            for (int i = 0; i < fields.Count; i++) if (fields[i] != null && fields[i].Element == ElementType.Wind) return true;
            return false;
        }

        public static Vector3 SpellWindAt(Vector3 point)
        {
            var fields = MagicField.Active;
            Vector3 wind = Vector3.zero;
            for (int i = 0; i < fields.Count; i++)
            {
                var f = fields[i];
                if (f == null || f.Element != ElementType.Wind) continue;
                float envelope = f.BodyEnvelope;
                if (f.HasJet)
                {
                    if (envelope <= 0f) continue;
                    Vector3 dir = f.MainDirection;
                    float c = WindCatcherMath.JetCatch(point - f.Frame.Origin, dir, f.ConeLength, f.JetRadius);
                    if (c > 0f) wind += dir * (f.WindSpeed * envelope * c);
                }
                else
                {
                    float e = f.ExposureAt(point);
                    if (e <= 0f) continue;
                    Vector3 away = point - f.Frame.Origin;
                    wind += (away.sqrMagnitude > 1e-6f ? away.normalized : f.MainDirection) * (f.WindSpeed * e);
                }
            }
            return wind;
        }
    }
}
