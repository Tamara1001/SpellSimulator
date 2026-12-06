using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests
{
    /// <summary>Contacto de la punta con el papel en VR (histeresis, tolerancia, marca y haptica) y consumo de tinta del modo Libre.</summary>
    public class TipContactTests
    {
        [Test]
        public void Histeresis_SaleMuchoMasLejosDeLoQueEntra()
        {
            Assert.Greater(TipContactMath.KeepHeight, TipContactMath.StartHeight * 3f);
            float between = (TipContactMath.StartHeight + TipContactMath.KeepHeight) * 0.5f;
            Assert.IsFalse(TipContactMath.Touches(between, false)); // todavia no apoyo
            Assert.IsTrue(TipContactMath.Touches(between, true));   // pero si ya dibujaba, sigue
            Assert.IsFalse(TipContactMath.Touches(TipContactMath.KeepHeight + 0.001f, true));
        }

        [Test]
        public void Hundirse_NoCortaYSeProyectaAlPlano()
        {
            Assert.IsTrue(TipContactMath.Touches(-TipContactMath.MaxDepth + 0.001f, true));
            Assert.IsFalse(TipContactMath.Touches(-TipContactMath.MaxDepth - 0.001f, true));
            Assert.AreEqual(TipContactMath.RestHeight + 0.05f, TipContactMath.PushOut(-0.05f), 1e-5f);
        }

        [Test]
        public void Tolerancia_TemporalEsMayorQueUnCuadro()
        {
            Assert.GreaterOrEqual(TipContactMath.Grace, 0.1f);
        }

        [Test]
        public void Marca_ProximidadVaDeLejosAApoyada()
        {
            Assert.AreEqual(0f, TipContactMath.Proximity(TipContactMath.NearHeight + 0.01f));
            Assert.AreEqual(1f, TipContactMath.Proximity(0f));
            float mid = TipContactMath.Proximity((TipContactMath.StartHeight + TipContactMath.NearHeight) * 0.5f);
            Assert.AreEqual(0.5f, mid, 1e-4f);
        }

        [Test]
        public void Haptica_PulsoAlApoyarYRenovacionPorIntervalo()
        {
            Assert.IsTrue(TipContactMath.JustLanded(false, true));
            Assert.IsFalse(TipContactMath.JustLanded(true, true));
            Assert.IsFalse(TipContactMath.JustLanded(false, false));
            Assert.IsFalse(TipContactMath.RestDue(1.01f, 1f));
            Assert.IsTrue(TipContactMath.RestDue(1f + TipContactMath.RestInterval + 1e-4f, 1f));
            Assert.Less(TipContactMath.RestAmplitude, TipContactMath.LandAmplitude);
        }

        [Test]
        public void TintaLibre_CuestaLaMitadQueElDuelo()
        {
            Vector2 size = new Vector2(0.5f, 0.5f);
            float duel = InkMath.StrokeCost(1f, size, 8f, InkKind.Normal);
            float free = InkMath.FreeStrokeCost(1f, size, 8f, InkKind.Normal);
            Assert.AreEqual(0.5f, InkMath.FreeModeInkFactor, 1e-6f);
            Assert.AreEqual(duel * 0.5f, free, 1e-5f);
            Assert.AreEqual(0f, InkMath.FreeStrokeCost(-1f, size, 8f, InkKind.Normal));
        }

        [Test]
        public void Tutorial_SoloVaciaLasPlumasDeLaTorre()
        {
            Assert.IsTrue(TutorialRules.InsideTower(new Vector3(1f, 6f, 1f)));
            Assert.IsFalse(TutorialRules.InsideTower(new Vector3(TutorialRules.OuterRadius + 1f, 0f, 0f)));
            Assert.IsFalse(TutorialRules.InsideTower(new Vector3(0f, -5f, 0f)));
        }
    }
}
