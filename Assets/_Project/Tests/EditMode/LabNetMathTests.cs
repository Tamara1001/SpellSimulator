using NUnit.Framework;
using SpellSimulator.Lab;

namespace SpellSimulator.Tests
{
    /// <summary>labred25: estado del laboratorio en red (sello del banco + mesa de variables) y quién hace las acciones con efectos.</summary>
    public class LabNetMathTests
    {
        private static LabSealSpec Sample()
        {
            LabSealSpec s = LabSealSpec.Default();
            s.recipeId = "fireball";
            s.sigilId = "fire";
            s.signId = null;
            s.signCount = 3;
            s.baseAngleDeg = 45f;
            s.turnDeg = 180f;
            s.ink = LabInkKind.Powerful;
            s.paperX = -1.25f;
            s.paperDistance = 7.5f;
            s.paperTiltDeg = -30f;
            s.penWidthIndex = 2;
            s.paperPose = LabSealSpec.FreePaperPose;
            s.seed = 12345;
            return s;
        }

        [Test]
        public void State_RoundTripsSealAndParameters()
        {
            LabSealSpec s = Sample();
            float[] parameters = { 1f, 0.78f, 9.81f, 3f };
            byte[] data = LabNetMath.Encode(s, parameters);
            var back = new float[parameters.Length];
            Assert.IsTrue(LabNetMath.TryDecode(data, data.Length, out LabSealSpec r, back));
            Assert.AreEqual(s.recipeId, r.recipeId);
            Assert.AreEqual(s.sigilId, r.sigilId);
            Assert.IsNull(r.signId, "sin signo sigue siendo null (no cadena vacía)");
            Assert.AreEqual(s.signCount, r.signCount);
            Assert.AreEqual(s.baseAngleDeg, r.baseAngleDeg);
            Assert.AreEqual(s.turnDeg, r.turnDeg);
            Assert.AreEqual(s.ink, r.ink);
            Assert.AreEqual(s.paperX, r.paperX);
            Assert.AreEqual(s.paperDistance, r.paperDistance);
            Assert.AreEqual(s.paperTiltDeg, r.paperTiltDeg);
            Assert.AreEqual(s.penWidthIndex, r.penWidthIndex);
            Assert.AreEqual(s.paperPose, r.paperPose);
            Assert.AreEqual(s.seed, r.seed);
            Assert.AreEqual(s.paperSize, r.paperSize);
            CollectionAssert.AreEqual(parameters, back);
            Assert.IsTrue(LabNetMath.Same(LabNetMath.Encode(r, back), data.Length, data), "aplicar lo recibido no genera un cambio (sin eco)");
        }

        [Test]
        public void State_RejectsBrokenOrForeignData()
        {
            byte[] data = LabNetMath.Encode(Sample(), new float[3]);
            Assert.IsFalse(LabNetMath.TryDecode(data, data.Length, out _, new float[4]), "otra cantidad de variables: otra versión del juego");
            Assert.IsFalse(LabNetMath.TryDecode(data, data.Length - 3, out _, new float[3]), "cortado");
            data[0] = 99;
            Assert.IsFalse(LabNetMath.TryDecode(data, data.Length, out _, new float[3]), "otra versión del formato");
            Assert.IsFalse(LabNetMath.TryDecode(null, 0, out _, new float[3]));
        }

        [Test]
        public void Same_DetectsAnyChange()
        {
            float[] p = { 1f, 2f };
            byte[] a = LabNetMath.Encode(Sample(), p);
            LabSealSpec moved = Sample();
            moved.paperX += 0.01f;
            byte[] b = LabNetMath.Encode(moved, p);
            Assert.IsTrue(LabNetMath.Same(a, a.Length, (byte[])a.Clone()));
            Assert.IsFalse(LabNetMath.Same(a, a.Length, b), "mover el papel es un cambio que se manda");
            Assert.IsFalse(LabNetMath.Same(a, a.Length, null), "nada mandado todavía: se manda");
        }

        [Test]
        public void RunsHere_HostOrOffline()
        {
            Assert.IsTrue(LabNetMath.RunsHere(false, false), "sin red: todo local");
            Assert.IsTrue(LabNetMath.RunsHere(true, false), "anfitrión: arma el papel, lanza y limpia");
            Assert.IsFalse(LabNetMath.RunsHere(true, true), "cliente: se lo pide al anfitrión");
        }
    }
}
