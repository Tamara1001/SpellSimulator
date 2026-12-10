using System.Text;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Casting;
using SpellSimulator.Lab;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>lentes26: las lentes leen sin lanzar los lienzos con dibujo (atril, papel del laboratorio, tutorial).</summary>
    public class InkLensReadPolicyTests
    {
        [Test]
        public void NeedsRead_SoloConDibujoNuevoYSinLanzarse()
        {
            Assert.IsTrue(InkLensReadPolicy.NeedsRead(false, false, false, false), "dibujo nunca leido: se lee");
            Assert.IsTrue(InkLensReadPolicy.NeedsRead(false, false, true, false), "el dibujo cambio: se vuelve a leer");
            Assert.IsFalse(InkLensReadPolicy.NeedsRead(false, false, true, true), "mismo dibujo: no se relee");
            Assert.IsFalse(InkLensReadPolicy.NeedsRead(true, false, false, false), "lienzo vacio: nada que leer");
            Assert.IsFalse(InkLensReadPolicy.NeedsRead(false, true, false, false), "se esta lanzando: la lectura llega por SealAnalyzed");
        }

        [Test]
        public void ReadDue_UnaLecturaCadaMedioSegundo()
        {
            Assert.IsTrue(InkLensReadPolicy.ReadDue(10f, -10f));
            Assert.IsFalse(InkLensReadPolicy.ReadDue(10.2f, 10f));
            Assert.IsTrue(InkLensReadPolicy.ReadDue(10f + InkLensReadPolicy.ReadInterval, 10f));
        }

        [Test]
        public void PickNext_ElMasAlineadoConLaMirada_DentroDeRangoYAngulo()
        {
            var centers = new[]
            {
                new Vector3(0.8f, 0f, 2f),   // a un costado (~22°)
                new Vector3(0.1f, 0f, 2f),   // casi al frente
                new Vector3(0f, 0f, 9f),     // al frente pero lejos
                new Vector3(0f, 0f, -2f),    // atras
                new Vector3(0f, 0f, 1f),     // al frente pero ya leido
            };
            var stale = new[] { true, true, true, true, false };
            Assert.AreEqual(1, InkLensReadPolicy.PickNext(Vector3.zero, Vector3.forward, centers, stale, centers.Length));

            stale[1] = false;
            Assert.AreEqual(0, InkLensReadPolicy.PickNext(Vector3.zero, Vector3.forward, centers, stale, centers.Length));

            stale[0] = false;
            Assert.AreEqual(-1, InkLensReadPolicy.PickNext(Vector3.zero, Vector3.forward, centers, stale, centers.Length),
                "lejos o atras no se lee");
            Assert.AreEqual(-1, InkLensReadPolicy.PickNext(Vector3.zero, Vector3.forward, null, stale, 3));
        }

        [Test]
        public void Placa_LecturaSinLanzar_DiceSiSaldriaYMantieneElCuerpo()
        {
            var sb = new StringBuilder();
            const string body = "Sigilo: Fuego 92 %";
            InkLensText.ComposeCanvas(sb, SealPhase.Drawing, true, true, 1, body, true);
            string text = sb.ToString();
            StringAssert.Contains(InkLensText.PreviewHeading(true, true), text);
            StringAssert.DoesNotContain("Dibujando", text, "no es la fase del sello: es una lectura sin lanzar");
            StringAssert.EndsWith(body, text);

            InkLensText.ComposeCanvas(sb, SealPhase.Prepared, false, false, 2, body, true);
            StringAssert.Contains(InkLensText.PreviewHeading(false, false), sb.ToString());
            StringAssert.Contains("2 círculos", sb.ToString());

            Assert.AreNotEqual(InkLensText.PreviewHeading(true, true), InkLensText.PreviewHeading(true, false));

            // Sin vista previa sigue el encabezado de siempre.
            InkLensText.ComposeCanvas(sb, SealPhase.Drawing, true, true, 1, body);
            StringAssert.Contains(InkLensText.Heading(SealPhase.Drawing, true, true), sb.ToString());
        }
    }
}
