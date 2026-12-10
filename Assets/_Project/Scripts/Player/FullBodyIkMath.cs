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
    /// brazos25 (Tamara: «los brazos quedan pegados al cuerpo, hacia abajo y separados de la mano»): el brazo llega SIEMPRE a la muñeca
    /// (<see cref="SolveArm"/>: largo calibrado a la altura del jugador, <see cref="ArmScale"/>, y estirado si igual no alcanza), el codo sale
    /// según dónde está la mano y hacia dónde mira la palma (<see cref="ElbowPole"/>), el giro de la muñeca se reparte con el antebrazo
    /// (<see cref="ForearmRoll"/>) y las manitos del espejo y de los remotos van en proporción al cuerpo (<see cref="HandScale"/>).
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
        /// <summary>
        /// avatar23: distancia mínima de la mano suelta al eje del cuerpo, en medios anchos de hombros (1 = justo debajo del hombro). Con las manos
        /// pegadas al torso (Tamara) se veía rígido: la mano suelta queda un poco por fuera del hombro.
        /// </summary>
        public const float HandClearance = 1.25f;
        /// <summary>avatar23: más adelante que esto (en medios anchos de hombros) la mano está delante del cuerpo y no se aparta.</summary>
        public const float FrontFree = 1f;
        /// <summary>
        /// brazos25: largo del brazo (hombro a muñeca) por metro de altura de los ojos. Una persona mide ~1,07 veces la altura de sus ojos y su
        /// brazo (brazo + antebrazo) ~0,33 de su altura: 0,33 × 1,07 ≈ 0,355.
        /// </summary>
        public const float ArmPerEyeHeight = 0.355f;
        /// <summary>brazos25: tope del alargue del brazo del modelo (el cuerpo es más chico que el jugador; más que esto se ve deforme).</summary>
        public const float MaxArmScale = 1.5f;
        /// <summary>brazos25: la altura de los ojos calibrada sube rápido (m/s)…</summary>
        public const float EyeRiseRate = 2f;
        /// <summary>…y baja despacio (m/s): agacharse un rato no acorta los brazos.</summary>
        public const float EyeFallRate = 0.03f;
        /// <summary>brazos25: parte del giro de la muñeca (alrededor del antebrazo) que hace el antebrazo; el resto, la mano.</summary>
        public const float ForearmTwistShare = 0.5f;
        /// <summary>brazos25: largo de la mano por largo del antebrazo en una persona (0,108 / 0,146 de la altura), si el modelo no dice otra cosa.</summary>
        public const float HandPerForearm = 0.74f;
        /// <summary>brazos25: topes de la escala de las manitos (espejo y remotos) respecto de las de primera persona.</summary>
        public const float MinHandScale = 0.75f, MaxHandScale = 2.5f;
        /// <summary>altura25: topes de la escala del cuerpo (multiplicador del modelo) al ajustarlo a la altura de los ojos.</summary>
        public const float MinBodyScale = 0.5f, MaxBodyScale = 3f;
        /// <summary>altura25: diferencia de altura de ojos (m) a partir de la cual se rearma el cuerpo con otra escala (menos que los 2 cm pedidos).</summary>
        public const float EyeRescaleTolerance = 0.015f;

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
            new Vector3(side * 0.12f * reach, -0.88f * reach, 0.06f * reach + swing); // avatar23: antes 0,07 de costado (pegada al cuerpo)

        /// <summary>
        /// avatar23: aparta una mano suelta del torso. <paramref name="local"/>: la muñeca en el marco del cuerpo, relativa al eje del pecho (x al
        /// costado, z adelante). Al costado del cuerpo la mano queda al menos a <see cref="HandClearance"/> medios anchos de hombros de su lado;
        /// delante del cuerpo (más de <see cref="FrontFree"/>) queda libre, con una transición suave entre las dos.
        /// </summary>
        public static Vector3 KeepClear(Vector3 local, float side, float shoulderHalf)
        {
            if (shoulderHalf <= 0f) return local;
            float front = shoulderHalf * FrontFree;
            float beside = Mathf.Clamp01((front - local.z) / (front * 0.5f)); // 1 al costado o atrás, 0 bien adelante
            float required = shoulderHalf * HandClearance * beside;
            float s = side < 0f ? -1f : 1f;
            if (s * local.x < required) local.x = s * required;
            return local;
        }

        /// <summary>
        /// brazos25: altura de los ojos calibrada (m sobre los pies). Sube rápido hasta la vista (<see cref="EyeRiseRate"/>) y baja despacio
        /// (<see cref="EyeFallRate"/>), así agacharse no achica los brazos. <paramref name="calibrated"/> 0 = sin calibrar: toma la vista.
        /// </summary>
        public static float TrackEyeHeight(float calibrated, float observed, float dt)
        {
            if (observed <= 0f) return calibrated;
            if (calibrated <= 0f) return observed;
            float rate = observed > calibrated ? EyeRiseRate : EyeFallRate;
            return Mathf.MoveTowards(calibrated, observed, rate * Mathf.Max(0f, dt));
        }

        /// <summary>
        /// brazos25: cuánto alargar el brazo del modelo (<paramref name="modelReach"/>: brazo + antebrazo, m) para que tenga el largo del brazo
        /// de un jugador con los ojos a <paramref name="eyeHeight"/>. Nunca lo acorta y topa en <see cref="MaxArmScale"/>; sin datos, 1.
        /// </summary>
        public static float ArmScale(float eyeHeight, float modelReach)
        {
            if (eyeHeight <= 0f || modelReach <= 0f) return 1f;
            return Mathf.Clamp(eyeHeight * ArmPerEyeHeight / modelReach, 1f, MaxArmScale);
        }

        /// <summary>
        /// brazos25: hacia dónde sale el codo (en el marco del cuerpo: x al costado, y arriba, z adelante; normalizado).
        /// <paramref name="wristFromShoulder"/>: la muñeca relativa al hombro, en ese marco. <paramref name="palmUp"/>: hacia dónde mira la
        /// palma, en ese marco (unitario; más corto = menos peso, cero = sin dato). <paramref name="side"/>: −1 izquierdo, +1 derecho.
        /// <paramref name="reach"/>: largo del brazo. En reposo, abajo, atrás y un poco afuera (como antes). Con la palma arriba y el brazo
        /// estirado, abajo y afuera (el brazo extendido mostrando la palma); con la palma abajo, más afuera; con la mano alta, al costado;
        /// con la mano cruzando el cuerpo, afuera.
        /// </summary>
        public static Vector3 ElbowPole(Vector3 wristFromShoulder, Vector3 palmUp, float side, float reach)
        {
            float s = side < 0f ? -1f : 1f;
            float r = reach > 0f ? reach : 1f;
            Vector3 pole = new Vector3(s * 0.4f, -0.6f, -0.7f);
            float extension = Mathf.Clamp01((wristFromShoulder.magnitude / r - 0.3f) / 0.6f); // 0 doblado, 1 estirado
            float up = Mathf.Clamp(palmUp.y, -1f, 1f);
            pole = Vector3.Lerp(pole, new Vector3(s * 0.55f, -1f, -0.05f), Mathf.Max(0f, up) * extension);
            pole = Vector3.Lerp(pole, new Vector3(s * 0.9f, -0.45f, -0.25f), Mathf.Max(0f, -up) * extension * 0.6f);
            float raised = Mathf.Clamp01((wristFromShoulder.y / r + 0.1f) / 0.6f);
            pole = Vector3.Lerp(pole, new Vector3(s * 1f, -0.35f, -0.35f), raised * 0.8f);
            float cross = Mathf.Clamp01(-s * wristFromShoulder.x / (0.5f * r));
            pole = Vector3.Lerp(pole, new Vector3(s * 0.8f, -0.6f, 0f), cross * 0.6f);
            return pole.normalized;
        }

        /// <summary>
        /// brazos25: codo de un brazo que llega SIEMPRE a <paramref name="wrist"/>. Los largos del modelo se alargan por <paramref name="scale"/>
        /// (<see cref="ArmScale"/>) y, si igual no alcanza, los dos huesos se estiran lo justo (<paramref name="stretch"/> ≥ 1) y el brazo queda
        /// recto hacia la mano: nunca queda un hueco entre el antebrazo y la muñeca. <paramref name="pole"/>: hacia dónde sale el codo (mundo).
        /// </summary>
        public static Vector3 SolveArm(Vector3 shoulder, Vector3 wrist, Vector3 pole, float upperLength, float forearmLength, float scale, out float stretch)
        {
            float k = Mathf.Max(0.01f, scale);
            float upper = Mathf.Max(0.0001f, upperLength * k), lower = Mathf.Max(0.0001f, forearmLength * k);
            float distance = Vector3.Distance(shoulder, wrist);
            stretch = Mathf.Max(1f, distance / (upper + lower));
            return VrArmMath.Elbow(shoulder, wrist, pole, Vector3.down, upper * stretch, lower * stretch, out _);
        }

        /// <summary>
        /// brazos25: giro (grados) de la muñeca alrededor del antebrazo (<paramref name="axis"/>: del codo a la muñeca), desde la palma «neutra»
        /// (mirando hacia el cuerpo y un poco abajo: <paramref name="inward"/> hacia el eje del cuerpo, más un poco hacia abajo) hasta la palma
        /// real <paramref name="palmUp"/>. El que llama reparte <see cref="ForearmTwistShare"/> al antebrazo y el resto a la mano.
        /// </summary>
        public static float ForearmRoll(Vector3 axis, Vector3 palmUp, Vector3 inward)
        {
            if (axis.sqrMagnitude < 1e-8f || palmUp.sqrMagnitude < 1e-8f) return 0f;
            Vector3 neutral = Vector3.ProjectOnPlane(inward.normalized + Vector3.down * 0.5f, axis);
            Vector3 palm = Vector3.ProjectOnPlane(palmUp, axis);
            if (neutral.sqrMagnitude < 1e-6f || palm.sqrMagnitude < 1e-6f) return 0f;
            return Vector3.SignedAngle(neutral, palm, axis);
        }

        /// <summary>
        /// brazos25: largo de la mano del modelo del cuerpo (m). <paramref name="measured"/>: lo medido en su malla (0 si no se pudo); se acota a
        /// lo razonable para su antebrazo (<paramref name="forearmLength"/>). Sin medida, la proporción de una persona (<see cref="HandPerForearm"/>).
        /// </summary>
        public static float AvatarHandLength(float measured, float forearmLength)
        {
            if (forearmLength <= 0f) return Mathf.Max(0f, measured);
            if (measured <= 0f) return forearmLength * HandPerForearm;
            return Mathf.Clamp(measured, forearmLength * 0.4f, forearmLength * 1.2f);
        }

        /// <summary>
        /// altura25 (Tamara: «en VR mi vista queda en el cuello de mi jugador: los demás parecen más altos»): multiplicador del modelo para que,
        /// parado, sus ojos (el anclaje del visor, HeadAnchor) queden a <paramref name="targetEye"/> sobre los pies, sin mover la cámara.
        /// <paramref name="unitEye"/>: altura del anclaje sobre las suelas en la pose de reposo, con multiplicador 1. <paramref name="unitStandDrop"/>:
        /// cuánto baja la cadera al estar parado, también con multiplicador 1 (<c>AvatarPoseMath.PelvisLowering(0)</c>: la cuenta de PlayerAvatar
        /// la escala igual). Sin datos, <paramref name="fallback"/> (la escala del prefab).
        /// </summary>
        public static float BodyScale(float targetEye, float unitEye, float unitStandDrop, float fallback)
        {
            float standing = unitEye - Mathf.Max(0f, unitStandDrop);
            if (targetEye <= 0f || standing <= 0.01f) return fallback;
            return Mathf.Clamp(targetEye / standing, MinBodyScale, MaxBodyScale);
        }

        /// <summary>altura25: altura de los ojos del cuerpo parado (m sobre los pies) con el multiplicador <paramref name="scale"/>.</summary>
        public static float StandingEye(float scale, float unitEye, float unitStandDrop) => scale * (unitEye - Mathf.Max(0f, unitStandDrop));

        /// <summary>altura25: true si el cuerpo, armado para ojos a <paramref name="builtEye"/>, hay que rearmarlo para <paramref name="targetEye"/>.</summary>
        public static bool NeedsRescale(float builtEye, float targetEye) =>
            targetEye > 0f && Mathf.Abs(targetEye - builtEye) > EyeRescaleTolerance;

        /// <summary>altura25: altura de ojos (m) para la red, en milímetros (0 = sin dato).</summary>
        /// <summary>
        /// altura25b: rango (m) de alturas de ojos de pie creíbles para escalar el cuerpo. Fuera de él (p. ej. la cámara del menú orbitando
        /// la torre a varios metros, que en PC se tomaba como la altura de los ojos y dejaba gigantes a los jugadores) no se escala.
        /// </summary>
        public const float MinStandingEye = 1.2f, MaxStandingEye = 2.1f;

        /// <summary>altura25b: la altura de ojos si es creíble (<see cref="MinStandingEye"/>–<see cref="MaxStandingEye"/>); si no, 0 (= la escala del prefab).</summary>
        public static float PlausibleEye(float meters) => meters >= MinStandingEye && meters <= MaxStandingEye ? meters : 0f;

        public static ushort PackEye(float meters) => (ushort)Mathf.Clamp(Mathf.RoundToInt(meters * 1000f), 0, ushort.MaxValue);

        /// <summary>altura25: altura de ojos (m) que llegó por red (0 = sin dato).</summary>
        public static float UnpackEye(ushort millimeters) => PlausibleEye(millimeters * 0.001f); // altura25b: lo no creíble, como sin dato

        /// <summary>
        /// brazos25: escala de las manitos (las mismas de primera persona, <paramref name="floatingHandLength"/> de largo a escala 1) para que
        /// tengan el largo de la mano del cuerpo (<paramref name="avatarHandLength"/>, ya alargada con el brazo). Con topes; sin datos, 1.
        /// </summary>
        public static float HandScale(float avatarHandLength, float floatingHandLength)
        {
            if (avatarHandLength <= 0f || floatingHandLength <= 0f) return 1f;
            return Mathf.Clamp(avatarHandLength / floatingHandLength, MinHandScale, MaxHandScale);
        }
    }
}
