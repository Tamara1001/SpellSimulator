using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Output;

namespace SpellSimulator.Tests
{
    /// <summary>atriles14: el sosten de un lienzo es un mueble (nunca un edificio) y un cuerpo del hechizo se separa del atril con holgura.</summary>
    public class SpellOriginMathTests
    {
        [Test]
        public void ElSostenEsUnMuebleNoUnEdificio()
        {
            Assert.IsTrue(SpellOriginMath.HolderFits(new Vector3(1.2f, 2.1f, 0.9f)), "caballete de tutorial");
            Assert.IsTrue(SpellOriginMath.HolderFits(new Vector3(SpellOriginMath.MaxHolderSize, 1f, 1f)), "justo en el tope");
            Assert.IsFalse(SpellOriginMath.HolderFits(new Vector3(12f, 9f, 12f)), "una cabaña o la torre no");
            Assert.IsFalse(SpellOriginMath.HolderFits(new Vector3(1f, 6f, 1f)), "un lado largo alcanza para descartarlo");
            Assert.IsTrue(SpellOriginMath.HolderFits(Vector3.zero), "sin colliders ni renderers: nada grande que excluir");
        }

        [Test]
        public void UnCuerpoSeSeparaDelAtrilConHolgura()
        {
            var easel = new Bounds(new Vector3(0f, 1f, 0f), new Vector3(1.2f, 2f, 0.8f));
            var onFeet = new Bounds(new Vector3(0f, 0.3f, 0.6f), Vector3.one * 0.6f);
            Assert.IsFalse(SpellOriginMath.Clear(onFeet, easel), "roca encimada en las patas");
            float edge = 0.4f; // borde del atril en z
            var justOut = new Bounds(new Vector3(0f, 1f, edge + SpellOriginMath.ClearMargin * 0.5f + 0.3f), Vector3.one * 0.6f);
            Assert.IsFalse(SpellOriginMath.Clear(justOut, easel), "afuera pero dentro de la holgura");
            var away = new Bounds(new Vector3(0f, 1f, edge + SpellOriginMath.ClearMargin + 0.31f), Vector3.one * 0.6f);
            Assert.IsTrue(SpellOriginMath.Clear(away, easel), "ya separada");
        }
    }
}
