using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// puente25 (Tamara: «el puente sobre el agua sigue medio roto, llega a tocar el agua, se tambalea raro y no se puede caminar
    /// normal»): forma y movimiento del puente colgante con tablas CINEMATICAS. En vez de una cadena de tablas con juntas (que el
    /// cuerpo del jugador empujaba y el solver sacudia), cada tabla va a un punto de una curva calculada: la caida de reposo, un
    /// hundimiento suave bajo quien camina (resorte amortiguado que sigue a la carga) y un vaiven de costado chico. Todo acotado:
    /// el tablero nunca baja de <see cref="LowestDeck"/>. Logica pura, con test EditMode.
    /// </summary>
    public static class BridgeSwayMath
    {
        /// <summary>Caida del tablero al medio en reposo (m): una flecha chica.</summary>
        public const float RestSag = 0.15f;
        /// <summary>Cuanto se hunde (m) bajo una persona parada encima.</summary>
        public const float LoadDip = 0.07f;
        /// <summary>Tope del hundimiento (m): carga, rebote y golpes juntos nunca bajan mas.</summary>
        public const float MaxDip = 0.12f;
        /// <summary>Tope hacia arriba (m) del rebote.</summary>
        public const float MaxRise = 0.04f;
        /// <summary>Resorte del hundimiento: ~0,8 Hz, poco rebote.</summary>
        public const float DipOmega = 5f, DipZeta = 0.45f;
        /// <summary>Resorte del vaiven de costado: lento (~0,4 Hz) y que se apaga en unos 2 s.</summary>
        public const float SwayOmega = 2.4f, SwayZeta = 0.2f;
        /// <summary>Tope del vaiven de costado al medio (m).</summary>
        public const float MaxSway = 0.05f;
        /// <summary>Vaiven (m) por cada metro que quien camina se corre del eje del tablero.</summary>
        public const float SwayPerOffset = 0.06f;
        /// <summary>Giro del tablero (grados) por metro de vaiven: con el tope, 3°.</summary>
        public const float RollPerSway = 60f;
        /// <summary>Hamaqueo de fondo (m) y su periodo (s): el puente nunca queda del todo quieto.</summary>
        public const float AmbientSway = 0.008f, AmbientPeriod = 4.5f;
        /// <summary>fisica30 (Tamara: «el viento no le afecta al puente»): vaiven de costado maximo (m) que puede imponer el viento al medio del tablero.</summary>
        public const float MaxWindSway = 0.28f;
        /// <summary>Vaiven (m) por cada m/s de viento de costado (un chorro de ~8 m/s lo lleva casi al tope).</summary>
        public const float SwayPerWindSpeed = 0.035f;
        /// <summary>Giro maximo del tablero (grados): con el vaiven del viento el tablero se inclina pero nunca vuelca.</summary>
        public const float MaxRoll = 14f;
        /// <summary>Ráfagas: cuanto varia el viento (0-1) y su periodo (s), para que no sea una inclinación fija.</summary>
        public const float GustDepth = 0.25f, GustPeriod = 1.7f;
        /// <summary>Velocidad de hundimiento (m/s) por kg·m/s de un golpe que no corta, y su tope.</summary>
        public const float ImpactScale = 0.0025f, MaxImpactSpeed = 0.6f;
        /// <summary>Distancia minima (m) de lo mas bajo del tablero al agua.</summary>
        public const float MinClearance = 0.8f;
        /// <summary>Cuanto (m) sale el tablero sobre la orilla mas alta en los anclajes.</summary>
        public const float GroundLift = 0.15f;

        /// <summary>Forma del hundimiento bajo una carga en <paramref name="loadT"/> (0 en los anclajes, 1 bajo la carga), como una soga tirante con un peso.</summary>
        public static float LoadShape(float t, float loadT)
        {
            t = Mathf.Clamp01(t);
            loadT = Mathf.Clamp(loadT, 0.05f, 0.95f);
            return t <= loadT ? t / loadT : (1f - t) / (1f - loadT);
        }

        /// <summary>Forma del vaiven de costado: 0 en los anclajes, 1 al medio.</summary>
        public static float SwayShape(float t) => Mathf.Sin(Mathf.PI * Mathf.Clamp01(t));

        /// <summary>Un paso (Euler semi-implicito, estable con el paso fijo de 0,02 s) de un resorte amortiguado hacia <paramref name="target"/>.</summary>
        public static void Spring(ref float x, ref float v, float target, float omega, float zeta, float dt)
        {
            float a = -omega * omega * (x - target) - 2f * zeta * omega * v;
            v += a * dt;
            x += v * dt;
        }

        /// <summary>Acota el hundimiento; si toca el tope, frena la velocidad que lo empuja afuera.</summary>
        public static void ClampDip(ref float dip, ref float v)
        {
            if (dip > MaxDip) { dip = MaxDip; if (v > 0f) v = 0f; }
            else if (dip < -MaxRise) { dip = -MaxRise; if (v < 0f) v = 0f; }
        }

        /// <summary>Acota el vaiven de costado igual que <see cref="ClampDip"/>.</summary>
        public static void ClampSway(ref float sway, ref float v)
        {
            if (sway > MaxSway) { sway = MaxSway; if (v > 0f) v = 0f; }
            else if (sway < -MaxSway) { sway = -MaxSway; if (v < 0f) v = 0f; }
        }

        /// <summary>Acota el vaiven de costado a <paramref name="max"/> (el del viento es mayor que el del paso).</summary>
        public static void ClampSway(ref float sway, ref float v, float max)
        {
            if (sway > max) { sway = max; if (v > 0f) v = 0f; }
            else if (sway < -max) { sway = -max; if (v < 0f) v = 0f; }
        }

        /// <summary>Vaiven buscado por un viento de costado de <paramref name="lateralWind"/> m/s (con signo, acotado) en el instante <paramref name="time"/>.</summary>
        public static float WindSwayTarget(float lateralWind, float time)
        {
            float gust = 1f + GustDepth * Mathf.Sin(time * (2f * Mathf.PI / GustPeriod));
            return Mathf.Clamp(lateralWind * SwayPerWindSpeed * gust, -MaxWindSway, MaxWindSway);
        }

        /// <summary>Vaiven buscado por alguien corrido <paramref name="lateral"/> m del eje (acotado).</summary>
        public static float SwayTarget(float lateral) => Mathf.Clamp(lateral * SwayPerOffset, -MaxSway, MaxSway);

        /// <summary>Velocidad de hundimiento (m/s) que suma un golpe de <paramref name="momentum"/> kg·m/s que no corta la tabla.</summary>
        public static float ImpactKick(float momentum) => Mathf.Min(MaxImpactSpeed, Mathf.Max(0f, momentum) * ImpactScale);

        /// <summary>Hamaqueo de fondo en el instante <paramref name="time"/> (s).</summary>
        public static float Ambient(float time) => AmbientSway * Mathf.Sin(time * (2f * Mathf.PI / AmbientPeriod));

        /// <summary>
        /// Punto de la cara de arriba del tablero en la fraccion <paramref name="t"/> del tramo: caida de reposo <paramref name="sag"/>, hundimiento
        /// <paramref name="dip"/> con la carga en <paramref name="loadT"/> y vaiven <paramref name="sway"/> hacia <paramref name="side"/>.
        /// </summary>
        public static Vector3 DeckPoint(Vector3 a, Vector3 b, Vector3 side, float sag, float t, float dip, float loadT, float sway)
            => RopeMath.PointAt(a, b, sag, t) + Vector3.down * (dip * LoadShape(t, loadT)) + side * (sway * SwayShape(t));

        /// <summary>Giro del tablero (grados) en la fraccion <paramref name="t"/> con vaiven <paramref name="sway"/>.</summary>
        public static float Roll(float t, float sway) => Mathf.Clamp(sway * RollPerSway * SwayShape(t), -MaxRoll, MaxRoll);

        /// <summary>
        /// Altura del tablero en los anclajes: la orilla mas alta + <see cref="GroundLift"/>, y nunca tan baja que lo mas hundido quede a menos
        /// de <see cref="MinClearance"/> del agua.
        /// </summary>
        public static float DeckHeight(float groundA, float groundB, float waterLevel, float sag)
            => Mathf.Max(Mathf.Max(groundA, groundB) + GroundLift, waterLevel + MinClearance + sag + MaxDip);

        /// <summary>Lo mas bajo que puede quedar la cara de arriba del tablero con los anclajes a <paramref name="anchorY"/>.</summary>
        public static float LowestDeck(float anchorY, float sag) => anchorY - sag - MaxDip;
    }
}
