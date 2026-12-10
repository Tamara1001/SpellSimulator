using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Rendering;

namespace SpellSimulator.Tests
{
    /// <summary>Contorno de punteria (agarre-vr3): crema que late suave, ancho segun el tamaño, y cuando se muestra.</summary>
    public class AimOutlineMathTests
    {
        [Test]
        public void Latido_EntreCeroYUno()
        {
            for (float t = 0f; t < 2f; t += 0.07f)
            {
                float p = AimOutlineMath.Pulse(t);
                Assert.That(p, Is.InRange(0f, 1f));
            }
        }

        [Test]
        public void Ancho_ConTopes()
        {
            Assert.AreEqual(AimOutlineMath.MinWidth, AimOutlineMath.BaseWidth(0.01f), 1e-6f, "un frasco chico");
            Assert.AreEqual(AimOutlineMath.MaxWidth, AimOutlineMath.BaseWidth(5f), 1e-6f, "un caballete grande");
            float w = AimOutlineMath.BaseWidth(0.3f);
            Assert.Greater(AimOutlineMath.Width(w, 1f), AimOutlineMath.Width(w, 0f), "late");
        }

        [Test]
        public void Color_CremaNoDorado()
        {
            Color low = AimOutlineMath.Tint(0f), high = AimOutlineMath.Tint(1f);
            Assert.Greater(low.b, 0.8f, "crema, no dorado (el dorado es del tutorial)");
            Assert.GreaterOrEqual(low.r, low.b, "calido");
            Assert.GreaterOrEqual(high.b, low.b, "late apenas");
        }

        [Test]
        public void HojaPlana_SeDibujaDeLosDosLados()
        {
            // contorno23: el Quad de los lienzos (media caja 0,5 x 0,5 x 0) no tiene caras de atras: su casco va sin culling.
            Assert.IsTrue(AimOutlineMath.IsFlat(new Vector3(0.5f, 0.5f, 0f)), "Quad de los lienzos");
            Assert.IsFalse(AimOutlineMath.IsFlat(new Vector3(0.25f, 0.35f, 0.002f)), "una hoja con espesor ya tiene casco cerrado");
            Assert.IsFalse(AimOutlineMath.IsFlat(new Vector3(0.2f, 0.2f, 0.2f)), "una caja");
            Assert.IsFalse(AimOutlineMath.IsFlat(Vector3.zero), "sin malla");
        }

        [Test]
        public void HojaFina_ContornoFino()
        {
            // Una hoja de 0,5 m: el ancho por lado mayor (como una caja de 0,5 m) se recorta; una caja de 0,5 m no cambia.
            float wide = 0.016f;
            Assert.AreEqual(AimOutlineMath.ThinMaxWidth, AimOutlineMath.ThinCap(wide, new Vector3(0.5f, 0.5f, 0f)), 1e-6f, "hoja: borde fino");
            Assert.AreEqual(wide, AimOutlineMath.ThinCap(wide, new Vector3(0.5f, 0.5f, 0.5f)), 1e-6f, "caja: igual que antes");
            Assert.AreEqual(0.004f, AimOutlineMath.ThinCap(0.004f, new Vector3(0.5f, 0.5f, 0f)), 1e-6f, "si ya era fino, no se agranda");
            Assert.AreEqual(wide, AimOutlineMath.ThinCap(wide, Vector3.zero), 1e-6f, "sin tamaño no se toca");
        }

        [Test]
        public void Espejo_SinCascoEnLosPasesDelReflejo()
        {
            // espejo25: el cuarto reflejado y los pases de la luna van por stencil; un casco ahi tapaba todo.
            Assert.IsTrue(AimOutlineMath.SkipsHull(World.FakeMirrorMath.MarkQueue), "marca de la luna");
            Assert.IsTrue(AimOutlineMath.SkipsHull(World.FakeMirrorMath.ClearQueue), "borrado a la niebla");
            Assert.IsTrue(AimOutlineMath.SkipsHull(World.FakeMirrorMath.CopyQueue), "cuarto y cuerpos reflejados");
            Assert.IsTrue(AimOutlineMath.SkipsHull(World.FakeMirrorMath.SealQueue), "sello");
            Assert.IsFalse(AimOutlineMath.SkipsHull(2000), "opaco comun (marco, pie, lienzos)");
            Assert.IsFalse(AimOutlineMath.SkipsHull(2001), "el propio casco");
            Assert.IsFalse(AimOutlineMath.SkipsHull(2450), "alpha test");
            Assert.IsFalse(AimOutlineMath.SkipsHull(3000), "transparente");
        }

        [Test]
        public void HojaPlana_ElCascoNoPintaSobreLaTinta()
        {
            // contorno26: Quad de 1 x 1 (media caja 0,5 x 0,5 x 0); el casco plano solo deja el borde que sobresale.
            var quad = new Vector3(0.5f, 0.5f, 0f);
            Assert.IsTrue(AimOutlineMath.ClipsFace(Vector3.zero, quad), "centro de la hoja: manda la tinta");
            Assert.IsTrue(AimOutlineMath.ClipsFace(new Vector3(0.49f, -0.49f, 0f), quad), "esquina, todavia adentro");
            Assert.IsTrue(AimOutlineMath.ClipsFace(new Vector3(0.2f, 0.1f, 0.003f), quad), "el eje sin espesor no cuenta");
            Assert.IsFalse(AimOutlineMath.ClipsFace(new Vector3(0.505f, 0f, 0f), quad), "borde que sobresale a la derecha");
            Assert.IsFalse(AimOutlineMath.ClipsFace(new Vector3(0f, -0.51f, 0f), quad), "borde de abajo");
            Assert.IsFalse(AimOutlineMath.ClipsFace(Vector3.zero, Vector3.zero), "sin caja no se recorta");
        }

        [Test]
        public void SeMuestra_SoloSiHayAlgoLibre()
        {
            Assert.IsTrue(AimOutlineMath.Shows(true, false, false));
            Assert.IsFalse(AimOutlineMath.Shows(false, false, false), "nada apuntado");
            Assert.IsFalse(AimOutlineMath.Shows(true, true, false), "vista completa o leyendo");
            Assert.IsFalse(AimOutlineMath.Shows(true, false, true), "ya lo llevo");
        }
    }
}
