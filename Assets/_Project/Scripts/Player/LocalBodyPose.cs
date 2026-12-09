using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [Red, manos13 + multiplayer4] Pose del cuerpo del jugador local para mandarla: cadera, columna y pecho. Marco: la raíz del
    /// jugador con solo su giro en Y (el mismo que usa <c>NetPlayer</c> para la cabeza y las manos). <see cref="PelvisLocal"/> es la
    /// posición del hueso Pelvis; las rotaciones son las de los huesos Pelvis, Spine y Chest del cuerpo del vestidor en ese marco
    /// (el remoto tiene el mismo modelo y la misma escala). <see cref="Valid"/> = false si no hay cuerpo armado.
    /// </summary>
    public struct BodyPose
    {
        public Vector3 PelvisLocal;
        public Quaternion PelvisLocalRot;
        public Quaternion SpineLocalRot;
        public Quaternion ChestLocalRot;
        /// <summary>
        /// multiplayer6: hacia dónde mira el cuerpo respecto de la raíz (grados en Y, <see cref="BodyTurnMath"/>). Ya va adentro de las
        /// rotaciones de arriba; se manda aparte para que el remoto gire el pivote de las piernas sin deducirlo de la cadera (que se tuerce al caminar).
        /// </summary>
        public float BodyYaw;
        public bool Valid;
    }

    /// <summary>La última pose del cuerpo local (la escribe <see cref="PlayerAvatar"/> al final de cada cuadro).</summary>
    public static class LocalBodyPose
    {
        public static BodyPose Current;
    }
}
