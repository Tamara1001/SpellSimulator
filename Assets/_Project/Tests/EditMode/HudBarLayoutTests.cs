using NUnit.Framework;
using SpellSimulator.UI;

namespace SpellSimulator.Tests
{
    /// <summary>barras25: estándar de la barra contextual de PC. La mano derecha va centrada, nada se pisa y todo entra.</summary>
    public class HudBarLayoutTests
    {
        [Test]
        public void ManoDerechaCentradaEnTodasLasVariantes()
        {
            foreach (bool belt in new[] { false, true })
            foreach (int carts in new[] { 1, 3 })
            {
                HudBarLayout.Bar bar = HudBarLayout.ComputeBar(belt, carts);
                Assert.AreEqual(0f, bar.Main.Center, 1e-3f, "la mano derecha en el centro (cinturón " + belt + ", cartuchos " + carts + ")");
                Assert.AreEqual(0f, bar.Whole.Center, 1e-3f, "la barra entera, con el espaciador, también centrada");
            }
        }

        [Test]
        public void LosGruposNoSePisanYRespetanSuSeparacion()
        {
            foreach (bool belt in new[] { false, true })
            foreach (int carts in new[] { 1, 3 })
            {
                HudBarLayout.Bar b = HudBarLayout.ComputeBar(belt, carts);
                var order = belt
                    ? new[] { b.Belt, b.Book, b.Secondary, b.Main, b.Ink }
                    : new[] { b.Book, b.Secondary, b.Main, b.Ink };
                for (int i = 0; i < order.Length; i++)
                for (int k = i + 1; k < order.Length; k++)
                    Assert.IsFalse(order[i].Overlaps(order[k]), "grupos " + i + " y " + k + " se pisan");
                Assert.AreEqual(HudBarLayout.InnerGap, b.Secondary.X - b.Book.Right, 1e-3f, "grimorio · mano izquierda");
                Assert.AreEqual(HudBarLayout.GroupGap, b.Main.X - b.Secondary.Right, 1e-3f, "mano izquierda | mano derecha");
                Assert.AreEqual(HudBarLayout.GroupGap, b.Ink.X - b.Main.Right, 1e-3f, "mano derecha | tinta");
                Assert.LessOrEqual(b.Whole.X, order[0].X + 1e-3f);
                Assert.GreaterOrEqual(b.Whole.Right, order[order.Length - 1].Right - 1e-3f);
            }
        }

        [Test]
        public void AnchosDeBandeja()
        {
            Assert.AreEqual(24f + 3 * 76f, HudBarLayout.TrayWidth(3), 1e-3f, "3 slots de 72 + 2 + 2 con padding 12");
            Assert.AreEqual(100f, HudBarLayout.TrayWidth(1), 1e-3f);
            Assert.AreEqual(24f + 3 * 62f, HudBarLayout.TrayWidth(3, HudBarLayout.MiniCartWidth), 1e-3f, "cartuchos chicos del cinturón");
            Assert.AreEqual(24f, HudBarLayout.TrayWidth(-2), 1e-3f, "sin slots, solo el padding");
        }

        [Test]
        public void EquilibrioCreceSoloElLadoLiviano()
        {
            HudBarLayout.Balance(246f, 120f, out float l, out float r);
            Assert.AreEqual(0f, l); Assert.AreEqual(126f, r, 1e-3f);
            HudBarLayout.Balance(80f, 200f, out l, out r);
            Assert.AreEqual(120f, l, 1e-3f); Assert.AreEqual(0f, r);
            HudBarLayout.Balance(-5f, float.NaN, out l, out r);
            Assert.AreEqual(0f, l); Assert.AreEqual(0f, r, "NaN o negativos cuentan como 0");
        }

        [Test]
        public void TarjetaAlAnchoDelContenidoConTopes()
        {
            Assert.AreEqual(0f, HudBarLayout.CardWidth(0f, 0f), "sin nada en las manos no hay tarjeta");
            Assert.AreEqual(300f + 32f, HudBarLayout.CardWidth(0f, 300f), 1e-3f, "una mano: el contenido + padding");
            Assert.AreEqual(HudBarLayout.SingleColumnMax + 32f, HudBarLayout.CardWidth(0f, 2000f), 1e-3f, "una mano: tope");
            Assert.AreEqual(HudBarLayout.SecColumnMax + HudBarLayout.ColumnGap + HudBarLayout.MainColumnMax + 32f,
                HudBarLayout.CardWidth(5000f, 5000f), 1e-3f, "dos manos: cada columna con su tope");
            Assert.AreEqual(200f + HudBarLayout.ColumnGap + 250f + 32f, HudBarLayout.CardWidth(200f, 250f), 1e-3f);
        }

        [Test]
        public void TodoEntraEnLaPantallaMasAngosta()
        {
            // 4:3 con escala por alto: 1440 de ancho lógico. La tarjeta más ancha y la barra más ancha entran con margen.
            float card = HudBarLayout.CardWidth(9999f, 9999f);
            Assert.Less(card, HudBarLayout.NarrowestWidth * 0.96f, "tarjeta de dos manos");
            HudBarLayout.Bar widest = HudBarLayout.ComputeBar(true, 3);
            Assert.Less(widest.Whole.Width, HudBarLayout.NarrowestWidth * 0.96f, "barra con cinturón y cartuchos chicos");
            HudBarLayout.Span c = HudBarLayout.Card(9999f, 9999f);
            Assert.AreEqual(0f, c.Center, 1e-3f, "la tarjeta va centrada, sobre la mano derecha");
        }

        [Test]
        public void BloqueDeAbajoMasBajoQueAntes()
        {
            // Antes (main c15b2240): pluma 258 y pluma + hoja 342 de 1080. Con el estándar: 2 filas = 219, 3 filas = 245.
            Assert.LessOrEqual(HudBarLayout.BlockHeight(2), 0.21f * HudBarLayout.ReferenceHeight, "pluma sola: 21 % del alto como mucho (antes 24 %)");
            Assert.LessOrEqual(HudBarLayout.BlockHeight(3), 0.23f * HudBarLayout.ReferenceHeight, "pluma + hoja: 23 % como mucho (antes 32 %)");
            Assert.AreEqual(HudBarLayout.CardHeight(HudBarLayout.MaxHintRows), HudBarLayout.CardHeight(9), 1e-3f, "las filas se recortan al tope");
        }
    }
}
