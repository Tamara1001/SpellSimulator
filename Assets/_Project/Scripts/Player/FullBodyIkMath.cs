using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// IK de cuerpo completo liviano (multiplayer22), común al cuerpo local (<see cref="PlayerAvatar"/>, el del espejo) y al de los remotos
    /// (<see cref="RemoteAvatarPose"/>), en PC y en VR. Tiene tres partes:
    /// - Cadera: se reorienta al pasar un umbral, con <see cref="BodyTurnMath"/> (tope, espera y alineado al caminar).
    /// - Torso: sigue a la cabeza con retardo (<see cref="StepTorso"/>). Hace una parte del giro y del cabeceo de la cabeza respecto de la
    ///   cadera, con tope; el resto lo hace el cuello. Se reparte entre la columna (<see cref="SpineShare"/>) y el pecho.
    /// - Brazos: IK de dos huesos hacia la mano (<see cref="VrArmMath.Elbow"/>). El peso (<see cref="StepReach"/>) pasa sin saltos de
    ///   «brazo suelto» a «brazo en la mano»: en VR siempre está en la mano; en PC, solo si esa mano sostiene algo.
    /// Lógica pura, sin allocations; la prueban los tests EditMode.
    /// </summary>
    public static class FullBodyIkMath
    {
        /// <summary>Fracción del giro cabeza-cadera que hace el torso.</summary>
        public const float TwistShare = 0.6f;
        /// <summary>Fracción del cabeceo de la cabeza que hace el torso (mirar al piso encorva un poco la espalda).</summary>
        public const float BowShare = 0.3f;
        /// <summary>Tope del giro del torso respecto de la cadera (grados). Pasado esto gira la cadera (BodyTurnMath).</summary>
        public const float MaxTwist = 35f;
        /// <summary>Tope del cabeceo del torso (grados, hacia abajo y hacia arriba).</summary>
        public const float MaxBow = 20f;
        /// <summary>Qué tan rápido el torso alcanza a la cabeza (por segundo): con 5, en 0,2 s hace casi dos tercios del camino.</summary>
        public const float FollowRate = 5f;
        /// <summary>Parte del giro del torso que hace la columna; el resto, el pecho (que cuelga de ella).</summary>
        public const float SpineShare = 0.4f;
        /// <summary>Qué tan rápido el brazo pasa de suelto a la mano y al revés (peso por segundo: 4 → 0,25 s).</summary>
        public const float ReachRate = 4f;

        /// <summary>Giro y cabeceo del torso respecto de la cadera (grados). Vacío: arranca donde está la cabeza.</summary>
        public struct Torso
        {
            public float Twist;
            public float Bow;
            public bool Started;
        }

        /// <summary>A dónde quiere ir el torso: una parte del giro y del cabeceo de la cabeza respecto de la cadera, con tope.</summary>
        public static void TorsoTarget(float headYawFromBody, float headPitch, out float twist, out float bow)
        {
            twist = Mathf.Clamp(Mathf.DeltaAngle(0f, headYawFromBody) * TwistShare, -MaxTwist, MaxTwist);
            bow = Mathf.Clamp(headPitch * BowShare, -MaxBow, MaxBow);
        }

        /// <summary>
        /// Un paso del torso hacia la cabeza, con retardo. <paramref name="headYawFromBody"/>: giro de la cabeza respecto de la cadera (grados);
        /// <paramref name="headPitch"/>: cabeceo de la cabeza (grados, positivo hacia abajo como en Unity). La primera vez se ubica directo.
        /// </summary>
        public static void StepTorso(ref Torso torso, float headYawFromBody, float headPitch, float dt)
        {
            TorsoTarget(headYawFromBody, headPitch, out float twist, out float bow);
            if (!torso.Started)
            {
                torso.Twist = twist;
                torso.Bow = bow;
                torso.Started = true;
                return;
            }
            float k = 1f - Mathf.Exp(-FollowRate * Mathf.Max(0f, dt));
            torso.Twist += (twist - torso.Twist) * k;
            torso.Bow += (bow - torso.Bow) * k;
        }

        /// <summary>Peso del brazo hacia la mano (0 suelto, 1 en la mano), avanzando hacia <paramref name="reaching"/>.</summary>
        public static float StepReach(float weight, bool reaching, float dt) =>
            Mathf.MoveTowards(Mathf.Clamp01(weight), reaching ? 1f : 0f, ReachRate * Mathf.Max(0f, dt));

        /// <summary>Peso suavizado (arranca y termina despacio): para mezclar posiciones sin un quiebre.</summary>
        public static float Ease(float weight)
        {
            float w = Mathf.Clamp01(weight);
            return w * w * (3f - 2f * w);
        }

        /// <summary>
        /// Muñeca de un brazo suelto, colgando relajado (en el marco del cuerpo, relativa al hombro). <paramref name="side"/>: −1 izquierdo,
        /// +1 derecho. <paramref name="reach"/>: largo del brazo (brazo + antebrazo). <paramref name="swing"/>: adelante/atrás al caminar (m).
        /// </summary>
        public static Vector3 RestWrist(float side, float reach, float swing) =>
            new Vector3(side * 0.07f * reach, -0.9f * reach, 0.08f * reach + swing);
    }
}
