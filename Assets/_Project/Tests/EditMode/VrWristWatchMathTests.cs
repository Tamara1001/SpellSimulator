using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    public class VrWristWatchMathTests
    {
        // Ojos en el origen mirando a +Z; la muñeca 40 cm adelante y un poco abajo.
        private static readonly Vector3 Eye = Vector3.zero, Look = new Vector3(0f, -0.3f, 1f).normalized;
        private static readonly Vector3 Wrist = new Vector3(0f, -0.12f, 0.4f);

        [Test]
        public void ElDorsoEsLaContrariaDeLaPalma()
        {
            // La palma es +X del mando izquierdo y −X del derecho (HandGestureMath.PalmNormal): el dorso, al revés.
            Assert.AreEqual(Vector3.left, VrWristWatchMath.BackOfHand(Vector3.right, false));
            Assert.AreEqual(Vector3.right, VrWristWatchMath.BackOfHand(Vector3.right, true));
        }

        [Test]
        public void MirarElRelojAbreYMostrarLaPalmaNo()
        {
            Vector3 toEye = (Eye - Wrist).normalized;
            // Muñeca izquierda con el dorso a los ojos: el +X (palma) apunta lejos de los ojos. Antebrazo de costado (+X del mundo).
            WristPose watch = VrWristWatchMath.Measure(Wrist, -toEye, Vector3.right, false, Eye, Look, 0.1f);
            Assert.Greater(watch.Back, 0.9f);
            Assert.IsTrue(VrWristWatchMath.Wants(false, watch, false), "dorso a los ojos: abre");
            // La palma a los ojos (lo de antes): ya no abre.
            WristPose palm = VrWristWatchMath.Measure(Wrist, toEye, Vector3.right, false, Eye, Look, 0.1f);
            Assert.IsFalse(VrWristWatchMath.Wants(false, palm, false), "palma a los ojos: no abre");
            // Muñeca derecha: el dorso es +X.
            WristPose right = VrWristWatchMath.Measure(Wrist, toEye, Vector3.left, true, Eye, Look, 0.1f);
            Assert.IsTrue(VrWristWatchMath.Wants(false, right, false), "muñeca derecha con el dorso a los ojos");
        }

        [Test]
        public void SinQuererNoAbre()
        {
            Vector3 toEye = (Eye - Wrist).normalized;
            // Apuntando el mando a la cara (antebrazo en la línea de la vista), aunque el dorso mire a los ojos.
            Vector3 up = Vector3.Cross(toEye, Vector3.right).normalized;
            WristPose pointing = VrWristWatchMath.Measure(Wrist, -up, toEye, false, Eye, Look, 0.1f);
            Assert.IsFalse(VrWristWatchMath.Wants(false, pointing, false), "antebrazo hacia los ojos");
            // Mano rápida (pasando por delante).
            WristPose fast = VrWristWatchMath.Measure(Wrist, -toEye, Vector3.right, false, Eye, Look, 1.2f);
            Assert.IsFalse(VrWristWatchMath.Wants(false, fast, false), "mano en movimiento");
            // Fuera de la mirada (la muñeca a un costado).
            WristPose aside = VrWristWatchMath.Measure(new Vector3(0.4f, -0.12f, 0.2f), Vector3.right, Vector3.forward, false, Eye, Look, 0.1f);
            Assert.IsFalse(VrWristWatchMath.Wants(false, aside, false), "fuera de la mirada");
            // Lejos (brazo estirado).
            WristPose far = VrWristWatchMath.Measure(Wrist * 2.2f, -toEye, Vector3.right, false, Eye, Look, 0.1f);
            Assert.IsFalse(VrWristWatchMath.Wants(false, far, false), "lejos");
            // Algo en curso (gatillo, menú, la otra muñeca abierta).
            WristPose watch = VrWristWatchMath.Measure(Wrist, -toEye, Vector3.right, false, Eye, Look, 0.1f);
            Assert.IsFalse(VrWristWatchMath.Wants(false, watch, true), "ocupado");
        }

        [Test]
        public void HisteresisYSinPedirQuietudAbierto()
        {
            var tilted = new WristPose { Back = 0.45f, Gaze = 0.7f, Across = 0.8f, Distance = 0.4f, Speed = 1f };
            Assert.IsFalse(VrWristWatchMath.Wants(false, tilted, false), "a medio girar no abre");
            Assert.IsTrue(VrWristWatchMath.Wants(true, tilted, false), "pero abierto sigue (y moviéndose)");
            var away = new WristPose { Back = 0.2f, Gaze = 0.9f, Across = 0.2f, Distance = 0.4f };
            Assert.IsFalse(VrWristWatchMath.Wants(true, away, false), "girar la muñeca de vuelta lo cierra");
        }

        [Test]
        public void HaySostenerAntesDeAbrir()
        {
            float held = 0f;
            Assert.IsFalse(VrWristWatchMath.StepDwell(ref held, true, false, 0.1f));
            Assert.IsFalse(VrWristWatchMath.StepDwell(ref held, true, false, 0.1f));
            Assert.IsTrue(VrWristWatchMath.StepDwell(ref held, true, false, 0.1f), "0,3 s sostenido: abre");
            Assert.IsTrue(VrWristWatchMath.StepDwell(ref held, true, true, 0.1f), "abierto sigue");
            Assert.IsFalse(VrWristWatchMath.StepDwell(ref held, false, true, 0.1f), "deja de quererlo: cierra");
            held = 0f;
            VrWristWatchMath.StepDwell(ref held, true, false, 0.2f);
            VrWristWatchMath.StepDwell(ref held, false, false, 0.02f);
            Assert.IsFalse(VrWristWatchMath.StepDwell(ref held, true, false, 0.1f), "si se corta, vuelve a contar");
        }
    }
}
