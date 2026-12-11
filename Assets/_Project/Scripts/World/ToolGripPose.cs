using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// manos-pc: cómo se toma una herramienta, como data (antes, ángulos ajustados a ojo en código: PenGripMath.PcDownDegrees).
    /// Todo está dado para la mano DERECHA; la izquierda usa el espejo (<see cref="Player.HandToolPoseMath.Mirror"/>).
    /// Se ajusta a ojo con la ventana del Editor «SpellSimulator/Manos/Posar herramienta» (ToolGripPoser) y lo lee
    /// <see cref="Player.VrArmsRig"/> en PC cada cuadro (cambiarlo en el Inspector durante Play se ve al instante).
    /// Marco de la palma: origen en el hueso de la muñeca; +Z hacia los nudillos, +Y saliendo de la palma (lo mismo que usa el rig).
    /// </summary>
    [CreateAssetMenu(menuName = "SpellSimulator/Tool Grip Pose", fileName = "Agarre")]
    public class ToolGripPose : ScriptableObject
    {
        [Header("Herramienta en la mano (marco de la palma, metros y grados)")]
        [Tooltip("Dónde queda el origen de la herramienta respecto de la muñeca.")]
        public Vector3 toolPosition = new Vector3(0f, 0.03f, 0.08f);
        [Tooltip("Giro de la herramienta respecto de la palma.")]
        public Vector3 toolEuler;

        [Header("Cierre de los dedos (0 = abierto, 1 = puño)")]
        [Range(0f, 1f)] public float thumb = 0.5f;
        [Range(0f, 1f)] public float index = 0.5f;
        [Range(0f, 1f)] public float middle = 0.5f;
        [Range(0f, 1f)] public float ring = 0.7f;
        [Range(0f, 1f)] public float pinky = 0.75f;

        [Header("PC: dónde va la mano respecto del cuerpo (marco de la cabeza sin la mirada)")]
        [Tooltip("Muñeca derecha: x derecha, y arriba, z adelante, desde la cabeza.")]
        public Vector3 pcWristPosition = new Vector3(0.2f, -0.3f, 0.32f);
        [Tooltip("Giro de la palma derecha respecto del cuerpo.")]
        public Vector3 pcWristEuler;

        public Quaternion ToolRotation => Quaternion.Euler(toolEuler);
        public Quaternion PcWristRotation => Quaternion.Euler(pcWristEuler);

        /// <summary>Cierre del dedo <paramref name="digit"/> (0 pulgar .. 4 meñique).</summary>
        public float Curl(int digit)
        {
            switch (digit)
            {
                case 0: return thumb;
                case 1: return index;
                case 2: return middle;
                case 3: return ring;
                default: return pinky;
            }
        }

        public void SetCurl(int digit, float amount)
        {
            amount = Mathf.Clamp01(amount);
            switch (digit)
            {
                case 0: thumb = amount; break;
                case 1: index = amount; break;
                case 2: middle = amount; break;
                case 3: ring = amount; break;
                default: pinky = amount; break;
            }
        }
    }
}
