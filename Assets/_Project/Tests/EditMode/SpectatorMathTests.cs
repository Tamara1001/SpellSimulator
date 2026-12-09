using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player.Spectator;

namespace SpellSimulator.Tests
{
    public class SpectatorMathTests
    {
        [Test]
        public void GrupoCentroYRadioConMargen()
        {
            var pts = new[] { new Vector3(-4f, 0f, 0f), new Vector3(4f, 0f, 0f) };
            Assert.IsTrue(SpectatorMath.GroupBounds(pts, 2, out Vector3 c, out float r));
            Assert.AreEqual(Vector3.zero, c);
            Assert.AreEqual(4f + SpectatorMath.GroupMargin, r, 1e-4f);
        }

        [Test]
        public void GrupoVacioNoEncuadra()
        {
            Assert.IsFalse(SpectatorMath.GroupBounds(new Vector3[4], 0, out _, out _));
            Assert.IsFalse(SpectatorMath.GroupBounds(null, 3, out _, out _));
        }

        [Test]
        public void EncuadreDeGrupoHaceEntrarATodos()
        {
            var pts = new[] { new Vector3(-10f, 0f, 3f), new Vector3(12f, 1f, -5f), new Vector3(0f, 0f, 9f) };
            SpectatorMath.GroupBounds(pts, 3, out Vector3 c, out float r);
            SpectatorMath.GroupPose(c, r, 60f, 16f / 9f, 30f, 30f, 1f, out Vector3 pos, out Quaternion rot);
            // cada jugador queda dentro del cono vertical (el mas cerrado) de la camara
            for (int i = 0; i < pts.Length; i++)
            {
                Vector3 local = Quaternion.Inverse(rot) * (pts[i] - pos);
                Assert.Greater(local.z, 0f, "delante de la camara");
                Assert.LessOrEqual(Mathf.Abs(Mathf.Atan2(local.y, local.z)) * Mathf.Rad2Deg, 30.01f);
            }
        }

        [Test]
        public void GrupoDeUnoNoSePegaALaCara()
        {
            SpectatorMath.GroupPose(Vector3.zero, SpectatorMath.GroupMargin, 60f, 1.7f, 0f, 30f, 1f, out Vector3 pos, out _);
            Assert.GreaterOrEqual(pos.magnitude, SpectatorMath.GroupMinDistance - 1e-3f);
        }

        [Test]
        public void AereaQuedaAltaYMirandoAbajo()
        {
            SpectatorMath.AerialPose(new Vector3(5f, 2f, 5f), 3f, 60f, 1.7f, 0f, out Vector3 pos, out Quaternion rot);
            Assert.GreaterOrEqual(pos.y, 2f + SpectatorMath.AerialMinHeight - 1e-3f);
            Assert.Less((rot * Vector3.forward).y, -0.5f);
        }

        [Test]
        public void TerceraPersonaDetrasDelJugador()
        {
            // jugador mirando a +Z: la camara queda en -Z (detras) y mira hacia su cabeza
            SpectatorMath.ThirdPersonPose(new Vector3(0f, 1.7f, 0f), 0f, 0f, 10f, 4f, out Vector3 pos, out Quaternion rot);
            Assert.Less(pos.z, -3f);
            Assert.Greater((rot * Vector3.forward).z, 0.9f);
        }

        [Test]
        public void SuavizadoNoDependeDelCuadro()
        {
            // dos cuadros de 1/60 avanzan lo mismo que uno de 1/30
            float a = SpectatorMath.DampFactor(5f, 1f / 60f);
            float two = 1f - (1f - a) * (1f - a);
            Assert.AreEqual(SpectatorMath.DampFactor(5f, 1f / 30f), two, 1e-5f);
            Assert.AreEqual(0f, SpectatorMath.Ease(0f), 1e-6f);
            Assert.AreEqual(1f, SpectatorMath.Ease(1f), 1e-6f);
            Assert.AreEqual(0.5f, SpectatorMath.Ease(0.5f), 1e-6f);
        }

        [Test]
        public void DirectorEligeAlMasActivoSalvoSiSeLoMostroRecien()
        {
            var act = new[] { 1f, 3f, 2f };
            var since = new[] { -1f, -1f, -1f };
            Assert.AreEqual(1, SpectatorMath.PickPlayer(act, since, 3));
            since[1] = 1f; // recien mostrado: pierde casi 3 puntos
            Assert.AreEqual(2, SpectatorMath.PickPlayer(act, since, 3));
            Assert.AreEqual(-1, SpectatorMath.PickPlayer(act, since, 0));
        }

        [Test]
        public void DirectorTomasSegunJugadoresYPuntos()
        {
            Assert.AreEqual(SpectatorShot.Free, SpectatorMath.DirectorShot(0.5f, 0, 0));
            Assert.AreEqual(SpectatorShot.Point, SpectatorMath.DirectorShot(0.5f, 0, 2));
            Assert.AreEqual(SpectatorShot.ThirdPerson, SpectatorMath.DirectorShot(0.1f, 3, 0));
            Assert.AreEqual(SpectatorShot.Group, SpectatorMath.DirectorShot(0.5f, 3, 0));
            Assert.AreEqual(SpectatorShot.ThirdPerson, SpectatorMath.DirectorShot(0.5f, 1, 0), "con uno solo no hay grupo");
            Assert.AreEqual(SpectatorShot.Group, SpectatorMath.DirectorShot(0.95f, 3, 0), "sin puntos guardados");
            Assert.AreEqual(SpectatorShot.Point, SpectatorMath.DirectorShot(0.95f, 3, 1));
            Assert.Less(SpectatorMath.DirectorShotSeconds(SpectatorShot.FirstPerson, 1f), SpectatorMath.DirectorShotSeconds(SpectatorShot.Group, 0f));
        }

        [Test]
        public void TabCiclaTodasLasTomas()
        {
            Assert.AreEqual(SpectatorShot.ThirdPerson, SpectatorMath.Cycle(SpectatorShot.Free, 1));
            Assert.AreEqual(SpectatorShot.Point, SpectatorMath.Cycle(SpectatorShot.Free, -1));
            Assert.AreEqual(SpectatorShot.Free, SpectatorMath.Cycle(SpectatorShot.Point, 1));
        }
    }
}
