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
            float[] order = TutorialLecternRules.StationAngles;
            Assert.AreEqual(7, order.Length, "mesa, libro, tres calcos, borrar y el primer hechizo");
            for (int i = 1; i < order.Length; i++)
                Assert.Greater(TutorialLecternRules.AlongPath(order[i]), TutorialLecternRules.AlongPath(order[i - 1]), $"el {i + 1} va despues del {i}");
            // El atril 7 queda antes del fin de la baranda del hueco (205): despues se la rodea hasta la cortina de la bajada.
            Assert.Less(TutorialLecternRules.FinalAngle, 205f);
            Assert.Less(TutorialLecternRules.AlongPath(TutorialLecternRules.TableAngle), TutorialLecternRules.AlongPath(5f), "la mesa queda antes de la escalera");
        }

        [Test]
        public void Cuerdas_EntreEstacionYEstacion()
        {
            float[] st = TutorialLecternRules.StationAngles, ropes = TutorialLecternRules.RopeAngles;
            Assert.AreEqual(st.Length - 1, ropes.Length, "una cuerda despues de cada estacion menos la ultima");
            for (int i = 0; i < ropes.Length; i++)
            {
                float rope = TutorialLecternRules.AlongPath(ropes[i]);
                Assert.Greater(rope, TutorialLecternRules.AlongPath(st[i]), $"la cuerda {i + 1} va despues de la estacion {i + 1}");
                Assert.Less(rope, TutorialLecternRules.AlongPath(st[i + 1]), $"la cuerda {i + 1} va antes de la estacion {i + 2}");
            }
            // Las de los atajos cierran el rincon de las ventanas: detras de la mesa y despues del atril 7.
            Assert.Less(TutorialLecternRules.AlongPath(TutorialLecternRules.ShortcutRopeAngles[0]), TutorialLecternRules.AlongPath(TutorialLecternRules.TableAngle));
            Assert.Greater(TutorialLecternRules.AlongPath(TutorialLecternRules.ShortcutRopeAngles[1]), TutorialLecternRules.AlongPath(TutorialLecternRules.FinalAngle));
            Assert.LessOrEqual(TutorialLecternRules.RopeHeight, 0.6f, "se tiene que poder saltar");
        }

        [Test]
        public void Pasillo_Mesa_YCarteles_SinChoques()
        {
            // Pasillo entre el cerco y la baranda, con lugar para pararse frente a los atriles.
            Assert.GreaterOrEqual(4.1f - TutorialLecternRules.FenceR, 1.9f);
            Assert.Greater(TutorialLecternRules.StandR, TutorialLecternRules.FenceR + 0.5f);
            // La mesa deja ~1 m hasta el muro para rodearla (Tamara).
            float wall = SpellSimulator.EditorTools.Map.TowerBuilder.WallRadius(TutorialLecternRules.TableAngle, 0f);
            Assert.GreaterOrEqual(wall - (TutorialLecternRules.TableR + SpellSimulator.EditorTools.Map.TowerProps.StudyTableDepth * 0.5f), 0.95f);
            // Los carteles quedan delante de la baranda (4,06) o de la zanca de la escalera (3,98), con sus postes.
            foreach (float a in TutorialLecternRules.StationAngles)
            {
                if (a == TutorialLecternRules.TableAngle || a == TutorialLecternRules.FinalAngle) continue;
                float r = a == TutorialLecternRules.BookAngle ? TutorialLecternRules.BookR : TutorialLecternRules.LecternR;
                float limit = a < TutorialLecternRules.StairEnd ? 3.98f : 4.02f;
                Assert.Less(r + TutorialLecternRules.SignBehind(a) + 0.03f, limit, $"el cartel del atril de {a}° choca con la baranda");
            }
        }
    }
}
