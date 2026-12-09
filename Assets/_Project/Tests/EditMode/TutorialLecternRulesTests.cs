using NUnit.Framework;
using SpellSimulator.World.Map;
using UnityEngine;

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
        public void Atril_AlturaParecidaALosTutorialesDeAfuera()
        {
            // atriles24 (Tamara): a 1,05 m quedaban muy bajos; los papeles parados de afuera van a 1,25 m o mas.
            Assert.GreaterOrEqual(TutorialLecternRules.PaperCenterY, TutorialLecternRules.MinPaperCenterY);
            Assert.LessOrEqual(Mathf.Abs(TutorialLecternRules.PaperCenterY - TutorialChallenges.MinUprightCanvasHeight), 0.1f,
                "parecido a los papeles parados de los tutoriales de elementos");
            // El borde de arriba de la tabla (papel de 0,6, el mas grande) no tapa el cartel de atras (SignY 1,75 - SignH/2 = 1,44): mirando
            // desde 1,6 m a 0,7 m del atril, la linea a la base del cartel pasa por encima.
            float h = 0.6f * 0.5f + TutorialLecternRules.BoardMargin;
            float topOut = h * Mathf.Sin(TutorialLecternRules.Tilt * Mathf.Deg2Rad);
            float topY = TutorialLecternRules.PaperCenterY + h * Mathf.Cos(TutorialLecternRules.Tilt * Mathf.Deg2Rad);
            float sightY = Mathf.Lerp(1.6f, 1.44f, (topOut + 0.7f) / (0.45f + 0.7f));
            Assert.Less(topY, sightY, "el atril tapa el cartel de atras");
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
            // pisos24: pasillo entre el circulo de sogas y los atriles de al menos MinAisle (Tamara: «mucho mas lugar para caminar»), con
            // lugar para pararse frente a cada atril.
            float reach = TutorialLecternRules.LecternInnerReach(0.5f);
            foreach (float r in new[] { TutorialLecternRules.LecternR, TutorialLecternRules.BookR })
                Assert.GreaterOrEqual(r - reach - TutorialLecternRules.RingOuter, TutorialLecternRules.MinAisle, $"pasillo frente al atril a r {r}");
            float finalReach = TutorialLecternRules.LecternInnerReach(SpellSimulator.EditorTools.Map.MapTutorialStations.CanvasSize);
            Assert.GreaterOrEqual(TutorialLecternRules.FinalR - finalReach - TutorialLecternRules.RingOuter, TutorialLecternRules.MinAisle, "pasillo frente al atril 7");
            Assert.Greater(TutorialLecternRules.StandR, TutorialLecternRules.RingOuter + 0.6f);
            // Tramos cortos de soga (Tamara: «atadas a postecitos»).
            Assert.Less(2f * Mathf.PI * TutorialLecternRules.RingR / TutorialLecternRules.RingPosts, 0.6f);
            // La mesa se rodea por los dos lados (Tamara: ~1 m): sus esquinas quedan lejos del muro y del cerco (TowerArrivalRulesTests).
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
