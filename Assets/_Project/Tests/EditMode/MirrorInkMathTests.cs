using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    public class MirrorInkMathTests
    {
        [Test]
        public void Centro_QuedaEnElPlanoDeLaLunaYLevantado()
        {
            Vector3 center = MirrorInkMath.DecalCenter(new Vector3(0.1f, 1f, 0.14f), new Vector3(0f, 1.3f, 0.05f), Vector3.forward);
            Assert.AreEqual(0.05f + MirrorInkMath.Lift, center.z, 1e-5f);
            Assert.AreEqual(0.1f, center.x, 1e-5f);
            Assert.AreEqual(1f, center.y, 1e-5f);
        }

        [Test]
        public void Tamano_NoPasaDelLadoAngostoDeLaLuna()
        {
            Assert.AreEqual(1.2f, MirrorInkMath.DecalSize(1.2f, 0.7f, 1.3f), 1e-5f);
            Assert.AreEqual(0.7f * 2f * MirrorInkMath.EdgeMargin, MirrorInkMath.DecalSize(2f, 0.7f, 1.3f), 1e-5f);
        }

        [Test]
        public void KeepInside_MetaElCuadradoAdentroDelVidrio()
        {
            Vector3 c = MirrorInkMath.KeepInside(new Vector3(5f, 9f, 0.2f), Vector3.zero, Vector3.right, Vector3.up, 0.7f, 1.3f, 1f);
            Assert.AreEqual(0.2f, c.x, 1e-5f);   // 0,7 - 0,5
            Assert.AreEqual(0.8f, c.y, 1e-5f);   // 1,3 - 0,5
            Assert.AreEqual(0.2f, c.z, 1e-5f);   // la profundidad no se toca
        }
    }
}
