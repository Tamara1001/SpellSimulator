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
        public void Linterna_HorneadaConContornoYVidrioEncendidoEnSuSubmalla()
        {
            // luz24: farol de cristal (esfera de vidrio, plato, banda, tapa cónica y aro) con el vidrio en la última submalla.
            var b = new LowPolyMesh();
            WhaProps.CocoLanternInto(b, Vector3.zero, 0.5f, TowerBuilder.LanternGlow, 0.2f);
            Assert.That(b.TriangleCount, Is.GreaterThan(400));
            var mesh = b.Build("TestCoco");
            Assert.AreEqual(0.7f, mesh.bounds.size.y, 1e-3f, "farol de 0,5 m más 0,2 m de cadena");
            Assert.AreEqual(0f, mesh.bounds.min.y, 1e-3f);
            Assert.AreEqual(LowPolyMesh.InkNormalMarker, mesh.tangents[0].w);
            Assert.AreEqual(2, mesh.subMeshCount);
            Assert.IsTrue(LanternGlassSetup.HasGlass(mesh));
            var colors = mesh.colors;
            int[] glassTris = mesh.GetTriangles(1);
            Assert.That(colors[glassTris[0]].r, Is.GreaterThan(1.5f), "la luz de adentro es el color HDR del farol");
            foreach (int i in mesh.GetTriangles(0)) Assert.That(colors[i].maxColorComponent, Is.LessThanOrEqualTo(1f), "el metal no brilla");
            float glass = WhaProps.CocoGlassCenterY(0.5f);
            Assert.That(glass, Is.GreaterThan(0.05f).And.LessThan(0.45f));
            var gb = new Bounds();
            bool first = true;
            var verts = mesh.vertices;
            foreach (int i in glassTris) { if (first) { gb = new Bounds(verts[i], Vector3.zero); first = false; } else gb.Encapsulate(verts[i]); }
            Assert.AreEqual(glass, gb.center.y, 0.01f, "la luz (TowerBuilder) va en el centro del vidrio");
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Linterna_ApagadaTieneVidrioSinLuzYLaGlowEsSoloVidrio()
        {
            var off = new LowPolyMesh();
            WhaProps.CocoLanternInto(off, Vector3.zero, 0.32f, new Color(0.28f, 0.26f, 0.24f));
            var mesh = off.Build("TestCocoOff");
            var colors = mesh.colors;
            foreach (int i in mesh.GetTriangles(1)) Assert.That(colors[i].maxColorComponent, Is.LessThan(0.01f));
            Object.DestroyImmediate(mesh);

            var glow = new LowPolyMesh();
            WhaProps.CocoGlassInto(glow, Vector3.zero, 0.32f, new Color(3.8f, 2.6f, 1.1f));
            var g = glow.Build("TestCocoGlow");
            Assert.AreEqual(2, g.subMeshCount);
            Assert.AreEqual(0, g.GetTriangles(0).Length, "la Glow no tiene metal: solo la esfera de luz");
            Assert.IsTrue(LanternGlassSetup.HasGlass(g));
            Object.DestroyImmediate(g);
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
