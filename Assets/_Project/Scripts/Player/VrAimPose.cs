using UnityEngine;
using UnityEngine.InputSystem;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR mandos] Pose de apuntado («aim pose» de OpenXR) de cada mando, respecto de la pose de agarre (la «grip pose» que el
    /// TrackedPoseDriver escribe en el transform del mando). Es lo que usan Meta y el XR Interaction Toolkit para el rayo: sale del
    /// frente del mando, a la altura del indice, apuntando hacia donde apunta el mando. Antes el rayo era el eje del agarre girado
    /// 90° a mano (vrRayPitchOffset), que en el Quest salia en una direccion rara (prueba de Tamara de la build de la tanda 15; agarre17).
    /// La pose relativa es rigida (depende solo del modelo del mando): se guarda la ultima buena y vale aunque un cuadro no llegue.
    /// Sin mando real (editor, harness) no hay pose y el que llama usa el rayo de antes. Sin allocations por cuadro.
    /// </summary>
    public sealed class VrAimPose : System.IDisposable
    {
        private readonly Hand left = new Hand("Left"), right = new Hand("Right");

        public void Enable()
        {
            left.Enable();
            right.Enable();
        }

        public void Dispose()
        {
            left.Dispose();
            right.Dispose();
        }

        /// <summary>
        /// Pose de apuntado de esa mano en el espacio del mando (<paramref name="localPosition"/>, <paramref name="localRotation"/>).
        /// False si el mando nunca la dio (sin visor o con un perfil sin «pointer»).
        /// </summary>
        public bool TryGetLocal(bool isRight, out Vector3 localPosition, out Quaternion localRotation)
        {
            Hand h = isRight ? right : left;
            h.Refresh();
            localPosition = h.LocalPosition;
            localRotation = h.LocalRotation;
            return h.Valid;
        }

        private sealed class Hand
        {
            private readonly InputAction pointerPosition, pointerRotation, devicePosition, deviceRotation;
            private int frame = -1;
            public bool Valid;
            public Vector3 LocalPosition;
            public Quaternion LocalRotation = Quaternion.identity;

            public Hand(string side)
            {
                string device = "<XRController>{" + side + "Hand}/";
                pointerPosition = new InputAction("AimPos" + side, InputActionType.Value, device + "pointerPosition", expectedControlType: "Vector3");
                pointerRotation = new InputAction("AimRot" + side, InputActionType.Value, device + "pointerRotation", expectedControlType: "Quaternion");
                devicePosition = new InputAction("GripPos" + side, InputActionType.Value, device + "devicePosition", expectedControlType: "Vector3");
                deviceRotation = new InputAction("GripRot" + side, InputActionType.Value, device + "deviceRotation", expectedControlType: "Quaternion");
            }

            public void Enable()
            {
                pointerPosition.Enable();
                pointerRotation.Enable();
                devicePosition.Enable();
                deviceRotation.Enable();
            }

            public void Dispose()
            {
                pointerPosition.Dispose();
                pointerRotation.Dispose();
                devicePosition.Dispose();
                deviceRotation.Dispose();
            }

            /// <summary>Una vez por cuadro: si el mando da las dos poses, actualiza la relativa.</summary>
            public void Refresh()
            {
                if (frame == Time.frameCount) return;
                frame = Time.frameCount;
                if (pointerRotation.activeControl == null || deviceRotation.activeControl == null) return;
                Quaternion aim = pointerRotation.ReadValue<Quaternion>();
                Quaternion grip = deviceRotation.ReadValue<Quaternion>();
                if (!AimPoseMath.IsUsable(aim) || !AimPoseMath.IsUsable(grip)) return;
                AimPoseMath.Relative(devicePosition.ReadValue<Vector3>(), grip, pointerPosition.ReadValue<Vector3>(), aim,
                    out LocalPosition, out LocalRotation);
                Valid = true;
            }
        }
    }

    /// <summary>Cuentas de la pose de apuntado (puras, con test EditMode).</summary>
    public static class AimPoseMath
    {
        /// <summary>
        /// La pose de apuntado (<paramref name="aimPosition"/>, <paramref name="aimRotation"/>) expresada en el espacio de la pose de
        /// agarre (<paramref name="gripPosition"/>, <paramref name="gripRotation"/>); las cuatro en el mismo espacio de seguimiento.
        /// </summary>
        public static void Relative(Vector3 gripPosition, Quaternion gripRotation, Vector3 aimPosition, Quaternion aimRotation,
            out Vector3 localPosition, out Quaternion localRotation)
        {
            Quaternion inverse = Quaternion.Inverse(gripRotation);
            localPosition = inverse * (aimPosition - gripPosition);
            localRotation = inverse * aimRotation;
        }

        /// <summary>El rayo de apuntado en el mundo, a partir del transform del mando (pose de agarre) y la pose relativa.</summary>
        public static Ray WorldRay(Vector3 handPosition, Quaternion handRotation, Vector3 localPosition, Quaternion localRotation) =>
            new Ray(handPosition + handRotation * localPosition, handRotation * localRotation * Vector3.forward);

        /// <summary>False para un cuaternion vacio (0,0,0,0: el control no tiene dato) o no normalizable.</summary>
        public static bool IsUsable(Quaternion q) => q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w > 0.5f;
    }
}
