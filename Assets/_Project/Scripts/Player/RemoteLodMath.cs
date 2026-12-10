using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>Nivel de detalle de un jugador remoto (opt-faseB-red).</summary>
    public enum RemoteLod : byte
    {
        /// <summary>Cerca: todo como siempre (cada cuadro, dedos, sombras, calidad de pielado original).</summary>
        Near = 0,
        /// <summary>Media distancia: pose cada 2 cuadros, sin sombras, pielado de 2 huesos.</summary>
        Mid = 1,
        /// <summary>Lejos: pose cada 4 cuadros, sin dedos, pielado de 1 hueso.</summary>
        Far = 2,
        /// <summary>Lejos o a media distancia y fuera de vista: pose cada 8 cuadros (para no aparecer congelado al girar).</summary>
        Hidden = 3,
    }

    /// <summary>
    /// LOD de los jugadores remotos (fase B de OPTIMIZACION_2026-12-08, hallazgo H5 de la auditoría de red): cuánto detalle y cada cuántos
    /// cuadros se anima el cuerpo del vestidor, las manos de VR y el Brushbuddy de otro jugador según la distancia a la cámara local y si se ve.
    /// Lógica pura (la usa <c>Net.NetPlayer</c>). Cerca nunca pasa a «fuera de vista»: el espejo falso (espejo18) clona a los remotos cercanos
    /// compartiendo sus huesos, así que un remoto a tu espalda que se ve en el espejo tiene que seguir posándose.
    /// </summary>
    public static class RemoteLodMath
    {
        /// <summary>Hasta acá (m) es «cerca». Cubre todo lo que puede reflejar un espejo falso (ver test MirrorReach).</summary>
        public const float NearDistance = 12f;
        /// <summary>Desde acá (m) es «lejos».</summary>
        public const float FarDistance = 30f;
        /// <summary>Margen (m) para salir de un nivel hacia uno más barato: evita que parpadee en el borde.</summary>
        public const float Hysteresis = 2f;

        /// <summary>Nivel para este cuadro. <paramref name="visible"/>: algún renderer del cuerpo lo ve una cámara.</summary>
        public static RemoteLod Level(float distance, bool visible, RemoteLod previous)
        {
            RemoteLod byDistance = ByDistance(distance, previous == RemoteLod.Hidden ? RemoteLod.Far : previous);
            if (byDistance == RemoteLod.Near) return RemoteLod.Near;
            return visible ? byDistance : RemoteLod.Hidden;
        }

        /// <summary>Nivel solo por distancia, con histéresis respecto del anterior (Near, Mid o Far).</summary>
        public static RemoteLod ByDistance(float distance, RemoteLod previous) => ByDistance(distance, previous, 1f);

        /// <summary>
        /// Nivel para este cuadro con el ajuste «Jugadores lejanos» (rendimiento26, V8): <paramref name=scale/> multiplica la distancia de
        /// «lejos» (0,66 = se simplifican antes, 1,5 = después). «Cerca» nunca baja de <see cref="NearDistance"/>: cubre el espejo falso.
        /// </summary>
        public static RemoteLod Level(float distance, bool visible, RemoteLod previous, float scale)
        {
            RemoteLod byDistance = ByDistance(distance, previous == RemoteLod.Hidden ? RemoteLod.Far : previous, scale);
            if (byDistance == RemoteLod.Near) return RemoteLod.Near;
            return visible ? byDistance : RemoteLod.Hidden;
        }

        /// <summary>Distancias (cerca, lejos) con el multiplicador del ajuste; «lejos» queda siempre más allá de «cerca» y su margen.</summary>
        public static void Distances(float scale, out float near, out float far)
        {
            float s = scale > 0f ? scale : 1f;
            near = s > 1f ? NearDistance * s : NearDistance;
            far = Mathf.Max(near + 2f * Hysteresis, FarDistance * s);
        }

        private static RemoteLod ByDistance(float distance, RemoteLod previous, float scale)
        {
            if (float.IsNaN(distance)) return RemoteLod.Near;
            Distances(scale, out float near, out float far);
            float nearOut = previous == RemoteLod.Near ? near + Hysteresis : near;
            if (distance <= nearOut) return RemoteLod.Near;
            float farIn = previous == RemoteLod.Far ? far : far + Hysteresis;
            return distance > farIn ? RemoteLod.Far : RemoteLod.Mid;
        }

        /// <summary>Cada cuántos cuadros se posa (1 = todos).</summary>
        public static int Interval(RemoteLod level)
        {
            switch (level)
            {
                case RemoteLod.Mid: return 2;
                case RemoteLod.Far: return 4;
                case RemoteLod.Hidden: return 8;
                default: return 1;
            }
        }

        /// <summary>True si a este jugador le toca posarse en este cuadro. <paramref name="stagger"/> reparte a los remotos entre cuadros.</summary>
        public static bool Due(int frame, int interval, int stagger)
        {
            if (interval <= 1) return true;
            int r = (frame + stagger) % interval;
            return (r < 0 ? r + interval : r) == 0;
        }

        /// <summary>Proyecta sombras (solo cerca).</summary>
        public static bool Shadows(RemoteLod level) => level == RemoteLod.Near;

        /// <summary>Se animan los dedos de las manos de VR.</summary>
        public static bool Fingers(RemoteLod level) => level == RemoteLod.Near || level == RemoteLod.Mid;

        /// <summary>El Brushbuddy remoto se piela aunque esté fuera de vista (KI-160: solo cerca, donde se nota si se apaga de golpe).</summary>
        public static bool BuddyAlwaysSkinned(RemoteLod level) => level == RemoteLod.Near;

        /// <summary>Huesos por vértice del pielado: cerca el original, a media distancia hasta 2 y lejos 1.</summary>
        public static SkinQuality Quality(RemoteLod level, SkinQuality original)
        {
            int limit = level == RemoteLod.Near ? 4 : level == RemoteLod.Mid ? 2 : 1;
            int bones = original == SkinQuality.Auto ? 4 : (int)original;
            int chosen = Mathf.Min(bones, limit);
            if (level == RemoteLod.Near) return original;
            return chosen >= 4 ? SkinQuality.Bone4 : chosen >= 2 ? SkinQuality.Bone2 : SkinQuality.Bone1;
        }
    }
}
