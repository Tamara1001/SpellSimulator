using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Net
{
    /// <summary>
    /// Solo en el ANFITRIÓN, en el avatar de cada jugador remoto: una cápsula de disparo (trigger) del tamaño del jugador. Cuando un objeto
    /// que simula el anfitrión entra rápido, se lo avisa a <see cref="NetContact"/>, que decide el golpe una sola vez y se lo manda a la víctima.
    /// Es trigger para no desviar los objetos en la copia del anfitrión (la víctima, en su máquina, choca con su cuerpo real). No cuenta lo
    /// que sostiene ese mismo jugador ni lo que acaba de soltar (si no, cada tiro le pegaría al que lo tira).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NetPlayerContact : MonoBehaviour
    {
        /// <summary>Segundos después de soltar algo en los que ese objeto no golpea a quien lo soltó.</summary>
        public const float OwnThrowGrace = 0.6f;

        private NetPlayer player;

        /// <summary>Capa «Ignore Raycast»: la cápsula no corta los rayos de agarrar, apuntar ni de los hechizos del anfitrión.</summary>
        private const int IgnoreRaycastLayer = 2;

        /// <summary>
        /// Arma la cápsula en el avatar remoto (raíz = centro del cuerpo, como la cápsula local del jugador): un hijo en la capa que ignoran los
        /// rayos y un cuerpo cinemático en la raíz (los avisos de trigger llegan a la raíz).
        /// </summary>
        public static NetPlayerContact Mount(NetPlayer owner)
        {
            GameObject go = owner.gameObject;
            var child = new GameObject("Contacto");
            child.layer = IgnoreRaycastLayer;
            child.transform.SetParent(go.transform, false);
            var capsule = child.AddComponent<CapsuleCollider>();
            capsule.isTrigger = true;
            capsule.direction = 1;
            capsule.radius = PlayerContactMath.BodyRadius;
            capsule.height = PlayerContactMath.BodyHalfHeight * 2f;
            capsule.center = Vector3.zero;
            if (!go.TryGetComponent(out Rigidbody rb)) rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            var contact = go.AddComponent<NetPlayerContact>();
            contact.player = owner;
            return contact;
        }

        private void OnTriggerEnter(Collider other) => Check(other);

        /// <summary>
        /// fisica31: también mientras está adentro. Lo tirado a quemarropa entra a la cápsula todavía agarrado (cinemático) y el aviso de entrada
        /// ya no se repite al soltarlo. El enfriamiento por objeto evita que cuente dos veces.
        /// </summary>
        private void OnTriggerStay(Collider other) => Check(other);

        private void Check(Collider other)
        {
            NetContact contact = NetContact.Active;
            if (contact == null || player == null || !player.IsSpawned) return;
            Rigidbody rb = other.attachedRigidbody;
            if (rb == null || rb.isKinematic || rb.transform == transform) return;
            if (rb.linearVelocity.sqrMagnitude < PlayerContactMath.ObjectMinSpeed * PlayerContactMath.ObjectMinSpeed) return;
            // opt-faseB-fisica2: los escombros atraviesan al jugador real (capa Player), así que tampoco le pegan a su copia en el anfitrión.
            int debris = Reactions.DebrisLayer.Layer;
            if (debris >= 0 && rb.gameObject.layer == debris) return;
            if (rb.GetComponentInParent<PlayerMovement>() != null || rb.GetComponentInParent<NetPlayer>() != null) return;
            if (rb.GetComponent<World.Companion.Brushbuddy>() != null) return; // el gusano volando no es un proyectil
            int victim = (int)player.OwnerClientId;
            NetBody body = rb.GetComponent<NetBody>();
            if (body != null && (body.HeldBy == victim || (body.LastHolder == victim && Time.time - body.ReleasedAt < OwnThrowGrace))) return;
            Vector3 velocity = rb.linearVelocity;
            Vector3 toward = transform.position - rb.worldCenterOfMass;
            if (Vector3.Dot(velocity, toward) <= 0f) return; // se aleja: no es un golpe
            toward.y = 0f;
            if (toward.sqrMagnitude < 1e-4f) toward = velocity;
            ulong source = body != null ? body.Id : (ulong)(uint)rb.GetInstanceID();
            contact.ServerObjectHit(player.OwnerClientId, velocity, rb.mass, toward, source);
        }
    }
}
