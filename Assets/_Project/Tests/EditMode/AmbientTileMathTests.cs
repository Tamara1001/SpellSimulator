using NUnit.Framework;
using SpellSimulator.Rendering;
using SpellSimulator.World.Ambient;

namespace SpellSimulator.Tests.EditMode
{
    public class AmbientTileMathTests
    {
        [Test]
        public void Cap_VrIsTheSmallest()
        {
            Assert.AreEqual(AmbientTileMath.CapVr, AmbientTileMath.Cap(GraphicsQualityLevel.High, true));
            Assert.Less(AmbientTileMath.CapVr, AmbientTileMath.Cap(GraphicsQualityLevel.Low, false));
            Assert.Less(AmbientTileMath.Cap(GraphicsQualityLevel.Low, false), AmbientTileMath.Cap(GraphicsQualityLevel.High, false));
        }

        [Test]
        public void Rate_RestIsFaint_LitIsMore()
        {
            Assert.AreEqual(AmbientTileMath.RestRate, AmbientTileMath.Rate(0f, 1f), 1e-5f);
            Assert.Greater(AmbientTileMath.Rate(1f, 1f), AmbientTileMath.Rate(0f, 1f) * 20f);
            Assert.AreEqual(AmbientTileMath.Rate(1f, 1f), AmbientTileMath.Rate(3f, 1f), 1e-5f);
            Assert.AreEqual(0f, AmbientTileMath.Rate(1f, 0f), 1e-5f);
        }

        [Test]
        public void Accumulate_EmitsWholeParticlesAndKeepsRest()
        {
            float acc = 0f;
            Assert.AreEqual(0, AmbientTileMath.Accumulate(ref acc, 2f, 0.3f, 3));
            Assert.AreEqual(1, AmbientTileMath.Accumulate(ref acc, 2f, 0.3f, 3));
            Assert.AreEqual(0.2f, acc, 1e-4f);
            Assert.AreEqual(3, AmbientTileMath.Accumulate(ref acc, 100f, 1f, 3));
            Assert.AreEqual(0f, acc, 1e-5f);
            Assert.AreEqual(0, AmbientTileMath.Accumulate(ref acc, 2f, -1f, 3));
        }
    }

    public class SkyLayoutMathTests
    {
        [Test]
        public void ElevationAndBins()
        {
            var eye = new UnityEngine.Vector3(0f, 0f, 0f);
            Assert.AreEqual(0.6f, SpellSimulator.World.Map.SkyLayoutMath.ElevationSine(eye, new UnityEngine.Vector3(8f, 6f, 0f)), 1e-4f);
            int east = SpellSimulator.World.Map.SkyLayoutMath.AzimuthBin(eye, new UnityEngine.Vector3(10f, 0f, 0f), 4);
            int west = SpellSimulator.World.Map.SkyLayoutMath.AzimuthBin(eye, new UnityEngine.Vector3(-10f, 0f, 0.001f), 4);
            Assert.AreNotEqual(east, west);
        }

        [Test]
        public void Ridge_IsPercentileOfFilledBins()
        {
            var bins = new float[10];
            for (int i = 0; i < bins.Length; i++) bins[i] = float.MinValue;
            Assert.AreEqual(0f, SpellSimulator.World.Map.SkyLayoutMath.RidgeSine(bins, 0.85f));
            for (int i = 0; i < 10; i++) bins[i] = i * 0.05f;   // 0 .. 0.45
            Assert.AreEqual(0.4f, SpellSimulator.World.Map.SkyLayoutMath.RidgeSine(bins, 0.85f), 1e-4f);
            Assert.AreEqual(0.45f, SpellSimulator.World.Map.SkyLayoutMath.RidgeSine(bins, 1f), 1e-4f);
        }

        [Test]
        public void CloudBand_AsomaDetrasDeLaCresta_SinSubirDeMas_YBajoElTope()
        {
            // La cresta de hoy vista desde la aparicion (Sky.mat de ambiente 4: 0,724 - 0,06 = 0,664).
            var b = SpellSimulator.World.Map.SkyLayoutMath.CloudBand(0.664f);
            Assert.Less(b.x, 0.664f, "la base de la franja cercana queda tapada por las montañas");
            Assert.Greater(b.y, 0.664f, "las copas asoman sobre la cresta");
            Assert.LessOrEqual(b.x, SpellSimulator.World.Map.SkyLayoutMath.NearBaseCap);
            Assert.LessOrEqual(b.y, 0.76f, "no sube de mas (antes llegaba a 0,95)");
            Assert.LessOrEqual(b.z, SpellSimulator.World.Map.SkyLayoutMath.FarBaseCap);
            Assert.Greater(b.y, b.x);
            Assert.Greater(b.w, b.z);
            var low = SpellSimulator.World.Map.SkyLayoutMath.CloudBand(0.1f);
            Assert.GreaterOrEqual(low.x, SpellSimulator.World.Map.SkyLayoutMath.NearBaseMin);
            Assert.GreaterOrEqual(low.z, SpellSimulator.World.Map.SkyLayoutMath.FarBaseMin);
            var high = SpellSimulator.World.Map.SkyLayoutMath.CloudBand(5f);
            Assert.LessOrEqual(high.y, SpellSimulator.World.Map.SkyLayoutMath.MaxTop);
            Assert.Greater(high.y, high.x);
        }
    }
}
