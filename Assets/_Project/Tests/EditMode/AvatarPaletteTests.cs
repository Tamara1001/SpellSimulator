using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>Paleta del cuerpo liviano: los mismos colores que daba el modelo de una ranura de material por color.</summary>
    public class AvatarPaletteTests
    {
        private const string Art = "Assets/_Project/Art/Avatars/";

        [Test]
        public void ColoresDeFabrica_SonLosDeLosMateriales()
        {
            foreach (AvatarPalette.Cell cell in AvatarPalette.Cells)
            {
                Match m = Regex.Match(File.ReadAllText(Art + cell.Material + ".mat"),
                    @"- _BaseColor: \{r: ([\d.]+), g: ([\d.]+), b: ([\d.]+), a: 1\}");
                Assert.IsTrue(m.Success, cell.Material);
                float Part(int i) => float.Parse(m.Groups[i].Value, CultureInfo.InvariantCulture);
                Assert.AreEqual(Part(1), cell.Factory.r, 1e-5f, cell.Material);
                Assert.AreEqual(Part(2), cell.Factory.g, 1e-5f, cell.Material);
                Assert.AreEqual(Part(3), cell.Factory.b, 1e-5f, cell.Material);
            }
        }

        [Test]
        public void ElOrden_EsElDelScriptQueArmaElFbx()
        {
            string script = File.ReadAllText("Tools/Blender/Avatar/avatar_liviano.py");
            string list = Regex.Match(script, @"ORDEN = \[(.*?)\]", RegexOptions.Singleline).Groups[1].Value;
            MatchCollection names = Regex.Matches(list, @"'(?:Hat/)?(\w+)'");
            Assert.AreEqual(AvatarPalette.Cells.Length, names.Count);
            for (int i = 0; i < names.Count; i++) Assert.AreEqual(AvatarPalette.Cells[i].Material, names[i].Groups[1].Value, $"casilla {i}");
            StringAssert.Contains($"CASILLAS = {AvatarPalette.Width}", script);
            Assert.LessOrEqual(AvatarPalette.Cells.Length, AvatarPalette.Width);
        }

        [Test]
        public void RopaCero_EsLaDeFabrica_YLaPielSaleSiempreDeLaPaleta()
        {
            for (int i = 0; i < AvatarPalette.Cells.Length; i++)
            {
                Color expected = i == AvatarPalette.SkinCell ? AvatarAppearance.Swatch(AvatarOption.Skin, 0) : AvatarPalette.Cells[i].Factory;
                Same(expected, AvatarPalette.ColorOf(i, 0, 0, 0), $"casilla {i}");
            }
        }

        [Test]
        public void CadaOpcion_PintaSoloSusCasillas_ConElTonoDeLaPieza()
        {
            Color tunic = AvatarAppearance.Swatch(AvatarOption.Tunic, 5), cape = AvatarAppearance.Swatch(AvatarOption.Cape, 7);
            Same(tunic, AvatarPalette.ColorOf(1, 5, 7, 3), "túnica");
            Same(tunic * 0.88f, AvatarPalette.ColorOf(2, 5, 7, 3), "puños");
            Same(cape, AvatarPalette.ColorOf(AvatarPalette.CapeCell, 5, 7, 3), "capa");
            Same(cape, AvatarPalette.ColorOf(4, 5, 7, 3), "sombrero");
            Same(cape * 0.66f, AvatarPalette.ColorOf(5, 5, 7, 3), "forro");
            Same(AvatarAppearance.Swatch(AvatarOption.Skin, 3), AvatarPalette.ColorOf(AvatarPalette.SkinCell, 5, 7, 3), "piel");
            for (int i = 6; i < AvatarPalette.Cells.Length; i++) Same(AvatarPalette.Cells[i].Factory, AvatarPalette.ColorOf(i, 5, 7, 3), $"fija {i}");
        }

        [Test]
        public void Fila_OpacaYCompleta_YClavesSinRepetir()
        {
            var pixels = new Color32[AvatarPalette.Width];
            AvatarPalette.Fill(pixels, 3, 4, 5);
            foreach (Color32 p in pixels) Assert.AreEqual(255, p.a);
            Color32 skin = AvatarAppearance.Swatch(AvatarOption.Skin, 5);
            Assert.AreEqual(skin.r, pixels[AvatarPalette.SkinCell].r);
            var keys = new HashSet<int>();
            for (int t = 0; t < 12; t++)
                for (int c = 0; c < 12; c++)
                    for (int s = 0; s < 6; s++) Assert.IsTrue(keys.Add(AvatarPalette.Key(t, c, s)), $"{t}/{c}/{s}");
        }

        private static void Same(Color expected, Color actual, string message)
        {
            Assert.AreEqual(expected.r, actual.r, 1e-5f, message);
            Assert.AreEqual(expected.g, actual.g, 1e-5f, message);
            Assert.AreEqual(expected.b, actual.b, 1e-5f, message);
            Assert.AreEqual(1f, actual.a, message);
        }
    }
}
