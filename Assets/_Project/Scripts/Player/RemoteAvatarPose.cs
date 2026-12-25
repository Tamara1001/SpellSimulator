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
    /// multiplayer22 (IK de cuerpo completo liviano, <see cref="FullBodyIkMath"/>): sin pose de cuerpo, el torso sigue a la cabeza con retardo
    /// (columna y pecho); con pose, el torso ya viene del dueño. Cada brazo va a su mano con un peso: en VR siempre; en PC solo si esa mano
    /// sostiene algo (si no, cuelga y se balancea con la marcha). Las muñecas ya llegan interpoladas por el búfer de red: no se suavizan otra vez.
    /// </summary>
    internal sealed class RemoteAvatarPose
    {
        private const float FootLift = 0.09f;
        private const float BobAmount = 0.025f;
        private const float VelocityRate = 8f;

        private readonly Transform netRoot;   // raíz del avatar de red: marco de la cabeza, las manos y la pose del cuerpo
        private readonly Transform owner;     // pivote del cuerpo (hijo de netRoot): gira en Y hacia donde mira el cuerpo
        private readonly Transform pelvis;
        private readonly Vector3 pelvisRest;
        private readonly Transform spine;
        private readonly Quaternion spineRestLocal;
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
        private FullBodyIkMath.Torso torso;
        private float leftReach = 1f, rightReach = 1f;
        // brazos25: palma de cada mano de VR (local a la raíz de red; cero = sin dato) y altura de los ojos calibrada (largo del brazo).
        private Vector3 leftPalm, rightPalm;
        private float eyeHeight;
        private float armScale = 1f;

        /// <summary>brazos25: cuánto se alargan los brazos (calibrados a la altura del jugador remoto en VR; 1 en PC). Las manitos lo siguen.</summary>
        internal float ArmScale => armScale;

        /// <summary>brazos25: largo del antebrazo del modelo (m del mundo), para la mano del cuerpo. 0 si no hay brazos.</summary>
        internal float ForearmLength => leftArm != null ? leftArm.LowerLength : 0f;

        private RemoteAvatarPose(Dictionary<string, Transform> bones, Transform netRoot, Transform body)
        {
            this.netRoot = netRoot;
            owner = body;
            if (bones.TryGetValue("Pelvis", out pelvis))
            {
                pelvisRest = pelvis.localPosition;
            }
            if (bones.TryGetValue("Spine", out spine)) spineRestLocal = spine.localRotation;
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
        /// brazos25: datos de VR del cuadro, antes de <see cref="Tick"/>. <paramref name="headHeight"/>: altura de la cabeza sobre la raíz de red
        /// (se le suma lo que los pies del modelo quedan por debajo de ella: la raíz está en el medio de la cápsula). <paramref name="vr"/>: si alguna mano es de VR (solo entonces se calibra el largo del brazo). Palmas: hacia dónde miran, locales
        /// a la raíz de red (cero = sin dato: mano de PC o sin rastreo).
        /// </summary>
        internal void SetVrHands(float headHeight, bool vr, Vector3 leftPalmLocal, Vector3 rightPalmLocal, float dt)
        {
            leftPalm = leftPalmLocal;
            rightPalm = rightPalmLocal;
            if (!vr || leftArm == null) { armScale = 1f; return; }
            float feet = leftLeg != null ? leftLeg.RestSoleY : 0f;
            eyeHeight = FullBodyIkMath.TrackEyeHeight(eyeHeight, headHeight - feet, dt);
            armScale = FullBodyIkMath.ArmScale(eyeHeight, leftArm.UpperLength + leftArm.LowerLength);
        }

        /// <summary>
        /// Un cuadro. <paramref name="headLocal"/>: giro de la cabeza relativo a la raíz. <paramref name="leftTarget"/>/<paramref name="rightTarget"/>:
        /// muñecas (locales a la raíz). <paramref name="hideLeftHand"/>/<paramref name="hideRightHand"/>: en VR la manito de red se dibuja ahí,
        /// así que la mano del modelo se esconde. <paramref name="reachLeft"/>/<paramref name="reachRight"/>: si el brazo va a esa mano (VR, o PC
        /// sosteniendo algo) o cuelga suelto.
        /// </summary>
        internal void Tick(float dt, Quaternion headLocal, Vector3 leftTarget, Vector3 rightTarget, bool hideLeftHand, bool hideRightHand, BodyPose body,
                           bool reachLeft = true, bool reachRight = true)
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
                    // El torso hace una parte del giro y del cabeceo de la cabeza respecto del cuerpo, con retardo (multiplayer22): la columna una
                    // parte y el pecho el resto (el cuello, lo que falta).
                    chest.localRotation = chestRestLocal;
                    // La columna también parte del reposo: si no, el giro y el cabeceo se sumaban cuadro a cuadro y el cuerpo terminaba
                    // dando vueltas y encorvado (visto en los actores del trailer).
                    if (spine != null) spine.localRotation = spineRestLocal;
                    FullBodyIkMath.StepTorso(ref torso, Mathf.DeltaAngle(bodyYaw, headYaw), RemoteGaitMath.Pitch(headLocal), dt);
                    float spineShare = FullBodyIkMath.SpineShare, chestShare = 1f - spineShare;
                    Vector3 right = frame * Vector3.right;
                    if (spine != null)
                    {
                        spine.rotation = Quaternion.AngleAxis(torso.Twist * spineShare, Vector3.up) * Quaternion.AngleAxis(torso.Bow * spineShare, right) * spine.rotation;
                        right = Quaternion.AngleAxis(torso.Twist * spineShare, Vector3.up) * right;
                    }
                    else chestShare = 1f;
                    chest.rotation = Quaternion.AngleAxis(torso.Twist * chestShare, Vector3.up) * Quaternion.AngleAxis(torso.Bow * chestShare, right) * chest.rotation;
                }
            }
            if (leftLeg != null) leftLeg.Walk(owner, frame, travel, phase, 0, weight, stride);
            if (rightLeg != null) rightLeg.Walk(owner, frame, travel, phase, 1, weight, stride);

            // Brazos: de colgar suelto (con el balanceo de la marcha) a la mano, con peso; la mano ya llega interpolada (búfer de red).
            leftReach = FullBodyIkMath.StepReach(leftReach, reachLeft, dt);
            rightReach = FullBodyIkMath.StepReach(rightReach, reachRight, dt);
            float swing = Mathf.Sin(phase) * weight;
            // brazos25: largo calibrado, codo según la mano y su palma, y el brazo llega siempre a la muñeca.
            if (leftArm != null) leftArm.Reach(leftArm.Blend(netRoot.TransformPoint(leftTarget), leftReach, frame, swing), frame, hideLeftHand,
                Mathf.Lerp(1f, armScale, FullBodyIkMath.Ease(leftReach)), rootFrame * leftPalm * FullBodyIkMath.Ease(leftReach));
            if (rightArm != null) rightArm.Reach(rightArm.Blend(netRoot.TransformPoint(rightTarget), rightReach, frame, swing), frame, hideRightHand,
                Mathf.Lerp(1f, armScale, FullBodyIkMath.Ease(rightReach)), rootFrame * rightPalm * FullBodyIkMath.Ease(rightReach));

            if (head != null) head.rotation = rootFrame * headLocal * headRest;
        }

        /// <summary>Cadena de dos huesos (pierna o brazo) con sus reposos.</summary>
        /// <summary>fisica31: codo y muñeca (mundo) de un brazo como se ven ahora. False si falta el brazo.</summary>
        internal bool TryGetForearm(bool right, out Vector3 elbow, out Vector3 wrist)
        {
            Limb arm = right ? rightArm : leftArm;
            elbow = arm != null ? arm.Middle : Vector3.zero;
            wrist = arm != null ? arm.Tip : Vector3.zero;
            return arm != null;
        }

        private sealed class Limb
        {
            private readonly Transform upper, lower, end;
            private readonly Quaternion upperRest, lowerRest;
            private readonly Quaternion endRestInOwner;
            private readonly Vector3 soleFromEnd;
            private readonly Vector3 restSole;
            private readonly Vector3 endScale;
            private readonly Vector3 lowerRestPosition, endRestPosition; // brazos25: el brazo se estira moviendo estos huesos
            private readonly float upperLength, lowerLength;
            private readonly float side;

            /// <summary>brazos25: altura de la suela en reposo, en el marco del pivote del cuerpo (los pies quedan por debajo de la raíz).</summary>
            internal Vector3 Middle => lower.position;
            internal Vector3 Tip => end.position;
            internal float RestSoleY => restSole.y;
            internal float UpperLength => upperLength;
            internal float LowerLength => lowerLength;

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
                lowerRestPosition = lower.localPosition;
                endRestPosition = end.localPosition;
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

            /// <summary>
            /// multiplayer22: muñeca entre el brazo suelto (colgando, con el balanceo de la marcha opuesto a la pierna del mismo lado) y la mano,
            /// según el peso. <paramref name="swing"/>: seno de la fase de la marcha por su peso.
            /// </summary>
            internal Vector3 Blend(Vector3 hand, float weight, Quaternion frame, float swing)
            {
                if (weight >= 1f) return hand;
                float reach = upperLength + lowerLength;
                Vector3 rest = upper.position + frame * FullBodyIkMath.RestWrist(side, reach, side * swing * 0.18f * reach); // avatar23: más separada del cuerpo
                return Vector3.Lerp(rest, hand, FullBodyIkMath.Ease(weight));
            }

            /// <summary>
            /// Brazo hacia la mano sincronizada. brazos25: largo alargado a <paramref name="scale"/> y, si igual no alcanza, estirado: el antebrazo
            /// termina SIEMPRE en la muñeca (antes quedaba recto y corto, separado de la mano). El codo sale según la mano y la palma
            /// (<paramref name="palm"/>, mundo, con su peso; cero = sin dato) y el giro de la muñeca se reparte entre antebrazo y mano.
            /// </summary>
            internal void Reach(Vector3 wrist, Quaternion frame, bool hideHand, float scale, Vector3 palm)
            {
                upper.localRotation = upperRest;
                lower.localRotation = lowerRest;
                lower.localPosition = lowerRestPosition;
                end.localPosition = endRestPosition;
                Vector3 shoulder = upper.position;
                Quaternion toBody = Quaternion.Inverse(frame);
                Vector3 pole = FullBodyIkMath.ElbowPole(toBody * (wrist - shoulder), toBody * palm, side, (upperLength + lowerLength) * scale);
                Vector3 elbow = FullBodyIkMath.SolveArm(shoulder, wrist, frame * pole, upperLength, lowerLength, scale, out _);
                PlayerAvatar.AimBone(upper, lower, elbow);
                lower.position = elbow;
                PlayerAvatar.AimBone(lower, end, wrist);
                end.position = wrist;
                end.localScale = hideHand ? endScale * 0.001f : endScale;
                if (palm.sqrMagnitude < 1e-6f) return;
                Vector3 axis = wrist - elbow;
                float roll = FullBodyIkMath.ForearmRoll(axis, palm, frame * new Vector3(-side, 0f, 0f)) * Mathf.Min(1f, palm.magnitude);
                lower.rotation = Quaternion.AngleAxis(roll * FullBodyIkMath.ForearmTwistShare, axis) * lower.rotation;
                end.rotation = Quaternion.AngleAxis(roll * (1f - FullBodyIkMath.ForearmTwistShare), axis) * end.rotation;
            }
        }
    }
}
