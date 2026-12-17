using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Output;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>Lógica pura de los quick wins de la auditoría de diseño del 2026-12-17 (#4, #5, #9, #10).</summary>
    public class AuditoriaQuickWinsTests
    {
        // ---------------------------------------------------------------- #4 CCD solo en lo chico

        [Test]
        public void CcdSoloEnLoChico()
        {
            Assert.AreEqual(CollisionDetectionMode.ContinuousDynamic, CcdPolicy.For(CollisionDetectionMode.Discrete, 0.2f, false), "lápiz en PC");
            Assert.AreEqual(CollisionDetectionMode.ContinuousSpeculative, CcdPolicy.For(CollisionDetectionMode.Discrete, 0.2f, true), "lápiz en el visor");
            Assert.AreEqual(CollisionDetectionMode.Discrete, CcdPolicy.For(CollisionDetectionMode.Discrete, 0.9f, false), "caja grande");
            Assert.AreEqual(CollisionDetectionMode.Discrete, CcdPolicy.For(CollisionDetectionMode.Discrete, CcdPolicy.SmallSize, true), "justo en el borde");
        }

        [Test]
        public void CcdRespetaLoDeLaEscenaYLoDesconocidoQuedaContinuo()
        {
            Assert.AreEqual(CollisionDetectionMode.ContinuousDynamic, CcdPolicy.For(CollisionDetectionMode.ContinuousDynamic, 2f, true), "lo serializado con CCD no se toca");
            Assert.AreEqual(CollisionDetectionMode.Continuous, CcdPolicy.For(CollisionDetectionMode.Continuous, 0.1f, false));
            Assert.AreEqual(CollisionDetectionMode.ContinuousDynamic, CcdPolicy.For(CollisionDetectionMode.Discrete, 0f, false), "sin colliders medibles: como antes");
        }

        // ---------------------------------------------------------------- #5 ronda de Respawnable

        [Test]
        public void RondaVisitaTodosEnPocosPasos()
        {
            const int count = 277, budget = 32;
            var seen = new bool[count];
            int cursor = 0;
            int steps = Mathf.CeilToInt(count / (float)budget);
            for (int s = 0; s < steps; s++)
            {
                int visits = RoundRobinMath.Visits(count, budget);
                for (int k = 0; k < visits; k++)
                {
                    cursor = RoundRobinMath.Wrap(cursor, count);
                    seen[cursor++] = true;
                }
            }
            for (int i = 0; i < count; i++) Assert.IsTrue(seen[i], "sin visitar: " + i);
        }

        [Test]
        public void RondaConListaChicaOVaciaYCursorFuera()
        {
            Assert.AreEqual(5, RoundRobinMath.Visits(5, 32), "si caben, todos (una vez)");
            Assert.AreEqual(0, RoundRobinMath.Visits(0, 32));
            Assert.AreEqual(0, RoundRobinMath.Visits(10, 0));
            Assert.AreEqual(0, RoundRobinMath.Wrap(12, 10), "la lista se achicó");
            Assert.AreEqual(0, RoundRobinMath.Wrap(-1, 10));
            Assert.AreEqual(7, RoundRobinMath.Wrap(7, 10));
        }

        // ---------------------------------------------------------------- #9 bloque del papel

        [Test]
        public void TinteDelPapelEscribeSoloSiCambiaYSacaElBloqueAlVolver()
        {
            Color white = Color.white, blue = new Color(0.75f, 0.9f, 1f);
            Assert.AreEqual(SealTintMath.Action.None, SealTintMath.Next(false, default, white, white), "en reposo no hay bloque");
            Assert.AreEqual(SealTintMath.Action.Write, SealTintMath.Next(false, default, blue, white));
            Assert.AreEqual(SealTintMath.Action.None, SealTintMath.Next(true, blue, blue, white), "igual a lo que se ve");
            Assert.AreEqual(SealTintMath.Action.Write, SealTintMath.Next(true, blue, Color.Lerp(blue, white, 0.5f), white));
            Assert.AreEqual(SealTintMath.Action.Clear, SealTintMath.Next(true, blue, white, white), "vuelve al SRP Batcher");
        }

        // ---------------------------------------------------------------- #10 cola de spawn

        [Test]
        public void ColaDeSpawnElijeLoMasCercano()
        {
            var positions = new List<Vector3> { new Vector3(30f, 0f, 0f), new Vector3(2f, 1f, 0f), new Vector3(-5f, 0f, 0f), new Vector3(2f, 1f, 0f) };
            Assert.AreEqual(1, SpawnQueueMath.Nearest(positions, Vector3.zero), "el primero en empate");
            Assert.AreEqual(0, SpawnQueueMath.Nearest(positions, new Vector3(28f, 0f, 0f)));
            Assert.AreEqual(-1, SpawnQueueMath.Nearest(new List<Vector3>(), Vector3.zero));
        }

        [Test]
        public void ColaDeSpawnPresupuestoPorCuadro()
        {
            Assert.AreEqual(3, SpawnQueueMath.PerFrame(true));
            Assert.Greater(SpawnQueueMath.PerFrame(false), SpawnQueueMath.PerFrame(true));
            // ~80 piezas de la pradera: en el visor, menos de medio segundo a 72 Hz.
            Assert.Less(Mathf.CeilToInt(80f / SpawnQueueMath.PerFrame(true)) / 72f, 0.5f);
        }
    }
}
