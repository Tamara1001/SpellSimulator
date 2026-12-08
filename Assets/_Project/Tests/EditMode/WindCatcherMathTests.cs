using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Tests.EditMode
{
    public class WindCatcherMathTests
    {
        [Test]
        public void ElChorroLlegaAlCostadoYSeApagaLejos()
        {
            Vector3 dir = Vector3.forward;
            Assert.AreEqual(1f, WindCatcherMath.JetCatch(new Vector3(0f, 0f, 2f), dir, 4f, 0.3f), 1e-4f);
            float side = WindCatcherMath.JetCatch(new Vector3(1.2f, 0f, 2f), dir, 4f, 0.3f);
            Assert.Greater(side, 0.2f, "a 1,2 m del eje (radio real 0,3 m) el juguete tiene que sentirlo");
            Assert.Less(side, 1f);
            Assert.AreEqual(0f, WindCatcherMath.JetCatch(new Vector3(3f, 0f, 2f), dir, 4f, 0.3f), "a 3 m del eje ya no");
            Assert.AreEqual(0f, WindCatcherMath.JetCatch(new Vector3(0f, 0f, -0.5f), dir, 4f, 0.3f), "detrás del lienzo no");
            Assert.AreEqual(0f, WindCatcherMath.JetCatch(new Vector3(0f, 0f, 6.1f), dir, 4f, 0.3f), "más allá de 1,5 veces el largo no");
            Assert.Greater(WindCatcherMath.JetCatch(new Vector3(0f, 0f, 5f), dir, 4f, 0.3f), 0f, "en la cola se apaga de a poco");
        }

        [Test]
        public void LaBrisaEsSuaveYCambia()
        {
            float min = float.MaxValue, max = 0f;
            for (float t = 0f; t < 120f; t += 0.25f)
            {
                Vector2 b = WindCatcherMath.Breeze(t, 0.3f);
                Assert.GreaterOrEqual(b.x, 0f);
                Assert.LessOrEqual(b.x, 1.25f);
                Assert.LessOrEqual(Mathf.Abs(b.y), 33.1f);
                min = Mathf.Min(min, b.x); max = Mathf.Max(max, b.x);
            }
            Assert.Greater(max - min, 0.5f, "tiene ráfagas");
        }

        [Test]
        public void LaPlacaEmpujaPorSuCaraYElBultoAFavor()
        {
            Vector3 f = WindCatcherMath.PlateForce(new Vector3(0f, 0f, 10f), Vector3.forward, 0.1f);
            Assert.AreEqual(0.5f * 1.2f * 1.1f * 0.1f * 100f, f.z, 1e-3f);
            Assert.AreEqual(0f, WindCatcherMath.PlateForce(new Vector3(10f, 0f, 0f), Vector3.forward, 0.1f).magnitude, 1e-5f, "de canto no empuja");
            Assert.Less(WindCatcherMath.PlateForce(new Vector3(0f, 0f, -10f), Vector3.forward, 0.1f).z, 0f, "del otro lado empuja al revés");
            // Placa inclinada (molinete): parte de la fuerza va de costado, eso es lo que la hace girar.
            Vector3 pitched = Quaternion.Euler(0f, 35f, 0f) * Vector3.forward;
            Assert.Greater(Mathf.Abs(WindCatcherMath.PlateForce(new Vector3(0f, 0f, 10f), pitched, 0.1f).x), 0.5f);
            Assert.Greater(WindCatcherMath.BluffForce(new Vector3(3f, 0f, 0f), 0.2f).x, 0f);
        }
    }
}
