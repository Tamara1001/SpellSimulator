using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.Tests
{
    /// <summary>Follaje de tarjetas: copa del roble con tarjetas bien formadas y flores con normal hacia arriba.</summary>
    public class FoliageCardsTests
    {
        [Test]
        public void OakCrown_MatchesTheFacetedCrown()
        {
            for (int v = 0; v < TreeBuilder.Variants; v++)
            {
                var blobs = TreeBuilder.OakCrown(v);
                Assert.AreEqual(4 + v % 2, blobs.Length);
                foreach (var b in blobs) Assert.Greater(b.w, 1f);
            }
        }

        [Test]
        public void Crown_HasOneQuadPerCard_UnitNormals_UvInsideAtlas()
        {
            var blobs = TreeBuilder.OakCrown(0);
            var mesh = FoliageCards.BuildCrown(blobs, 3, "test", cardsPerBlob: 8);
            Assert.AreEqual(blobs.Length * 8 * 4, mesh.vertexCount);
            Assert.AreEqual(blobs.Length * 8 * 6, mesh.triangles.Length);
            foreach (var n in mesh.normals) Assert.AreEqual(1f, n.magnitude, 1e-3f);
            var uvs = new System.Collections.Generic.List<Vector2>();
            mesh.GetUVs(0, uvs);
            foreach (var uv in uvs)
            {
                Assert.That(uv.x, Is.InRange(0f, 1f));
                Assert.That(uv.y, Is.InRange(0f, 1f));
            }
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Crown_NormalsPointAwayFromTheCrownCenter()
        {
            var blobs = TreeBuilder.OakCrown(1);
            var mesh = FoliageCards.BuildCrown(blobs, 5, "test");
            Vector3 center = Vector3.zero;
            foreach (var b in blobs) center += new Vector3(b.x, b.y, b.z);
            center /= blobs.Length;
            var v = mesh.vertices;
            var n = mesh.normals;
            int outward = 0;
            for (int i = 0; i < v.Length; i++) if (Vector3.Dot(n[i], v[i] - center) > 0f) outward++;
            Assert.Greater(outward, v.Length * 0.9f);
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void ScatterCrown_KeepsGapsBetweenClusters()
        {
            const float blob = 0.9f, gap = 0.9f;
            var blobs = FoliageCards.ScatterCrown(4, 12, 3f, 2f, 4f, blob, gap);
            Assert.Greater(blobs.Length, 6);
            for (int i = 0; i < blobs.Length; i++)
            for (int j = i + 1; j < blobs.Length; j++)
                Assert.GreaterOrEqual(Vector3.Distance(blobs[i], blobs[j]) + 1e-3f, blob * gap * 2f);
        }

        [Test]
        public void BushBody_SitsOnTheGround_AndFlowersAreOnTop()
        {
            var body = FoliageCards.BuildBushBody(0.8f, 0.7f, 2f, "test");
            Assert.Less(body.bounds.min.y, 0f);              // base un poco enterrada
            Assert.Greater(body.bounds.max.y, 0.8f);
            foreach (var h in FoliageCards.BushFlowerHeads(0.8f, 0.7f, 10, 3)) Assert.Greater(h.y, 0.3f);
            Object.DestroyImmediate(body);
        }

        [Test]
        public void FlowerPatch_UsesOnlyTheGroupCells()
        {
            var heads = new Vector3[40];
            var mesh = FoliageCards.BuildFlowerPatch(heads, 2, "test", cells: new[] { 5 });
            var uvs = new System.Collections.Generic.List<Vector2>();
            mesh.GetUVs(0, uvs);
            foreach (var uv in uvs)
            {
                Assert.That(uv.x, Is.InRange(0.25f, 0.5f)); // celda 5 = columna 1, fila 1
                Assert.That(uv.y, Is.InRange(0.25f, 0.5f));
            }
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void FlowerPatch_OneQuadPerHead_NormalsUp()
        {
            var heads = new[] { Vector3.zero, new Vector3(1f, 0.1f, 0f), new Vector3(0f, 0.2f, 2f) };
            var mesh = FoliageCards.BuildFlowerPatch(heads, 1, "test");
            Assert.AreEqual(12, mesh.vertexCount);
            foreach (var n in mesh.normals) Assert.AreEqual(Vector3.up, n);
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void CleanAtlas_RemovesSpecks_KeepsBigShapes()
        {
            const int w = 64, h = 64;
            var px = new Color32[w * h];
            for (int y = 10; y < 40; y++) for (int x = 10; x < 40; x++) px[y * w + x] = new Color32(0, 200, 0, 255); // racimo
            px[60 * w + 60] = new Color32(0, 200, 0, 255); // motita
            int removed = FoliagePrototype.CleanAtlas(px, w, h, 1);
            Assert.AreEqual(1, removed);
            Assert.AreEqual(0, px[60 * w + 60].a);
            Assert.AreEqual(255, px[20 * w + 20].a);
            Assert.AreEqual(200, px[20 * w + 41].g); // color rellenado afuera, con alfa 0
            Assert.AreEqual(0, px[20 * w + 41].a);
        }

        [Test]
        public void ConnectCrown_LeavesNoFloatingCluster()
        {
            var core = new[] { new Vector4(0f, 3f, 0f, 1.2f) };
            var outer = new[] { new Vector4(5f, 3f, 0f, 0.8f), new Vector4(0f, 3f, -7f, 0.8f), new Vector4(9f, 4f, 0f, 0.8f) };
            Assert.IsFalse(FoliageCards.IsConnected(new[] { core[0], outer[0] }));
            var all = FoliageCards.ConnectCrown(core, outer);
            Assert.AreEqual(4, all.Length);
            Assert.AreEqual(core[0], all[0]);
            Assert.IsTrue(FoliageCards.IsConnected(all));
        }

        [Test]
        public void FusionCrown_EveryOakIsConnected_AndReachesPastTheCore()
        {
            for (int oak = 0; oak < 3; oak++)
            for (int v = 0; v < TreeBuilder.Variants; v++)
            {
                var blobs = FoliagePrototype.FusionBlobs(oak, v, out int core);
                Assert.IsTrue(FoliageCards.IsConnected(blobs), $"roble {oak} variante {v}");
                float coreReach = 0f, reach = 0f, coreTop = 0f, top = 0f;
                for (int i = 0; i < blobs.Length; i++)
                {
                    float r = new Vector2(blobs[i].x, blobs[i].z).magnitude + blobs[i].w;
                    float t = blobs[i].y + blobs[i].w;
                    if (i < core) { coreReach = Mathf.Max(coreReach, r); coreTop = Mathf.Max(coreTop, t); }
                    else { reach = Mathf.Max(reach, r); top = Mathf.Max(top, t); }
                }
                // Oak 1 crece para arriba; los otros por los costados.
                if (oak == 0) Assert.Greater(top, coreTop, $"variante {v}: los racimos de afuera suben por encima del nucleo");
                else Assert.Greater(reach, coreReach, $"variante {v}: los racimos de afuera salen por los costados del nucleo");
            }
        }

        [Test]
        public void RolloutCrowns_Oak2RecipeAndBirch_AreConnected()
        {
            for (int v = 0; v < TreeBuilder.Variants; v++)
            {
                for (int seed = 1; seed <= 2; seed++)
                    Assert.IsTrue(FoliageCards.IsConnected(FoliagePrototype.FusionBlobs(1, v, out _, seed)), $"roble variante {v} semilla {seed}");
                var birch = FoliageRollout.BirchBlobs(v, out int core);
                Assert.AreEqual(3, core);
                Assert.IsTrue(FoliageCards.IsConnected(birch), $"abedul variante {v}");
                Assert.Greater(TreeBuilder.BirchCrown(v)[0].y, TreeBuilder.BirchTrunkTop(v) - 0.5f);
            }
        }

        [Test]
        public void FusionCrown_HasLeavesOverEveryBranchTip()
        {
            for (int v = 0; v < TreeBuilder.Variants; v++)
            {
                var blobs = FoliagePrototype.FusionBlobs(0, v, out int core);
                foreach (var tip in TreeBuilder.OakBranchTips(v))
                {
                    bool covered = false;
                    for (int i = 0; i < core; i++) covered |= Vector3.Distance(tip, blobs[i]) < blobs[i].w;
                    Assert.IsTrue(covered, $"variante {v}: punta de rama {tip} sin hojas");
                }
            }
        }

        [Test]
        public void LooseCards_OneQuadEach_UnitNormals()
        {
            var blobs = new[] { new Vector4(0f, 3f, 0f, 1.2f), new Vector4(2f, 3f, 0f, 0.8f) };
            var mesh = FoliageCards.BuildLooseCards(blobs, 1, 3, "test", 3);
            Assert.AreEqual((2 * 3 + 2) * 4, mesh.vertexCount); // 3 por racimo + 2 de costura por el exterior
            foreach (var n in mesh.normals) Assert.AreEqual(1f, n.magnitude, 1e-3f);
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void GrassFlowerHeads_SplitsHeadsByKind_KeepsStems()
        {
            var stem = new Color(0.3f, 0.6f, 0.2f);
            var petal = new Color(1f, 0.97f, 0.9f);   // MapDetails.DaisyPetal
            var bell = new Color(0.48f, 0.55f, 0.95f); // MapDetails.Bluebell
            var v = new[]
            {
                new Vector3(0f, 0f, 0f), new Vector3(0.02f, 0f, 0f), new Vector3(0f, 0.3f, 0f),            // tallo
                new Vector3(0f, 0.3f, 0f), new Vector3(0.1f, 0.31f, 0f), new Vector3(0f, 0.31f, 0.1f),   // petalo 1
                new Vector3(0f, 0.3f, 0f), new Vector3(-0.1f, 0.32f, 0f), new Vector3(0f, 0.31f, -0.1f), // petalo 2
                new Vector3(2f, 0.2f, 0f), new Vector3(2.05f, 0.25f, 0f), new Vector3(2f, 0.25f, 0.05f), // campanita
            };
            var c = new[] { stem, stem, stem, petal, petal, petal, petal, petal, petal, bell, bell, bell };
            var tris = new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 };
            var heads = GrassFlowerHeads.Split(v, c, tris, out int[] kept);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, kept);
            Assert.AreEqual(2, heads.Count);
            Assert.AreEqual(GrassFlowerHeads.Daisy, heads[0].Kind);
            Assert.AreEqual(0.32f, heads[0].Position.y, 1e-4f);
            Assert.AreEqual(GrassFlowerHeads.Bluebell, heads[1].Kind);
        }
    }
}
