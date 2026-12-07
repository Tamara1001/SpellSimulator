using System.Linq;
using NUnit.Framework;
using SpellSimulator.EditorTools;
using SpellSimulator.Player;
using UnityEngine;

namespace SpellSimulator.Tests
{
    /// <summary>
    /// KI-172: la pose de mano cerrada va horneada (en la build no se puede muestrear el clip) y con manos rastreadas los dedos del
    /// modelo copian la direccion de los reales.
    /// </summary>
    public class VrGripBakeTests
    {
        [Test]
        public void PoseHorneada_CoincideConElClip()
        {
            Assert.IsTrue(VrGripBake.Available, "Falta hornear: menú SpellSimulator/VR/Hornear pose de agarre de las manos");
            float error = VrGripBaker.MaxError();
            Assert.Less(error, 0.05f, "La pose horneada quedó vieja: volver a hornear (menú SpellSimulator/VR/Hornear pose de agarre de las manos)");
        }

        [Test]
        public void PoseHorneada_CierraLasDosManos()
        {
            var instance = Object.Instantiate(Resources.Load<GameObject>(VrArmsRig.ModelResource));
            try
            {
                var bones = instance.GetComponentsInChildren<Transform>(true).ToDictionary(b => b.name);
                foreach (string side in new[] { "L", "R" })
                {
                    Assert.IsTrue(VrGripBake.Apply(bones, false));
                    Vector3 open = bones["tip_index." + side].position - bones["hand." + side].position;
                    Assert.IsTrue(VrGripBake.Apply(bones, true));
                    Vector3 closed = bones["tip_index." + side].position - bones["hand." + side].position;
                    // Sin la pose cerrada (lo que pasaba en la build) el indice no se movia y la palma izquierda quedaba al reves.
                    Assert.Greater(Vector3.Distance(open, closed), 0.03f, $"mano {side}: la pose cerrada no cierra el indice");
                }
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [Test]
        public void ConMandosEnEspejo_LasDosManosQuedanEnEspejo()
        {
            var root = new GameObject("RigDePruebaBrazos");
            try
            {
                var camera = new GameObject("Cabeza").AddComponent<Camera>();
                camera.transform.SetParent(root.transform, false);
                camera.transform.localPosition = new Vector3(0f, 1.6f, 0f);
                Transform right = new GameObject("R").transform, left = new GameObject("L").transform;
                right.SetParent(root.transform, false);
                left.SetParent(root.transform, false);
                // Mando derecho adelante y abajo, girado; el izquierdo es su espejo (x -> -x), como la pose de agarre de OpenXR.
                right.localPosition = new Vector3(0.22f, 1.15f, 0.35f);
                Quaternion q = Quaternion.Euler(-25f, 15f, -30f);
                right.localRotation = q;
                left.localPosition = new Vector3(-0.22f, 1.15f, 0.35f);
                left.localRotation = new Quaternion(q.x, -q.y, -q.z, q.w);

                VrArmsRig.Mount(null, left, right);
                Transform arms = root.transform.Find("BrazosVR");
                Assert.IsNotNull(arms, "no se montaron los brazos");
                var bones = arms.GetComponentsInChildren<Transform>(true).ToDictionary(b => b.name);
                foreach (string bone in new[] { "hand", "tip_index", "tip_thumb", "tip_pinky", "f_middle.02" })
                {
                    Vector3 r = bones[bone + ".R"].position, l = bones[bone + ".L"].position;
                    Vector3 mirrored = new Vector3(-r.x, r.y, r.z);
                    Assert.Less(Vector3.Distance(mirrored, l), 0.01f, $"{bone}: la mano izquierda no es el espejo de la derecha (torcida)");
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void ManosRastreadas_LosDedosApuntanComoLosReales()
        {
            var instance = Object.Instantiate(Resources.Load<GameObject>(VrArmsRig.ModelResource));
            try
            {
                var bones = instance.GetComponentsInChildren<Transform>(true).ToDictionary(b => b.name);
                Assert.IsTrue(VrGripBake.Apply(bones, false));
                var grip = new VrGripPose();
                Assert.IsTrue(grip.Bind(bones, "R"));
                grip.Capture(false);
                VrGripBake.Apply(bones, true);
                grip.Capture(true);
                VrGripBake.Apply(bones, false);

                // Indice doblado en L: la falange media y la distal apuntan hacia abajo respecto de la proximal.
                Vector3 j0 = bones["f_index.01.R"].position;
                Vector3 j1 = j0 + Vector3.forward * 0.045f;
                Vector3 j2 = j1 + (Vector3.forward + Vector3.down).normalized * 0.03f;
                Vector3 j3 = j2 + Vector3.down * 0.025f;
                for (int pass = 0; pass < 3; pass++) grip.Retarget(1, j0, j1, j2, j3);
                Assert.Less(Vector3.Angle(grip.Joint(1, 1).position - grip.Joint(1, 0).position, j1 - j0), 1f);
                Assert.Less(Vector3.Angle(grip.Joint(1, 2).position - grip.Joint(1, 1).position, j2 - j1), 1f);
                Assert.Less(Vector3.Angle(grip.Joint(1, 3).position - grip.Joint(1, 2).position, j3 - j2), 1f);
            }
            finally { Object.DestroyImmediate(instance); }
        }
    }
}
