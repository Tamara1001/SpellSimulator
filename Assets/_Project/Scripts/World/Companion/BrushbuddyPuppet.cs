using UnityEngine;

namespace SpellSimulator.World.Companion
{
    /// <summary>
    /// Copia del Brushbuddy de OTRO jugador en red (la arma <see cref="BrushbuddySpawner.SpawnPuppet"/>; la mueve <c>Net.NetPlayer</c>). No piensa
    /// ni tiene física: sigue lo que manda el dueño (posición, giro, estado, si lo miran) con interpolación, y <see cref="BrushbuddyRig"/> lo anima
    /// igual que al local: gatea, mira a SU jugador, se sacude, patalea en el aire. Los festejos y sustos llegan como contadores y se repiten acá.
    /// Sin allocations por cuadro.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BrushbuddyPuppet : MonoBehaviour, IBuddyMotion
    {
        private const float FollowRate = 12f;
        private const float SnapDistance = 3f;
        private const int MaxReactionsPerUpdate = 2;

        private Vector3 targetPosition;
        private Quaternion targetRotation = Quaternion.identity;
        private bool hasTarget, countersSeen;
        private byte celebrations, startles;
        private Transform playerRoot, playerHead;
        private BrushbuddyRig rig;

        public BuddyState State { get; private set; } = BuddyState.Idle;
        public float TimeInState { get; private set; }
        public float GroundSpeed { get; private set; }
        public Vector3 LookTarget => playerHead != null ? playerHead.position : (playerRoot != null ? playerRoot.position : Vector3.zero);
        public bool PlayerLooking { get; private set; }
        public float DistanceToPlayer
        {
            get
            {
                if (playerRoot == null) return float.PositiveInfinity;
                Vector3 d = playerRoot.position - transform.position;
                d.y = 0f;
                return d.magnitude;
            }
        }
        public float PlayerStillTime { get; private set; }

        private void Awake() => rig = GetComponent<BrushbuddyRig>();

        /// <summary>De quién es: la raíz y la cabeza del avatar remoto de su jugador (para mirarlo y medir la distancia).</summary>
        public void SetOwner(Transform root, Transform head)
        {
            playerRoot = root;
            playerHead = head;
        }

        /// <summary>Lo último que mandó el dueño. Los contadores disparan un festejo / susto por cada uno nuevo.</summary>
        public void SetTarget(Vector3 position, Quaternion rotation, BuddyState state, float groundSpeed, float playerStill, bool looking,
                              byte celebrationCount, byte startleCount)
        {
            targetPosition = position;
            targetRotation = rotation;
            if (!hasTarget || (transform.position - position).sqrMagnitude > SnapDistance * SnapDistance)
                transform.SetPositionAndRotation(position, rotation); // primera vez o reapareció junto a su jugador: sin deslizarse
            hasTarget = true;
            if (state != State) { State = state; TimeInState = 0f; }
            GroundSpeed = groundSpeed;
            PlayerStillTime = playerStill;
            PlayerLooking = looking;
            if (rig == null) rig = GetComponent<BrushbuddyRig>();
            if (countersSeen && rig != null)
            {
                int cheer = Mathf.Min((byte)(celebrationCount - celebrations), MaxReactionsPerUpdate);
                int fright = Mathf.Min((byte)(startleCount - startles), MaxReactionsPerUpdate);
                if (cheer > 0) rig.Celebrate();
                if (fright > 0) rig.Startle();
            }
            celebrations = celebrationCount;
            startles = startleCount;
            countersSeen = true;
        }

        /// <summary>Aspecto de su jugador (el sombrerito): se lo pasa a lo que implemente <see cref="IBuddyLook"/> en el gusano.</summary>
        public void ApplyLook(int[] look)
        {
            if (look == null) return;
            var looks = GetComponentsInChildren<IBuddyLook>(true); // solo cuando cambia el aspecto, no por cuadro
            for (int i = 0; i < looks.Length; i++) looks[i].ApplyLook(look);
        }

        private void Update()
        {
            TimeInState += Time.deltaTime;
            if (!hasTarget) return;
            float k = 1f - Mathf.Exp(-FollowRate * Time.deltaTime);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, targetPosition, k), Quaternion.Slerp(transform.rotation, targetRotation, k));
        }
    }
}
