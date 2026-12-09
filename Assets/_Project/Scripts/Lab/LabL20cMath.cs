using UnityEngine;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Laboratorio 20 (L20c): «fantasmas» del campo. Una flecha en el piso muestra hacia dónde y qué tan fuerte va a soplar el
    /// viento, y un aro muestra dónde y qué tan grande prende el fuego, antes de agregarlos. Brillan un momento después de cada
    /// cambio, para que se vea qué movió cada control.
    /// </summary>
    public static class LabGhostMath
    {
        /// <summary>Largo de la flecha del viento (m) con velocidad 0 y con la máxima.</summary>
        public const float WindMinLength = 0.8f, WindMaxLength = 3.2f, WindMaxSpeed = 20f;
        /// <summary>Segundos que dura el brillo después de un cambio, y brillo en reposo.</summary>
        public const float FlashSeconds = 1.2f, IdleGlow = 0.35f;

        /// <summary>Largo de la flecha para una velocidad (m/s), recortado al rango del catálogo.</summary>
        public static float WindLength(float speed) =>
            Mathf.Lerp(WindMinLength, WindMaxLength, Mathf.Clamp01(speed / WindMaxSpeed));

        /// <summary>Brillo (multiplica el color) <paramref name="sinceChange"/> segundos después del último cambio.</summary>
        public static float Glow(float sinceChange)
        {
            if (sinceChange < 0f || sinceChange >= FlashSeconds) return IdleGlow;
            return Mathf.Lerp(1f, IdleGlow, sinceChange / FlashSeconds);
        }
    }

    /// <summary>
    /// Laboratorio 20 (L20c): guía de 3 pasos (① Elegí los glifos, ② Dibujá o ajustá, ③ Tocá LANZAR). Se enciende el paso en que
    /// está el jugador, contado desde el último lanzamiento.
    /// </summary>
    public static class LabStepGuideMath
    {
        public const int StepCount = 3;
        public static readonly string[] Labels = { "Elegí los glifos", "Dibujá o ajustá", "Tocá LANZAR" };

        /// <summary>
        /// Paso actual (1..3): sin cambios desde el último lanzamiento, el 1; si ya eligió un glifo pero no ajustó nada más, el 2; si
        /// ajustó algo (otra variable o el dibujo), el 3.
        /// </summary>
        public static int Current(bool glyphChosen, bool adjusted)
        {
            if (adjusted) return 3;
            return glyphChosen ? 2 : 1;
        }

        /// <summary>¿La variable del sello es un glifo (sigilo o signo)?</summary>
        public static bool IsGlyph(LabSealVarId id) => id == LabSealVarId.Sigil || id == LabSealVarId.SignType;
    }
}
