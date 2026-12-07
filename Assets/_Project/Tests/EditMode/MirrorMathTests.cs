using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>Espejo plano (WHA W4): reflexión, plano de recorte, cuándo se dibuja y tamaño de la textura.</summary>
    public class MirrorMathTests
    {
        [Test]
        public void Reflection_MirrorsPointsAcrossThePlane_AndKeepsPointsOnIt()
        {
            var point = new Vector3(1f, 1.12f, 2f);
            var normal = Vector3.forward;
            Matrix4x4 r = MirrorMath.Reflection(point, normal);
            Vector3 front = new Vector3(0.3f, 1.5f, 3f);
            Vector3 back = r.MultiplyPoint(front);
            Assert.AreEqual(1f, back.z, 1e-5f);              // 1 m delante -> 1 m detrás
            Assert.AreEqual(0.3f, back.x, 1e-5f);
            Assert.AreEqual(1.5f, back.y, 1e-5f);
            Vector3 on = new Vector3(-4f, 0f, 2f);
            Assert.That(Vector3.Distance(on, r.MultiplyPoint(on)), Is.LessThan(1e-5f));
        }

        [Test]
        public void Reflection_WorksForTiltedPlanes_AndIsItsOwnInverse()
        {
            var normal = new Vector3(0.2f, 0.1f, 1f).normalized;
            var point = new Vector3(0f, 1f, 0f);
            Matrix4x4 r = MirrorMath.Reflection(point, normal);
            var p = new Vector3(0.5f, 2f, 1.5f);
            Vector3 twice = r.MultiplyPoint(r.MultiplyPoint(p));
            Assert.That(Vector3.Distance(p, twice), Is.LessThan(1e-4f));
            float before = Vector3.Dot(p - point, normal), after = Vector3.Dot(r.MultiplyPoint(p) - point, normal);
            Assert.AreEqual(-before, after, 1e-4f);
            Assert.That(r.determinant, Is.EqualTo(-1f).Within(1e-4f));   // invierte el giro de las caras
        }

        [Test]
        public void CameraSpacePlane_IdentityCamera_GivesPlaneThroughOffsetPoint()
        {
            Vector4 plane = MirrorMath.CameraSpacePlane(Matrix4x4.identity, new Vector3(0f, 0f, 2f), Vector3.back, 0.1f);
            Assert.AreEqual(-1f, plane.z, 1e-5f);
            // Punto del plano corrido: (0, 0, 1.9). n·p + w = 0
            Assert.AreEqual(0f, 1.9f * plane.z + plane.w, 1e-5f);
        }

        [Test]
        public void ShouldRender_OnlyInFront_Near_AndInView()
        {
            var c = new Vector3(0f, 1f, 0f);
            var n = Vector3.forward;
            Assert.IsTrue(MirrorMath.ShouldRender(new Vector3(0f, 1.6f, 2f), c, n, 4f, true));
            Assert.IsFalse(MirrorMath.ShouldRender(new Vector3(0f, 1.6f, 2f), c, n, 4f, false), "fuera de la vista");
            Assert.IsFalse(MirrorMath.ShouldRender(new Vector3(0f, 1.6f, -2f), c, n, 4f, true), "detrás");
            Assert.IsFalse(MirrorMath.ShouldRender(new Vector3(0f, 1.6f, 5f), c, n, 4f, true), "lejos");
            Assert.IsFalse(MirrorMath.ShouldRender(new Vector3(3f, 1f, 0.01f), c, n, 4f, true), "de canto");
        }

        [Test]
        public void TextureSize_ScalesByPlatform_KeepsAspect_AndClamps()
        {
            Assert.AreEqual(new Vector2Int(960, 540), MirrorMath.TextureSize(1920, 1080, false));
            Vector2Int vr = MirrorMath.TextureSize(1680, 1760, true);
            Assert.AreEqual(588, vr.x);
            Assert.AreEqual(616, vr.y);
            Vector2Int big = MirrorMath.TextureSize(7680, 4320, false);
            Assert.AreEqual(1024, big.x);
            Assert.AreEqual(576, big.y);
            Vector2Int tiny = MirrorMath.TextureSize(40, 40, false);
            Assert.AreEqual(MirrorMath.MinSide, tiny.x);
        }

        [Test]
        public void Fade_MovesTowardsTarget_WithoutOvershoot()
        {
            Assert.AreEqual(0.4f, MirrorMath.Fade(0f, true, 0.1f), 1e-5f);
            Assert.AreEqual(1f, MirrorMath.Fade(0.9f, true, 0.1f), 1e-5f);
            Assert.AreEqual(0.6f, MirrorMath.Fade(1f, false, 0.1f), 1e-5f);
            Assert.AreEqual(1f, MirrorMath.Fade(0f, true, 0.1f, 0f), 1e-5f);
        }
    }
}
