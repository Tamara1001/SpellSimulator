using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.Tests
{
    /// <summary>opt-mapa: pinos de la ladera en sectores y lista blanca de mallas legibles (Read/Write).</summary>
    public class OptMapaTests
    {
        [Test]
        public void PinosDeLaLadera_EntreDieciseisYTreintaYDosSectores_TodosUsados()
        {
            Assert.That(MapBuilder.MountainPineSectors, Is.InRange(16, 32));
            var hit = new bool[MapBuilder.MountainPineSectors];
            for (int a = 0; a < 720; a++)
            {
                float t = a * Mathf.PI / 360f;
                int s = MapBuilder.MountainPineSector(Mathf.Cos(t) * 75f, Mathf.Sin(t) * 75f);
                Assert.That(s, Is.InRange(0, MapBuilder.MountainPineSectors - 1));
                hit[s] = true;
            }
            foreach (bool h in hit) Assert.IsTrue(h, "cada sector tiene su porción del anillo");
            Assert.AreEqual(MapBuilder.MountainPineSector(80f, 1f), MapBuilder.MountainPineSector(80f, 2f), "pinos vecinos, mismo sector");
        }

        [Test]
        public void Legibles_SoloLoQueSeLeeEnJuego()
        {
            Assert.IsNull(MeshReadability.ReasonFor(false, false, false, false, false, false), "lo demás, sin Read/Write");
            Assert.AreEqual(MeshReadability.MeshCollider, MeshReadability.ReasonFor(true, false, false, false, false, false));
            Assert.AreEqual(MeshReadability.Breakable, MeshReadability.ReasonFor(true, true, false, false, false, false));
            Assert.AreEqual(MeshReadability.Ground, MeshReadability.ReasonFor(true, false, false, true, false, false));
            Assert.AreEqual(MeshReadability.Canvas, MeshReadability.ReasonFor(false, false, true, false, false, false));
            Assert.AreEqual(MeshReadability.BazaarFrame, MeshReadability.ReasonFor(false, false, false, false, true, false));
            Assert.AreEqual(MeshReadability.BurnShape, MeshReadability.ReasonFor(false, false, false, false, false, true));
            Assert.AreEqual(0, MeshReadability.Bytes(null));
        }
    }
}
