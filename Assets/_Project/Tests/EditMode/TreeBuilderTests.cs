using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.Tests
{
    /// <summary>
    /// Arboles del valle (TreeBuilder): cada especie y variante trae tronco y copa en submallas, con un alto razonable.
    /// </summary>
    public class TreeBuilderTests
    {
        [Test]
        public void TodasLasEspeciesYVariantes_TroncoYCopaEnDosSubmallas()
        {
            foreach (TreeBuilder.Species s in System.Enum.GetValues(typeof(TreeBuilder.Species)))
                for (int v = 0; v < TreeBuilder.Variants; v++)
                {
                    var mesh = TreeBuilder.Build(s, v).Build("TestTree");
                    Assert.AreEqual(2, mesh.subMeshCount, $"{s} {v}");
                    Assert.That(mesh.GetTriangles(0).Length, Is.GreaterThan(0));
                    Assert.That(mesh.GetTriangles(1).Length, Is.GreaterThan(0));
                    Assert.That(mesh.bounds.size.y, Is.InRange(3.5f, 10f), $"{s} {v}");
                    Assert.That(mesh.triangles.Length / 3, Is.LessThan(400), $"{s} {v}");
                    Object.DestroyImmediate(mesh);
                }
        }

        [Test]
        public void LaCapsulaCabeEnElArbol()
        {
            foreach (TreeBuilder.Species s in System.Enum.GetValues(typeof(TreeBuilder.Species)))
            {
                var mesh = TreeBuilder.Build(s, 0).Build("TestTree");
                Vector2 c = TreeBuilder.TrunkCapsule(s);
                Assert.That(c.y, Is.LessThanOrEqualTo(mesh.bounds.max.y), $"{s}");
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void LaEspecieDependeDelLugar()
        {
            Assert.AreEqual(TreeBuilder.Species.Pine, TreeBuilder.SpeciesAt(0f, 80f));
            Assert.AreEqual(TreeBuilder.SpeciesAt(12.3f, -4.5f), TreeBuilder.SpeciesAt(12.3f, -4.5f));
            Assert.That(TreeBuilder.VariantAt(-20f, 33f), Is.InRange(0, TreeBuilder.Variants - 1));
        }

        [Test]
        public void LosArbolesCC0NoReemplazanPinosYLosRetorcidosSonPocos()
        {
            int common = 0, twisted = 0, oaks = 0;
            for (float x = -90f; x <= 90f; x += 1.7f)
                for (float z = -90f; z <= 90f; z += 1.9f)
                {
                    Assert.AreEqual(-1, TreeBuilder.Cc0At(x, z, TreeBuilder.Species.Pine));
                    int v = TreeBuilder.Cc0At(x, z, TreeBuilder.Species.Oak);
                    Assert.That(v, Is.InRange(-1, TreeBuilder.Cc0Variants - 1));
                    Assert.AreEqual(v, TreeBuilder.Cc0At(x, z, TreeBuilder.Species.Oak));
                    oaks++;
                    if (v < 0) continue;
                    if (TreeBuilder.Cc0IsTwisted(v)) twisted++; else common++;
                }
            Assert.That(common, Is.InRange(oaks / 10, oaks / 3), "comunes ~22 %");
            Assert.That(twisted, Is.GreaterThan(0).And.LessThan(common / 3), "retorcidos, pocos");
        }
    }
}
