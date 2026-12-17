using UnityEngine;

namespace SpellSimulator.World.Companion
{
    /// <summary>
    /// Pose del Brushbuddy. brushbuddy23 (Tamara, con la referencia del anime): camina SIEMPRE con la cabecita levantada, como una foca o
    /// un gusanito erguido, y la cara mira al frente. brushbuddy23b (Tamara, con el peluche): a veces camina en 4 patas y levanta solo el
    /// cuello (<see cref="ErectQuad"/>), y a veces se para en las 2 traseras y endereza todo lo de adelante (<see cref="ErectBiped"/>), con
    /// las delanteras de bracitos. En los dos casos la cabeza queda vertical. Por eso en el modelo
    /// la cara (ojos) está en el lado de la panza de la cabeza y el gorrito en la punta (<see cref="BrushbuddyHatMath.TipMount"/>): con la
    /// cabeza acostada los ojos mirarían el piso. Parado a mirar, además se para el cuerpito (<see cref="LiftProfile"/>) y la cabeza lo
    /// compensa (brushbuddy22). Lo usa <see cref="BrushbuddyRig"/>.
    /// </summary>
    public static class BrushbuddyPoseMath
    {
        /// <summary>
        /// En 4 patas (grados hacia arriba por hueso, Spine_0 … Head): solo el cuello corto, Spine_6 + Head, que suman
        /// <see cref="ErectAngle"/>: la punta de la cabeza queda arriba y la cara al frente. Las patitas delanteras cuelgan de Spine_6
        /// (17,5 cm de la punta) y siguen a la piel (<see cref="SkinWeights"/>), paradas derechas (<see cref="FrontLegsPlanted"/>). Repartido en dos huesos
        /// para que la nuca se curve redonda (con un solo hueso a 90° quedaba un pliegue). brushbuddy23d: Spine_5 baja 20° para que la
        /// panza donde se pegan las delanteras no se levante con el cuello (sin eso las patitas, pegadas a la piel, quedaban 5,6 cm en el
        /// aire); Spine_6 + Head suben 20° más para que la cabeza siga vertical.
        /// </summary>
        public static readonly float[] ErectQuad = { 0f, 0f, 0f, 0f, 0f, -20f, 62f, 48f };

        /// <summary>
        /// En 2 patas: se para sobre las traseras (cuelgan de Spine_4) y Spine_5 + Spine_6 enderezan el tronco. Las delanteras (Spine_6)
        /// quedan de bracitos y la cabeza sigue derecha (vertical).
        /// </summary>
        public static readonly float[] ErectBiped = { 0f, 0f, 0f, 0f, 0f, 50f, 40f, 0f };

        /// <summary>
        /// Cuánto se paran derechas las patitas delanteras (0: giran con la piel, de bracitos; 1: derechas como el tronco de atrás, aunque
        /// el cuello se levante o gire). La posición siempre sigue a la piel (<see cref="SkinWeights"/>), así nunca se despegan.
        /// En 4 patas y en el piso, derechas; en 2 patas, agarrado o en el aire, no.
        /// </summary>
        public static float FrontLegsPlanted(float biped, float hang, bool air) => air ? 0f : (1f - Mathf.Clamp01(biped)) * (1f - Mathf.Clamp01(hang));

        /// <summary>Lo que suma cada perfil erguido (grados): con 90 la cabeza queda vertical.</summary>
        public const float ErectAngle = 90f;

        /// <summary>
        /// brushbuddy23d: pesos de skin de la piel en un punto del cuerpo, iguales a los de <c>wha_props.py</c> (B-spline cúbica por hueso,
        /// el hueso i con el centro en u = i). <paramref name="u"/> = distancia desde la cola / largo del hueso − 0,5. Las patitas usan
        /// estos pesos para moverse exactamente como la piel donde se pegan (Tamara: «las patitas delanteras a veces se separan mucho
        /// del cuerpo»: eran rígidas de un solo hueso y la piel se repartía entre tres).
        /// </summary>
        public static void SkinWeights(float u, float[] weights)
        {
            int n = weights.Length;
            u = Mathf.Clamp(u, 0f, n - 1);
            float sum = 0f;
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Abs(u - i);
                float w = x < 1f ? (4f - 6f * x * x + 3f * x * x * x) / 6f : x < 2f ? (2f - x) * (2f - x) * (2f - x) / 6f : 0f;
                weights[i] = w;
                sum += w;
            }
            for (int i = 0; i < n; i++) weights[i] /= sum;
        }

