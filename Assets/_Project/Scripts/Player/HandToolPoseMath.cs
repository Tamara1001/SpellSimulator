using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// manos-pc: cuentas puras de las manos de PC ancladas al cuerpo (no a la cámara) y de la herramienta puesta en la mano
    /// según su <see cref="World.ToolGripPose"/>. Las prueban los tests EditMode (HandToolPoseMathTests).
    /// </summary>
    public static class HandToolPoseMath
    {
        /// <summary>Fracción de la inclinación de la mirada que sigue el cuerpo: mirar arriba saca las manos de la vista, abajo las muestra.</summary>
        public const float PitchFollow = 0.35f;
        /// <summary>Tope (grados) de la inclinación del cuerpo hacia arriba y hacia abajo.</summary>
        public const float MaxBodyPitchUp = 12f;
        public const float MaxBodyPitchDown = 28f;
        /// <summary>Retraso del cuerpo al girar (s, resorte amortiguado) y tope (grados) para que las manos no se pierdan al girar rápido.</summary>
        public const float YawLagTime = 0.09f;
        public const float MaxYawLag = 18f;
        public const float PitchLagTime = 0.07f;

        /// <summary>Inclinación del cuerpo (grados, + = abajo, como el euler X de Unity) para una mirada de <paramref name="cameraPitch"/>.</summary>
        public static float BodyPitch(float cameraPitch)
        {
            float p = Mathf.DeltaAngle(0f, cameraPitch) * PitchFollow;
            return Mathf.Clamp(p, -MaxBodyPitchUp, MaxBodyPitchDown);
        }

        /// <summary>Lleva <paramref name="current"/> hacia <paramref name="target"/> con resorte, sin quedar más de <paramref name="maxLag"/> grados atrás.</summary>
        public static float LagAngle(float current, float target, ref float velocity, float smoothTime, float maxLag, float dt)
        {
            if (dt <= 0f) { velocity = 0f; return target; }
            float next = Mathf.SmoothDampAngle(current, target, ref velocity, smoothTime, Mathf.Infinity, dt);
            float behind = Mathf.DeltaAngle(target, next);
            if (Mathf.Abs(behind) > maxLag) next = target + Mathf.Sign(behind) * maxLag;
            return next;
        }

        /// <summary>Marco del cuerpo: giro (yaw) y una parte de la inclinación de la mirada; sin rolido.</summary>
        public static Quaternion BodyFrame(float yaw, float pitch) => Quaternion.Euler(pitch, yaw, 0f);

        /// <summary>
        /// Idle sutil: respiración (sube y baja ~4 mm cada 4 s) y un vaivén mínimo de lado. <paramref name="side"/> desfasa cada mano.
        /// </summary>
        public static Vector3 Idle(float time, float side, float amount = 1f)
        {
            float breath = Mathf.Sin(time * (2f * Mathf.PI / 4.2f));
            float sway = Mathf.Sin(time * 0.9f + side * 1.3f);
            return new Vector3(sway * 0.0018f, breath * 0.0042f, breath * 0.0015f) * Mathf.Clamp01(amount);
        }

        /// <summary>Dedos que se relajan de a poco: cierre base más una onda lenta y distinta por dedo (±0,06).</summary>
        public static float IdleCurl(float baseCurl, float time, int digit)
        {
            float wave = Mathf.Sin(time * (0.45f + digit * 0.07f) + digit * 1.7f);
            return Mathf.Clamp01(baseCurl + wave * 0.06f);
        }

        /// <summary>Espejo izquierda/derecha en el marco de la palma (o del cuerpo): x cambia de signo.</summary>
        public static void Mirror(ref Vector3 position, ref Quaternion rotation)
        {
            position.x = -position.x;
            rotation = new Quaternion(rotation.x, -rotation.y, -rotation.z, rotation.w);
        }

        /// <summary>Espejo de una pose dada en la palma y del giro de la palma (mano izquierda).</summary>
        public static void MirrorBoth(ref Vector3 position, ref Quaternion rotation, ref Quaternion palm)
        {
            Mirror(ref position, ref rotation);
            palm = new Quaternion(palm.x, -palm.y, -palm.z, palm.w);
        }

        /// <summary>Pose en mundo de algo dado en el marco <paramref name="framePos"/>/<paramref name="frameRot"/> (sin escala).</summary>
        public static void ToWorld(Vector3 framePos, Quaternion frameRot, Vector3 localPos, Quaternion localRot,
            out Vector3 worldPos, out Quaternion worldRot)
        {
            worldPos = framePos + frameRot * localPos;
            worldRot = frameRot * localRot;
        }

        /// <summary>Al revés que <see cref="ToWorld"/>: lo que guarda la herramienta de pose.</summary>
        public static void ToLocal(Vector3 framePos, Quaternion frameRot, Vector3 worldPos, Quaternion worldRot,
            out Vector3 localPos, out Quaternion localRot)
        {
            Quaternion inv = Quaternion.Inverse(frameRot);
            localPos = inv * (worldPos - framePos);
            localRot = inv * worldRot;
        }
    }
}
