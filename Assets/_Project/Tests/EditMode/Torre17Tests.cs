using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.Output;
using SpellSimulator.World;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests
{
    /// <summary>torre17: pastitos flotando en la torre (hojas del ambiente y pasto bajo el talud) y piedras de los hechizos de tierra.</summary>
    public class Torre17Tests
    {
        [Test]
        public void HojasDelAmbiente_NoNacenEnLaTorre()
        {
            Vector2 c = ValleyShape.TowerCenter;
            Assert.IsTrue(AmbientLeavesMath.NearTower(new Vector3(c.x, 12f, c.y)), "piso 2 de la torre");
            Assert.IsTrue(AmbientLeavesMath.NearTower(new Vector3(c.x + 6f, 1f, c.y)), "junto al muro");
            Assert.IsFalse(AmbientLeavesMath.NearTower(new Vector3(c.x + 30f, 1f, c.y)), "en la pradera sigue habiendo rafagas");
        }

        [Test]
        public void Pasto_NoCreceBajoElTaludDeLaTorre()
        {
            Assert.That(MapDetails.TowerGrassClearRadius, Is.GreaterThan(TowerBuilder.BaseRadius));
        }

        [Test]
        public void RocaDeTierra_CerradaConvexaYGris()
        {
            for (int v = 0; v < RockSpell.VariantCount; v++)
            {
                Mesh mesh = RockSpell.BuildRock(1000 + v * 7919);
                Assert.AreEqual(80 * 3, mesh.triangles.Length, "80 triangulos (collider convexo)");
                Vector3 size = mesh.bounds.size;
                Assert.That(size.x, Is.InRange(1.2f, 2.6f));
                Assert.That(size.y, Is.InRange(1f, 2.4f));
                Assert.That(size.z, Is.InRange(1.2f, 2.6f));
                foreach (Color c in mesh.colors)
                {
                    float sat = Mathf.Max(c.r, Mathf.Max(c.g, c.b)) - Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                    Assert.That(sat, Is.LessThan(0.12f), "gris: el shader le pone la textura de piedra");
                }
                Vector3[] verts = mesh.vertices, normals = mesh.normals;
                for (int i = 0; i < verts.Length; i++)
                    Assert.That(Vector3.Dot(normals[i], verts[i]), Is.GreaterThan(0f), "normales hacia afuera");
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void RocaDeTierra_DeterministaPorVariante()
        {
            Mesh a = RockSpell.BuildRock(1000), b = RockSpell.BuildRock(1000), c = RockSpell.BuildRock(1000 + 7919);
            CollectionAssert.AreEqual(a.vertices, b.vertices, "la red manda solo la variante");
            CollectionAssert.AreNotEqual(a.vertices, c.vertices);
            Object.DestroyImmediate(a); Object.DestroyImmediate(b); Object.DestroyImmediate(c);
        }
    }
}
