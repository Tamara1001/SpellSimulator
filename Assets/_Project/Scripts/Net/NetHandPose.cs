using System;
using Unity.Netcode;
using UnityEngine;

namespace SpellSimulator.Net
{
    /// <summary>
    /// Pose de una mano de VR en red (20 bytes): muñeca relativa al avatar en mm, rotación en 4 shorts y cierre de los 5 dedos.
    /// Valid = 0 cuando el jugador no está en VR (los demás ven las esferas de siempre).
    /// </summary>
    public struct NetHandPose : INetworkSerializable, IEquatable<NetHandPose>
    {
        public short X, Y, Z;
        public short Qx, Qy, Qz, Qw;
        public byte Thumb, Index, Middle, Ring, Pinky;
        public byte Valid;

        public static NetHandPose Encode(Vector3 localPosition, Quaternion localRotation, float[] curls)
        {
            var pose = new NetHandPose
            {
                X = NetHandMath.PackMeters(localPosition.x),
                Y = NetHandMath.PackMeters(localPosition.y),
                Z = NetHandMath.PackMeters(localPosition.z),
                Thumb = NetHandMath.PackCurl(curls[0]),
                Index = NetHandMath.PackCurl(curls[1]),
                Middle = NetHandMath.PackCurl(curls[2]),
                Ring = NetHandMath.PackCurl(curls[3]),
                Pinky = NetHandMath.PackCurl(curls[4]),
                Valid = 1,
            };
            NetBodyMath.PackRotation(localRotation, out pose.Qx, out pose.Qy, out pose.Qz, out pose.Qw);
            return pose;
        }

        public Vector3 Position => new Vector3(NetHandMath.UnpackMeters(X), NetHandMath.UnpackMeters(Y), NetHandMath.UnpackMeters(Z));

        public Quaternion Rotation => NetBodyMath.UnpackRotation(Qx, Qy, Qz, Qw);

        public void ReadCurls(float[] curls)
        {
            curls[0] = NetHandMath.UnpackCurl(Thumb);
            curls[1] = NetHandMath.UnpackCurl(Index);
            curls[2] = NetHandMath.UnpackCurl(Middle);
            curls[3] = NetHandMath.UnpackCurl(Ring);
            curls[4] = NetHandMath.UnpackCurl(Pinky);
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref X);
            serializer.SerializeValue(ref Y);
            serializer.SerializeValue(ref Z);
            serializer.SerializeValue(ref Qx);
            serializer.SerializeValue(ref Qy);
            serializer.SerializeValue(ref Qz);
            serializer.SerializeValue(ref Qw);
            serializer.SerializeValue(ref Thumb);
            serializer.SerializeValue(ref Index);
            serializer.SerializeValue(ref Middle);
            serializer.SerializeValue(ref Ring);
            serializer.SerializeValue(ref Pinky);
            serializer.SerializeValue(ref Valid);
        }

        public bool Equals(NetHandPose o) =>
            X == o.X && Y == o.Y && Z == o.Z && Qx == o.Qx && Qy == o.Qy && Qz == o.Qz && Qw == o.Qw &&
            Thumb == o.Thumb && Index == o.Index && Middle == o.Middle && Ring == o.Ring && Pinky == o.Pinky && Valid == o.Valid;

        public override bool Equals(object obj) => obj is NetHandPose o && Equals(o);

        public override int GetHashCode() => HashCode.Combine(X, Y, Z, Qx, Qy, Qz, Qw, Index ^ (Middle << 8) ^ (Valid << 16));
    }
}
