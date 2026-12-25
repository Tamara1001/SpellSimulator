using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Lo puro de «me empujaron» (fisica31): cuánto dura el tambaleo después de un golpe y cuánto manda el jugador sobre su cuerpo mientras
    /// tanto. Sin esto el freno de <see cref="PlayerMovement"/> (7 veces la velocidad por segundo) y el tope de velocidad se comían cualquier
    /// empujón en 0,1 s: el manotazo más fuerte corría al otro 34 cm y un libro tirado, nada. En VR los topes son más bajos (mareo). Con tests EditMode.
    /// </summary>
    public static class KnockMath
    {
        /// <summary>Empuje (m/s) por debajo del cual no pasa nada (rozarse).</summary>
        public const float MinPush = 0.35f;
        /// <summary>Tope horizontal y vertical (m/s) de un empujón.</summary>
        public const float MaxFlatPc = 9f, MaxFlatVr = 4.5f, MaxUpPc = 5.5f, MaxUpVr = 2.2f;
        /// <summary>PC: velocidad hacia arriba mínima de un empujón que se nota (si no, el roce de las suelas lo frena en el lugar).</summary>
        public const float MinHopPc = 1.5f, HopFromPush = 0.9f;
        public const float MinSeconds = 0.25f, MaxSeconds = 1.1f, FullPush = 8f;
        /// <summary>Control que queda apenas recibido el golpe (0..1).</summary>
        public const float MinGrip = 0.08f;
        /// <summary>En el aire el tambaleo pasa más lento: el control vuelve al pisar.</summary>
        public const float AirRate = 0.35f;

        /// <summary>Empujón ya acotado (cero si es un roce).</summary>
        public static Vector3 Shape(Vector3 push, bool vr)
        {
            float size = push.magnitude;
            if (!(size >= MinPush) || float.IsInfinity(size)) return Vector3.zero; // también descarta NaN
            Vector3 flat = Vector3.ClampMagnitude(new Vector3(push.x, 0f, push.z), vr ? MaxFlatVr : MaxFlatPc);
            float up = Mathf.Clamp(push.y, 0f, vr ? MaxUpVr : MaxUpPc);
            if (!vr && size >= HopFromPush) up = Mathf.Max(up, MinHopPc);
            return new Vector3(flat.x, up, flat.z);
        }

        /// <summary>
        /// Velocidad después del empujón: lleva la del cuerpo HASTA la del empujón en su dirección, no la suma encima. Así el choque físico
        /// local (que ya movió al cuerpo) y el aviso de red no empujan dos veces.
        /// </summary>
        public static Vector3 Raise(Vector3 velocity, Vector3 push)
        {
            Vector3 flat = new Vector3(push.x, 0f, push.z);
            float size = flat.magnitude;
            if (size > 1e-4f)
            {
                Vector3 dir = flat / size;
                float missing = size - (velocity.x * dir.x + velocity.z * dir.z);
                if (missing > 0f) velocity += dir * missing;
            }
            velocity.y = Mathf.Max(velocity.y, push.y);
            return velocity;
        }

        /// <summary>Duración (s) del tambaleo según el empujón.</summary>
        public static float Seconds(float push) => Mathf.Lerp(MinSeconds, MaxSeconds, Mathf.Clamp01(push / FullPush));

        /// <summary>Control del jugador (MinGrip..1) con <paramref name="remaining"/> s de tambaleo por delante de un total de <paramref name="total"/>.</summary>
        public static float Grip(float remaining, float total)
        {
            if (remaining <= 0f || total <= 0f) return 1f;
            float done = 1f - Mathf.Clamp01(remaining / total);
            return Mathf.Lerp(MinGrip, 1f, done * done);
        }

        /// <summary>Lo que queda de tambaleo después de <paramref name="dt"/>.</summary>
        public static float Step(float remaining, bool grounded, float dt) => Mathf.Max(0f, remaining - dt * (grounded ? 1f : AirRate));
    }
}
