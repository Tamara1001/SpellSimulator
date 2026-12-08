using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Matematica pura del cuerpo del jugador con el visor: girar alrededor de la cabeza sin bajar al jugador del piso,
    /// y ubicar la CABEZA (no el origen del rig) en un punto de aparicion. La usan <see cref="PlayerLook"/> y <see cref="PlayerSpawn"/>.
    /// </summary>
    public static class VrRigMath
    {
        /// <summary>Margen (m) sobre el piso al re-apoyar el cuerpo.</summary>
        public const float GroundSkin = 0.02f;

        /// <summary>
        /// Posicion del cuerpo despues de girar <paramref name="degrees"/> alrededor de la vertical que pasa por la cabeza.
        /// Solo cambia X y Z: la altura del cuerpo queda igual (un giro nunca sube ni baja al jugador por si mismo).
        /// </summary>
        public static Vector3 RotateAroundHead(Vector3 bodyPosition, Vector3 headPosition, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            float sin = Mathf.Sin(rad), cos = Mathf.Cos(rad);
            float dx = bodyPosition.x - headPosition.x, dz = bodyPosition.z - headPosition.z;
            // Mismo sentido que Quaternion.AngleAxis(degrees, Vector3.up).
            return new Vector3(headPosition.x + dx * cos + dz * sin, bodyPosition.y, headPosition.z - dx * sin + dz * cos);
        }

        /// <summary>
        /// Altura del centro del cuerpo para que la esfera de los pies (radio <paramref name="radius"/>) no quede bajo el piso,
        /// dado el resultado de un SphereCast hacia abajo desde <paramref name="originY"/> que toco a <paramref name="hitDistance"/>.
        /// </summary>
        public static float CenterYFromSphereHit(float originY, float hitDistance, float feetOffset, float radius)
            => originY - hitDistance + feetOffset - radius + GroundSkin;

        /// <summary>Nunca baja el cuerpo: devuelve la mayor entre la altura actual y la minima sobre el piso.</summary>
        public static float LiftAbove(float currentCenterY, float minCenterY) => Mathf.Max(currentCenterY, minCenterY);

        /// <summary>
        /// Posicion del cuerpo para que la cabeza quede en XZ del punto de aparicion (y el cuerpo a su altura).
        /// Compensa que el jugador se haya movido fisicamente (la cabeza no esta sobre el origen del rig).
        /// </summary>
        public static Vector3 PlaceHeadAt(Vector3 target, Vector3 bodyPosition, Vector3 headPosition)
            => new Vector3(target.x - (headPosition.x - bodyPosition.x), target.y, target.z - (headPosition.z - bodyPosition.z));

        /// <summary>
        /// KI-168: corrimiento horizontal del origen del rig (XR Origin) para que la cabeza quede sobre <paramref name="target"/> SIN mover
        /// el cuerpo. Antes se movia la capsula lo que la cabeza estaba corrida del centro del area de juego: en el balcon de la terraza
        /// (1,1 m de ancho) quedaba sobre el parapeto o del otro lado y el jugador caia de la torre.
        /// </summary>
        public static Vector3 RigShiftToHead(Vector3 target, Vector3 headPosition)
            => new Vector3(target.x - headPosition.x, 0f, target.z - headPosition.z);

        /// <summary>
        /// KI-189: giro en el lugar. El jugador gira <paramref name="degrees"/> sobre su propio pivote (<paramref name="root"/>, la capsula
        /// no se mueve) y este es el corrimiento horizontal del rig para que la cabeza quede donde estaba. Antes se giraba alrededor de la
        /// cabeza moviendo la capsula sin chequear colisiones: con la cabeza lejos del cuerpo, la capsula saltaba y atravesaba paredes.
        /// </summary>
        public static Vector3 TurnInPlaceRigShift(Vector3 root, Vector3 head, float degrees)
        {
            Vector3 rotated = root + Quaternion.AngleAxis(degrees, Vector3.up) * (head - root);
            return new Vector3(head.x - rotated.x, 0f, head.z - rotated.z);
        }

        /// <summary>
        /// KI-190: salto horizontal (m) de la pose del visor dentro del espacio de tracking, de un cuadro al otro, a partir del cual
        /// es un recentrado (o una perdida y recuperacion del tracking) y no un movimiento real: una cabeza no recorre 25 cm en 14 ms.
        /// </summary>
        public const float TrackingJump = 0.25f;

        /// <summary>True si la pose local del visor salto como en un recentrado (ver <see cref="TrackingJump"/>). Solo cuenta el plano.</summary>
        public static bool IsTrackingJump(Vector3 previousLocal, Vector3 currentLocal) => HeadError(previousLocal, currentLocal) > TrackingJump;

        /// <summary>Radio (m) de la esfera con que se mide si la cabeza real atraviesa una pared, y separacion minima con la pared.</summary>
        public const float HeadRadius = 0.12f;

        /// <summary>
        /// Cabeza en la pared (VR, planta baja de la torre, 2026-12-07): la cabeza real esta a <paramref name="headDistance"/> (m, en el plano)
        /// del cuerpo y la esfera de la cabeza choca a <paramref name="hitDistance"/> (o infinito si nada). Devuelve cuanto hay que traer la
        /// cabeza hacia el cuerpo (m, &gt;= 0) para que no quede del otro lado. El cuerpo nunca se mueve: se corre el rig.
        /// </summary>
        public static float HeadPullBack(float headDistance, float hitDistance)
            => float.IsInfinity(hitDistance) || hitDistance >= headDistance ? 0f : headDistance - Mathf.Max(0f, hitDistance);

        /// <summary>Distancia horizontal (m) entre la cabeza y el punto de aparicion.</summary>
        public static float HeadError(Vector3 target, Vector3 headPosition)
            => Mathf.Sqrt((headPosition.x - target.x) * (headPosition.x - target.x) + (headPosition.z - target.z) * (headPosition.z - target.z));
    }
}
