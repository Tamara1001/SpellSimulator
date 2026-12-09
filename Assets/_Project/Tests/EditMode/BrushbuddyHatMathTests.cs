using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World.Companion;

namespace SpellSimulator.Tests
{
    /// <summary>Sombrerito del Brushbuddy (tanda brushbuddy-sombrero): dónde apoya, qué tan grande y que conserve el giro del avatar.</summary>
    public class BrushbuddyHatMathTests
    {
        private const float Eps = 1e-4f;

        [Test]
        public void HeadTop_EstaArribaYAdelanteDelHueso_SegunLaRaiz()
        {
            Vector3 top = BrushbuddyHatMath.HeadTop(new Vector3(1f, 0.1f, 2f), Quaternion.identity);
            Assert.AreEqual(1f, top.x, Eps);
            Assert.AreEqual(0.1f + BrushbuddyHatMath.HeadTopUp - BrushbuddyHatMath.Sink, top.y, Eps);
            Assert.AreEqual(2f + BrushbuddyHatMath.HeadCenterForward, top.z, Eps);

            // Gusano girado 90° (mira a +X): el «adelante» de la cabeza pasa a X.
            Vector3 turned = BrushbuddyHatMath.HeadTop(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
            Assert.AreEqual(BrushbuddyHatMath.HeadCenterForward, turned.x, Eps);
            Assert.AreEqual(0f, turned.z, Eps);
        }

        [Test]
        public void AvatarToBuddy_LlevaElFrenteDelAvatarAlDelGusano()
        {
            // Avatar que mira a -Z (como los FBX de Blender) y gusano que mira a +X.
            Quaternion q = BrushbuddyHatMath.AvatarToBuddy(Quaternion.Euler(0f, 90f, 0f), new Vector3(0f, 0.2f, -1f));
            Vector3 f = q * Vector3.back;
            Assert.AreEqual(1f, f.x, Eps);
            Assert.AreEqual(0f, f.y, Eps);
            Assert.AreEqual(1f, (q * Vector3.up).y, Eps, "el arriba del avatar sigue arriba");
        }

        [Test]
        public void AvatarToBuddy_FrenteVertical_NoRompe()
        {
            Quaternion q = BrushbuddyHatMath.AvatarToBuddy(Quaternion.identity, Vector3.up);
            Assert.AreEqual(1f, (q * Vector3.up).y, Eps);
        }

        [Test]
        public void BaseCenter_DaElPuntoMasBajoYElAncho_ConElGiroDelAvatar()
        {
            // Malla de sombrero con Z como alto (sin conversión de ejes), girada -90° en X para quedar parada (Z → Y).
            var bounds = new Bounds(new Vector3(0f, 0f, 0.2f), new Vector3(0.34f, 0.28f, 0.4f));
            Quaternion stand = Quaternion.Euler(-90f, 0f, 0f);
            Vector3 b = BrushbuddyHatMath.BaseCenter(bounds, stand, out float width);
            Assert.AreEqual(0f, b.y, Eps, "la base es la cara de abajo (z = 0 de la malla)");
            Assert.AreEqual(0f, b.x, Eps);
            Assert.AreEqual(0f, b.z, Eps);
            Assert.AreEqual(0.34f, width, Eps);
        }

        [Test]
        public void Scale_DejaElAlaDelAnchoPedido_YNoDivideEntreCero()
        {
            Assert.AreEqual(BrushbuddyHatMath.HatWidth, 0.34f * BrushbuddyHatMath.Scale(0.34f), Eps);
            Assert.AreEqual(1f, BrushbuddyHatMath.Scale(0f), Eps);
            Assert.Less(BrushbuddyHatMath.HatWidth, BrushbuddyHatMath.HeadWidth, "sombrerito: más angosto que la cabeza (modelos17)");
            Assert.Greater(BrushbuddyHatMath.HatWidth, BrushbuddyHatMath.HeadWidth * 0.6f, "pero que se vea");
        }

        [Test]
        public void TipMount_EnLaPuntaDeLaCabeza_ALoLargoDeElla()
        {
            Vector3 tip = BrushbuddyHatMath.TipMount(new Vector3(1f, 0.1f, 2f), Quaternion.identity);
            Assert.AreEqual(1f, tip.x, Eps);
            Assert.AreEqual(0.1f, tip.y, Eps, "a la altura del eje: la punta, no la coronilla");
            Assert.AreEqual(2f + BrushbuddyHatMath.TipForward - BrushbuddyHatMath.TipSink, tip.z, Eps);
            Vector3 turned = BrushbuddyHatMath.TipMount(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
            Assert.AreEqual(BrushbuddyHatMath.TipForward - BrushbuddyHatMath.TipSink, turned.x, Eps);
        }

        [Test]
        public void TipFrame_ArribaSigueALaCabeza_ElFrenteMiraALaPanza()
        {
            // Avatar mirando a +Z: el arriba del sombrero va a lo largo de la cabeza y su frente a la cara (panza de la cabeza acostada).
            Quaternion q = BrushbuddyHatMath.AvatarToBuddy(BrushbuddyHatMath.TipFrame, Vector3.forward);
            Assert.Greater(Vector3.Dot(q * Vector3.up, Vector3.forward), 0.999f);
            Assert.Greater(Vector3.Dot(q * Vector3.forward, Vector3.down), 0.999f);
            // Con el cuello erguido 90° (la cabeza gira hacia arriba sobre el eje X de la raíz): arriba = cielo, frente = adelante.
            Quaternion erect = Quaternion.AngleAxis(-90f, Vector3.right);
            Assert.Greater(Vector3.Dot(erect * (q * Vector3.up), Vector3.up), 0.999f);
            Assert.Greater(Vector3.Dot(erect * (q * Vector3.forward), Vector3.forward), 0.999f);
        }

        [Test]
        public void Position_PoneLaBaseEscaladaEnLaCoronilla()
        {
            Vector3 top = new Vector3(0.5f, 0.15f, 1f);
            Quaternion q = Quaternion.Euler(0f, 30f, 0f);
            Vector3 baseCenter = new Vector3(0.02f, -0.1f, 0.03f);
            const float s = 0.6f;
            Vector3 pivot = BrushbuddyHatMath.Position(top, q, baseCenter, s);
            Vector3 landed = pivot + q * (baseCenter * s);
            Assert.AreEqual(top.x, landed.x, Eps);
            Assert.AreEqual(top.y, landed.y, Eps);
            Assert.AreEqual(top.z, landed.z, Eps);
        }
    }
}
