using SpellSimulator.Casting;
using SpellSimulator.Interfaces;
using SpellSimulator.Player;
using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Un anillo de un portal (Windowway) que se gira para elegir un símbolo. Se maneja como cualquier control
    /// (<see cref="IManipulable"/>): en PC se apunta y se gira con la rueda (un símbolo por muesca), se arrastra con clic
    /// sostenido o se hace clic para avanzar uno; en VR se agarra con el grip y se arrastra la mano alrededor del centro, como
    /// una calesita. Al soltarlo encaja en el símbolo más cercano y le avisa a <see cref="PortalDials"/>.
    /// Gira sobre su Z local; el pivot es el centro del portal.
    /// </summary>
    public sealed class PortalRing : MonoBehaviour, IManipulable
    {
        private const float PcDegPerUnit = 0.35f;     // grados por unidad de delta del mouse
        private const float StickDegPerUnit = 0.6f;   // VR: stick derecho como ayuda
        private const float SnapSpeed = 420f;         // grados por segundo al encajar
        private const float ReturnSpeed = 160f;       // grados por segundo al volver al código
        private const float ClickMaxDrag = 3f;        // menos que esto entre agarrar y soltar = clic (avanza uno)

        private static readonly string HelpPc = "Rueda o arrastrar: girar el anillo";
        private static readonly string HelpVr = "Agarrar y arrastrar: girar el anillo";

        [SerializeField] private PortalDials dials;
        [SerializeField] private int ringIndex;
        [SerializeField] private int slots = 1;

        private float angle, target, speed = SnapSpeed;
        private bool held, usedWheel, wasSettled = true;
        private float dragTotal, lastPointerDeg;
        private bool hasPointer;
        private int lastSlot;
        private bool byUser;

        public int RingIndex => ringIndex;
        public int Slots => slots;
        public bool Held => held;
        /// <summary>El último giro lo hizo un jugador (no la vuelta automática al código).</summary>
        public bool MovedByUser => byUser;
        /// <summary>Quieto y encajado (sin agarrar ni animar).</summary>
        public bool Settled => !held && Mathf.Approximately(angle, target);
        /// <summary>Símbolo que queda bajo la marca (el de destino si todavía está girando solo).</summary>
        public int SelectedSlot => PortalDialMath.SelectedSlot(held ? angle : target, slots);
        public string HelpText => PlatformDetector.IsVR ? HelpVr : HelpPc;

        /// <summary>Lo llama el builder.</summary>
        public void Configure(PortalDials owner, int index, int slotCount)
        {
            dials = owner;
            ringIndex = index;
            slots = Mathf.Max(1, slotCount);
        }

        /// <summary>Lo pone en un símbolo: de golpe o girando por el camino corto.</summary>
        public void SetSlot(int slot, bool instant, bool asPlayer = false)
        {
            if (slot < 0) return;
            float goal = PortalDialMath.Nearest(angle, PortalDialMath.AngleFor(slot, slots));
            target = goal;
            byUser = asPlayer;
            speed = ReturnSpeed;
            if (instant) Apply(goal);
            lastSlot = PortalDialMath.SelectedSlot(angle, slots);
            wasSettled = !asPlayer && Settled;
        }

        public void BeginManipulation(RaycastHit hit)
        {
            held = dials == null || dials.CanTurn;
            if (!held)
            {
                Hud.Notify("portal", "El portal está abierto: los anillos no giran", 2f);
                return;
            }
            usedWheel = false;
            byUser = true;
            dragTotal = 0f;
            hasPointer = false;
            if (dials != null) dials.Touched();
        }

        public void UpdateManipulation(in ManipulationInput input)
        {
            if (!held) return;
            if (input.Wheel != 0f)
            {
                usedWheel = true;
                target = PortalDialMath.Snap(target, slots) + (input.Wheel > 0f ? 1f : -1f) * PortalDialMath.Step(slots);
                speed = SnapSpeed;
                return;
            }

            float delta = 0f;
            if (input.IsVR)
            {
                // Calesita: el ángulo del punto donde la mano apunta (o toca) el plano del anillo, alrededor del centro.
                if (PointerDeg(input.RayOrigin, input.RayDirection, out float deg))
                {
                    if (hasPointer) delta = Mathf.DeltaAngle(lastPointerDeg, deg);
                    lastPointerDeg = deg;
                    hasPointer = true;
                }
                delta += input.PointerDelta.x * StickDegPerUnit;
            }
            else
            {
                // Arrastrar a la derecha (de quien mira) lleva la parte de arriba hacia la derecha.
                float side = Vector3.Dot(input.CameraRight, transform.parent != null ? transform.parent.right : transform.right) < 0f ? 1f : -1f;
                delta = input.PointerDelta.x * PcDegPerUnit * side;
            }
            if (delta == 0f) return;
            dragTotal += Mathf.Abs(delta);
            Apply(angle + delta);
            target = angle;
        }

        public void EndManipulation()
        {
            if (!held) return;
            held = false;
            float step = PortalDialMath.Step(slots);
            if (!usedWheel && dragTotal < ClickMaxDrag && !PlatformDetector.IsVR)
                target = PortalDialMath.Snap(angle, slots) + step;   // clic: un símbolo
            else if (!usedWheel)
                target = PortalDialMath.Snap(angle, slots);
            speed = SnapSpeed;
            wasSettled = false;
        }

        private void Awake()
        {
            angle = target = transform.localEulerAngles.z;
            lastSlot = PortalDialMath.SelectedSlot(angle, slots);
        }

        private bool PointerDeg(Vector3 origin, Vector3 dir, out float deg)
        {
            deg = 0f;
            Transform frame = transform.parent != null ? transform.parent : transform;
            Vector3 center = transform.position;
            Vector3 normal = frame.forward;
            Vector3 point;
            float denom = Vector3.Dot(dir, normal);
            float dist = Vector3.Dot(center - origin, normal);
            if (Mathf.Abs(dist) < 0.25f) point = origin;                 // la mano está sobre el anillo: vale su posición
            else if (Mathf.Abs(denom) > 1e-4f) point = origin + dir * (dist / denom);
            else return false;
            Vector3 local = frame.InverseTransformVector(point - center);
            if (local.x * local.x + local.y * local.y < 0.04f) return false; // muy cerca del centro: el ángulo no sirve
            deg = Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg;
            return true;
        }

        private void Update()
        {
            if (held || Mathf.Approximately(angle, target))
            {
                if (!held && !wasSettled)
                {
                    wasSettled = true;
                    if (dials != null) dials.RingSettled(this);
                }
                return;
            }
            Apply(Mathf.MoveTowards(angle, target, speed * Time.deltaTime));
        }

        private void Apply(float deg)
        {
            angle = deg;
            if (angle > 3600f || angle < -3600f)
            {
                float wrap = Mathf.Repeat(angle, 360f) - angle;
                angle += wrap;
                target += wrap;
            }
            transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            int slot = PortalDialMath.SelectedSlot(angle, slots);
            if (slot != lastSlot)
            {
                lastSlot = slot;
                if (held) Haptics.Pulse(HandType.Right, 0.25f, 0.03f);   // muesca
            }
        }
    }
}
