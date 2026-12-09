using UnityEngine;

namespace SpellSimulator.World.Map
{
    /// <summary>
    /// Reglas puras de la terraza-tutorial (Docs/MAPA_FLUJO_PLAN.md, §17 y v2): una viga baja (hay que agacharse) y un muro bajo
    /// (hay que saltar) cruzan la terraza de borde a borde, pasando por el centro hasta la baranda del hueco, asi que no se les da la vuelta.
    /// Una reja magica tapa la bajada hasta que se hicieron las dos cosas. Posiciones relativas al pie de la torre.
    /// </summary>
    public static class TerraceRules
    {
        /// <summary>
        /// Angulos (grados, 0 = este) de la viga y del muro bajo. terraza18 (Tamara, 2026-12-08): todo el recorrido de la terraza va
        /// <see cref="TutorialShift"/> grados hacia adelante (antes 25 y 325), para que el arranque quede donde termina el hueco de la escalera.
        /// </summary>
        public const float BeamAngle = 349f, JumpWallAngle = 289f;
        /// <summary>
        /// terraza18: cuanto se corrio el recorrido (spawn, palanca, valla, carteles, viga, muro y paso al centro). Es un multiplo de 36
        /// (la separacion de los postes del techo): cada cosa sigue igual de lejos de su poste. La reja de la bajada (<see cref="GateAngle"/>)
        /// y el hueco de la escalera no se mueven.
        /// </summary>
        public const float TutorialShift = -36f;
        /// <summary>Radio de la terraza, medio ancho de la franja que cuenta como «bajo la viga» / «sobre el muro» y altura de la terraza.</summary>
        public const float Radius = 7.7f, StripHalfWidth = 0.55f, TerraceY = 15f;
        /// <summary>Angulo de la reja que tapa la rampa (entre las barandas del hueco).</summary>
        public const float GateAngle = 195f;

        /// <summary>True si el punto esta sobre la linea de ese angulo (a cualquiera de los dos lados del centro), dentro de la franja.</summary>
        public static bool OnLine(Vector3 local, float angle, float halfWidth)
        {
            if (local.y < TerraceY - 0.5f || local.y > TerraceY + 4f) return false;
            float a = angle * Mathf.Deg2Rad;
            float cos = Mathf.Cos(a), sin = Mathf.Sin(a);
            float along = local.x * cos + local.z * sin;
            float lateral = local.x * sin - local.z * cos;
            return Mathf.Abs(lateral) <= halfWidth && Mathf.Abs(along) <= Radius;
        }

        /// <summary>Esta pasando agachado bajo la viga.</summary>
        public static bool Crouched(Vector3 local, bool low) => low && OnLine(local, BeamAngle, StripHalfWidth);

        /// <summary>Esta pasando por el aire sobre el muro bajo.</summary>
        public static bool Jumped(Vector3 local, bool grounded) => !grounded && OnLine(local, JumpWallAngle, StripHalfWidth + 0.2f);

        /// <summary>
        /// Paso al disco central de cristal (Tamara, 2026-12-07): un hueco en la baranda interior, despues del muro y antes de la reja
        /// (terraza18: el camino va 50 → 349 viga → 289 muro → 234 → 195 reja; antes 90 → 25 → 325 → 270). Medio arco en grados: 9 grados a
        /// r 4,1 son ~1,3 m de paso.
        /// </summary>
        public const float CenterGateAngle = 234f, CenterGateHalfArc = 9f;

        /// <summary>
        /// ¿Esta abierto el paso al centro? Fuera del tutorial siempre; durante el tutorial, cuando ya se agacho y salto en esta vuelta
        /// o en una anterior (queda guardado).
        /// </summary>
        public static bool CenterOpen(bool tutorialActive, bool movesDone, bool learnedBefore) => !tutorialActive || movesDone || learnedBefore;

        /// <summary>Segundos que tarda en abrirse la barrera del centro (los barrotes se hunden y sube un aro de luz).</summary>
        public const float CenterOpenSeconds = 1.1f;

        /// <summary>Avance suavizado de la apertura (0 cerrada, 1 abierta): arranca rapido y frena al final.</summary>
        public static float CenterOpenEase(float t)
        {
            t = Mathf.Clamp01(t);
            float u = 1f - t;
            return 1f - u * u * u;
        }
    }
}
