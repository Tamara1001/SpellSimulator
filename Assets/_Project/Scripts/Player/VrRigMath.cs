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

        /// <summary>Distancia horizontal (m) entre la cabeza y el punto de aparicion.</summary>
        public static float HeadError(Vector3 target, Vector3 headPosition)
            => Mathf.Sqrt((headPosition.x - target.x) * (headPosition.x - target.x) + (headPosition.z - target.z) * (headPosition.z - target.z));
    }
}
