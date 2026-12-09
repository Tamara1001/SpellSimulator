using System.Collections.Generic;
using NUnit.Framework;
using SpellSimulator.EditorTools;

namespace SpellSimulator.Tests
{
    /// <summary>Opt-assets (A9): reglas de importacion de audio y reescritura de fuentes de la UI Toolkit, como logica pura.</summary>
    public class OptAssetsRulesTests
    {
        [TestCase("Assets/_Project/Audio/Synth/cast_fire.wav", AudioImportRules.ClipKind.Effect)]
        [TestCase("Assets/_Project/Audio/Kenney/footstep_grass_000.ogg", AudioImportRules.ClipKind.Effect)]
        [TestCase("Assets/_Project/Audio/Synth/wind_loop.wav", AudioImportRules.ClipKind.Loop)]
        [TestCase("Assets/_Project/Audio/Synth/music_pad.wav", AudioImportRules.ClipKind.Music)]
        [TestCase("Assets/_Project/Audio/Music/ost_01_intro.mp3", AudioImportRules.ClipKind.Music)]
        [TestCase("Assets\\_Project\\Audio\\Music\\ost_02.mp3", AudioImportRules.ClipKind.Music)]
        public void KindOf_ClasificaPorNombreYCarpeta(string path, AudioImportRules.ClipKind expected)
        {
            Assert.AreEqual(expected, AudioImportRules.KindOf(path));
        }

        [Test]
        public void RewriteFontUrls_CambiaSoloLasRutasDeFuente()
        {
            var swaps = new Dictionary<string, string>
            {
                { "project:///" + UiToolkitFonts.NunitoTtf, "project:///" + UiToolkitFonts.NunitoAsset },
                { "project:///" + UiToolkitFonts.LoraTtf, "project:///" + UiToolkitFonts.LoraAsset },
            };
            string uss = ".a { -unity-font-definition: url(\"project:///Assets/_Project/Art/Fonts/Nunito-Regular.ttf\"); }\n" +
                         ".b { -unity-font-definition: url(\"project:///Assets/_Project/Art/Fonts/Lora-Regular.ttf\"); /* libros */ }\n" +
                         ".c { background-image: url(\"Sprites/page.png\"); }";
            string result = UiToolkitFonts.RewriteFontUrls(uss, swaps);
            StringAssert.Contains("url(\"project:///Assets/_Project/UI/Fonts/Nunito UITK.asset\")", result);
            StringAssert.Contains("url(\"project:///Assets/_Project/UI/Fonts/Lora UITK.asset\"); /* libros */", result);
            StringAssert.Contains("url(\"Sprites/page.png\")", result);
            StringAssert.DoesNotContain(".ttf", result);
            Assert.AreEqual(result, UiToolkitFonts.RewriteFontUrls(result, swaps), "idempotente");
        }
    }
}
