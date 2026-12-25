using System.Linq;
using NUnit.Framework;
using SpellSimulator.Player;
using UnityEngine;

namespace SpellSimulator.Tests
{
    /// <summary>KI-186: en VR se ven solo las manos (sin brazo que se retuerza o se estire), con un puño de manga en cada muñeca.</summary>
    public class VrFloatingHandsTests
    {
        [Test]
        public void ManitosFlotantes_SinTriangulosDelBrazoYConPunos()
        {
            var instance = Object.Instantiate(Resources.Load<GameObject>(VrArmsRig.ModelResource));
            Mesh trimmed = null;
            try
            {
                var bones = instance.GetComponentsInChildren<Transform>(true).ToDictionary(b => b.name);
                Assert.IsTrue(VrGripBake.Apply(bones, false));
                var skin = instance.GetComponentInChildren<SkinnedMeshRenderer>();
                Mesh source = skin.sharedMesh;
                int before = source.triangles.Length / 3;
                Transform[] cuffs = VrFloatingHands.Apply(skin, bones, -1);
                Assert.IsNotNull(cuffs, "No se armaron las manitos (¿esqueleto incompleto?)");
                trimmed = skin.sharedMesh;
                Assert.AreNotSame(source, trimmed);

                int after = trimmed.triangles.Length / 3;
                Assert.Greater(after, 200, "Se borraron las manos");
                Assert.Less(after, before, "No se sacó el brazo");

                bool[] arm = VrFloatingHands.ArmMask(skin.bones);
                BoneWeight[] weights = trimmed.boneWeights;
                Vector3[] positions = trimmed.vertices;
                foreach (int v in trimmed.triangles)
                    Assert.Less(VrFloatingHands.ArmWeight(weights[v], arm), 0.001f, "Un vértice que queda lo sigue moviendo el brazo (se estiraría)");

                string[] sides = { "L", "R" };
                for (int i = 0; i < 2; i++)
                {
                    Assert.IsNotNull(cuffs[i], "Falta el puño " + sides[i]);
                    Transform wrist = bones["hand." + sides[i]];
                    Assert.AreSame(wrist, cuffs[i].parent, "El puño tiene que seguir a la muñeca");
                    float radius = cuffs[i].localScale.x;
                    Assert.That(radius, Is.InRange(0.015f, 0.08f), "Radio de puño raro: " + radius);
                    Assert.Less(cuffs[i].localPosition.magnitude, 0.09f, "El puño quedó lejos de la muñeca");

                    // manos32: ninguna piel de esta mano que quede de la boca para adentro asoma por la tela.
                    int wristIndex = System.Array.IndexOf(skin.bones, wrist);
                    Matrix4x4 toCuff = Matrix4x4.TRS(cuffs[i].localPosition, cuffs[i].localRotation, cuffs[i].localScale).inverse * trimmed.bindposes[wristIndex];
                    foreach (int v in trimmed.triangles.Distinct())
                    {
                        if (!skin.bones[weights[v].boneIndex0].name.EndsWith(sides[i])) continue;
                        Vector3 p = toCuff.MultiplyPoint3x4(positions[v]);
                        if (p.y > -0.5f) Assert.LessOrEqual(new Vector2(p.x, p.z).magnitude, SleeveFitMath.InnerRadius + 1e-3f, "La piel asoma de la manga " + sides[i]);
                    }
                }
                // Espejo: los dos puños del mismo tamaño.
                Assert.AreEqual(cuffs[0].localScale.x, cuffs[1].localScale.x, 0.01f);
            }
            finally
            {
                Object.DestroyImmediate(instance);
                if (trimmed != null) Object.DestroyImmediate(trimmed);
            }
        }

        [Test]
        public void HuesosDelBrazo_SeReconocenPorNombre()
        {
            Assert.IsTrue(VrFloatingHands.IsArmBone("forearm.L"));
            Assert.IsTrue(VrFloatingHands.IsArmBone("upper_arm.R"));
            Assert.IsTrue(VrFloatingHands.IsArmBone("clavicle.L"));
            Assert.IsFalse(VrFloatingHands.IsArmBone("hand.L"));
            Assert.IsFalse(VrFloatingHands.IsArmBone("palm_index.R"));
            Assert.IsFalse(VrFloatingHands.IsArmBone("f_index.02.L"));
        }
    }
}
