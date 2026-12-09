using System;
using Unity.Netcode;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Net
{
    /// <summary>
    /// <see cref="BodyPose"/> (manos13) para la red (33 bytes con el giro del cuerpo de multiplayer6 en centésimas de grado, a 20 Hz con las manos): posición de la cadera en mm y los giros de cadera, columna
    /// y pecho en 4 shorts cada uno, todo en el marco de la raíz con solo su giro en Y. Valid = 0: el remoto deriva el cuerpo de la cabeza y del
    /// andar (multiplayer3).
    /// </summary>
    public struct NetBodyPose : INetworkSerializable, IEquatable<NetBodyPose>
    {
        public short X, Y, Z;
        public short Px, Py, Pz, Pw;
        public short Sx, Sy, Sz, Sw;
        public short Cx, Cy, Cz, Cw;
        public short Yaw;
        public byte Valid;

        public static NetBodyPose Encode(BodyPose pose)
        {
            if (!pose.Valid) return default;
            var n = new NetBodyPose
            {
                X = NetHandMath.PackMeters(pose.PelvisLocal.x),
                Y = NetHandMath.PackMeters(pose.PelvisLocal.y),
                Z = NetHandMath.PackMeters(pose.PelvisLocal.z),
                Yaw = PackYaw(pose.BodyYaw),
                Valid = 1,
            };
            NetBodyMath.PackRotation(pose.PelvisLocalRot, out n.Px, out n.Py, out n.Pz, out n.Pw);
            NetBodyMath.PackRotation(pose.SpineLocalRot, out n.Sx, out n.Sy, out n.Sz, out n.Sw);
            NetBodyMath.PackRotation(pose.ChestLocalRot, out n.Cx, out n.Cy, out n.Cz, out n.Cw);
            return n;
        }

        public BodyPose Decode()
        {
            if (Valid == 0) return default;
            return new BodyPose
            {
                PelvisLocal = new Vector3(NetHandMath.UnpackMeters(X), NetHandMath.UnpackMeters(Y), NetHandMath.UnpackMeters(Z)),
                PelvisLocalRot = NetBodyMath.UnpackRotation(Px, Py, Pz, Pw),
                SpineLocalRot = NetBodyMath.UnpackRotation(Sx, Sy, Sz, Sw),
                ChestLocalRot = NetBodyMath.UnpackRotation(Cx, Cy, Cz, Cw),
                BodyYaw = Yaw * 0.01f,
                Valid = true,
            };
        }

        /// <summary>Grados a centésimas, en (-180, 180].</summary>
        public static short PackYaw(float degrees) => (short)Mathf.RoundToInt(BodyTurnMath.Wrap(degrees) * 100f);

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref X);
            serializer.SerializeValue(ref Y);
            serializer.SerializeValue(ref Z);
            serializer.SerializeValue(ref Px);
            serializer.SerializeValue(ref Py);
            serializer.SerializeValue(ref Pz);
            serializer.SerializeValue(ref Pw);
            serializer.SerializeValue(ref Sx);
            serializer.SerializeValue(ref Sy);
            serializer.SerializeValue(ref Sz);
            serializer.SerializeValue(ref Sw);
            serializer.SerializeValue(ref Cx);
            serializer.SerializeValue(ref Cy);
            serializer.SerializeValue(ref Cz);
            serializer.SerializeValue(ref Cw);
            serializer.SerializeValue(ref Yaw);
            serializer.SerializeValue(ref Valid);
        }

        public bool Equals(NetBodyPose o) =>
            X == o.X && Y == o.Y && Z == o.Z && Px == o.Px && Py == o.Py && Pz == o.Pz && Pw == o.Pw &&
            Sx == o.Sx && Sy == o.Sy && Sz == o.Sz && Sw == o.Sw &&
            Cx == o.Cx && Cy == o.Cy && Cz == o.Cz && Cw == o.Cw && Yaw == o.Yaw && Valid == o.Valid;

        public override bool Equals(object obj) => obj is NetBodyPose o && Equals(o);

        public override int GetHashCode() => HashCode.Combine(X, Y, Z, Px ^ (Pw << 16), Sx ^ (Sw << 16), Cx ^ (Cw << 16), Yaw ^ (Valid << 16));
    }
}
