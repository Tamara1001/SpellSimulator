using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>
    /// Mano visible con mandos (<see cref="VrArmMath.ControllerPalm"/>): con la pose «grip» de OpenXR de un mando sostenido de
    /// frente (mango inclinado ~30° hacia adelante, +Y hacia la muñeca), la palma mira hacia el cuerpo y los nudillos hacia
    /// adelante, en las dos manos. Antes la palma iba al eje del mango: 90° de error, hacia lados opuestos en cada mano.
    /// </summary>
    public class VrControllerPalmTests
    {
        private static readonly Vector3 ControllerToWrist = new Vector3(0f, 0.07f, -0.036f);

        /// <summary>Mando sostenido de frente: +Z = mango (del meñique al pulgar, hacia arriba y un poco adelante), +Y = hacia la muñeca.</summary>
        private static Quaternion HeldForward()
        {
            Vector3 handle = new Vector3(0f, Mathf.Cos(30f * Mathf.Deg2Rad), Mathf.Sin(30f * Mathf.Deg2Rad));
            Vector3 towardWrist = Vector3.Cross(handle, Vector3.right); // perpendicular al mango, hacia atras y arriba
            return Quaternion.LookRotation(handle, towardWrist);
        }

        [Test]
        public void ConvencionDelMando_RayoAdelanteYDerechaComun()
        {
            Quaternion grip = HeldForward();
            // El rayo del juego (90° de cabeceo sobre +X) sale hacia adelante y +X es la derecha del mundo en las dos manos.
            Vector3 ray = Quaternion.AngleAxis(90f, grip * Vector3.right) * (grip * Vector3.forward);
            Assert.Greater(Vector3.Dot(ray, Vector3.forward), 0.8f, "el rayo del mando apunta adelante");
            Assert.Greater(Vector3.Dot(grip * Vector3.right, Vector3.right), 0.99f);
        }

        [Test]
        public void PalmaHaciaElCuerpo_NudillosAdelante_EnLasDosManos()
        {
            Quaternion grip = HeldForward();
            Quaternion left = VrArmMath.ControllerPalm(grip, false, ControllerToWrist);
            Quaternion right = VrArmMath.ControllerPalm(grip, true, ControllerToWrist);
            Assert.Greater(Vector3.Dot(left * Vector3.up, Vector3.right), 0.99f, "palma izquierda mira a la derecha (al cuerpo)");
            Assert.Greater(Vector3.Dot(right * Vector3.up, Vector3.left), 0.99f, "palma derecha mira a la izquierda (al cuerpo)");
            Assert.Greater(Vector3.Dot(left * Vector3.forward, Vector3.forward), 0.6f, "nudillos hacia adelante");
            Assert.Greater(Vector3.Dot(right * Vector3.forward, Vector3.forward), 0.6f);
            Assert.Less(Mathf.Abs(Vector3.Dot(left * Vector3.forward, Vector3.right)), 0.01f, "sin desvío al costado");
        }

        [Test]
        public void ConLaCuentaVieja_LasManosQuedabanGiradas90()
        {
            Quaternion grip = HeldForward();
            Vector3 oldPalm = grip * Vector3.forward; // antes: palma = eje del mango en las dos manos
            float leftError = Vector3.Angle(oldPalm, VrArmMath.ControllerPalm(grip, false, ControllerToWrist) * Vector3.up);
            float rightError = Vector3.Angle(oldPalm, VrArmMath.ControllerPalm(grip, true, ControllerToWrist) * Vector3.up);
            Assert.AreEqual(90f, leftError, 1f);
            Assert.AreEqual(90f, rightError, 1f);
        }

        [Test]
        public void SigueAlMandoAlGirarLaMuneca()
        {
            // Palma hacia la cara: la mano izquierda girada 90° (supinación) sobre el antebrazo.
            Quaternion grip = HeldForward();
            Vector3 forearm = VrArmMath.ControllerPalm(grip, false, ControllerToWrist) * Vector3.forward;
            Quaternion turned = Quaternion.AngleAxis(-90f, forearm) * grip;
            Vector3 palm = VrArmMath.ControllerPalm(turned, false, ControllerToWrist) * Vector3.up;
            Assert.Greater(Vector3.Dot(palm, turned * Vector3.right), 0.99f, "la palma sigue al +X del mando");
        }
    }
}
