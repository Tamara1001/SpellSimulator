using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Flotacion con fisica (flotar-fisico, Tamara 2026-12-08: «que tengan fisica y puedan salir volando»): lo que queda flotando
    /// (<see cref="PinnedBody"/>) es un cuerpo dinamico sin gravedad que un resorte amortiguado lleva a su lugar.
    /// flotar20 (Tamara 2026-12-09: «se sienten muy tiesas», sin volver al bamboleo): resortes mas blandos y con algo de inercia (ζ ≈ 0,5:
    /// se pasa un poco una vez y se acomoda, sin vaiven quieto). Ahora tambien vuelve de costado y de giro:
    /// - Posicion: si lo empujan o lo tocan se corre y vuelve a su lugar. Con una correa de <see cref="Leash"/> m: un golpe mas fuerte (un hechizo)
    ///   arrastra el lugar y queda flotando cerca de donde lo dejo el golpe, como antes.
    /// - Giro: los golpes y el viento lo giran un poco y vuelve a su orientacion; con una correa de <see cref="TurnLeash"/>° (un golpe que lo da
    ///   vuelta lo deja girado).
    /// Todo en <see cref="ForceMode.Acceleration"/>: un banco y una hoja responden igual. Logica pura (tests: FloatSpringMathTests).
    /// </summary>
    public static class FloatSpringMath
    {
        /// <summary>Resorte vertical (1/s²) y su amortiguacion (1/s): ω ≈ 2,6 rad/s, ζ ≈ 0,53 (antes 18 y 6: ω 4,2, ζ 0,7, tieso).</summary>
        public const float Stiffness = 7f, Damping = 2.8f;
        /// <summary>Resorte de costado (1/s²) y su amortiguacion (1/s): ω ≈ 1,7 rad/s, ζ ≈ 0,52. Mas blando que el vertical: se deja llevar.</summary>
        public const float SideStiffness = 3f, SideDamping = 1.8f;
        /// <summary>Correa de costado (m): mas lejos de su lugar, el lugar se arrastra con el cuerpo (no vuelve de mas de esto).</summary>
        public const float Leash = 1.5f;
        /// <summary>Resorte del giro (1/s²) y su amortiguacion (1/s): ω = 2 rad/s, ζ ≈ 0,55.</summary>
        public const float TurnStiffness = 4f, TurnDamping = 2.2f;
        /// <summary>Correa del giro (grados): girado mas que esto, la orientacion de reposo se arrastra.</summary>
        public const float TurnLeash = 30f;
        /// <summary>Giro (rad/s) que le da el empujon de la palma en VR (VrHandPush): se inclina hacia donde va y vuelve.</summary>
        public const float PushSpin = 1.5f;
        /// <summary>Topes (m/s² y rad/s²): un hechizo que lo sube 10 m no lo devuelve como una catapulta.</summary>
        public const float MaxAcceleration = 25f, MaxSpinAcceleration = 20f;
        /// <summary>Quieto: a menos de esto de su lugar (m), mas lento que esto (m/s), a menos de esto de su orientacion (grados) y girando menos que esto (rad/s)...</summary>
        public const float SettleHeight = 0.02f, SettleSpeed = 0.05f, SettleAngle = 1f, SettleSpin = 0.1f;
        /// <summary>... durante estos pasos de fisica seguidos: ahi se lo duerme (sin fuerzas, sin costo y sin poses por red).</summary>
        public const int SettleSteps = 10;

        /// <summary>Aceleracion lineal hacia su lugar; <paramref name="offset"/> = lugar - posicion (m, mundo).</summary>
        public static Vector3 Acceleration(Vector3 offset, Vector3 velocity)
        {
            var a = new Vector3(SideStiffness * offset.x - SideDamping * velocity.x,
                                Stiffness * offset.y - Damping * velocity.y,
                                SideStiffness * offset.z - SideDamping * velocity.z);
            return Vector3.ClampMagnitude(a, MaxAcceleration);
        }

        /// <summary>El lugar con la correa: de costado nunca queda a mas de <see cref="Leash"/> m del cuerpo; la altura no cambia.</summary>
        public static Vector3 DragAnchor(Vector3 anchor, Vector3 position)
        {
            var side = new Vector2(anchor.x - position.x, anchor.z - position.z);
            if (side.sqrMagnitude <= Leash * Leash) return anchor;
            side = side.normalized * Leash;
            return new Vector3(position.x + side.x, anchor.y, position.z + side.y);
        }

        /// <summary>Giro que falta para volver a <paramref name="anchor"/> desde <paramref name="current"/>: eje * radianes (mundo).</summary>
        public static Vector3 TurnOffset(Quaternion anchor, Quaternion current)
        {
            Quaternion q = anchor * Quaternion.Inverse(current);
            if (q.w < 0f) { q.x = -q.x; q.y = -q.y; q.z = -q.z; q.w = -q.w; }   // el camino corto
            var v = new Vector3(q.x, q.y, q.z);
            float s = v.magnitude;
            if (s < 1e-6f) return v * 2f;
            return v / s * (2f * Mathf.Atan2(s, q.w));
        }

        /// <summary>La orientacion de reposo con la correa: nunca a mas de <see cref="TurnLeash"/>° de la actual.</summary>
        public static Quaternion DragAnchorRotation(Quaternion anchor, Quaternion current)
        {
            Vector3 turn = TurnOffset(anchor, current);
            float angle = turn.magnitude;
            if (angle <= TurnLeash * Mathf.Deg2Rad) return anchor;
            return Quaternion.AngleAxis(TurnLeash, turn / angle) * current;
        }

        /// <summary>Aceleracion angular hacia su orientacion (<paramref name="turn"/> de <see cref="TurnOffset"/>) que ademas frena el giro.</summary>
        public static Vector3 SpinAcceleration(Vector3 turn, Vector3 angularVelocity) =>
            Vector3.ClampMagnitude(TurnStiffness * turn - TurnDamping * angularVelocity, MaxSpinAcceleration);

        /// <summary>Giro del empujon de la palma hacia <paramref name="facing"/>: se inclina hacia adelante (rad/s, mundo).</summary>
        public static Vector3 PushTumble(Vector3 facing)
        {
            Vector3 axis = Vector3.Cross(Vector3.up, facing);
            return axis.sqrMagnitude < 1e-6f ? Vector3.zero : axis.normalized * PushSpin;
        }

        /// <summary>¿Ya esta quieto en su lugar y en su orientacion?</summary>
        public static bool Settled(Vector3 offset, Vector3 turn, Vector3 velocity, Vector3 angularVelocity) =>
            offset.sqrMagnitude < SettleHeight * SettleHeight && velocity.sqrMagnitude < SettleSpeed * SettleSpeed
            && turn.sqrMagnitude < (SettleAngle * Mathf.Deg2Rad) * (SettleAngle * Mathf.Deg2Rad)
            && angularVelocity.sqrMagnitude < SettleSpin * SettleSpin;
    }
}
