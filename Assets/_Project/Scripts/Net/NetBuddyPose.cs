using System;
using Unity.Netcode;
using UnityEngine;

namespace SpellSimulator.Net
{
    /// <summary>
    /// Estado del Brushbuddy de un jugador para la red (26 bytes, a 10 Hz): posición en el mundo, giro (4 shorts), estado del cerebro, rapidez,
    /// cuánto lleva quieto su jugador, si lo mira, y dos contadores de reacciones (festejo y susto) que dan la vuelta. Flags = 0: no tiene gusano
    /// (otra escena, apagado en las preferencias): los demás no ven copia.
    /// </summary>
    public struct NetBuddyPose : INetworkSerializable, IEquatable<NetBuddyPose>
    {
        public const byte ValidFlag = 1, LookingFlag = 2;
        /// <summary>Rapidez: un byte con pasos de 1/40 m/s (tope 6,4 m/s, el gusano no corre más que eso salvo en el aire).</summary>
        public const float SpeedStep = 1f / 40f;
        /// <summary>Quietud del jugador: un byte con pasos de 0,1 s (tope 25,5 s).</summary>
        public const float StillStep = 0.1f;

        public Vector3 Position;
        public short Qx, Qy, Qz, Qw;
        public byte State, Speed, Still, Flags, Celebrations, Startles;

        public bool Valid => (Flags & ValidFlag) != 0;
        public bool Looking => (Flags & LookingFlag) != 0;
        public Quaternion Rotation => NetBodyMath.UnpackRotation(Qx, Qy, Qz, Qw);
        public float GroundSpeed => Speed * SpeedStep;
        public float StillTime => Still * StillStep;

        public static NetBuddyPose Encode(Vector3 position, Quaternion rotation, byte state, float speed, float stillTime, bool looking, byte celebrations, byte startles)
        {
            var pose = new NetBuddyPose
            {
                Position = position,
                State = state,
                Speed = PackUnit(speed, SpeedStep),
                Still = PackUnit(stillTime, StillStep),
                Flags = (byte)(ValidFlag | (looking ? LookingFlag : 0)),
                Celebrations = celebrations,
                Startles = startles,
            };
            NetBodyMath.PackRotation(rotation, out pose.Qx, out pose.Qy, out pose.Qz, out pose.Qw);
            return pose;
        }

        public static byte PackUnit(float value, float step) => (byte)Mathf.Clamp(Mathf.Round(value / step), 0f, 255f);

        /// <summary>
        /// Cuánto avanzó un contador que da la vuelta (0..255) de <paramref name="previous"/> a <paramref name="now"/>. Un salto grande hacia
        /// atrás también es avance (dio la vuelta). Se usa para disparar en la copia una reacción por cada una del dueño (con tope).
        /// </summary>
        public static int CounterDelta(byte previous, byte now) => (byte)(now - previous);

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Position);
            serializer.SerializeValue(ref Qx);
            serializer.SerializeValue(ref Qy);
            serializer.SerializeValue(ref Qz);
            serializer.SerializeValue(ref Qw);
            serializer.SerializeValue(ref State);
            serializer.SerializeValue(ref Speed);
            serializer.SerializeValue(ref Still);
            serializer.SerializeValue(ref Flags);
            serializer.SerializeValue(ref Celebrations);
            serializer.SerializeValue(ref Startles);
        }

        public bool Equals(NetBuddyPose o) =>
            Position == o.Position && Qx == o.Qx && Qy == o.Qy && Qz == o.Qz && Qw == o.Qw && State == o.State && Speed == o.Speed &&
            Still == o.Still && Flags == o.Flags && Celebrations == o.Celebrations && Startles == o.Startles;

        public override bool Equals(object obj) => obj is NetBuddyPose o && Equals(o);

        public override int GetHashCode() => HashCode.Combine(Position, Qx, Qw, State, Flags, Celebrations ^ (Startles << 8));
    }
}
