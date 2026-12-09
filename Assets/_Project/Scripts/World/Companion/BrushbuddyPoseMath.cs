using UnityEngine;

namespace SpellSimulator.World.Companion
{
    /// <summary>
    /// Pose «parado» del Brushbuddy (tanda brushbuddy22, Tamara: «parado, los ojos miran muy para arriba y el sombrero se le va para
    /// atrás»). Es cartoon: el cuerpito se para con el cuello, pero la cabeza se endereza y sigue mirando al frente, con el gorrito en la
    /// punta. Lo usa <see cref="BrushbuddyRig"/> (columna) y <see cref="BrushbuddyHat"/> (sombrero).
    /// </summary>
    public static class BrushbuddyPoseMath
    {
        /// <summary>
        /// Cuánto levanta cada hueso de la columna al pararse a mirar (grados hacia arriba; Spine_0 … Head). La cabeza no levanta por su
        /// cuenta: la endereza <see cref="HeadCounterPitch"/>. Antes la cabeza sumaba 4 + 13 + 18 + 11 = 46° (74° con «te vio»): miraba al cielo.
        /// </summary>
        public static readonly float[] LiftProfile = { 0f, 0f, 0f, 0f, 4f, 13f, 18f, 0f };

        /// <summary>Fracción del levantamiento del cuello que la cabeza deshace (0: nada, 1: queda horizontal).</summary>
        public const float HeadLevel = 0.75f;

        /// <summary>Sombrero parado: cuánto se corre hacia la cara (m) y cuánto se inclina hacia adelante (grados), con la pose entera.</summary>
        public const float HatForward = 0.015f, HatTilt = 10f;

        /// <summary>
        /// Cuánto puede levantar la cabeza para mirarte (grados, repartidos en los 3 huesos delanteros). Antes 40: con el jugador parado al
        /// lado (su cabeza a 1,6 m) los ojos terminaban en la frente aunque la pose estuviera bien (build intermedia 8).
        /// </summary>
        public const float LookPitchMax = 15f;

        /// <summary>Agarrado: el cuerpo se apoya en el piso con este margen (m) entre el eje y el piso (radio del cuerpo 0,06 + 2 cm).</summary>
        public const float FloorClearance = 0.08f;

        /// <summary>Por debajo de este levantamiento (el de caminar, 0,2) no cuenta como parado; a 1, parado del todo.</summary>
        public const float WalkLift = 0.2f;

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

        /// <summary>Cuánto está parado (0 a 1, suave) según el levantamiento del rig (0 tendido, 0,2 caminando, 1 parado a mirar).</summary>
        public static float StandWeight(float lift)
        {
            float u = Mathf.Clamp01((lift - WalkLift) / (1f - WalkLift));
            return u * u * (3f - 2f * u);
        }
    }
}
