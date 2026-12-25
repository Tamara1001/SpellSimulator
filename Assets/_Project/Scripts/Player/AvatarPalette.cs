using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Colores del cuerpo liviano (<c>Resources/Avatar/AvatarLiviano.fbx</c>, hecho por <c>Tools/Blender/Avatar/avatar_liviano.py</c>): una sola
    /// malla con un material cuya textura es una fila de casillas de color, una por material del cuerpo original. Las UV de cada pieza apuntan al
    /// centro de su casilla. Las reglas son las del vestidor de siempre: el color 0 de túnica y capa es el de fábrica; el resto, el de la
    /// paleta por el tono de la pieza. La piel siempre sale de la paleta.
    /// </summary>
    internal static class AvatarPalette
    {
        // Colores elegibles del vestidor (el pelo no va en la textura: tiene su propio material).
        private static readonly Color32[] HairColors =
        {
            new(102, 81, 110, 255), new(74, 65, 65, 255), new(150, 100, 72, 255), new(213, 190, 121, 255),
            new(212, 214, 218, 255), new(70, 77, 102, 255), new(26, 23, 34, 255), new(177, 86, 52, 255),
            new(223, 254, 138, 255), new(255, 195, 181, 255), new(166, 226, 239, 255), new(224, 29, 75, 255)
        };

        private static readonly Color32[] TunicColors =
        {
            new(237, 223, 194, 255), new(197, 184, 209, 255), new(201, 211, 178, 255), new(217, 173, 173, 255),
            new(121, 125, 145, 255), new(65, 67, 74, 255), new(233, 193, 142, 255), new(181, 209, 209, 255),
            new(159, 193, 162, 255), new(184, 193, 128, 255), new(166, 183, 209, 255), new(119, 111, 105, 255)
        };

        private static readonly Color32[] CapeColors =
        {
            new(99, 122, 156, 255), new(67, 138, 134, 255), new(148, 107, 162, 255), new(166, 91, 96, 255),
            new(120, 141, 87, 255), new(67, 67, 76, 255), new(70, 47, 95, 255), new(134, 51, 71, 255),
            new(163, 103, 55, 255), new(181, 146, 66, 255), new(86, 117, 128, 255), new(66, 81, 117, 255)
        };

        private static readonly Color32[] SkinColors =
        {
            new(241, 221, 203, 255), new(236, 195, 156, 255), new(222, 170, 128, 255),
            new(173, 132, 89, 255), new(131, 68, 32, 255), new(83, 64, 55, 255)
        };

        internal static Color32[] Swatches(AvatarOption option) => option switch
        {
            AvatarOption.HairColor => HairColors,
            AvatarOption.Tunic => TunicColors,
            AvatarOption.Skin => SkinColors,
            _ => CapeColors
        };

        internal static Color Swatch(AvatarOption option, int index) => Swatches(option)[index];

        internal const string MaterialName = "Avatar_Paleta";
        /// <summary>Casillas de la textura (las del FBX: sobran para agregar piezas).</summary>
        internal const int Width = 16;
        internal const float LiningTone = 0.66f, CuffTone = 0.88f;

        /// <summary>Qué opción pinta una casilla.</summary>
        internal enum Source { Fixed, Skin, Tunic, Cape }

        internal readonly struct Cell
        {
            internal readonly string Material;
            internal readonly Source Source;
            internal readonly float Tone;
            internal readonly Color Factory;

            internal Cell(string material, Source source, float tone, float r, float g, float b)
            {
                Material = material;
                Source = source;
                Tone = tone;
                Factory = new Color(r, g, b, 1f);
            }
        }

        // Mismo orden que ORDEN en avatar_liviano.py. Los colores de fábrica son el _BaseColor de Art/Avatars/Masculine_*.mat.
        internal const int SkinCell = 0, CapeCell = 3;
        internal static readonly Cell[] Cells =
        {
            new("Masculine_Skin", Source.Skin, 1f, 0.8823529f, 0.65098035f, 0.49411762f),
            new("Masculine_Tunic", Source.Tunic, 1f, 0.9333333f, 0.8784313f, 0.7490195f),
            new("Masculine_Cuff", Source.Tunic, CuffTone, 0.8431372f, 0.76470584f, 0.61960775f),
            new("Masculine_Cape", Source.Cape, 1f, 0.28627446f, 0.39607838f, 0.5411764f),
            new("Masculine_Hat", Source.Cape, 1f, 0.32549015f, 0.43921563f, 0.5843137f),
            new("Masculine_Lining", Source.Cape, LiningTone, 0.18823528f, 0.24313721f, 0.345098f),
            new("Masculine_Leather", Source.Fixed, 1f, 0.2705882f, 0.2313725f, 0.28627446f),
            new("Masculine_Boots", Source.Fixed, 1f, 0.55294114f, 0.39607838f, 0.2941176f),
            new("Masculine_Trim", Source.Fixed, 1f, 0.835294f, 0.635294f, 0.34901956f),
            new("Masculine_Tunic", Source.Fixed, 1f, 0.9333333f, 0.8784313f, 0.7490195f), // la cinta del sombrero no cambia con la túnica
        };

        /// <summary>Color de una casilla para esas opciones (ya recortadas a su rango).</summary>
        internal static Color ColorOf(int cell, int tunic, int cape, int skin)
        {
            Cell c = Cells[cell];
            Color color;
            switch (c.Source)
            {
                case Source.Skin: color = Swatch(AvatarOption.Skin, skin); break;
                case Source.Tunic: color = tunic == 0 ? c.Factory : Swatch(AvatarOption.Tunic, tunic) * c.Tone; break;
                case Source.Cape: color = cape == 0 ? c.Factory : Swatch(AvatarOption.Cape, cape) * c.Tone; break;
                default: color = c.Factory; break;
            }
            color.a = 1f;
            return color;
        }

        /// <summary>Llena la fila de la textura; las casillas de más quedan negras.</summary>
        internal static void Fill(Color32[] pixels, int tunic, int cape, int skin)
        {
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = i < Cells.Length ? (Color32)ColorOf(i, tunic, cape, skin) : new Color32(0, 0, 0, 255);
        }

        /// <summary>Número único de una combinación de ropa y piel.</summary>
        internal static int Key(int tunic, int cape, int skin) => (tunic << 16) | (cape << 8) | skin;

        // Una textura por combinación vista, compartida por todos los cuerpos con esa ropa (a lo sumo 12 × 12 × 6, de 64 bytes cada una).
        private static readonly Dictionary<int, Texture2D> textures = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => textures.Clear();

        /// <summary>Textura de esa combinación. Se arma la primera vez; se llama solo al cambiar el aspecto, nunca por cuadro.</summary>
        internal static Texture2D Texture(int tunic, int cape, int skin)
        {
            int key = Key(tunic, cape, skin);
            if (textures.TryGetValue(key, out Texture2D texture) && texture != null) return texture;
            var pixels = new Color32[Width];
            Fill(pixels, tunic, cape, skin);
            texture = new Texture2D(Width, 1, TextureFormat.RGBA32, false, false)
            {
                name = MaterialName + "_" + key, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave,
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            textures[key] = texture;
            return texture;
        }
    }
}
