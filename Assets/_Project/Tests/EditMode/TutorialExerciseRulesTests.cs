using System.Collections.Generic;
using NUnit.Framework;
using SpellSimulator.Core;
using SpellSimulator.World;
using UnityEngine;

namespace SpellSimulator.Tests
{
    public class TutorialExerciseRulesTests
    {
        [Test]
        public void Upright_LienzoDeCanto_Cuenta()
        {
            Assert.IsTrue(TutorialExerciseRules.Upright(Vector3.forward));
            Assert.IsTrue(TutorialExerciseRules.Upright(new Vector3(0.9f, 0.2f, 0f).normalized));
        }

        [Test]
        public void Upright_LienzoAcostado_NoCuenta()
        {
            Assert.IsFalse(TutorialExerciseRules.Upright(Vector3.up));
            Assert.IsFalse(TutorialExerciseRules.Upright(Vector3.down));
        }

        [Test]
        public void HardEnough_RoceNo_TiroSi()
        {
            Assert.IsFalse(TutorialExerciseRules.HardEnough(0.5f));
            Assert.IsTrue(TutorialExerciseRules.HardEnough(5f));
        }
        [Test]
        public void PaperAtSpot_Acostado_EnElLugar_Cuenta()
        {
            Vector3 spot = new Vector3(1f, 2f, 3f);
            Assert.IsTrue(TutorialExerciseRules.PaperAtSpot(spot + new Vector3(0.2f, 0.1f, 0f), Vector3.up, spot, false));
            Assert.IsFalse(TutorialExerciseRules.PaperAtSpot(spot, Vector3.forward, spot, false), "de canto no es acostado");
        }

        [Test]
        public void PaperAtSpot_Parado_PideLaPosturaYElLugar()
        {
            Vector3 spot = Vector3.zero;
            Assert.IsTrue(TutorialExerciseRules.PaperAtSpot(spot, Vector3.right, spot, true));
            Assert.IsFalse(TutorialExerciseRules.PaperAtSpot(spot, Vector3.up, spot, true), "acostado no es parado");
            Assert.IsFalse(TutorialExerciseRules.PaperAtSpot(new Vector3(2f, 0f, 0f), Vector3.right, spot, true), "lejos del fantasma");
        }

        private static Stroke S() => new Stroke(new List<Vector2> { Vector2.zero, Vector2.one });

        [Test]
        public void Borrar_SacarLasRayasYDejarElDibujo_Cumple()
        {
            Stroke dibujo = S(), raya1 = S(), raya2 = S();
            var keep = new List<Stroke> { dibujo };
            var extras = new List<Stroke> { raya1, raya2 };
            Assert.AreEqual(TutorialExerciseRules.EraseState.Pending, TutorialExerciseRules.EraseProgress(new List<Stroke> { dibujo, raya1, raya2 }, keep, extras));
            Assert.AreEqual(TutorialExerciseRules.EraseState.Pending, TutorialExerciseRules.EraseProgress(new List<Stroke> { dibujo, raya2 }, keep, extras), "falta una raya");
            Assert.AreEqual(TutorialExerciseRules.EraseState.Done, TutorialExerciseRules.EraseProgress(new List<Stroke> { dibujo }, keep, extras));
            Assert.AreEqual(TutorialExerciseRules.EraseState.Done, TutorialExerciseRules.EraseProgress(new List<Stroke> { dibujo, S() }, keep, extras), "lo que dibuja el jugador no molesta");
        }

        [Test]
        public void Borrar_PapelVacioOSinDibujo_SeVuelveAArmar()
        {
            Stroke dibujo = S(), raya = S();
            var keep = new List<Stroke> { dibujo };
            var extras = new List<Stroke> { raya };
            Assert.AreEqual(TutorialExerciseRules.EraseState.Reseed, TutorialExerciseRules.EraseProgress(new List<Stroke>(), keep, extras), "trapo o reinicio");
            Assert.AreEqual(TutorialExerciseRules.EraseState.Reseed, TutorialExerciseRules.EraseProgress(new List<Stroke> { S() }, keep, extras), "borró también el dibujo");
        }

        [Test]
        public void Borrar_CuentaPorReferencia_NoPorParecido()
        {
            Stroke raya = S();
            Assert.AreEqual(0, TutorialExerciseRules.CountPresent(new List<Stroke> { S() }, new List<Stroke> { raya }));
            Assert.AreEqual(1, TutorialExerciseRules.CountPresent(new List<Stroke> { S(), raya }, new List<Stroke> { raya }));
        }

        [Test]
        public void Recargar_SoloCuentaCercaDeLaEstacion()
        {
            Assert.IsTrue(TutorialExerciseRules.NearStation(new Vector3(1f, 1.2f, 0.5f), Vector3.zero, TutorialExerciseRules.RefillRadius));
            Assert.IsFalse(TutorialExerciseRules.NearStation(new Vector3(4f, 0f, 0f), Vector3.zero, TutorialExerciseRules.RefillRadius));
        }

        [Test]
        public void Flotar_SoloCuentaAdentroDelCubo_AunqueEsteGirado()
        {
            Vector3 c = new Vector3(2f, 11.45f, 1f);
            Assert.IsTrue(TutorialExerciseRules.InsideCube(c + new Vector3(0.1f, -0.2f, 0.15f), c, 0f, 0.25f));
            Assert.IsFalse(TutorialExerciseRules.InsideCube(c + new Vector3(0f, -0.35f, 0f), c, 0f, 0.25f), "apoyado en el pedestal, abajo del cubo");
            // Una esquina: (0,24; 0; 0,24) entra derecho pero no con el cubo girado 45 grados (queda a 0,34 m sobre un eje).
            Assert.IsTrue(TutorialExerciseRules.InsideCube(c + new Vector3(0.24f, 0f, 0.24f), c, 0f, 0.25f));
            Assert.IsFalse(TutorialExerciseRules.InsideCube(c + new Vector3(0.24f, 0f, 0.24f), c, 45f, 0.25f));
        }

        [Test]
        public void PlumaFantasma_BajaSeQuedaYSube()
        {
            Assert.AreEqual(0f, TutorialExerciseRules.DipCurve(0f), 1e-4f, "arranca arriba");
            Assert.AreEqual(1f, TutorialExerciseRules.DipCurve(Mathf.PI), 1e-4f, "metida en el tintero");
            Assert.AreEqual(1f, TutorialExerciseRules.DipCurve(Mathf.PI * 0.85f), 1e-4f, "se queda adentro un rato");
            Assert.AreEqual(0f, TutorialExerciseRules.DipCurve(Mathf.PI * 2f), 1e-4f, "vuelve arriba");
            for (float p = 0f; p < 7f; p += 0.1f) Assert.That(TutorialExerciseRules.DipCurve(p), Is.InRange(0f, 1f));
        }
    }
}
