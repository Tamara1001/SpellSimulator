using UnityEngine;

namespace SpellSimulator.World.Companion
{
    /// <summary>
    /// Dónde va el sombrerito del Brushbuddy (copia del sombrero del avatar del jugador, <see cref="BrushbuddyHat"/>). Lógica pura:
    /// se calcula una sola vez al armar el gusano, en su pose de reposo (cabeza hacia +Z de la raíz, panza en y = 0).
    /// Las medidas de la cabeza salen de WHA_Brushbuddy.fbx (Blender, vértices con peso del hueso Head &gt; 0,5, casco de tinta incluido).
    /// </summary>
    public static class BrushbuddyHatMath
    {
        /// <summary>Altura de la coronilla sobre el hueso Head (m).</summary>
        public const float HeadTopUp = 0.079f;
        /// <summary>Centro de la cabeza, adelante del hueso Head (m).</summary>
        public const float HeadCenterForward = 0.05f;   // modelos17: un poco más atrás, sin taparle los ojos (antes 0,065)
        /// <summary>Ancho de la cabeza (m).</summary>
        public const float HeadWidth = 0.16f;
        /// <summary>Ancho del ala (modelos17, Tamara: «les quedan muy grandes»): un sombrerito más angosto que la cabeza, apoyado en la coronilla. Antes 0,2.</summary>
        public const float HatWidth = 0.13f;
        /// <summary>Cuánto se hunde el borde de abajo del sombrero en la coronilla (m), para que no flote.</summary>
        public const float Sink = 0.025f;   // con el ala más angosta que la cabeza, el borde apoya sin quedar en el aire

        /// <summary>
        /// brushbuddy23: el gorrito va en la PUNTA de la cabeza, apuntando a lo largo de la cabeza (Tamara: «el gorro está en la parte de
        /// atrás o arriba de la cabeza, apuntando en la dirección de la cabeza»). Como camina con el cuello erguido, la punta queda arriba.
        /// Distancia del hueso Head a la punta de la cabeza (m): el largo del hueso (0,125, wha_props.py).
        /// </summary>
        public const float TipForward = 0.125f;
        /// <summary>Cuánto se hunde la base del gorrito en la punta (m), a lo largo de la cabeza.</summary>
        public const float TipSink = 0.025f;
        /// <summary>
        /// Giro (en el espacio de la raíz, cabeza en reposo: acostada) del gorrito montado en la punta: su arriba sigue a la cabeza (+Z de la
        /// raíz) y su frente mira a la cara, que está en la panza (-Y). Con el cuello erguido 90°, arriba es el cielo y el frente, adelante.
        /// </summary>
        public static readonly Quaternion TipFrame = Quaternion.LookRotation(Vector3.down, Vector3.forward);

        /// <summary>Punto de la punta de la cabeza donde apoya la base del gorrito, en el mundo (cabeza en reposo).</summary>
        public static Vector3 TipMount(Vector3 headBone, Quaternion buddyRoot) =>
            headBone + buddyRoot * new Vector3(0f, 0f, TipForward - TipSink);

        /// <summary>Punto de la coronilla donde apoya el sombrero, en el mundo (montaje anterior a brushbuddy23, sobre la cabeza acostada).</summary>
        public static Vector3 HeadTop(Vector3 headBone, Quaternion buddyRoot) =>
            headBone + buddyRoot * new Vector3(0f, HeadTopUp - Sink, HeadCenterForward);

        /// <summary>Giro que lleva el espacio del avatar (Y arriba, mirando a <paramref name="avatarForward"/>) al del gusano.</summary>
        public static Quaternion AvatarToBuddy(Quaternion buddyRoot, Vector3 avatarForward)
        {
            Vector3 flat = Vector3.ProjectOnPlane(avatarForward, Vector3.up);
            if (flat.sqrMagnitude < 1e-8f) flat = Vector3.forward;
            return buddyRoot * Quaternion.Inverse(Quaternion.LookRotation(flat.normalized, Vector3.up));
        }

        /// <summary>
        /// Caja de la malla del sombrero girada como en el avatar: centro de la base (x y z del centro, y del punto más bajo) y ancho
        /// horizontal mayor. Sin escala.
        /// </summary>
        public static Vector3 BaseCenter(Bounds mesh, Quaternion hatInAvatar, out float width)
        {
            Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), max = -min;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = mesh.center + Vector3.Scale(mesh.extents,
                    new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                Vector3 p = hatInAvatar * corner;
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);
            }
            width = Mathf.Max(max.x - min.x, max.z - min.z);
            return new Vector3((min.x + max.x) * 0.5f, min.y, (min.z + max.z) * 0.5f);
        }

        /// <summary>Escala uniforme para que el ala mida <see cref="HatWidth"/>.</summary>
        public static float Scale(float width) => width > 1e-5f ? HatWidth / width : 1f;

        /// <summary>Posición del pivote del sombrero para que el centro de su base caiga en <paramref name="headTop"/>.</summary>
        public static Vector3 Position(Vector3 headTop, Quaternion avatarToBuddy, Vector3 baseCenter, float scale) =>
            headTop - avatarToBuddy * (baseCenter * scale);
    }
}
