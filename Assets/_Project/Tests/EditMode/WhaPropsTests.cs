using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.Rendering;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>
    /// Catalogo WHA (ARTE A2): material -> detalle, horneado de la linterna de Coco con contorno y veta, y el enganche de las baldosas.
    /// </summary>
    public class WhaPropsTests
    {
        [Test]
        public void DetallePorNombreDeMaterial()
        {
            Assert.AreEqual(DetailClassifier.Wood, WhaProps.DetailFor("WHA_Wood", Color.white));
            Assert.AreEqual(DetailClassifier.Metal, WhaProps.DetailFor("WHA_Gold", Color.yellow));
            Assert.AreEqual(DetailClassifier.Metal, WhaProps.DetailFor("WHA_Iron", Color.gray));
            Assert.AreEqual(DetailClassifier.Stone, WhaProps.DetailFor("WHA_Stone", Color.gray));
            Assert.IsTrue(WhaProps.IsGlass("WHA_LanternGlass"));
            Assert.IsFalse(WhaProps.IsGlass("WHA_Gold"));
        }

        [Test]
        public void Linterna_HorneadaConContornoVetaYVidrioEncendido()
        {
            var b = new LowPolyMesh();
            WhaProps.CocoLanternInto(b, Vector3.zero, 0.5f, TowerBuilder.LanternGlow);
            Assert.That(b.TriangleCount, Is.GreaterThan(1000));
            var mesh = b.Build("TestCoco");
            Assert.AreEqual(0.5f, mesh.bounds.size.y, 1e-3f);
            Assert.AreEqual(0f, mesh.bounds.min.y, 1e-3f);
            Assert.AreEqual(LowPolyMesh.InkNormalMarker, mesh.tangents[0].w);
            bool lit = false;
            foreach (var c in mesh.colors) if (c.r > 1.5f) { lit = true; break; }
            Assert.IsTrue(lit, "el vidrio toma el color HDR del farol");
            float glass = WhaProps.CocoGlassCenterY(0.5f);
            Assert.That(glass, Is.GreaterThan(0.05f).And.LessThan(0.45f));
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Baldosas_SeLeenYMidenLoDelFbx()
        {
            foreach (var t in WhaProps.Tiles)
            {
                var bb = WhaProps.GetBounds(t);
                Assert.AreEqual(0.08f, bb.size.y, 0.02f, t);
                Assert.That(bb.size.x, Is.GreaterThan(0.25f), t);
            }
        }

        [Test]
        public void TileAt_DevuelveLaBaldosaBajoElPunto()
        {
            var root = new GameObject("WhaTilesTest");
            var tiles = new Renderer[3];
            for (int i = 0; i < 3; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.SetParent(root.transform);
                go.transform.position = new Vector3(i * 0.7f, 0f, 0f);
                tiles[i] = go.GetComponent<Renderer>();
            }
            var path = root.AddComponent<WhaTilePath>();
            path.Configure(tiles);
            Assert.AreEqual(1, path.TileAt(new Vector3(0.75f, 1.6f, 0.05f)));
            Assert.AreEqual(-1, path.TileAt(new Vector3(0.35f, 0f, 0f)));
            Assert.AreEqual(3, path.Tiles.Count);
            Object.DestroyImmediate(root);
        }

        [Test]
        public void LanternPost_BakesAtRequestedHeight()
        {
            var b = new LowPolyMesh();
            WhaProps.Bake(b, WhaProps.LanternPost, WhaProps.BaseFit(WhaProps.LanternPost, MapWhaTiles.PostHeight, Vector3.zero, Quaternion.identity));
            Assert.Greater(b.TriangleCount, 20);
            var mesh = b.Build("PostTest");
            Assert.AreEqual(0f, mesh.bounds.min.y, 1e-3f);
            Assert.AreEqual(MapWhaTiles.PostHeight, mesh.bounds.max.y, 1e-3f);
            Object.DestroyImmediate(mesh);
        }
    }
}
