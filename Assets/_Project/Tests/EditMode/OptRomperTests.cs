using NUnit.Framework;
using SpellSimulator.Reactions;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>opt-romper (fase A de la auditoria de fisica): corte en frames por defecto, fin escalonado del cristal y bloques del Shatter.</summary>
    public class OptRomperTests
    {
        [Test]
        public void Breakable_CooksTheColliderInAJob_ByDefault()
        {
            Assert.IsTrue(Breakable.DeferColliderBake, "A10: el collider del corte se cocina en un job, de a uno por frame");
        }

        [Test]
        public void CrystalThaw_SpreadsOverAFewFrames_UnderHalfASecond()
        {
            Assert.AreEqual(0f, CrystalThawMath.Stagger(0));
            Assert.Less(CrystalThawMath.MaxStagger, 0.5f, "la onda tiene que ser corta: no cambia la sensacion");
            int distinct = 0;
            var seen = new System.Collections.Generic.HashSet<float>();
            for (int i = 0; i < 40; i++)
            {
                float s = CrystalThawMath.Stagger(i);
                Assert.GreaterOrEqual(s, 0f);
                Assert.LessOrEqual(s, CrystalThawMath.MaxStagger + 1e-5f);
                if (seen.Add(s)) distinct++;
            }
            Assert.AreEqual(CrystalThawMath.Groups, distinct, "40 cuerpos de un cast terminan en varias tandas, no en una");
            Assert.GreaterOrEqual(CrystalThawMath.Stagger(-3), 0f);
        }

        [Test]
        public void Shatter_PiecesPerAxis_CappedInVR()
        {
            Assert.AreEqual(4, ShatterMath.PerAxis(true, 4, false));
            Assert.AreEqual(3, ShatterMath.PerAxis(true, 4, true));
            Assert.AreEqual(2, ShatterMath.PerAxis(true, 2, true));
            Assert.AreEqual(1, ShatterMath.PerAxis(true, 0, false), "como antes: con perfil, de 1 a 4");
            Assert.AreEqual(2, ShatterMath.PerAxis(false, 0, false), "como antes: sin perfil, 2");
            Assert.AreEqual(4, ShatterMath.PerAxis(true, 9, false));
        }

        [Test]
        public void Shatter_BigBreak_SpreadsOverTwoOrThreeFrames()
        {
            Assert.AreEqual(3, ShatterMath.Frames(64));
            Assert.AreEqual(2, ShatterMath.Frames(27));
            Assert.AreEqual(1, ShatterMath.Frames(8));
            Assert.AreEqual(0, ShatterMath.Frames(0));
        }
    }
}
