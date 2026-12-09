using System.IO;
using NUnit.Framework;
using SpellSimulator.Player;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>iconos23: íconos de los carteles del mundo por nombre y dispositivo.</summary>
    public class SignIconMathTests
    {
        private const string ManifestPath = "Assets/_Project/Art/Icons/InfoIcons.json";

        [Test]
        public void SaltarYAgacharse_IconoGrandePorDispositivo()
        {
            Assert.IsTrue(SignIconMath.TryGet("Note_Tutorial_Jump", out var jump));
            Assert.AreEqual("key_space", jump.For(HintDevice.Pc));
            Assert.AreEqual("vr_stick_updown", jump.For(HintDevice.Controllers));
            Assert.AreEqual("hand_jump", jump.For(HintDevice.Hands));
            Assert.AreEqual(SignArrow.Up, jump.Arrow);
            Assert.IsTrue(jump.Big);

            Assert.IsTrue(SignIconMath.TryGet("Note_Tutorial_Crouch", out var crouch));
            Assert.AreEqual("key_c", crouch.For(HintDevice.Pc));
            Assert.AreEqual("vr_stick_updown", crouch.For(HintDevice.Controllers));
            Assert.AreEqual("hand_crouch", crouch.For(HintDevice.Hands));
            Assert.AreEqual(SignArrow.Down, crouch.Arrow);
            Assert.IsTrue(crouch.Big);
        }

        [Test]
        public void NombreExactoGanaAlPrefijo()
        {
            Assert.IsTrue(SignIconMath.TryGet("Sign_Archive_0", out var welcome));
            Assert.AreEqual("dest_archive", welcome.Pc);
            Assert.IsTrue(SignIconMath.TryGet("Sign_Archive_3", out var other));
            Assert.AreEqual("obj_book", other.Pc);
            Assert.IsTrue(SignIconMath.TryGet("Note_Tutorial_Skip_2", out var skip));
            Assert.AreEqual("obj_lever", skip.Pc);
        }

        [Test]
        public void SinEntrada_SinIcono()
        {
            Assert.IsFalse(SignIconMath.TryGet("Sign_QueNoExiste", out _));
            Assert.IsFalse(SignIconMath.TryGet("", out _));
            Assert.IsFalse(SignIconMath.TryGet(null, out _));
        }

        [Test]
        public void Textos24_CartelesQueNoTenianIcono()
        {
            foreach (string name in new[] { "Sign_Struct_Cabin_1", "Sign_Struct_Cabin_2", "Sign_NoDamage", "Shop_Note_Pens", "Shop_Note_Canvas",
                         "Shop_Note_Ink", "Shop_Note_Stamps", "Shop_Note_Runes" })
                Assert.IsTrue(SignIconMath.TryGet(name, out _), name);
            Assert.IsTrue(SignIconMath.TryGet("Toy_BellSign", out var bell));
            Assert.AreEqual("glyph_wind_directs_air", bell.For(HintDevice.Pc), "en PC la campana no se alcanza: Ráfaga");
            Assert.AreEqual("hand_palm", bell.For(HintDevice.Controllers));
            Assert.AreEqual("hand_palm", bell.For(HintDevice.Hands));
        }

        [Test]
        public void TodosLosIconosExistenEnElAtlas()
        {
            Assert.IsTrue(File.Exists(ManifestPath), ManifestPath);
            string manifest = File.ReadAllText(ManifestPath);
            foreach (var entry in SignIconMath.Entries)
                foreach (string sprite in new[] { entry.Value.Pc, entry.Value.Controllers, entry.Value.Hands })
                    StringAssert.Contains("\"name\": \"" + sprite + "\"", manifest, entry.Key + " usa un ícono que no está en el atlas: " + sprite);
        }

        [Test]
        public void TamanoDelIcono_DejaLugarAlTexto()
        {
            Assert.AreEqual(0.32f, SignIconMath.IconSize(1.3f, 0.5f, false), 1e-4f);
            Assert.AreEqual(0.45f, SignIconMath.IconSize(1.3f, 0.5f, true), 1e-4f);
            Assert.LessOrEqual(SignIconMath.IconSize(0.6f, 0.5f, true), 0.6f * 0.4f + 1e-4f);
            Assert.AreEqual(0.2f, SignIconMath.IconSize(0.9f, 0.28f, false), 1e-4f);
        }

        [Test]
        public void Tag_EsUnSpriteDeTmp()
        {
            Assert.AreEqual("<sprite name=\"key_e\">", SignIconMath.Tag("key_e"));
            Assert.AreEqual("", SignIconMath.Tag(null));
        }
    }
}
