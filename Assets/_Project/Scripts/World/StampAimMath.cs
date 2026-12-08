using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// [VR] Punteria del sello (sellos-vr): con que rotacion se lleva en la mano para que la base apunte por el rayo visible del
    /// mando, y cual es el golpe valido mas cercano sin contar al jugador. Logica pura, con test EditMode.
    /// </summary>
    public static class StampAimMath
    {
        /// <summary>
        /// Rotacion local del sello en el punto de agarre del mando: su base (-Y local) queda sobre el rayo visible, que es el
        /// adelante del mando girado <paramref name="rayPitch"/> grados sobre su X (PlayerInteractor.VrRayPitch, como la pluma).
        /// </summary>
        public static Quaternion HeldRotationVr(float rayPitch)
        {
            Vector3 aim = Quaternion.AngleAxis(rayPitch, Vector3.right) * Vector3.forward;
            return Quaternion.FromToRotation(Vector3.down, aim);
        }

        /// <summary>
        /// El golpe mas cercano de los primeros <paramref name="count"/> que no cuelga de <paramref name="self"/>, salvo lo que
        /// <paramref name="keep"/> acepte (el grimorio en la otra mano: se apunta a el para cargar el sello).
        /// </summary>
        public static bool Nearest(RaycastHit[] hits, int count, Transform self, System.Func<Collider, bool> keep, out RaycastHit best)
        {
            best = default;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider c = hits[i].collider;
                if (c == null || hits[i].distance >= bestDistance) continue;
                if (self != null && c.transform.IsChildOf(self) && (keep == null || !keep(c))) continue;
                best = hits[i];
                bestDistance = hits[i].distance;
            }
            return bestDistance < float.MaxValue;
        }
    }
}
