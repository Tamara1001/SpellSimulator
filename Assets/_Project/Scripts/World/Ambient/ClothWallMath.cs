using UnityEngine;

namespace SpellSimulator.World.Ambient
{
    /// <summary>
    /// banderas25 (Tamara: «los banderines de la torre a veces se entierran en la piedra al flamear»): limite de pared del flameo de las telas
    /// (<see cref="AmbientCloth"/>). El shader (StylizedLit, ApplyClothOS) mueve cada fila de la tela sobre su normal (Z local); los
    /// estandartes de la torre cuelgan a ~4,5 cm del muro y el flameo llegaba a ±20 cm con rafaga: se metian en la piedra.
    /// Ahora cada tela sabe cuanto aire tiene detras (-Z) y delante (+Z) hasta una pared (<see cref="AmbientCloth.MeasureWall"/>, al cargar):
    /// - hacia la pared el desplazamiento se recorta suave (<see cref="Limit"/>: nunca llega a la pared), asi flamea hacia afuera;
    /// - cerca de una pared toda la amplitud baja (<see cref="AmplitudeScale"/>);
    /// - si cuelga pegada al muro (menos de <see cref="MinGap"/>) se la separa un poco.
    /// Misma cuenta que el shader (el limite se aplica a cada fila antes de interpolar, asi la tela y sus adornos siguen pegados y la sombra
    /// la sigue igual que en banderas22). Logica pura (tests: ClothWallMathTests).
    /// </summary>
    public static class ClothWallMath
    {
        /// <summary>Aire (m) a partir del cual no hay pared: sin limite. Igual a CLOTH_FREE_GAP de StylizedLit.shader (lo chequea un test).</summary>
        public const float FreeGap = 0.5f;
        /// <summary>Alcance (m) de la busqueda de pared desde la tela.</summary>
        public const float Probe = 0.6f;
        /// <summary>Margen (m) que se deja entre la tela y la pared.</summary>
        public const float Margin = 0.01f;
        /// <summary>Aire minimo (m): una tela mas pegada que esto se separa del muro hasta tenerlo.</summary>
        public const float MinGap = 0.03f;
        /// <summary>Amplitud con la pared encima y aire (m) desde el que vuelve a ser la entera.</summary>
        public const float NearScale = 0.6f, FullScaleGap = 0.2f;

        /// <summary>Recorte suave hacia un limite <paramref name="gap"/> (m): pendiente 1 al empezar, nunca lo alcanza. Sin pared, igual.</summary>
        public static float Limit(float x, float gap)
        {
            if (gap >= FreeGap) return x;
            if (gap <= 0f) return 0f;
            return gap * (1f - Mathf.Exp(-x / gap));
        }

        /// <summary>Amplitud (fraccion) segun la pared mas cercana.</summary>
        public static float AmplitudeScale(float back, float front) =>
            Mathf.Lerp(NearScale, 1f, Mathf.Clamp01(Mathf.Min(back, front) / FullScaleGap));

        /// <summary>Desplazamiento en Z local de una fila con el limite de pared: <paramref name="back"/> aire detras (-Z), <paramref name="front"/> delante.</summary>
        public static float Clamp(float z, float back, float front)
        {
            z *= AmplitudeScale(back, front);
            return z >= 0f ? Limit(z, front) : -Limit(-z, back);
        }

        /// <summary>Aire (m) desde la cara de la tela hasta la pared: distancia del rayo desde el pivote menos lo que la tela sobresale, con margen; sin pared, libre.</summary>
        public static float Gap(float hitDistance, float clothExtent, bool hit)
        {
            if (!hit) return FreeGap;
            return Mathf.Clamp(hitDistance - clothExtent - Margin, 0f, FreeGap);
        }

        /// <summary>Aire redondeado hacia abajo al centimetro (las telas con el mismo aire comparten material).</summary>
        public static float Quantize(float gap) => gap >= FreeGap ? FreeGap : Mathf.Floor(gap * 100f) / 100f;

        /// <summary>Cuanto separar del muro (m, &gt;= 0) una tela con ese aire.</summary>
        public static float Separation(float gap) => gap < MinGap ? MinGap - gap : 0f;
    }
}
