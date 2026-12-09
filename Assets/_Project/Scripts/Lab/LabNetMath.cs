using System.IO;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// labred25 (Tamara: «en multijugador no funciona el laboratorio: no se pueden elegir glifos, columnas ni algunos botones, y no se
    /// sincroniza»): estado compartido del laboratorio en red. Es el sello del banco (<see cref="LabSealSpec"/>) y los valores de la mesa de
    /// variables (<see cref="LabParameters"/>), en bytes para Net.NetLab. Cualquiera mueve los controles: el que cambia algo manda el estado
    /// entero (el anfitrión lo reenvía a los demás; el último que escribe gana). El papel de prueba lo arma solo el anfitrión (sus trazos viajan
    /// como en cualquier lienzo) y LANZAR o limpiar los efectos desde un cliente se le piden a él (<see cref="RunsHere"/>).
    /// Lógica pura, con tests EditMode.
    /// </summary>
    public static class LabNetMath
    {
        /// <summary>Versión del formato (cambia si cambian los campos del sello).</summary>
        public const byte Version = 1;

        /// <summary>
        /// True si una acción con efectos en el mundo (armar el papel, lanzar, limpiar efectos, ajustar el fuego) se hace en esta máquina:
        /// sin red, o en el anfitrión. En un cliente se le pide al anfitrión.
        /// </summary>
        public static bool RunsHere(bool inRoom, bool clientOnly) => !inRoom || !clientOnly;

        /// <summary>Escribe el estado en <paramref name="stream"/> (desde el principio; lo deja con el largo justo).</summary>
        public static void Encode(MemoryStream stream, BinaryWriter writer, LabSealSpec s, float[] parameters)
        {
            stream.Position = 0;
            stream.SetLength(0);
            writer.Write(Version);
            writer.Write(s.recipeId ?? "");
            writer.Write(s.sigilId != null);
            writer.Write(s.sigilId ?? "");
            writer.Write(s.signId != null);
            writer.Write(s.signId ?? "");
            writer.Write(s.paperSize);
            writer.Write(s.ringFill);
            writer.Write(s.sigilScale);
            writer.Write(s.signCount);
            writer.Write(s.baseAngleDeg);
            writer.Write(s.turnDeg);
            writer.Write(s.signLength);
            writer.Write(s.asymmetry);
            writer.Write(s.signDistance);
            writer.Write(s.ringGapDeg);
            writer.Write(s.tremor);
            writer.Write((int)s.ink);
            writer.Write(s.paperFace);
            writer.Write(s.paperTiltDeg);
            writer.Write(s.penWidthIndex);
            writer.Write(s.paperPose);
            writer.Write(s.paperX);
            writer.Write(s.paperDistance);
            writer.Write(s.paperYawDeg);
            writer.Write(s.paperHeight);
            writer.Write(s.seed);
            int count = parameters != null ? parameters.Length : 0;
            writer.Write(count);
            for (int i = 0; i < count; i++) writer.Write(parameters[i]);
            writer.Flush();
        }

        /// <summary>Estado en un arreglo nuevo (para los tests y para guardar el último mandado).</summary>
        public static byte[] Encode(LabSealSpec s, float[] parameters)
        {
            using (var stream = new MemoryStream(256))
            using (var writer = new BinaryWriter(stream))
            {
                Encode(stream, writer, s, parameters);
                return stream.ToArray();
            }
        }

        /// <summary>
        /// Lee un estado. <paramref name="parameters"/> se llena si trae la misma cantidad de valores (si no, false: otra versión del juego).
        /// False si los bytes no son un estado válido.
        /// </summary>
        public static bool TryDecode(byte[] data, int length, out LabSealSpec s, float[] parameters)
        {
            s = LabSealSpec.Default();
            if (data == null || length <= 0 || length > data.Length) return false;
            try
            {
                using (var stream = new MemoryStream(data, 0, length, false))
                using (var reader = new BinaryReader(stream))
                {
                    if (reader.ReadByte() != Version) return false;
                    s.recipeId = reader.ReadString();
                    bool hasSigil = reader.ReadBoolean();
                    string sigil = reader.ReadString();
                    s.sigilId = hasSigil ? sigil : null;
                    bool hasSign = reader.ReadBoolean();
                    string sign = reader.ReadString();
                    s.signId = hasSign ? sign : null;
                    s.paperSize = reader.ReadSingle();
                    s.ringFill = reader.ReadSingle();
                    s.sigilScale = reader.ReadSingle();
                    s.signCount = reader.ReadInt32();
                    s.baseAngleDeg = reader.ReadSingle();
                    s.turnDeg = reader.ReadSingle();
                    s.signLength = reader.ReadSingle();
                    s.asymmetry = reader.ReadSingle();
                    s.signDistance = reader.ReadSingle();
                    s.ringGapDeg = reader.ReadSingle();
                    s.tremor = reader.ReadSingle();
                    s.ink = (LabInkKind)reader.ReadInt32();
                    s.paperFace = reader.ReadInt32();
                    s.paperTiltDeg = reader.ReadSingle();
                    s.penWidthIndex = reader.ReadInt32();
                    s.paperPose = reader.ReadInt32();
                    s.paperX = reader.ReadSingle();
                    s.paperDistance = reader.ReadSingle();
                    s.paperYawDeg = reader.ReadSingle();
                    s.paperHeight = reader.ReadSingle();
                    s.seed = reader.ReadInt32();
                    int count = reader.ReadInt32();
                    if (parameters == null || count != parameters.Length) return false;
                    for (int i = 0; i < count; i++) parameters[i] = reader.ReadSingle();
                    return stream.Position == length;
                }
            }
            catch (EndOfStreamException) { return false; }
            catch (IOException) { return false; }
        }

        /// <summary>True si los primeros <paramref name="length"/> bytes de <paramref name="a"/> son exactamente <paramref name="b"/>.</summary>
        public static bool Same(byte[] a, int length, byte[] b)
        {
            if (a == null || b == null || length != b.Length || length > a.Length) return false;
            for (int i = 0; i < length; i++) if (a[i] != b[i]) return false;
            return true;
        }
    }
}
