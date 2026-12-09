using NUnit.Framework;
using SpellSimulator.World.Map;
using UnityEngine;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>pisos22: el piso 2 se recorre en orden por la baranda; el cerco se abre frente a la diana y el estante corta el atajo.</summary>
    public class GrabFloorRulesTests
    {
        [Test]
        public void Estaciones_EnElOrdenDelCamino()
        {
            float[] st = GrabFloorRules.StationAngles;
            Assert.AreEqual(5, st.Length);
            for (int i = 1; i < st.Length; i++)
                Assert.Greater(GrabFloorRules.AlongPath(st[i]), GrabFloorRules.AlongPath(st[i - 1]), $"la {i + 1} va despues de la {i}");
            // La llegada (0°) queda entre la 1 y la 2; la pila, despues de la diana y antes del estante.
            Assert.Less(GrabFloorRules.AlongPath(GrabFloorRules.GrabAngle), GrabFloorRules.AlongPath(5f));
            Assert.Greater(GrabFloorRules.AlongPath(GrabFloorRules.ShelfAngle), GrabFloorRules.AlongPath(GrabFloorRules.PileAngle));
        }

        [Test]
        public void Cerco_SoloSeAbreFrenteALaDiana()
        {
            Assert.IsTrue(GrabFloorRules.InFenceGap(GrabFloorRules.TargetAngle));
            Assert.IsFalse(GrabFloorRules.InFenceGap(GrabFloorRules.PinAngle));
            Assert.IsFalse(GrabFloorRules.InFenceGap(GrabFloorRules.ShelfAngle));
            // El hueco mide al menos 0,9 m en el cerco (entran quien tira y la caja).
            float gap = (GrabFloorRules.FenceGapTo - GrabFloorRules.FenceGapFrom) * Mathf.Deg2Rad * TutorialLecternRules.FenceR;
            Assert.GreaterOrEqual(gap, 0.9f);
            // La alfombra de tiro esta adentro del cerco y la diana a ~3 m.
            Assert.Less(GrabFloorRules.ThrowMatR + GrabFloorRules.ThrowMatHalf, TutorialLecternRules.FenceR - 0.25f);
            float shot = GrabFloorRules.TargetR - GrabFloorRules.ThrowMatR;
            Assert.That(shot, Is.InRange(2.5f, 3.5f));
        }

        [Test]
        public void Carteles_DelanteDeLaBaranda()
        {
            for (int i = 1; i <= 2; i++)
            {
                float a = GrabFloorRules.StationAngles[i];
                float limit = a < TutorialLecternRules.StairEnd ? 3.98f : 4.02f;
                Assert.Less(GrabFloorRules.StationR + TutorialLecternRules.SignBehind(a) + 0.03f, limit, $"el cartel de {a}° choca");
            }
            // Los postes de la diana (14 cm detras del tablero) quedan delante de la baranda.
            Assert.Less(GrabFloorRules.TargetR + 0.14f + 0.04f, 4.06f);
        }
    }
}
