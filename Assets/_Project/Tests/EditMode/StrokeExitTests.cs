using NUnit.Framework;
using SpellSimulator.Core;

namespace SpellSimulator.Tests
{
    /// <summary>
    /// dibujo-vr18: cuando termina un trazo por contacto. Los dos casos de la prueba de Tamara: un circulo largo en el que la mano se
    /// va alejando despacio no se corta, y un trazo que termina justo (levantar la pluma) se corta enseguida, no varios cm despues.
    /// </summary>
    public class StrokeExitTests
    {
        private const float Dt = 1f / 90f; // Quest 3

        /// <summary>Corre la salida cuadro a cuadro con la altura dada; devuelve el cuadro en que corta (-1 si nunca).</summary>
        private static int RunUntilCut(System.Func<int, float> height, int frames, out float cutHeight)
        {
            var exit = new TipContactMath.StrokeExit();
            exit.Begin(height(0));
            cutHeight = float.NaN;
            for (int i = 1; i < frames; i++)
            {
                float h = height(i);
                if (!exit.Keep(h, Dt, i * Dt))
                {
                    cutHeight = h;
                    return i;
                }
            }
            return -1;
        }

        [Test]
        public void CirculoLargo_LaManoSeVaAlejandoDespacio_NoSeCorta()
        {
            // 1,5 s dibujando: la punta se va 3 cm del papel (2 cm/s) con temblor de ±1,5 mm por cuadro.
            int cut = RunUntilCut(i => System.Math.Min(0.03f, i * Dt * 0.02f) + (i % 2 == 0 ? 0.0015f : -0.0015f), 135, out _);
            Assert.AreEqual(-1, cut, "el circulo no se corta");
        }

        [Test]
        public void TrazoQueTerminaJusto_LevantarLaPluma_CortaAntesDeLos2cm()
        {
            // Levantar la pluma a 25 cm/s desde el papel. Antes cortaba a 3,5 cm y 0,15 s despues: unos 7 cm de tinta de mas.
            int cut = RunUntilCut(i => i * Dt * 0.25f, 90, out float h);
            Assert.Greater(cut, 0, "corta");
            Assert.Less(h, 0.02f, $"corta a {h * 100f:F1} cm del papel");
            Assert.Less(cut * Dt, 0.09f, "en menos de 90 ms");
        }

        [Test]
        public void LevantarDespacio_CortaAlPasarElMargen()
        {
            int cut = RunUntilCut(i => i * Dt * 0.05f, 200, out float h);
            Assert.Greater(cut, 0);
            Assert.Less(h, TipContactMath.KeepHeight + 0.003f, "un poco despues de 3,5 cm, sin los 0,15 s de antes");
        }

        [Test]
        public void ApretarContraElPapelYVolver_NoCorta()
        {
            // La mano se hunde 4 cm detras del papel y vuelve rapido: abajo de LiftHeight nunca se corta por velocidad.
            int cut = RunUntilCut(i => -0.04f * (float)System.Math.Sin(System.Math.Min(i, 30) / 30.0 * System.Math.PI), 60, out _);
            Assert.AreEqual(-1, cut);
        }

        [Test]
        public void CuadroSuelto_FueraOSinPapel_NoCorta()
        {
            var exit = new TipContactMath.StrokeExit();
            exit.Begin(0f);
            Assert.IsTrue(exit.Keep(0f, Dt, Dt));
            Assert.IsTrue(exit.Keep(0.06f, Dt, 2 * Dt), "un salto de un cuadro por encima del margen");
            Assert.IsTrue(exit.Keep(0f, Dt, 3 * Dt));
            Assert.IsTrue(exit.KeepLost(4 * Dt), "un cuadro sin papel");
            Assert.IsTrue(exit.Keep(0f, Dt, 5 * Dt));
            Assert.IsTrue(exit.KeepLost(6 * Dt));
            Assert.IsTrue(exit.KeepLost(7 * Dt));
            Assert.IsFalse(exit.KeepLost(8 * Dt), "varios cuadros seguidos sin papel cortan");
        }
    }
}
