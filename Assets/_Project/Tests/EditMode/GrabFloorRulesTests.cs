using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>piso-agarre21: el piso 2 se recorre en orden desde la escalera y el sendero no choca con ninguna estacion.</summary>
    public class GrabFloorRulesTests
    {
        private static readonly float[] Stations =
        {
            GrabFloorRules.GrabAngle, GrabFloorRules.PinAngle, GrabFloorRules.FloatAngle, GrabFloorRules.UprightAngle,
            GrabFloorRules.TargetAngle, GrabFloorRules.PileAngle,
        };

        [Test]
        public void Estaciones_EnElOrdenDelCamino_YLaPilaAlFinal()
        {
            for (int i = 1; i < Stations.Length; i++)
                Assert.Greater(GrabFloorRules.AlongPath(Stations[i]), GrabFloorRules.AlongPath(Stations[i - 1]), $"la {i + 1} va despues de la {i}");
            // La pila tapa la bajada: despues de ella solo esta la rampa (180°).
            Assert.Greater(GrabFloorRules.AlongPath(180f), GrabFloorRules.AlongPath(GrabFloorRules.PileAngle));
        }

        [Test]
        public void Sendero_EnOrden_YSinTocarPedestalesNiLaAlfombraDeTiro()
        {
            for (int i = 1; i < GrabFloorRules.Runner.Length; i++)
                Assert.GreaterOrEqual(GrabFloorRules.AlongPath(GrabFloorRules.Runner[i].y), GrabFloorRules.AlongPath(GrabFloorRules.Runner[i - 1].y), $"punto {i} del sendero");
            float half = GrabFloorRules.RunnerWidth * 0.5f;
            foreach (float a in new[] { GrabFloorRules.GrabAngle, GrabFloorRules.PinAngle, GrabFloorRules.FloatAngle, GrabFloorRules.UprightAngle })
                Assert.Greater(GrabFloorRules.RunnerDistance(GrabFloorRules.Flat(GrabFloorRules.StationR, a)), GrabFloorRules.PedestalHalf * Mathf.Sqrt(2f) + half,
                    $"el sendero pisa el pedestal de {a}°");
            Assert.Greater(GrabFloorRules.RunnerDistance(GrabFloorRules.Flat(GrabFloorRules.FarGrabR, GrabFloorRules.FarGrabAngle)), GrabFloorRules.PedestalHalf * Mathf.Sqrt(2f) + half);
            // La alfombra de tiro queda afuera del sendero (no se tira desde el paso).
            Assert.Greater(GrabFloorRules.ThrowMatR - GrabFloorRules.ThrowMatHalf, GrabFloorRules.RunnerR + half);
        }

        [Test]
        public void Sendero_EmpiezaEnLaLlegada_YTerminaAntesDeLaPila()
        {
            Vector2 first = GrabFloorRules.Runner[0], last = GrabFloorRules.Runner[GrabFloorRules.Runner.Length - 1];
            Assert.Less(GrabFloorRules.AlongPath(first.y), 10f, "arranca en la llegada de la rampa");
            Assert.Less(GrabFloorRules.AlongPath(last.y), GrabFloorRules.AlongPath(GrabFloorRules.PileAngle), "termina antes de la pila");
            Assert.Less(GrabFloorRules.AlongPath(GrabFloorRules.PileAngle) - GrabFloorRules.AlongPath(last.y), 6f, "y llega hasta ella");
        }
    }
}
