using UnityEngine;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Donde un hechizo de fuego puede prender el pasto: puntos del suelo bajo el sello y a lo largo de hacia donde sale
    /// (proyectados en XZ; la altura la pone quien llama con el terreno). Solo se prende el que el hechizo de verdad alcanza
    /// (<c>MagicField.ExposureAt</c> &gt;= <see cref="MinGroundExposure"/>): un fueguito que flota sobre la hoja o un chorro hacia
    /// el frente ya no queman el piso de atras (pedido de Tamara, 2026-12-06).
    /// </summary>
    public static class FireGroundMath
    {
        /// <summary>Exposicion minima en el suelo para prenderlo (GroundReactions marca desde 0,15; el pasto pide mas).</summary>
        public const float MinGroundExposure = 0.3f;
        /// <summary>Puntos a lo largo del alcance (ademas del de abajo del sello).</summary>
        public const int AlongSamples = 4;
        public const int MaxSamples = AlongSamples + 1;

        /// <summary>
        /// Llena <paramref name="results"/> (largo &gt;= <see cref="MaxSamples"/>) con puntos XZ (y = 0): el de abajo del origen y
        /// <see cref="AlongSamples"/> a lo largo de la proyeccion horizontal de <paramref name="direction"/>, hasta <paramref name="reach"/>.
        /// Si la direccion es casi vertical solo devuelve el de abajo. Devuelve cuantos puntos escribio.
        /// </summary>
        public static int GroundSamples(Vector3 origin, Vector3 direction, float reach, Vector3[] results)
        {
            results[0] = new Vector3(origin.x, 0f, origin.z);
            Vector3 flat = new Vector3(direction.x, 0f, direction.z);
            float len = flat.magnitude;
            if (len < 0.2f || reach <= 0f) return 1;
            flat /= len;
            for (int i = 1; i <= AlongSamples; i++)
            {
                Vector3 p = origin + flat * (reach * i / AlongSamples);
                results[i] = new Vector3(p.x, 0f, p.z);
            }
            return MaxSamples;
        }

        /// <summary>El hechizo esta tan alto que ni su alcance llega al suelo: no hace falta muestrear.</summary>
        public static bool OutOfReach(float heightAboveGround, float reach) => heightAboveGround > reach + 0.5f;
    }
}
