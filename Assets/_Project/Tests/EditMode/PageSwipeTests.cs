using NUnit.Framework;
using SpellSimulator.Player;
using UnityEngine;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>Barrido para pasar la hoja (libros23): rapido, largo, horizontal y cerca de la hoja; si no, no dispara.</summary>
    public class PageSwipeTests
    {
        private const float W = 0.17f, H = 0.23f;

        /// <summary>Barre de x0 a x1 en <paramref name="seconds"/> a 90 cuadros por segundo; devuelve el primer disparo (o 0).</summary>
        private static int Sweep(PageSwipe swipe, float x0, float x1, float seconds, float y0 = 0f, float y1 = 0f, float z = -0.03f,
            bool grabbing = false, float start = 0f)
        {
            int frames = Mathf.Max(2, Mathf.RoundToInt(seconds * 90f));
            for (int i = 0; i <= frames; i++)
            {
                float t = (float)i / frames;
                int r = swipe.Sample(new Vector3(Mathf.Lerp(x0, x1, t), Mathf.Lerp(y0, y1, t), z), start + t * seconds, grabbing, W, H);
                if (r != 0) return r;
            }
            return 0;
        }

        [Test]
        public void DeDerechaAIzquierda_Avanza_YAlReves_Vuelve()
        {
            Assert.AreEqual(1, Sweep(new PageSwipe(), 0.12f, -0.08f, 0.25f));
            Assert.AreEqual(-1, Sweep(new PageSwipe(), -0.12f, 0.08f, 0.25f));
        }

        [Test]
        public void Lento_Corto_Lejos_OAgarrando_NoDispara()
        {
            Assert.AreEqual(0, Sweep(new PageSwipe(), 0.12f, -0.08f, 1.5f), "lento");
            Assert.AreEqual(0, Sweep(new PageSwipe(), 0.05f, -0.02f, 0.1f), "corto");
            Assert.AreEqual(0, Sweep(new PageSwipe(), 0.12f, -0.08f, 0.25f, z: -0.2f), "lejos de la hoja");
            Assert.AreEqual(0, Sweep(new PageSwipe(), 0.12f, -0.08f, 0.25f, grabbing: true), "agarrando");
        }

        [Test]
        public void Vertical_NoDispara()
        {
            Assert.AreEqual(0, Sweep(new PageSwipe(), 0.06f, -0.02f, 0.25f, 0.11f, -0.11f));
        }

        [Test]
        public void UnBarrido_PasaUnaSola_Hoja()
        {
            var swipe = new PageSwipe();
            int fired = 0;
            // Un barrido largo de punta a punta: dispara una vez y la espera evita la segunda.
            for (int i = 0; i <= 60; i++)
            {
                float t = i / 60f;
                if (swipe.Sample(new Vector3(Mathf.Lerp(0.18f, -0.18f, t), 0f, -0.02f), t * 0.4f, false, W, H) != 0) fired++;
            }
            Assert.AreEqual(1, fired);
            // Pasada la espera, otro barrido vuelve a pasar.
            Assert.AreEqual(1, Sweep(swipe, 0.12f, -0.08f, 0.25f, start: 1.5f));
        }

        [Test]
        public void OtraFormaDePasar_Bloquea_ElBarrido()
        {
            var swipe = new PageSwipe();
            swipe.Block(0f);
            Assert.AreEqual(0, Sweep(swipe, 0.12f, -0.08f, 0.25f, start: 0.1f));
            Assert.AreEqual(1, Sweep(swipe, 0.12f, -0.08f, 0.25f, start: 1f));
        }

        [Test]
        public void Regla_DeDisparo()
        {
            Assert.IsTrue(PageSwipe.Fires(-0.15f, 0.02f, 0.3f));
            Assert.IsFalse(PageSwipe.Fires(-0.15f, 0.1f, 0.3f), "diagonal");
            Assert.IsFalse(PageSwipe.Fires(-0.09f, 0f, 0.1f), "corto");
            Assert.IsFalse(PageSwipe.Fires(-0.2f, 0f, 0.7f), "fuera de la ventana");
        }
    }
}
