using NUnit.Framework;
using SpellSimulator.World;

namespace SpellSimulator.Tests.EditMode
{
    public class RopeCutTests
    {
        private static bool Cuts(float speed, float mass) => RopeMath.CutsPlank(speed, mass, RopeMath.DefaultCutImpulse);

        [Test]
        public void UnaRocaPesadaCortaYLoLivianoNo()
        {
            Assert.IsTrue(Cuts(7f, 400f), "esfera de 400 kg que cae de 2,5 m (smoke)");
            Assert.IsTrue(Cuts(5.4f, 120f), "roca de tierra que cae de 1,5 m");
            Assert.IsFalse(Cuts(7f, 15f), "caja tirada");
            Assert.IsFalse(Cuts(8f, 2f), "piedra tirada");
            Assert.IsFalse(Cuts(3f, 120f), "roca de tierra que rueda despacio");
            Assert.IsFalse(Cuts(10f, 0f), "lo estatico no corta");
        }
    }
}
