using UnityEngine;

namespace SpellSimulator.Net
{
    /// <summary>
    /// Lo puro de las manos en red (manitos de VR que ven los demás): posición de la muñeca en milímetros (short, relativa al
    /// avatar) y cierre de cada dedo en un byte. La rotación usa <see cref="NetBodyMath.PackRotation"/>. Con tests EditMode.
    /// </summary>
    public static class NetHandMath
    {
        /// <summary>Cada cuánto el dueño manda sus manos (20 Hz).</summary>
        public const float SendInterval = 0.05f;
        public const int Digits = 5;
        private const float Millimeters = 1000f;

        public static short PackMeters(float meters) =>
            (short)Mathf.Clamp(Mathf.Round(meters * Millimeters), -32767f, 32767f);

        public static float UnpackMeters(short millimeters) => millimeters / Millimeters;

        public static byte PackCurl(float curl) => (byte)Mathf.Clamp(Mathf.Round(curl * 255f), 0f, 255f);

        public static float UnpackCurl(byte curl) => curl / 255f;
    }
}
