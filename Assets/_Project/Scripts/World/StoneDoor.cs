using SpellSimulator.World.Map;
using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// pisos24 (Tamara, 2026-12-09): puerta de la bajada del piso de dibujo de la torre-tutorial. Todo es fisica:
    /// <list type="bullet">
    /// <item>la hoja es un Rigidbody con un HingeJoint de eje vertical anclado al muro; el origen del objeto es la bisagra y la hoja va por su -X local;</item>
    /// <item>trabada, los limites del joint le dejan <see cref="StoneDoorRules.LatchedPlay"/> grados de juego: si el jugador la agarra (Movable) o la
    /// empuja con la mano se mueve un poquito y no se abre;</item>
    /// <item>la traba (un pasador del lado de atras, donde el jugador no llega) se suelta solo con un golpe fuerte de la piedra
    /// (<see cref="StoneDoorRules.Breaks"/>, en OnCollisionEnter): el pasador cae al piso con fisica y la bisagra queda libre;</item>
    /// <item>suelta, la abre la piedra o el jugador.</item>
    /// </list>
    /// La rearma <see cref="TowerTutorial.Begin"/>; fuera del tutorial la deja abierta <see cref="TutorialFloorGuide"/>. Sin allocations por cuadro.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(HingeJoint))]
    public class StoneDoor : MonoBehaviour
    {
        [SerializeField, Tooltip("Pasador de la traba (hijo de la hoja, del lado de atras): al soltarse cae con fisica.")] private Transform bolt;

        private Rigidbody body;
        private HingeJoint hinge;
        private Rigidbody boltBody;
        private Collider boltCollider;
        private Transform boltParent;
        private Vector3 home, boltLocalPos;
        private Quaternion homeRotation, boltLocalRot;
        private bool latched = true, initialized;

        /// <summary>Con la traba puesta.</summary>
        public bool Latched => latched;
        /// <summary>Giro actual de la hoja (°) respecto de cerrada.</summary>
        public float Angle => hinge != null ? hinge.angle : 0f;
        /// <summary>Tope actual de la bisagra (°, simetrico).</summary>
        public float Limit => hinge != null && hinge.useLimits ? hinge.limits.max : 0f;
        /// <summary>Veces que se solto la traba (para el smoke).</summary>
        public int Releases { get; private set; }
        /// <summary>Pasador de la traba.</summary>
        public Transform Bolt => bolt;

        /// <summary>Lo llama el generador del mapa (MapTutorial).</summary>
        public void Configure(Transform latchBolt) => bolt = latchBolt;

        private void Awake() => Init();

        private void Init()
        {
            if (initialized) return;
            initialized = true;
            body = GetComponent<Rigidbody>();
            hinge = GetComponent<HingeJoint>();
            home = transform.position;
            homeRotation = transform.rotation;
            if (bolt != null)
            {
                boltParent = bolt.parent;
                boltLocalPos = bolt.localPosition;
                boltLocalRot = bolt.localRotation;
                boltCollider = bolt.GetComponent<Collider>();
                if (boltCollider != null) boltCollider.enabled = false;   // mientras traba no es parte de la hoja: los golpes van a la hoja
            }
            SetLimit();
        }

        private void SetLimit()
        {
            float limit = StoneDoorRules.Limit(latched);
            hinge.useLimits = true;
            hinge.limits = new JointLimits { min = -limit, max = limit, bounciness = 0f };
        }

        private void OnCollisionEnter(Collision c)
        {
            if (!latched) return;
            Rigidbody other = c.rigidbody;
            if (other == null) return;   // el jugador (CharacterController) y lo estatico no tienen cuerpo
            Hit(c.impulse.magnitude, c.relativeVelocity.magnitude, other.mass, other.isKinematic, other.worldCenterOfMass);
        }

        /// <summary>
        /// Un golpe contra la hoja (lo llama OnCollisionEnter y el smoke). Si alcanza (<see cref="StoneDoorRules.Breaks"/>) suelta la traba y la
        /// hoja sigue el empujon alejandose de <paramref name="from"/>. True si la solto.
        /// </summary>
        public bool Hit(float impulse, float relativeSpeed, float otherMass, bool otherKinematic, Vector3 from)
        {
            Init();
            if (!latched || !StoneDoorRules.Breaks(impulse, relativeSpeed, otherMass, otherKinematic)) return false;
            Unlatch();
            float side = Vector3.Dot(from - transform.position, transform.forward);
            body.angularVelocity = Vector3.up * (StoneDoorRules.KickSign(side) * StoneDoorRules.KickSpeed);
            Debug.Log($"[Tutorial] la piedra golpeo la puerta ({impulse:F0} N·s, {otherMass:F0} kg, {relativeSpeed:F1} m/s): se suelta la traba", this);
            return true;
        }

        /// <summary>Fuera del tutorial: sin traba y abierta hacia la bajada (no tapa el paso).</summary>
        public void ReleaseOpen()
        {
            Init();
            if (latched) Unlatch();
            Quaternion open = homeRotation * Quaternion.Euler(0f, -StoneDoorRules.RestOpen, 0f);
            transform.SetPositionAndRotation(home, open);
            body.position = home;
            body.rotation = open;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        private void Unlatch()
        {
            latched = false;
            Releases++;
            SetLimit();
            if (bolt == null) return;
            // El pasador cae con fisica (se crea su cuerpo una sola vez; el rearme lo vuelve cinematico).
            bolt.SetParent(transform.parent, true);
            if (boltBody == null)
            {
                boltBody = bolt.GetComponent<Rigidbody>();
                if (boltBody == null) boltBody = bolt.gameObject.AddComponent<Rigidbody>();
                boltBody.mass = 1.5f;
                boltBody.interpolation = RigidbodyInterpolation.Interpolate;
            }
            boltBody.isKinematic = false;
            boltBody.useGravity = true;
            if (boltCollider != null) boltCollider.enabled = true;
        }

        /// <summary>Vuelve a cerrarla y trabarla (rearme del tutorial).</summary>
        public void Rearm()
        {
            Init();
            latched = true;
            transform.SetPositionAndRotation(home, homeRotation);
            body.position = home;
            body.rotation = homeRotation;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            SetLimit();
            if (bolt != null)
            {
                if (boltBody != null)
                {
                    boltBody.linearVelocity = Vector3.zero;
                    boltBody.angularVelocity = Vector3.zero;
                    boltBody.isKinematic = true;
                    boltBody.useGravity = false;
                }
                if (boltCollider != null) boltCollider.enabled = false;
                bolt.SetParent(boltParent, false);
                bolt.localPosition = boltLocalPos;
                bolt.localRotation = boltLocalRot;
            }
            Physics.SyncTransforms();
        }
    }
}
