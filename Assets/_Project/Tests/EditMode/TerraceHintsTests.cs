using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests
{
    /// <summary>iconos23: pista de primeras veces junto a la viga y al muro de la terraza.</summary>
    public class TerraceHintsTests
    {
        private static Vector3 OnLineAt(float angle, float along, float lateral)
        {
            float a = angle * Mathf.Deg2Rad;
            float cos = Mathf.Cos(a), sin = Mathf.Sin(a);
            // Inversa de TerraceRules.OnLine: along = x cos + z sin; lateral = x sin - z cos.
            return new Vector3(along * cos + lateral * sin, TerraceRules.TerraceY, along * sin - lateral * cos);
        }

        [Test]
        public void JuntoALaViga_SiLejos_No()
        {
            Assert.IsTrue(TerraceHints.NearBeam(OnLineAt(TerraceRules.BeamAngle, 5f, TerraceRules.StripHalfWidth + 1f)));
            Assert.IsFalse(TerraceHints.NearBeam(OnLineAt(TerraceRules.BeamAngle, 5f, TerraceRules.StripHalfWidth + 2.5f)));
            Assert.IsTrue(TerraceHints.NearWall(OnLineAt(TerraceRules.JumpWallAngle, 5f, 1.2f)));
            Assert.IsFalse(TerraceHints.NearWall(OnLineAt(TerraceRules.JumpWallAngle, 5f, 3f)));
        }

        [Test]
        public void Tick_UnaVezPorVisitaDespuesDeLaDemora()
        {
            float timer = 0f; bool shown = false;
            Assert.IsFalse(TerraceHints.Tick(ref timer, ref shown, true, false, TerraceHints.Delay - 0.5f));
            Assert.IsTrue(TerraceHints.Tick(ref timer, ref shown, true, false, 1f));
            Assert.IsFalse(TerraceHints.Tick(ref timer, ref shown, true, false, 10f), "una sola vez mientras sigue ahí");
            Assert.IsFalse(TerraceHints.Tick(ref timer, ref shown, false, false, 0.1f)); // se alejó
            Assert.IsFalse(shown);
            Assert.IsFalse(TerraceHints.Tick(ref timer, ref shown, true, true, 10f), "ya lo pasó: no sale");
        }

        [Test]
        public void Textos_ConElControlDelDispositivo()
        {
            StringAssert.Contains("Espacio", TerraceHints.JumpText(HintDevice.Pc));
            StringAssert.Contains("vr_stick_updown", TerraceHints.JumpText(HintDevice.Controllers));
            StringAssert.Contains("arriba", TerraceHints.JumpText(HintDevice.Controllers));
            StringAssert.Contains("hand_jump", TerraceHints.JumpText(HintDevice.Hands));
            StringAssert.Contains("<b>C</b>", TerraceHints.CrouchText(HintDevice.Pc));
            StringAssert.Contains("abajo", TerraceHints.CrouchText(HintDevice.Controllers));
            StringAssert.Contains("hand_crouch", TerraceHints.CrouchText(HintDevice.Hands));
        }
    }
}
