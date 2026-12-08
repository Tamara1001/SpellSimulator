using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World.Ambient;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>Ambiente 6: papeles de ambiente que el viento del hechizo corre (sin fisica) o suelta (los agarrables del Archivo).</summary>
    public class AmbientFloatMathTests
    {
        [Test]
        public void Target_SinViento_Cero_ConVientoPleno_HastaMaxPushYSube()
        {
            Assert.AreEqual(Vector3.zero, AmbientFloatMath.Target(0f, Vector3.right));
            Vector3 full = AmbientFloatMath.Target(1f, Vector3.right);
            Assert.AreEqual(AmbientFloatMath.MaxPush, full.x, 1e-5f);
            Assert.Greater(full.y, 0f, "el viento levanta la hoja");
            Assert.AreEqual(full, AmbientFloatMath.Target(3f, Vector3.right), "la exposicion se recorta a 1");
        }

        [Test]
        public void PushDirection_SigueElEje_YAbreHaciaAfuera()
        {
            Vector3 d = AmbientFloatMath.PushDirection(new Vector3(1f, 0f, 3f), Vector3.zero, Vector3.forward);
            Assert.AreEqual(1f, d.magnitude, 1e-4f);
            Assert.Greater(d.z, 0.8f, "va a lo largo del viento");
            Assert.Greater(d.x, 0f, "y un poco hacia afuera del sello");
            Assert.AreEqual(Vector3.forward, AmbientFloatMath.PushDirection(Vector3.zero, Vector3.zero, Vector3.forward), "en el sello mismo, el eje");
        }

        [Test]
        public void Step_EmpujaRapido_YVuelveDespacio_SinPasarseDeLargo()
        {
            Vector3 target = AmbientFloatMath.Target(1f, Vector3.right);
            Vector3 o = Vector3.zero;
            for (int i = 0; i < 30; i++) o = AmbientFloatMath.Step(o, target, 1f / 60f);   // medio segundo de viento
            Assert.Greater(o.magnitude, target.magnitude * 0.9f, "en 0,5 s ya llego casi a donde lo lleva el viento");
            Assert.LessOrEqual(o.magnitude, target.magnitude + 1e-4f, "no se pasa del objetivo");

            float start = o.magnitude;
            for (int i = 0; i < 60; i++) o = AmbientFloatMath.Step(o, Vector3.zero, 1f / 60f);
            Assert.Greater(o.magnitude, start * 0.4f, "al segundo de cortarse el viento sigue lejos (vuelve despacio)");
            for (int i = 0; i < 240; i++) o = AmbientFloatMath.Step(o, Vector3.zero, 1f / 60f);
            Assert.Less(o.magnitude, start * 0.06f, "a los 5 s volvio a su lugar");
            Assert.GreaterOrEqual(o.x, 0f, "nunca cruza al otro lado");
        }

        [Test]
        public void Step_IgualConCuadrosLargos_YConTope()
        {
            Vector3 target = AmbientFloatMath.Target(0.8f, Vector3.right);
            Vector3 fine = Vector3.zero, coarse = Vector3.zero;
            for (int i = 0; i < 60; i++) fine = AmbientFloatMath.Step(fine, target, 1f / 60f);
            for (int i = 0; i < 10; i++) coarse = AmbientFloatMath.Step(coarse, target, 0.1f);   // el mismo segundo en cuadros de 0,1 s
            Assert.AreEqual(fine.magnitude, coarse.magnitude, 0.02f, "el suavizado no depende de los cuadros por segundo");
            Vector3 far = AmbientFloatMath.Step(Vector3.zero, Vector3.right * 50f, 10f);
            Assert.LessOrEqual(far.magnitude, AmbientFloatMath.MaxOffset + 1e-4f);
            Assert.AreEqual(Vector3.zero, AmbientFloatMath.Step(Vector3.zero, Vector3.zero, 0.02f));
        }

        [Test]
        public void ShouldUnpin_SoloConVientoDeVerdad()
        {
            Assert.IsFalse(AmbientFloatMath.ShouldUnpin(0f));
            Assert.IsFalse(AmbientFloatMath.ShouldUnpin(AmbientFloatMath.UnpinExposure * 0.5f));
            Assert.IsTrue(AmbientFloatMath.ShouldUnpin(AmbientFloatMath.UnpinExposure));
            Assert.IsTrue(AmbientFloatMath.ShouldUnpin(1f));
        }
    }
}
