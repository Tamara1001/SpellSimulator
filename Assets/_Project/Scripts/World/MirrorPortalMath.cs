using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>Calidad del reflejo según la distancia (<see cref="MirrorPortalMath.Tier"/>).</summary>
    public enum MirrorTier { Off, Far, Mid, Near }

    /// <summary>Qué se dibuja en cada nivel: alto de la textura (px), si va un reflejo por ojo, cada cuántos cuadros y con sombras.</summary>
    public readonly struct MirrorQuality
    {
        public readonly int Height;
        public readonly bool Stereo;
        public readonly int Interval;
        public readonly bool Shadows;

        public MirrorQuality(int height, bool stereo, int interval, bool shadows)
        {
            Height = height; Stereo = stereo; Interval = interval; Shadows = shadows;
        }
    }

    /// <summary>
    /// Cuentas del espejo como «portal» (tanda espejo, 2026-12-07): la cámara del reflejo se pone en el ojo reflejado, mirando
    /// perpendicular a la luna, con un frustum descentrado que pasa justo por el rectángulo de la luna. Así la textura cubre solo
    /// la luna (se muestrea con la uv de la malla), el plano cercano es la luna misma (no hace falta recorte oblicuo) y no hay
    /// matriz de reflexión ni culling invertido. La calidad baja con la distancia. Lógica pura (tests: MirrorPortalMathTests).
    /// </summary>
    public static class MirrorPortalMath
    {
        /// <summary>En VR el reflejo se apaga antes (m).</summary>
        public const float DefaultMaxDistanceVr = 3.5f;

        /// <summary>Límites entre niveles (m) y margen para no saltar de uno a otro al quedar justo en el borde.</summary>
        public const float NearVr = 1.3f, MidVr = 2.5f, NearPc = 2f, MidPc = 3.2f, Hysteresis = 0.15f;

        /// <summary>Separación de los ojos (m) si el visor no la informa.</summary>
        public const float DefaultEyeSeparation = 0.063f;

        /// <summary>Punto reflejado en el plano que pasa por <paramref name="planePoint"/> con normal <paramref name="normal"/>.</summary>
        public static Vector3 ReflectPoint(Vector3 point, Vector3 planePoint, Vector3 normal)
        {
            Vector3 n = normal.normalized;
            return point - 2f * Vector3.Dot(point - planePoint, n) * n;
        }

        /// <summary>
        /// Bordes (izquierda, derecha, abajo, arriba) en el plano cercano <paramref name="near"/> del frustum que, desde
        /// <paramref name="eye"/> y mirando hacia <paramref name="normal"/> (con <paramref name="right"/> y <paramref name="up"/>
        /// como ejes de la pantalla), pasa justo por el rectángulo de centro <paramref name="center"/> y semiejes
        /// <paramref name="half"/>. El rectángulo tiene que estar delante del ojo.
        /// </summary>
        public static Vector4 OffAxis(Vector3 eye, Vector3 center, Vector3 right, Vector3 up, Vector3 normal, Vector2 half, float near)
        {
            Vector3 rel = center - eye;
            float d = Mathf.Max(1e-4f, Vector3.Dot(rel, normal));
            float s = near / d;
            float cx = Vector3.Dot(rel, right), cy = Vector3.Dot(rel, up);
            return new Vector4((cx - half.x) * s, (cx + half.x) * s, (cy - half.y) * s, (cy + half.y) * s);
        }

        /// <summary>
        /// Punto de la luna (rectángulo de centro <paramref name="center"/>, ejes <paramref name="right"/>/<paramref name="up"/> y
        /// semiejes <paramref name="half"/>) más cercano a <paramref name="viewer"/>. Con él se mide la distancia del nivel de calidad
        /// (espejo11): con la luna de cuerpo entero (1,76 m, centro a 1,03 m) medir al centro sumaba ~0,7 m de altura y, en VR, a 1 m
        /// de la luna se quedaba en Mid. Parado delante de la luna da la distancia perpendicular.
        /// </summary>
        public static Vector3 NearestPointOnPane(Vector3 viewer, Vector3 center, Vector3 right, Vector3 up, Vector2 half)
        {
            Vector3 rel = viewer - center;
            float x = Mathf.Clamp(Vector3.Dot(rel, right), -half.x, half.x);
            float y = Mathf.Clamp(Vector3.Dot(rel, up), -half.y, half.y);
            return center + right * x + up * y;
        }

        /// <summary>Nivel de calidad para quien mira desde <paramref name="distance"/> m (con margen respecto del nivel anterior).</summary>
        public static MirrorTier Tier(float distance, bool vr, MirrorTier previous)
        {
            float near = vr ? NearVr : NearPc, mid = vr ? MidVr : MidPc;
            float nearEdge = previous == MirrorTier.Off ? near : previous >= MirrorTier.Near ? near + Hysteresis : near - Hysteresis;
            if (distance < nearEdge) return MirrorTier.Near;
            float midEdge = previous == MirrorTier.Off ? mid : previous >= MirrorTier.Mid ? mid + Hysteresis : mid - Hysteresis;
            return distance < midEdge ? MirrorTier.Mid : MirrorTier.Far;
        }

        /// <summary>
        /// Qué dibuja cada nivel. VR (Quest): nunca sombras; un reflejo por ojo solo de cerca; de lejos, textura chica (se ve
        /// borroso) y un cuadro de cada dos. PC: más resolución, sombras salvo de lejos.
        /// </summary>
        public static MirrorQuality Quality(MirrorTier tier, bool vr)
        {
            switch (tier)
            {
                case MirrorTier.Near: return vr ? new MirrorQuality(384, true, 1, false) : new MirrorQuality(720, false, 1, true);
                case MirrorTier.Mid: return vr ? new MirrorQuality(256, false, 1, false) : new MirrorQuality(480, false, 1, true);
                case MirrorTier.Far: return vr ? new MirrorQuality(160, false, 2, false) : new MirrorQuality(320, false, 1, false);
                default: return new MirrorQuality(0, false, 0, false);
            }
        }

        /// <summary>Tamaño de la textura para una luna de proporción <paramref name="aspect"/> (ancho / alto), dentro de [MinSide, MaxSide].</summary>
        public static Vector2Int PortalTextureSize(int height, float aspect)
        {
            int h = Mathf.Clamp(height, MirrorMath.MinSide, MirrorMath.MaxSide);
            int w = Mathf.Clamp(Mathf.RoundToInt(h * Mathf.Max(0.01f, aspect)), MirrorMath.MinSide, MirrorMath.MaxSide);
            return new Vector2Int(w, h);
        }

        /// <summary>¿Toca volver a dibujar este cuadro? (<paramref name="interval"/> = cada cuántos cuadros).</summary>
        public static bool ShouldRefresh(int frame, int lastFrame, int interval) => interval <= 1 || frame - lastFrame >= interval;
    }
}
