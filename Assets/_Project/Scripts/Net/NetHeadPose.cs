using System;
using Unity.Netcode;
using UnityEngine;

namespace SpellSimulator.Net
{
    /// <summary>
    /// Cabeza y esferas de las manos de un jugador, cuantizadas, en un solo <c>NetworkVariable</c> (opt-faseB-red2). Reemplaza a los cuatro de
    /// antes (posición y giro de la cabeza y las dos esferas en float, 52 B a 30 Hz). Posiciones en mm (<see cref="NetHandMath.PackMeters"/>,
    /// relativas a la raíz del avatar), giro en 4×short (<see cref="NetBodyMath.PackRotation"/>). Las esferas solo viajan si alguna mano de
    /// VR no tiene seguimiento (en PC siempre): 17 B en VR y 29 B en PC.
    /// <see cref="Stamp"/> es el reloj del dueño en ms (da la vuelta a los 65,5 s): con él el remoto ubica cada muestra en el tiempo del que la
    /// mandó y la interpola con un búfer (<see cref="PoseBufferMath"/>). Las manos de VR y la pose del cuerpo se escriben en el mismo cuadro y
    /// viajan en el mismo mensaje, así que la marca les sirve también a ellas.
    /// multiplayer22: tres bits más en <see cref="Flags"/> (mismo tamaño): qué mano sostiene algo, para que en PC el brazo del cuerpo remoto
    /// vaya a la esfera solo si hay algo en ella (si no, cuelga suelto). Sin <see cref="HoldInfoFlag"/> (build vieja) los brazos van siempre.
    /// </summary>
    public struct NetHeadPose : INetworkSerializable, IEquatable<NetHeadPose>
    {
        public const byte ValidFlag = 1, SpheresFlag = 2;
        /// <summary>multiplayer22: el dueño informa qué sostiene (<see cref="HoldMainFlag"/>, <see cref="HoldSecondaryFlag"/>).</summary>
        public const byte HoldInfoFlag = 4, HoldMainFlag = 8, HoldSecondaryFlag = 16;

        public ushort Stamp;
        public byte Flags;
        public short X, Y, Z;
        public short Qx, Qy, Qz, Qw;
        public short Mx, My, Mz;
        public short Sx, Sy, Sz;

        public bool Valid => (Flags & ValidFlag) != 0;
        public bool HasSpheres => (Flags & SpheresFlag) != 0;
        /// <summary>True si la mano principal (o la secundaria) sostiene algo. Build vieja sin el dato: true (el brazo va a la esfera).</summary>
        public bool HoldsMain => (Flags & HoldInfoFlag) == 0 || (Flags & HoldMainFlag) != 0;
        public bool HoldsSecondary => (Flags & HoldInfoFlag) == 0 || (Flags & HoldSecondaryFlag) != 0;

        /// <summary>Bits de <see cref="Flags"/> que dicen qué sostiene cada mano.</summary>
        public static byte HoldFlags(bool main, bool secondary) => (byte)(HoldInfoFlag | (main ? HoldMainFlag : 0) | (secondary ? HoldSecondaryFlag : 0));

        public Vector3 Head => new Vector3(NetHandMath.UnpackMeters(X), NetHandMath.UnpackMeters(Y), NetHandMath.UnpackMeters(Z));
        public Quaternion HeadRotation => NetBodyMath.UnpackRotation(Qx, Qy, Qz, Qw);
        public Vector3 MainHand => new Vector3(NetHandMath.UnpackMeters(Mx), NetHandMath.UnpackMeters(My), NetHandMath.UnpackMeters(Mz));
        public Vector3 SecondaryHand => new Vector3(NetHandMath.UnpackMeters(Sx), NetHandMath.UnpackMeters(Sy), NetHandMath.UnpackMeters(Sz));

        /// <summary>Marca de tiempo (ms, con vuelta) para un tiempo en segundos del reloj del dueño.</summary>
        public static ushort StampFor(float seconds) => (ushort)((long)Math.Floor(seconds * 1000.0) & 0xFFFF);

        public static NetHeadPose Encode(ushort stamp, Vector3 headLocal, Quaternion headRotation, bool spheres, Vector3 mainLocal, Vector3 secondaryLocal,
                                         byte holdFlags = 0)
        {
            var p = new NetHeadPose
            {
                Stamp = stamp,
                Flags = (byte)(ValidFlag | (spheres ? SpheresFlag : 0) | (holdFlags & (HoldInfoFlag | HoldMainFlag | HoldSecondaryFlag))),
                X = NetHandMath.PackMeters(headLocal.x),
                Y = NetHandMath.PackMeters(headLocal.y),
                Z = NetHandMath.PackMeters(headLocal.z),
            };
            NetBodyMath.PackRotation(headRotation, out p.Qx, out p.Qy, out p.Qz, out p.Qw);
            if (spheres)
            {
                p.Mx = NetHandMath.PackMeters(mainLocal.x); p.My = NetHandMath.PackMeters(mainLocal.y); p.Mz = NetHandMath.PackMeters(mainLocal.z);
                p.Sx = NetHandMath.PackMeters(secondaryLocal.x); p.Sy = NetHandMath.PackMeters(secondaryLocal.y); p.Sz = NetHandMath.PackMeters(secondaryLocal.z);
            }
            return p;
        }

        /// <summary>Mismo contenido sin mirar la marca de tiempo (el dueño solo manda si algo cambió).</summary>
        public bool SameContent(NetHeadPose o) =>
            Flags == o.Flags && X == o.X && Y == o.Y && Z == o.Z && Qx == o.Qx && Qy == o.Qy && Qz == o.Qz && Qw == o.Qw &&
            Mx == o.Mx && My == o.My && Mz == o.Mz && Sx == o.Sx && Sy == o.Sy && Sz == o.Sz;

        /// <summary>Bytes de contenido que ocupa en la red.</summary>
        public int WireBytes => 2 + 1 + 6 + 8 + (HasSpheres ? 12 : 0);

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Stamp);
            serializer.SerializeValue(ref Flags);
            serializer.SerializeValue(ref X);
            serializer.SerializeValue(ref Y);
            serializer.SerializeValue(ref Z);
            serializer.SerializeValue(ref Qx);
            serializer.SerializeValue(ref Qy);
            serializer.SerializeValue(ref Qz);
            serializer.SerializeValue(ref Qw);
            if ((Flags & SpheresFlag) == 0)
            {
                if (serializer.IsReader) { Mx = My = Mz = Sx = Sy = Sz = 0; }
                return;
            }
            serializer.SerializeValue(ref Mx);
            serializer.SerializeValue(ref My);
            serializer.SerializeValue(ref Mz);
            serializer.SerializeValue(ref Sx);
            serializer.SerializeValue(ref Sy);
            serializer.SerializeValue(ref Sz);
        }

        public bool Equals(NetHeadPose o) => Stamp == o.Stamp && SameContent(o);

        public override bool Equals(object obj) => obj is NetHeadPose o && Equals(o);

        public override int GetHashCode() => HashCode.Combine(Stamp, Flags, X, Y, Z, Qx ^ (Qw << 16), Mx ^ (Sx << 16));
    }
}