        /// <summary>
        /// brushbuddy26: cae o rueda (lo soltaron, lo tiró el viento): va recto y estirado como la cápsula que rueda, así la cola no atraviesa
        /// el piso. Agarrado también está en Airborne (para la red), pero cuelga de la mano (BrushbuddyGrabMath.DanglePose): no cuenta.
        /// </summary>
        public static bool Tumbling(BuddyState state, bool held) => state == BuddyState.Airborne && !held;

        /// <summary>Qué tan rápido se estira al empezar a caer, y se vuelve a parar al aterrizar (1/s).</summary>
        public const float TumbleBlend = 8f;

        /// <summary>Cuánto queda de la pose (erguido, serpenteo, mirar, ladear) según <paramref name="tumble"/> (0 = en el piso, 1 = rodando).</summary>
        public static float TumbleKeep(float tumble) => 1f - Mathf.Clamp01(tumble);

        /// <summary>Hueso cuyo pivote está sobre las patitas traseras (Spine_5; las patitas cuelgan de Spine_4, 2,5 cm atrás): ahí se planta el rig.</summary>
        public const int RearLegBone = 5;

        /// <summary>Perfil erguido del hueso <paramref name="bone"/> según cuánto camina en 2 patas (0: en 4 patas; 1: en 2 patas).</summary>
        public static float Erect(int bone, float biped) => Mathf.Lerp(ErectQuad[bone], ErectBiped[bone], Mathf.Clamp01(biped));

        /// <summary>Tramos de <see cref="BoutSeconds"/> s: en una fracción <see cref="BipedChance"/> de ellos camina en 2 patas.</summary>
        public const float BoutSeconds = 7f, BipedChance = 0.35f;

        /// <summary>¿Camina en 2 patas en este momento? (determinista por tramo y por gusano).</summary>
        public static bool BipedBout(float time, int seed)
        {
            int k = Mathf.FloorToInt(time / BoutSeconds);
            unchecked
            {
                uint h = (uint)(k * 73856093) ^ (uint)(seed * 19349663);
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return (h & 0xFFFF) / 65535f < BipedChance;
            }
        }

        /// <summary>
        /// Cuánto se para además el cuerpito al pararse a mirar (grados hacia arriba; Spine_0 … Head), con la cabeza compensando
        /// (<see cref="HeadCounterPitch"/>). Antes de brushbuddy23 incluía a Spine_6 (18°); ahora Spine_6 ya va erguido.
        /// </summary>
        public static readonly float[] LiftProfile = { 0f, 0f, 0f, 0f, 0f, 0f, 18f, 0f };   // brushbuddy23b: solo el cuello (las delanteras quedan plantadas)

        /// <summary>Fracción del levantamiento del cuello que la cabeza deshace (0: nada, 1: queda horizontal).</summary>
        public const float HeadLevel = 0.75f;

        /// <summary>
        /// Cuánto puede levantar la cabeza para mirarte (grados, repartidos en los 2 huesos del cuello). Antes 40: con el jugador parado al
        /// lado (su cabeza a 1,6 m) los ojos terminaban en la frente aunque la pose estuviera bien (build intermedia 8).
        /// </summary>
        public const float LookPitchMax = 15f;

        /// <summary>«Te vio»: cuánto más levanta el cuello (fracción de <see cref="LiftProfile"/>) en el pico del aviso.</summary>
        public const float NoticeLift = 0.6f;

        /// <summary>
        /// buddy-cuello (Tamara: «al mirar hacia arriba se veía bug su cuello»): lo más que puede doblarse hacia arriba la articulación
        /// Spine_5 → Spine_6 (grados, cabeceo local de Spine_6). Medido en Blender con la malla y los pesos reales: hasta 80° la nuca no
        /// se aplasta con ningún cabeceo de la cabeza (hasta 65°); a 85° ya hay triángulos aplastados, a 90° 10 y a 98° (lo que daba
        /// erguido + parado + «te vio» + mirarte, todo en Spine_6) 13. Lo que pasa de este tope lo dobla la cabeza (<see cref="LimitNeck"/>).
        /// </summary>
        public const float NeckJointMax = 80f;

