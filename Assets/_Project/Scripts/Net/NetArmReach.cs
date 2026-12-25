using System;
using Unity.Netcode;
using UnityEngine;

namespace SpellSimulator.Net
{
    /// <summary>
    /// Punto (mm, en el marco de la raíz de red) al que va cada brazo de un jugador de PC cuando se lo agarraron o empuja o agarra a otro
    /// (fisica31, <c>Player.ArmReach</c>). 13 bytes, a 20 Hz solo mientras dura. Flags: 1 = izquierdo, 2 = derecho.
    /// </summary>
    public struct NetArmReach : INetworkSerializable, IEquatable<NetArmReach>
    {
        public byte Flags;
        public short Lx, Ly, Lz, Rx, Ry, Rz;

        public void Set(bool right, Vector3 local)
        {
            short x = NetHandMath.PackMeters(local.x), y = NetHandMath.PackMeters(local.y), z = NetHandMath.PackMeters(local.z);
            if (right) { Rx = x; Ry = y; Rz = z; Flags |= 2; }
            else { Lx = x; Ly = y; Lz = z; Flags |= 1; }
        }

        public bool TryGet(bool right, out Vector3 local)
        {
            local = right
                ? new Vector3(NetHandMath.UnpackMeters(Rx), NetHandMath.UnpackMeters(Ry), NetHandMath.UnpackMeters(Rz))
                : new Vector3(NetHandMath.UnpackMeters(Lx), NetHandMath.UnpackMeters(Ly), NetHandMath.UnpackMeters(Lz));
            return (Flags & (right ? 2 : 1)) != 0;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Flags);
            serializer.SerializeValue(ref Lx);
            serializer.SerializeValue(ref Ly);
            serializer.SerializeValue(ref Lz);
            serializer.SerializeValue(ref Rx);
            serializer.SerializeValue(ref Ry);
            serializer.SerializeValue(ref Rz);
        }

        public bool Equals(NetArmReach o) => Flags == o.Flags && Lx == o.Lx && Ly == o.Ly && Lz == o.Lz && Rx == o.Rx && Ry == o.Ry && Rz == o.Rz;
        public override bool Equals(object obj) => obj is NetArmReach o && Equals(o);
        public override int GetHashCode() => HashCode.Combine(Flags, Lx, Ly, Lz, Rx, Ry, Rz);
    }
}
