using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>Carteles chicos de VR (tanda paneles24): el fondo contiene al texto y los carteles no se pisan.</summary>
    public class TooltipLayoutMathTests
    {
        private static readonly Vector2 Pad = new Vector2(0.012f, 0.009f), Min = new Vector2(0.044f, 0.03f);

        private static bool Contains(Rect outer, Rect inner) =>
            outer.xMin <= inner.xMin + 1e-6f && outer.xMax >= inner.xMax - 1e-6f && outer.yMin <= inner.yMin + 1e-6f && outer.yMax >= inner.yMax - 1e-6f;

        [Test]
        public void Fondo_ContieneAlTextoConMargen_SegunElPivote()
        {
            Vector2 text = new Vector2(0.30f, 0.12f);
            // Pivote arriba a la izquierda (cartel de la mano derecha): el texto va de x 0..0,30 y de y -0,12..0.
            Rect plate = TooltipLayoutMath.ContainText(new Vector2(0f, 1f), text, false, Vector2.zero, Vector2.zero, Pad, Min);
            Rect textRect = new Rect(0f, -0.12f, 0.30f, 0.12f);
            Assert.IsTrue(Contains(plate, textRect));
            Assert.AreEqual(0.30f + 2f * Pad.x, plate.width, 1e-5f);
            Assert.AreEqual(0.12f + 2f * Pad.y, plate.height, 1e-5f);
        }

        [Test]
        public void Fondo_SinMallaTodaviaIgualCubreElTexto()
        {
            // El caso del bug: cartel oculto, textBounds vacío; antes el fondo quedaba en el mínimo.
            Vector2 text = new Vector2(0.40f, 0.05f);
            Rect plate = TooltipLayoutMath.ContainText(new Vector2(0.5f, 0f), text, true, Vector2.zero, Vector2.zero, Pad, Min);
            Assert.IsTrue(Contains(plate, new Rect(-0.20f, 0f, 0.40f, 0.05f)));
            Assert.Greater(plate.width, Min.x * 5f);
        }

        [Test]
        public void Fondo_SiLaMallaEsMasGrandeQueLoMedido_TambienLaCubre()
        {
            // Íconos de botones o una línea más ancha que lo que estimó TMP: manda la unión.
            Vector2 text = new Vector2(0.20f, 0.05f);
            Rect mesh = new Rect(-0.15f, -0.01f, 0.30f, 0.07f);
            Rect plate = TooltipLayoutMath.ContainText(new Vector2(0.5f, 0f), text, true, mesh.center, mesh.size, Pad, Min);
            Assert.IsTrue(Contains(plate, mesh));
            Assert.IsTrue(Contains(plate, new Rect(-0.10f, 0f, 0.20f, 0.05f)));
        }

        [Test]
        public void Fondo_ConMallaValida_SeCentraEnLaMalla_NoEnElPivoteSupuesto()
        {
            // avisos28: la malla real manda; un preferido supuesto desde el pivote que no coincide no agranda ni corre el fondo.
            Vector2 preferred = new Vector2(0.20f, 0.05f);
            Rect mesh = new Rect(0.30f, -0.40f, 0.20f, 0.05f);
            Rect plate = TooltipLayoutMath.ContainText(new Vector2(0.5f, 0f), preferred, true, mesh.center, mesh.size, Pad, Min);
            Assert.AreEqual(mesh.center.x, plate.center.x, 1e-5f);
            Assert.AreEqual(mesh.center.y, plate.center.y, 1e-5f);
            Assert.AreEqual(mesh.width + 2f * Pad.x, plate.width, 1e-5f);
            Assert.AreEqual(mesh.height + 2f * Pad.y, plate.height, 1e-5f);
        }

        [Test]
        public void Fondo_SiLaMallaEsMasChicaQueElPreferido_SeAmplia_Centrado()
        {
            Vector2 preferred = new Vector2(0.40f, 0.10f);
            Rect mesh = new Rect(-0.10f, 0f, 0.20f, 0.04f);
            Rect plate = TooltipLayoutMath.ContainText(new Vector2(0.5f, 0f), preferred, true, mesh.center, mesh.size, Pad, Min);
            Assert.AreEqual(mesh.center.x, plate.center.x, 1e-5f);
            Assert.AreEqual(mesh.center.y, plate.center.y, 1e-5f);
            Assert.AreEqual(0.40f + 2f * Pad.x, plate.width, 1e-5f);
            Assert.AreEqual(0.10f + 2f * Pad.y, plate.height, 1e-5f);
        }

        [Test]
        public void Fondo_TextoVacio_UsaElMinimo()
        {
            Rect plate = TooltipLayoutMath.ContainText(new Vector2(0.5f, 0.5f), Vector2.zero, false, Vector2.zero, Vector2.zero, Pad, Min);
            Assert.AreEqual(Min.x, plate.width, 1e-5f);
            Assert.AreEqual(Min.y, plate.height, 1e-5f);
        }

        [Test]
        public void SinBloqueos_NoSeMueve()
        {
            Rect tip = new Rect(0f, 0f, 0.1f, 0.05f);
            Rect[] b = { new Rect(0.5f, 0.5f, 0.1f, 0.1f) };
            Assert.IsTrue(TooltipLayoutMath.Resolve(tip, b, 1, TooltipLayoutMath.Gap, TooltipLayoutMath.MaxShift, out Vector2 s));
            Assert.AreEqual(Vector2.zero, s);
        }

        [Test]
        public void PisaLaBarra_SeCorreAlCostadoMasCercanoYYaNoLaPisa()
        {
            Rect bar = new Rect(-0.10f, -0.05f, 0.20f, 0.10f);
            Rect tip = new Rect(0.06f, -0.02f, 0.10f, 0.04f); // asoma por la derecha
            Rect[] b = { bar };
            Assert.IsTrue(TooltipLayoutMath.Resolve(tip, b, 1, TooltipLayoutMath.Gap, TooltipLayoutMath.MaxShift, out Vector2 s));
            Assert.Greater(s.x, 0f, "a la derecha, que es lo más cerca");
            Assert.AreEqual(0f, s.y);
            Rect moved = new Rect(tip.position + s, tip.size);
            Assert.IsFalse(TooltipLayoutMath.Overlaps(moved, bar, TooltipLayoutMath.Gap));
        }

        [Test]
        public void VariosBloqueos_ElLugarElegidoNoPisaNinguno()
        {
            Rect[] b =
            {
                new Rect(-0.10f, -0.05f, 0.20f, 0.10f), // barra
                new Rect(0.11f, -0.05f, 0.10f, 0.10f),  // botones a la derecha de la barra
                new Rect(-0.21f, -0.05f, 0.10f, 0.10f), // cartel de la otra mano a la izquierda
            };
            Rect tip = new Rect(-0.03f, -0.01f, 0.06f, 0.03f);
            Assert.IsTrue(TooltipLayoutMath.Resolve(tip, b, b.Length, TooltipLayoutMath.Gap, TooltipLayoutMath.MaxShift, out Vector2 s));
            Rect moved = new Rect(tip.position + s, tip.size);
            Assert.IsTrue(TooltipLayoutMath.IsFree(moved, b, b.Length, TooltipLayoutMath.Gap));
            Assert.AreEqual(0f, s.x, "los costados están ocupados: sube o baja");
        }

        [Test]
        public void SinLugarCerca_SeOculta()
        {
            Rect[] b = { new Rect(-1f, -1f, 2f, 2f) };
            Rect tip = new Rect(-0.05f, -0.02f, 0.10f, 0.04f);
            Assert.IsFalse(TooltipLayoutMath.Resolve(tip, b, 1, TooltipLayoutMath.Gap, TooltipLayoutMath.MaxShift, out _));
        }

        [Test]
        public void Vista_DetrasNoCuenta()
        {
            Assert.IsFalse(TooltipLayoutMath.ToView(new Vector3(0f, 0f, -1f), out _));
            Assert.IsTrue(TooltipLayoutMath.ToView(new Vector3(0.5f, 0.25f, 2f), out Vector2 v));
            Assert.AreEqual(new Vector2(0.25f, 0.125f), v);
        }
    }
}