        /// <summary>Lo más que puede doblarse la articulación Spine_6 → Head (grados). Medido igual: sin aplastar hasta 65°.</summary>
        public const float HeadJointMax = 60f;

        /// <summary>
        /// Cabeceo máximo de la cabeza respecto del piso (grados; 90 = vertical, la cara al frente): mirar arriba la echa para atrás
        /// como mucho <see cref="LookPitchMax"/>. Antes llegaba a 112° (erguido + parado + «te vio» + mirarte se sumaban de más).
        /// </summary>
        public const float HeadWorldMax = ErectAngle + LookPitchMax;

        /// <summary>
        /// Reparte y limita el cabeceo del cuello (<paramref name="up"/>: grados hacia arriba por hueso, Spine_0 … Head; el cuello son
        /// los dos últimos). Spine_6 no pasa de <see cref="NeckJointMax"/>: lo que sobra lo dobla la cabeza; la cabeza no pasa de
        /// <see cref="HeadJointMax"/> ni queda más atrás que <see cref="HeadWorldMax"/> respecto del piso. Solo recorta hacia arriba
        /// (agacharse, el susto y colgar de la mano no cambian).
        /// </summary>
        public static void LimitNeck(float[] up)
        {
            int head = up.Length - 1, neck = head - 1;
            if (neck < 0) return;
            float extra = up[neck] - NeckJointMax;
            if (extra > 0f)
            {
                up[neck] = NeckJointMax;
                up[head] += extra;
            }
            float below = 0f;
            for (int i = 0; i < head; i++) below += up[i];
            float cap = Mathf.Clamp(HeadWorldMax - below, -HeadJointMax, HeadJointMax);
            if (up[head] > cap) up[head] = cap;
        }

        /// <summary>Agarrado: el cuerpo se apoya en el piso con este margen (m) entre el eje y el piso (radio del cuerpo 0,06 + 2 cm).</summary>
        public const float FloorClearance = 0.08f;

        /// <summary>Cabeceo (grados, positivo arriba) que la cabeza agrega para enderezarse cuando el cuello levantó <paramref name="neckPitch"/>.</summary>
        public static float HeadCounterPitch(float neckPitch) => -HeadLevel * neckPitch;

        /// <summary>
        /// Agarrado y colgando de la cabeza: articulación (fraccionaria; 0 = punta de la cola, <paramref name="lastJoint"/> = la cabeza) donde el
        /// cuerpo llega al piso, si el piso está a <paramref name="drop"/> m (vertical) debajo de la cabeza y cada hueso baja
        /// <paramref name="segment"/> m. -1 si cuelga entero sin tocarlo. El rig dobla ahí 90° (repartidos entre las dos articulaciones
        /// vecinas, así es continuo) y lo que sigue queda acostado en el piso en vez de atravesarlo.
        /// </summary>
        public static float FoldJoint(float drop, float segment, int lastJoint)
        {
            if (segment <= 0f || lastJoint <= 0) return -1f;
            float k = lastJoint - drop / segment;
            if (!(k > 0f)) return -1f;
            return Mathf.Min(k, lastJoint);
        }

        /// <summary>
        /// Eje vertical del mundo visto desde un hueso que (con todo lo de atrás) ya cabeceó <paramref name="pitch"/> grados hacia arriba:
        /// para girarlo «a los costados» (el «no», mirar alrededor) después del cabeceo. Acostado es su arriba (<paramref name="up"/>);
        /// erguido 90°, su eje largo (<paramref name="forward"/>). Sin esto, con el cuello o el tronco erguidos el «no» se volvía un cabeceo.
        /// </summary>
        public static Vector3 TwistAxis(Vector3 up, Vector3 forward, float pitch)
        {
            float a = pitch * Mathf.Deg2Rad;
            return (up * Mathf.Cos(a) + forward * Mathf.Sin(a)).normalized;
        }

        /// <summary>Eje para ladear la cabeza (curiosa): hacia donde mira la cara. Acostada, <paramref name="forward"/>; erguida 90°, la panza (-<paramref name="up"/>).</summary>
        public static Vector3 TiltAxis(Vector3 up, Vector3 forward, float pitch)
        {
            float a = pitch * Mathf.Deg2Rad;
            return (forward * Mathf.Cos(a) - up * Mathf.Sin(a)).normalized;
        }
    }
}
