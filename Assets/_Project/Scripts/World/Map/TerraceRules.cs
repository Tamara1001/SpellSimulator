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

        // ---------------------------------------------------------------- carteles (torre23)

        /// <summary>
        /// torre23 (Tamara, 2026-12-09: «algunos carteles siguen muy en medio del camino»): los carteles de la terraza ya no van clavados en los
        /// postes del techo (r 6,1, en medio del paso) sino parados contra el parapeto, al costado de lo que explican. Medio ancho del tablero,
        /// alto de su centro sobre el piso (el borde de arriba queda a 1,65 m, bajo los ojos de VR) y separacion del parapeto (m).
        /// </summary>
        public const float CardHalfWidth = 0.65f, CardHeight = 1.4f, CardWallGap = 0.06f;
        /// <summary>Lo que el marco de madera sobresale del tablero a cada lado (MapTutorial.Note: 0,035 m).</summary>
        public const float CardTrim = 0.035f;
        /// <summary>
        /// Cuanto gira el tablero, como mucho, desde «de frente al centro» hacia quien llega (grados). torre23b: 20 (antes 25): con el
        /// cartel corrido para no tocar el parapeto, a 25 la punta de adentro quedaba casi en el borde del pasillo.
        /// </summary>
        public const float CardMaxYaw = 20f;
        /// <summary>
        /// Caras del parapeto (TowerBuilder.Sides). La cara de adentro es un poligono con los vertices en <see cref="Radius"/>: en el medio
        /// de cada cara la piedra esta mas cerca, a <see cref="ParapetApothem"/> (torre23b: el cartel metia la esquina 2-7 cm en la piedra).
        /// </summary>
        public const int ParapetSides = 20;
        /// <summary>Distancia mas corta del eje de la torre a la cara de adentro del parapeto (m).</summary>
        public static float ParapetApothem => Radius * Mathf.Cos(Mathf.PI / ParapetSides);
        /// <summary>
        /// Pasillo de juego (radios desde el eje de la torre): de la baranda del centro (4,1) mas un margen hasta 0,75 m antes del parapeto.
        /// Ningun cartel de la terraza puede tener un punto del tablero adentro.
        /// </summary>
        public const float LaneInner = 4.4f, LaneOuter = Radius - 0.75f;
        /// <summary>
        /// Angulos de los carteles (0 = este): caminar al lado del arranque, saltear entre la palanca y la valla, agacharse 10 grados antes de la
        /// viga y saltar 10 grados antes del muro (el camino baja de angulo: «antes» es mas grande). 10 grados son ~1,3 m sobre el parapeto.
        /// </summary>
        public const float MoveCardAngle = 74f + TutorialShift, SkipCardAngle = 108f + TutorialShift, CrouchCardAngle = BeamAngle + 10f,
            JumpCardAngle = JumpWallAngle + 10f;

        /// <summary>
        /// Pose de un cartel parado contra el parapeto en <paramref name="angle"/>: <paramref name="facing"/> es hacia donde mira el texto (de
        /// frente al centro, girado hacia <paramref name="viewer"/> hasta <see cref="CardMaxYaw"/>) y el centro se aleja del parapeto lo justo para
        /// que ninguna punta del marco pase de <see cref="ParapetApothem"/> menos <see cref="CardWallGap"/> (asi no toca ninguna cara del
        /// poligono, este donde este el cartel). Todo local al pie de la torre.
        /// </summary>
        public static Vector3 CardPose(float angle, float floorY, Vector3 viewer, out Vector3 facing)
        {
            float a = angle * Mathf.Deg2Rad;
            var radial = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Vector3 toViewer = viewer - radial * (Radius - 0.4f);
            toViewer.y = 0f;
            float yaw = toViewer.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp(Vector3.SignedAngle(-radial, toViewer, Vector3.up), -CardMaxYaw, CardMaxYaw);
            facing = Quaternion.AngleAxis(yaw, Vector3.up) * -radial;
            // Punta del marco a (r + w·sen, w·cos) del eje: su radio tiene que ser <= ParapetApothem - CardWallGap.
            float w = CardHalfWidth + CardTrim, wall = ParapetApothem - CardWallGap;
            float sin = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)), cos = Mathf.Cos(yaw * Mathf.Deg2Rad);
            float r = Mathf.Sqrt(wall * wall - w * cos * (w * cos)) - w * sin;
            return radial * r + Vector3.up * (floorY + CardHeight);
        }

        /// <summary>Radio mas chico del tablero (centro <paramref name="center"/>, texto hacia <paramref name="facing"/>, medio ancho dado).</summary>
        public static float CardInnerRadius(Vector3 center, Vector3 facing, float halfWidth)
        {
            Vector3 right = Vector3.Cross(Vector3.up, new Vector3(facing.x, 0f, facing.z).normalized) * halfWidth;
            float min = float.MaxValue;
            for (int i = -2; i <= 2; i++)
            {
                Vector3 p = center + right * (i * 0.5f);
                min = Mathf.Min(min, new Vector2(p.x, p.z).magnitude);
            }
            return min;
        }

        /// <summary>True si algun punto del tablero cae adentro del pasillo de juego (entre <see cref="LaneInner"/> y <see cref="LaneOuter"/>).</summary>
        public static bool CardInLane(Vector3 center, Vector3 facing, float halfWidth)
        {
            float inner = CardInnerRadius(center, facing, halfWidth);
            float outer = new Vector2(center.x, center.z).magnitude;
            return inner < LaneOuter && outer > LaneInner;
        }

        /// <summary>Avance suavizado de la apertura (0 cerrada, 1 abierta): arranca rapido y frena al final.</summary>
        public static float CenterOpenEase(float t)
        {
            t = Mathf.Clamp01(t);
            float u = 1f - t;
            return 1f - u * u * u;
        }
    }
}
