using System.Collections.Generic;
using NUnit.Framework;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    public class HintMemoryMathTests
    {
        [Test]
        public void SaleHastaNMuestrasOMExitosLoQuePasePrimero()
        {
            Assert.IsTrue(HintMemoryMath.Pending(new HintCount { Shows = 2, Dones = 0 }, 3, 1));
            Assert.IsFalse(HintMemoryMath.Pending(new HintCount { Shows = 3, Dones = 0 }, 3, 1), "tres muestras: listo");
            Assert.IsFalse(HintMemoryMath.Pending(new HintCount { Shows = 0, Dones = 1 }, 3, 1), "lo hizo una vez: listo");
            Assert.IsTrue(HintMemoryMath.Pending(new HintCount { Shows = 9, Dones = 2 }, 10, 3), "agarrar: 2 de 3 agarres");
            Assert.IsFalse(HintMemoryMath.Pending(new HintCount { Shows = 4, Dones = 3 }, 10, 3), "agarrar: 3 agarres");
        }

        [Test]
        public void TopeCeroNoLimita()
        {
            Assert.IsTrue(HintMemoryMath.Pending(new HintCount { Shows = 50, Dones = 0 }, 0, 1), "sin tope de muestras");
            Assert.IsTrue(HintMemoryMath.Pending(new HintCount { Shows = 0, Dones = 50 }, 3, 0), "sin tope de éxitos: los éxitos no la apagan");
            Assert.IsFalse(HintMemoryMath.Pending(new HintCount { Shows = 3, Dones = 50 }, 3, 0), "con tope de muestras igual cuenta las muestras");
            Assert.IsTrue(HintMemoryMath.Pending(new HintCount { Shows = 2, Dones = 50 }, 3, 0), "sin tope de éxitos");
        }

        [Test]
        public void GuardaYLeeIgual()
        {
            var counts = new Dictionary<string, HintCount>
            {
                ["hojear"] = new HintCount { Shows = 1, Dones = 0 },
                ["apuntar.agarrar"] = new HintCount { Shows = 4, Dones = 2 },
                ["vacio"] = new HintCount(),
            };
            string text = HintMemoryMath.Serialize(counts);
            Assert.AreEqual("apuntar.agarrar=4/2;hojear=1/0", text, "ordenado y sin los vacíos");
            var back = new Dictionary<string, HintCount>();
            HintMemoryMath.Parse(text, back);
            Assert.AreEqual(2, back.Count);
            Assert.AreEqual(4, back["apuntar.agarrar"].Shows);
            Assert.AreEqual(2, back["apuntar.agarrar"].Dones);
        }

        [Test]
        public void IgnoraLoRotoYLimpiaTemas()
        {
            var back = new Dictionary<string, HintCount>();
            HintMemoryMath.Parse("a=1/0;roto;b=x/1;=3/3;c=2;d=1/5", back);
            CollectionAssert.AreEquivalent(new[] { "a", "d" }, back.Keys);
            Assert.AreEqual("a_b_c_d", HintMemoryMath.CleanTopic(" a;b=c/d "));
            Assert.AreEqual("hojear", HintMemoryMath.CleanTopic("hojear"));
        }

        [Test]
        public void ConTopeNoSigueContando()
        {
            int v = HintMemoryMath.Cap - 1;
            Assert.IsTrue(HintMemoryMath.Bump(ref v));
            Assert.IsFalse(HintMemoryMath.Bump(ref v), "en el tope no hay nada que guardar");
            Assert.AreEqual(HintMemoryMath.Cap, v);
        }
    }
}
