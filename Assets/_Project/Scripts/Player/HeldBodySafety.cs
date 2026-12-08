using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Lo que se lleva PEGADO a la mano no choca con nada (KI-176). Antes, los colliders hijos de un lienzo o una losa
    /// (el objeto solo volvia trigger el collider de su raiz) quedaban solidos y cinematicos, movidos a saltos por la mano:
    /// empujaban con masa infinita al jugador y a lo que tocaban, que salia volando. Mientras se sostiene, todos los colliders
    /// del objeto pasan a trigger (el rayo y la punta de la pluma SI detectan triggers) y se ignoran contra los del jugador.
    /// Al soltar se devuelven los estados de trigger (despues el objeto aplica los suyos en OnDrop) y el choque contra el
    /// jugador sigue ignorado hasta que el objeto se separa del cuerpo (o pasan <see cref="GraceSeconds"/>): si no, al soltarlo
    /// encimado a la capsula, la depenetracion lo disparaba. Lo que sigue a la mano por fisica (cajas) no se toca.
    /// Sin allocations por cuadro: los arreglos se arman al agarrar.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HeldBodySafety : MonoBehaviour
    {
        /// <summary>Tope (s) del periodo sin choque contra el jugador despues de soltar.</summary>
        public const float GraceSeconds = 2f;
        private const float SeparationMargin = 0.05f;

        private Collider[] colliders;
        private bool[] wasTrigger;
        private Collider[] playerColliders;
        private bool holding;
        private float releasedAt;

        /// <summary>True mientras esta en la mano.</summary>
        public bool Holding => holding;
        /// <summary>True mientras el choque con el jugador sigue ignorado (en la mano o recien soltado).</summary>
        public bool IgnoringPlayer => playerColliders != null;

        /// <summary>
        /// Llamar DESPUES de <c>OnInteract</c>: si el objeto quedo cinematico (pegado a la mano), todos sus colliders pasan a trigger
        /// y se ignoran contra los del jugador. Devuelve el componente (null si no aplica).
        /// </summary>
        public static HeldBodySafety BeginHold(GameObject item, Transform playerRoot)
        {
            if (item == null) return null;
            Rigidbody rb = item.GetComponentInParent<Rigidbody>();
            if (rb != null && !rb.isKinematic) return null; // sigue a la mano por fisica: choca a proposito
            if (!item.TryGetComponent(out HeldBodySafety safety)) safety = item.AddComponent<HeldBodySafety>();
            safety.Begin(playerRoot);
            return safety;
        }

        /// <summary>Llamar ANTES de <c>OnDrop</c>: devuelve los triggers y deja el periodo de gracia contra el jugador.</summary>
        public static void EndHold(GameObject item)
        {
            if (item != null && item.TryGetComponent(out HeldBodySafety safety)) safety.End();
        }

        /// <summary>
        /// Llamar DESPUES de <c>OnDrop</c> para lo que se suelta desde la mano principal (herramientas, estampas): el objeto ya
        /// prendio su collider, muchas veces adentro de la capsula del jugador, y la depenetracion lo disparaba (matriz de agarre).
        /// No toca los triggers: solo ignora el choque contra el jugador hasta que se separa (o pasan <see cref="GraceSeconds"/>).
        /// </summary>
        public static HeldBodySafety ReleaseGrace(GameObject item, Transform playerRoot)
        {
            if (item == null || playerRoot == null) return null;
            if (!item.TryGetComponent(out HeldBodySafety safety)) safety = item.AddComponent<HeldBodySafety>();
            safety.Begin(playerRoot, false);
            safety.End();
            return safety;
        }

        private void Begin(Transform playerRoot, bool makeTriggers = true)
        {
            SetIgnore(false);
            colliders = GetComponentsInChildren<Collider>(true);
            wasTrigger = new bool[colliders.Length];
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider c = colliders[i];
                wasTrigger[i] = c.isTrigger;
                // Un MeshCollider no convexo no puede ser trigger: ese solo se ignora contra el jugador.
                if (!makeTriggers || (c is MeshCollider mesh && !mesh.convex)) continue;
                c.isTrigger = true;
            }
            playerColliders = null;
            if (playerRoot != null)
            {
                Collider[] all = playerRoot.GetComponentsInChildren<Collider>(true);
                int count = 0;
                for (int i = 0; i < all.Length; i++) if (Usable(all[i])) count++;
                playerColliders = new Collider[count];
                count = 0;
                for (int i = 0; i < all.Length; i++) if (Usable(all[i])) playerColliders[count++] = all[i];
            }
            SetIgnore(true);
            holding = true;
            enabled = true;
        }

        private void End()
        {
            if (!holding) return;
            holding = false;
            for (int i = 0; i < colliders.Length; i++)
                if (colliders[i] != null) colliders[i].isTrigger = wasTrigger[i];
            releasedAt = Time.time;
        }

        private void FixedUpdate()
        {
            if (holding || playerColliders == null) return;
            if (Time.time - releasedAt < GraceSeconds && OverlapsPlayer()) return;
            SetIgnore(false);
            playerColliders = null;
            enabled = false;
        }

        private bool OverlapsPlayer()
        {
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider mine = colliders[i];
                if (mine == null || !mine.enabled) continue;
                Bounds b = mine.bounds;
                b.Expand(SeparationMargin * 2f);
                for (int j = 0; j < playerColliders.Length; j++)
                {
                    Collider theirs = playerColliders[j];
                    if (theirs != null && theirs.enabled && !theirs.isTrigger && b.Intersects(theirs.bounds)) return true;
                }
            }
            return false;
        }

        /// <summary>Collider del jugador que cuenta: activo, solido y que no sea parte de este objeto.</summary>
        private bool Usable(Collider c) =>
            c != null && c.enabled && c.gameObject.activeInHierarchy && !c.isTrigger && !c.transform.IsChildOf(transform);

        private void SetIgnore(bool ignore)
        {
            if (colliders == null || playerColliders == null) return;
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] == null || !colliders[i].enabled || !colliders[i].gameObject.activeInHierarchy) continue;
                for (int j = 0; j < playerColliders.Length; j++)
                    if (playerColliders[j] != null) Physics.IgnoreCollision(colliders[i], playerColliders[j], ignore);
            }
        }

        private void OnDisable()
        {
            // Desactivado en la mano (guardado, reinicio): sin choques fantasma pendientes.
            if (!holding && playerColliders != null) { SetIgnore(false); playerColliders = null; }
        }
    }
}
