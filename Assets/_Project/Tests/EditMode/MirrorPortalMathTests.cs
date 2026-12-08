using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>Espejo como portal (tanda espejo): ojo reflejado, frustum descentrado por la luna, niveles de calidad.</summary>
    public class MirrorPortalMathTests
    {
        [Test]
        public void ReflectPoint_PutsTheEyeBehindTheGlass_AtTheSameDistance()
        {
            Vector3 eye = new Vector3(0.3f, 1.6f, 1.5f);
            Vector3 r = MirrorPortalMath.ReflectPoint(eye, new Vector3(0f, 1f, 0f), Vector3.forward);
            Assert.AreEqual(-1.5f, r.z, 1e-5f);
            Assert.AreEqual(0.3f, r.x, 1e-5f);
            Assert.AreEqual(1.6f, r.y, 1e-5f);
        }

        [Test]
        public void OffAxis_IsSymmetric_WhenTheEyeIsInFrontOfTheCenter()
        {
            // Ojo reflejado 2 m detrás de la luna (luna en z = 0, mira a +Z), justo en su eje.
            Vector3 eye = new Vector3(0f, 1f, -2f);
            Vector4 f = MirrorPortalMath.OffAxis(eye, new Vector3(0f, 1f, 0f), Vector3.right, Vector3.up, Vector3.forward,
                new Vector2(0.3f, 0.5f), 2f);
            Assert.AreEqual(-0.3f, f.x, 1e-5f);
            Assert.AreEqual(0.3f, f.y, 1e-5f);
            Assert.AreEqual(-0.5f, f.z, 1e-5f);
            Assert.AreEqual(0.5f, f.w, 1e-5f);
        }

        [Test]
        public void OffAxis_ShiftsTheWindow_WhenTheEyeMovesAside_AndScalesWithNear()
        {
            Vector3 eye = new Vector3(0.4f, 1f, -2f);   // corrido 0,4 m a la derecha
            Vector4 f = MirrorPortalMath.OffAxis(eye, new Vector3(0f, 1f, 0f), Vector3.right, Vector3.up, Vector3.forward,
                new Vector2(0.3f, 0.5f), 1f);          // plano cercano a mitad de camino: todo se escala por 0,5
            Assert.AreEqual((-0.4f - 0.3f) * 0.5f, f.x, 1e-5f);
            Assert.AreEqual((-0.4f + 0.3f) * 0.5f, f.y, 1e-5f);
            Assert.AreEqual(-0.25f, f.z, 1e-5f);
            Assert.AreEqual(0.25f, f.w, 1e-5f);
        }

        [Test]
        public void Tier_UsesTheDistance_WithHysteresisAtTheEdges()
        {
            Assert.AreEqual(MirrorTier.Near, MirrorPortalMath.Tier(1.0f, true, MirrorTier.Off));
            Assert.AreEqual(MirrorTier.Mid, MirrorPortalMath.Tier(1.35f, true, MirrorTier.Off));
            Assert.AreEqual(MirrorTier.Near, MirrorPortalMath.Tier(1.35f, true, MirrorTier.Near));  // se queda cerca hasta 1,45
            Assert.AreEqual(MirrorTier.Mid, MirrorPortalMath.Tier(1.2f, true, MirrorTier.Mid));     // para entrar hay que bajar de 1,15
            Assert.AreEqual(MirrorTier.Near, MirrorPortalMath.Tier(1.1f, true, MirrorTier.Mid));
            Assert.AreEqual(MirrorTier.Far, MirrorPortalMath.Tier(3f, true, MirrorTier.Mid));
            Assert.AreEqual(MirrorTier.Mid, MirrorPortalMath.Tier(3f, false, MirrorTier.Off));       // en PC los límites son más lejos
        }

        [Test]
        public void Quality_InVr_HasNoShadows_StereoOnlyNear_AndSkipsFramesFar()
        {
            foreach (MirrorTier t in new[] { MirrorTier.Near, MirrorTier.Mid, MirrorTier.Far })
                Assert.IsFalse(MirrorPortalMath.Quality(t, true).Shadows);
            Assert.IsTrue(MirrorPortalMath.Quality(MirrorTier.Near, true).Stereo);
            Assert.IsFalse(MirrorPortalMath.Quality(MirrorTier.Mid, true).Stereo);
            Assert.AreEqual(2, MirrorPortalMath.Quality(MirrorTier.Far, true).Interval);
            Assert.Less(MirrorPortalMath.Quality(MirrorTier.Far, true).Height, MirrorPortalMath.Quality(MirrorTier.Near, true).Height);
            Assert.AreEqual(0, MirrorPortalMath.Quality(MirrorTier.Off, true).Height);
        }

        [Test]
        public void PortalTextureSize_KeepsTheAspect_AndClamps()
        {
            Assert.AreEqual(new Vector2Int(192, 256), MirrorPortalMath.PortalTextureSize(256, 0.75f));
            Assert.AreEqual(MirrorMath.MinSide, MirrorPortalMath.PortalTextureSize(256, 0.01f).x);
            Assert.AreEqual(MirrorMath.MaxSide, MirrorPortalMath.PortalTextureSize(4000, 1f).y);
        }

        [Test]
        public void ShouldRefresh_EveryFrame_OrEveryNth()
        {
            Assert.IsTrue(MirrorPortalMath.ShouldRefresh(10, 9, 1));
            Assert.IsFalse(MirrorPortalMath.ShouldRefresh(10, 9, 2));
            Assert.IsTrue(MirrorPortalMath.ShouldRefresh(11, 9, 2));
        }
    }
}
