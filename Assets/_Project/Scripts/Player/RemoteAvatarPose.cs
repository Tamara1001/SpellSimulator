using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Anima la copia del cuerpo del vestidor de un jugador REMOTO (<see cref="PlayerAvatar.CreateRemote"/>) con lo que ya llega por red:
    /// camina según cuánto se mueve la raíz del avatar (<see cref="RemoteGaitMath"/>), los brazos siguen las manos sincronizadas con una IK
    /// de dos huesos (<see cref="VrArmMath.Elbow"/>) y la cabeza gira como la del jugador. Clase común (sin MonoBehaviour): la llama
    /// <c>Net.NetPlayer</c> en su LateUpdate. Sin allocations por cuadro y sin rayos al piso (barato para el Quest).
    /// Cuerpo (multiplayer4): el modelo cuelga de un pivote que gira en Y hacia donde mira el cuerpo. Si llega la pose del cuerpo de VR
    /// (<see cref="BodyPose"/>: cadera, columna y pecho, la escribe PlayerAvatar en la máquina del dueño), se usa tal cual; si no, el cuerpo sigue a la cabeza con un giro máximo
    /// (<see cref="RemoteGaitMath.FollowYaw"/>) y el pecho hace una parte del giro y del cabeceo de la cabeza.
    /// </summary>
    internal sealed class RemoteAvatarPose
    {
        private const float FootLift = 0.09f;
        private const float BobAmount = 0.025f;
        private const float TargetRate = 18f;
        private const float VelocityRate = 8f;

        private readonly Transform netRoot;   // raíz del avatar de red: marco de la cabeza, las manos y la pose del cuerpo
        private readonly Transform owner;     // pivote del cuerpo (hijo de netRoot): gira en Y hacia donde mira el cuerpo
        private readonly Transform pelvis;
        private readonly Vector3 pelvisRest;
        private readonly Transform spine;
        private readonly Transform chest;
        private readonly Quaternion chestRestLocal;
        private readonly Transform head;
        private readonly Quaternion headRest;
        private float bodyYaw, headYaw;
        private BodyTurnMath.State turn; // sin pose de cuerpo: la misma regla que el cuerpo local (multiplayer6)
        private bool yawStarted;
        private readonly Limb leftLeg, rightLeg;
        private readonly Limb leftArm, rightArm;

        private Vector3 lastOwnerPosition;
        private Vector3 velocity;
        private float phase;
        private bool started;
        private Vector3 leftHand, rightHand;
        private bool handsStarted;

        private RemoteAvatarPose(Dictionary<string, Transform> bones, Transform netRoot, Transform body)
        {
            this.netRoot = netRoot;
            owner = body;
            if (bones.TryGetValue("Pelvis", out pelvis))
            {
                pelvisRest = pelvis.localPosition;
            }
            bones.TryGetValue("Spine", out spine);
            if (bones.TryGetValue("Chest", out chest)) chestRestLocal = chest.localRotation;
            if (bones.TryGetValue("Head", out head)) headRest = Quaternion.Inverse(netRoot.rotation) * head.rotation;
            leftLeg = Limb.Bind(bones, "Thigh_L", "Shin_L", "Foot_L", "Sole_L", owner, -1f);
            rightLeg = Limb.Bind(bones, "Thigh_R", "Shin_R", "Foot_R", "Sole_R", owner, 1f);
            leftArm = Limb.Bind(bones, "UpperArm_L", "Forearm_L", "Hand_L", null, owner, -1f);
            rightArm = Limb.Bind(bones, "UpperArm_R", "Forearm_R", "Hand_R", null, owner, 1f);
        }

        /// <summary>
        /// Toma los reposos del rig tal como está (sin posar). Llamar después de ubicar la copia bajo <paramref name="owner"/>. Si
        /// <paramref name="owner"/> es el pivote del cuerpo (hijo de la raíz de red, sin giro propio todavía; lo arma <c>Net.NetPlayer</c>),
        /// el cuerpo gira en Y con él; la cabeza, las manos y la pose del cuerpo se leen en el marco de su padre (la raíz de red).
        /// </summary>
        internal static RemoteAvatarPose Bind(Dictionary<string, Transform> bones, Transform owner)
        {
            if (bones == null || owner == null) return null;
            return new RemoteAvatarPose(bones, owner.parent != null ? owner.parent : owner, owner);
        }

        /// <summary>
        /// Un cuadro. <paramref name="headLocal"/>: giro de la cabeza relativo a la raíz. <paramref name="leftTarget"/>/<paramref name="rightTarget"/>:
        /// muñecas (locales a la raíz). <paramref name="hideLeftHand"/>/<paramref name="hideRightHand"/>: en VR la manito de red se dibuja ahí,
        /// así que la mano del modelo se esconde.
        /// </summary>
        internal void Tick(float dt, Quaternion headLocal, Vector3 leftTarget, Vector3 rightTarget, bool hideLeftHand, bool hideRightHand, BodyPose body)
        {
            Vector3 position = owner.position;
            if (!started) { lastOwnerPosition = position; started = true; }
            velocity = RemoteGaitMath.SmoothVelocity(velocity, position - lastOwnerPosition, dt, VelocityRate);
            lastOwnerPosition = position;
            float speed = velocity.magnitude;
            float weight = RemoteGaitMath.GaitWeight(speed);
            float stride = RemoteGaitMath.Stride(speed, 1f);
            phase = RemoteGaitMath.AdvancePhase(phase, speed, dt, stride);
            // Hacia dónde mira el cuerpo: el de la pose de VR o, si no hay, siguiendo a la cabeza.
            headYaw = RemoteGaitMath.Yaw(headLocal, headYaw);
            if (!yawStarted) { bodyYaw = headYaw; yawStarted = true; }
            // Con pose: el giro del cuerpo que manda el dueño (multiplayer6, BodyTurnMath: igual que en su espejo). Sin pose: la misma regla
            // aplicada acá a la cabeza que llega.
            if (body.Valid)
            {
                bodyYaw = RemoteGaitMath.Wrap(body.BodyYaw);
                turn.BodyYaw = bodyYaw; turn.AnchorYaw = headYaw; turn.Started = true; // si se pierde la pose, sigue desde acá sin saltar
            }
            else bodyYaw = BodyTurnMath.Step(ref turn, headYaw, weight, dt);
            if (owner != netRoot) owner.localRotation = Quaternion.Euler(0f, bodyYaw, 0f);
            Quaternion frame = owner.rotation;
            Quaternion rootFrame = netRoot.rotation;
            Vector3 travel = speed > 0.05f ? velocity / speed : owner.forward;

            if (pelvis != null)
            {
                pelvis.localPosition = pelvisRest;
                if (body.Valid)
                {
                    // Mismo modelo y escala que el del dueño: los huesos van tal cual, empezando por la cadera (contrato de manos13).
                    pelvis.SetPositionAndRotation(netRoot.position + rootFrame * body.PelvisLocal, rootFrame * body.PelvisLocalRot);
                    if (spine != null) spine.rotation = rootFrame * body.SpineLocalRot;
                }
                else pelvis.position -= Vector3.up * RemoteGaitMath.PelvisBob(phase, weight, BobAmount);
            }
            if (chest != null)
            {
                if (body.Valid) chest.rotation = rootFrame * body.ChestLocalRot;
                else
                {
                    // El pecho hace una parte del giro y del cabeceo de la cabeza respecto del cuerpo (el resto, el cuello).
                    chest.localRotation = chestRestLocal;
                    float twist = Mathf.DeltaAngle(bodyYaw, headYaw) * RemoteGaitMath.ChestShare;
                    float bow = RemoteGaitMath.Pitch(headLocal) * RemoteGaitMath.ChestShare;
                    chest.rotation = Quaternion.AngleAxis(twist, Vector3.up) * Quaternion.AngleAxis(bow, frame * Vector3.right) * chest.rotation;
                }
            }
            if (leftLeg != null) leftLeg.Walk(owner, frame, travel, phase, 0, weight, stride);
            if (rightLeg != null) rightLeg.Walk(owner, frame, travel, phase, 1, weight, stride);

            float k = 1f - Mathf.Exp(-TargetRate * dt);
            if (!handsStarted) { leftHand = leftTarget; rightHand = rightTarget; handsStarted = true; }
            leftHand = Vector3.Lerp(leftHand, leftTarget, k);
            rightHand = Vector3.Lerp(rightHand, rightTarget, k);
            if (leftArm != null) leftArm.Reach(netRoot.TransformPoint(leftHand), frame, hideLeftHand);
            if (rightArm != null) rightArm.Reach(netRoot.TransformPoint(rightHand), frame, hideRightHand);

            if (head != null) head.rotation = rootFrame * headLocal * headRest;
        }

        /// <summary>Cadena de dos huesos (pierna o brazo) con sus reposos.</summary>
        private sealed class Limb
        {
            private readonly Transform upper, lower, end;
            private readonly Quaternion upperRest, lowerRest;
            private readonly Quaternion endRestInOwner;
            private readonly Vector3 soleFromEnd;
            private readonly Vector3 restSole;
            private readonly Vector3 endScale;
            private readonly float upperLength, lowerLength;
            private readonly float side;

            private Limb(Transform upper, Transform lower, Transform end, Transform sole, Transform owner, float side)
            {
                this.upper = upper;
                this.lower = lower;
                this.end = end;
                this.side = side;
                upperRest = upper.localRotation;
                lowerRest = lower.localRotation;
                endRestInOwner = Quaternion.Inverse(owner.rotation) * end.rotation;
                endScale = end.localScale;
                upperLength = Vector3.Distance(upper.position, lower.position);
                lowerLength = Vector3.Distance(lower.position, end.position);
                if (sole != null)
                {
                    soleFromEnd = Quaternion.Inverse(end.rotation) * (sole.position - end.position);
                    restSole = owner.InverseTransformPoint(sole.position);
                }
            }

            internal static Limb Bind(Dictionary<string, Transform> bones, string upper, string lower, string end, string sole, Transform owner, float side)
            {
                if (!bones.TryGetValue(upper, out Transform u) || !bones.TryGetValue(lower, out Transform l) || !bones.TryGetValue(end, out Transform e))
                    return null;
                Transform s = null;
                if (sole != null && !bones.TryGetValue(sole, out s)) return null;
                return new Limb(u, l, e, s, owner, side);
            }

            /// <summary>Pierna: la suela va a su lugar de reposo corrido por el ciclo de la marcha y el pie queda plano.</summary>
            internal void Walk(Transform owner, Quaternion frame, Vector3 travel, float phase, int index, float weight, float stride)
            {
                upper.localRotation = upperRest;
                lower.localRotation = lowerRest;
                RemoteGaitMath.FootOffset(phase, index, weight, stride, FootLift, out float along, out float lift);
                Quaternion footRotation = frame * endRestInOwner;
                Vector3 sole = owner.TransformPoint(restSole) + travel * along + Vector3.up * lift;
                Vector3 ankle = sole - footRotation * soleFromEnd;
                AvatarPoseMath.SolveLeg(upper.position, ankle, owner.forward, upperLength, lowerLength, out Vector3 knee, out Vector3 reached);
                PlayerAvatar.AimBone(upper, lower, knee);
                PlayerAvatar.AimBone(lower, end, reached);
                end.rotation = footRotation;
            }

            /// <summary>Brazo: el codo sale abajo, atrás y hacia afuera, y la muñeca va a la mano sincronizada (si no llega, el brazo queda estirado hacia ella).</summary>
            internal void Reach(Vector3 wrist, Quaternion frame, bool hideHand)
            {
                upper.localRotation = upperRest;
                lower.localRotation = lowerRest;
                Vector3 shoulder = upper.position;
                Vector3 bend = frame * new Vector3(side * 0.4f, -0.6f, -0.7f);
                Vector3 elbow = VrArmMath.Elbow(shoulder, wrist, bend, Vector3.down, upperLength, lowerLength, out _);
                PlayerAvatar.AimBone(upper, lower, elbow);
                PlayerAvatar.AimBone(lower, end, wrist);
                end.localScale = hideHand ? endScale * 0.001f : endScale;
            }
        }
    }
}
