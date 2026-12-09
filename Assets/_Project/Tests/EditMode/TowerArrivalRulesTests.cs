using NUnit.Framework;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.World.Map;
using UnityEngine;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>pisos22: la estacion 1 de los pisos 1 y 2 se ve al bajar la escalera, de frente, y se puede rodear.</summary>
    public class TowerArrivalRulesTests
    {
        [Test]
        public void Vista_DistanciaYDesvio()
        {
            Vector2 foot = TowerArrivalRules.Foot;
            Assert.IsTrue(TowerArrivalRules.InView(foot + new Vector2(0f, -1.5f)), "derecho adelante a 1,5 m");
            Assert.IsFalse(TowerArrivalRules.InView(foot + new Vector2(0f, -0.5f)), "demasiado cerca");
            Assert.IsFalse(TowerArrivalRules.InView(foot + new Vector2(0f, -2.5f)), "demasiado lejos");
            Assert.IsFalse(TowerArrivalRules.InView(foot + new Vector2(-1f, -1f)), "45° al costado");
            Assert.IsFalse(TowerArrivalRules.InView(foot + new Vector2(0f, 1.5f)), "detras");
            Assert.AreEqual(0f, TowerArrivalRules.OffAxis(foot + new Vector2(0f, -1f)), 0.01f);
        }

        [Test]
        public void Piso1_LaMesaSeVeAlBajar_YSeRodea()
        {
            Vector2 c = TutorialLecternRules.TableXZ;
            Assert.IsTrue(TowerArrivalRules.InView(c), $"mesa a {TowerArrivalRules.Distance(c):F2} m y {TowerArrivalRules.OffAxis(c):F1}°");
            Vector2 u = TowerArrivalRules.Sight(c), side = new Vector2(u.y, -u.x);
            float rMax = 0f, rMin = 99f;
            foreach (float a in new[] { -1f, 1f })
                foreach (float b in new[] { -1f, 1f })
                {
                    float r = (c + u * (a * TutorialLecternRules.TableLength * 0.5f) + side * (b * TutorialLecternRules.TableDepth * 0.5f)).magnitude;
                    rMax = Mathf.Max(rMax, r);
                    rMin = Mathf.Min(rMin, r);
                }
            float wall = TowerBuilder.WallRadius(TutorialLecternRules.TableAngle, 0f);
            Assert.GreaterOrEqual(wall - rMax, 0.8f, "pasillo del lado del muro");
            Assert.GreaterOrEqual(rMin - (TutorialLecternRules.FenceR + 0.22f), 1f, "pasillo del lado del cerco");
            // El +Z de la mesa mira al centro (ahi estan las herramientas y quien la usa).
            Vector3 front = Quaternion.Euler(0f, TutorialLecternRules.TableYaw, 0f) * Vector3.forward;
            Assert.Less(Vector2.Dot(new Vector2(front.x, front.z), c), 0f);
            Assert.Less(TutorialLecternRules.TableStandXZ.magnitude, c.magnitude);
        }

        [Test]
        public void Piso2_ElPedestalSeVeAlBajar_YSeRodea()
        {
            Vector2 p = GrabFloorRules.Flat(GrabFloorRules.GrabR, GrabFloorRules.GrabAngle);
            Assert.IsTrue(TowerArrivalRules.InView(p), $"pedestal a {TowerArrivalRules.Distance(p):F2} m y {TowerArrivalRules.OffAxis(p):F1}°");
            float half = GrabFloorRules.PedestalHalf;   // el pedestal va derecho (tangencial)
            Assert.GreaterOrEqual(TowerBuilder.WallRadius(GrabFloorRules.GrabAngle, 0f) - (GrabFloorRules.GrabR + half), 0.8f);
            Assert.GreaterOrEqual(GrabFloorRules.GrabR - half - (TutorialLecternRules.FenceR + 0.22f), 1f);
        }
    }
}
