using UnityEngine;
using SpellSimulator.Reactions;

namespace SpellSimulator.World
{
    /// <summary>
    /// Molino del campo de viento (KI-204, juguete): el rotor cuelga de una junta que lo deja girar sobre su eje y correrse un poco a lo
    /// largo de el con un resorte. El viento de un hechizo (<c>MagicField</c>) lo empuja; ese corrimiento se vuelve par de giro, como las
    /// palas inclinadas de un molino de verdad. Al girar enrolla la soga y sube el balde; quieto, el balde baja solo. El reinicio lo para.
    /// </summary>
    [DisallowMultipleComponent]
    public class Windmill : MonoBehaviour
    {
        [SerializeField] private Rigidbody rotor;
        [SerializeField, Tooltip("Eje del rotor (local de este objeto), hacia donde mira la cara de las palas.")] private Vector3 axleLocal = Vector3.forward;
        // fisica-t3fix2: con 400 N·m/m el smoke daba 0,8 rad/s y el balde no sube hasta ~1 rad/s. Campo renombrado (el 400 guardado en la
        // escena no lo pisa): 10 veces mas par. El tope de giro es el de Unity (maxAngularVelocity = 7 rad/s): nunca se dispara.
        [SerializeField, Tooltip("Par (N·m) por metro de corrimiento del rotor.")] private float spinTorquePerMeter = 4000f;
        [SerializeField] private float deadZone = 0.004f;
        [SerializeField] private Transform bucket;
        [SerializeField, Tooltip("Soga: caja fina, de alto 1, entre el tambor y el balde.")] private Transform rope;
        [SerializeField, Tooltip("Punto del tambor (local) del que cuelga la soga.")] private Vector3 drumLocal;
        [SerializeField] private float drumRadius = 0.12f, fallSpeed = 0.25f, bucketTravel = 2.2f;

        private Vector3 restLocal, bucketBottomLocal;
        private float bucketHeight;
        private bool ready;

        public float BucketHeightNow => bucketHeight;
        public float RotorSpeed => rotor != null ? Vector3.Dot(rotor.angularVelocity, transform.TransformDirection(axleLocal)) : 0f;

        private void Start()
        {
            if (rotor == null) return;
            if (rotor.TryGetComponent(out ConfigurableJoint axle)) CenterAxle(axle, rotor.position);   // fisica21b: escenas de antes del arreglo
            restLocal = transform.InverseTransformPoint(rotor.position);
            if (bucket != null) bucketBottomLocal = bucket.localPosition;
            ready = true;
        }

        /// <summary>
        /// fisica21b (KI-204, «giro max 0,0 rad/s, balde 0,00 m»): pone el ancla de la junta del rotor en su eje. Unity le da a una junta
        /// nueva un ancla que no es el centro del cuerpo ((0; 0,90; 0) en el rotor) y MapWindToys no la corregia: el rotor giraba alrededor
        /// de un punto 0,9 m arriba del cubo (el cubo se corria hasta 1,8 m), las palas barrian el suelo y el poste y se trababa, segun
        /// como hubiera quedado del giro anterior. Con el ancla en el eje el cubo no se corre y el empuje del smoke lo lleva al tope de
        /// giro de Unity. Arregla las escenas armadas antes del parche sin regenerar el mapa. Devuelve true si cambio algo.
        /// </summary>
        public static bool CenterAxle(ConfigurableJoint joint, Vector3 rotorWorld)
        {
            if (joint == null || joint.anchor == Vector3.zero) return false;
            joint.autoConfigureConnectedAnchor = false;
            joint.anchor = Vector3.zero;
            // Sin cuerpo conectado el ancla conectada va en coordenadas de mundo; con cuerpo, en las de ese cuerpo.
            joint.connectedAnchor = joint.connectedBody != null ? joint.connectedBody.transform.InverseTransformPoint(rotorWorld) : rotorWorld;
            return true;
        }

        private void OnEnable() => MagicWorld.WorldReset += Stop;
        private void OnDisable() => MagicWorld.WorldReset -= Stop;

        private void FixedUpdate()
        {
            if (!ready) return;
            Vector3 axle = transform.TransformDirection(axleLocal);
            float push = Vector3.Dot(rotor.position - transform.TransformPoint(restLocal), axle);
            float torque = WindToysMath.RotorTorque(push, spinTorquePerMeter, deadZone);
            if (torque > 0f) rotor.AddTorque(axle * torque, ForceMode.Force);
        }

        private void LateUpdate()
        {
            if (!ready || bucket == null) return;
            bucketHeight = WindToysMath.BucketHeight(bucketHeight, RotorSpeed, drumRadius, fallSpeed, bucketTravel, Time.deltaTime);
            bucket.localPosition = bucketBottomLocal + Vector3.up * bucketHeight;
            if (rope != null)
            {
                Vector3 top = drumLocal, bottom = bucket.localPosition + Vector3.up * 0.3f;
                rope.localPosition = (top + bottom) * 0.5f;
                rope.localScale = new Vector3(1f, Mathf.Max(0.01f, top.y - bottom.y), 1f);
            }
        }

        /// <summary>
        /// Para el rotor y baja el balde (reinicio del mundo). fisica-ki216 (KI-216): tambien devuelve el rotor a su lugar sobre el eje. Antes
        /// quedaba corrido por el ultimo empuje del viento y, con el par de t3fix2 (4000 N·m/m), ese corrimiento lo volvia a hacer girar en
        /// los pasos de fisica siguientes: el balde subia otra vez antes de que nadie lo mirara.
        /// </summary>
        public void Stop()
        {
            if (rotor != null)
            {
                rotor.angularVelocity = Vector3.zero;
                rotor.linearVelocity = Vector3.zero;
                if (ready)
                {
                    Vector3 rest = transform.TransformPoint(restLocal);
                    rotor.position = rest;
                    rotor.transform.position = rest;
                }
            }
            bucketHeight = 0f;
            if (ready && bucket != null) bucket.localPosition = bucketBottomLocal;
        }
    }
}
