using NUnit.Framework;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>piso-dibujo20: atriles de 45° del piso de dibujo; la piedra del atril 6 cae en el pedestal de atras, no entre las patas.</summary>
    public class TutorialLecternRulesTests
    {
        [Test]
        public void Piedra_NaceSinTocarElPoste_YCaeEnElPedestalDeAtras()
        {
            foreach (float paper in new[] { 0.45f, 0.5f, 0.6f })
                for (float r = TutorialLecternRules.MinRock; r <= TutorialLecternRules.MaxRock + 1e-4f; r += 0.05f)
                {
                    Assert.IsTrue(TutorialLecternRules.ClearOfPost(r, paper), $"roca {r:F2} en papel {paper:F2}: toca el poste");
                    Assert.IsTrue(TutorialLecternRules.LandsOnCatch(r), $"roca {r:F2}: no cae en el pedestal de atras");
                }
            Assert.IsTrue(TutorialLecternRules.CatchClearOfPost(0.6f));
        }

        [Test]
        public void Piedra_NaceDebajoYDetrasDelPapel()
        {
            var p = TutorialLecternRules.RockSpawn(0.3f);
            Assert.Greater(p.x, 0f, "detras del papel (lejos de quien dibuja)");
            Assert.Less(p.y, TutorialLecternRules.PaperCenterY, "debajo del centro del papel");
        }

        [Test]
        public void Recorrido_EnElOrdenDelCamino_DesdeLaEscalera()
        {
            float[] order =
            {
                TutorialLecternRules.TableAngle, TutorialLecternRules.SigilAngle, TutorialLecternRules.SignsAngle,
                TutorialLecternRules.RingAngle, TutorialLecternRules.EraseAngle, TutorialLecternRules.FinalAngle,
            };
            for (int i = 1; i < order.Length; i++)
                Assert.Greater(TutorialLecternRules.AlongPath(order[i]), TutorialLecternRules.AlongPath(order[i - 1]), $"el {i + 1} va despues del {i}");
            // La puerta (195) va al final, y el atril 6 deja paso al anillo de afuera despues del fin de la baranda del hueco (205).
            Assert.Greater(TutorialLecternRules.AlongPath(195f), TutorialLecternRules.AlongPath(TutorialLecternRules.FinalAngle));
            Assert.Greater(TutorialLecternRules.FinalAngle - 205f, 20f);
        }
    }
}
