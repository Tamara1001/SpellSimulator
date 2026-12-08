using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Reactions;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests.EditMode
{
    public class SoftGroundMathTests
    {
        [Test]
        public void Crater_IsDeepestAtCenter_HasRim_AndEndsAtReach()
        {
            float center = SoftGroundMath.CraterOffset(0f, 1.2f, 0.6f);
            Assert.AreEqual(-0.6f, center, 1e-4f);
            Assert.Less(SoftGroundMath.CraterOffset(0.6f, 1.2f, 0.6f), 0f);
            Assert.Greater(SoftGroundMath.CraterOffset(1.2f * SoftGroundMath.RimAt, 1.2f, 0.6f), 0.05f, "borde levantado");
            Assert.AreEqual(0f, SoftGroundMath.CraterOffset(1.2f * SoftGroundMath.Reach, 1.2f, 0.6f));
            Assert.AreEqual(0f, SoftGroundMath.CraterOffset(1.2f * (SoftGroundMath.Reach - 0.01f), 1.2f, 0.6f), 0.01f, "sin escalón al final");
        }

        [Test]
        public void Mound_IsDomeWithoutRim()
        {
            Assert.AreEqual(0.4f, SoftGroundMath.CraterOffset(0f, 1f, -0.4f), 1e-4f);
            Assert.AreEqual(0f, SoftGroundMath.CraterOffset(1.1f, 1f, -0.4f));
        }

        [Test]
        public void Accumulate_NeverDeeperThanOneMeter_AndRelaxReturnsToZero()
        {
            float h = 0f;
            for (int i = 0; i < 10; i++) h = SoftGroundMath.Accumulate(h, SoftGroundMath.CraterOffset(0f, 1f, 0.8f));
            Assert.AreEqual(-SoftGroundMath.MaxDepth, h, 1e-5f);
            Assert.AreEqual(SoftGroundMath.MaxRaise, SoftGroundMath.Accumulate(0.5f, 0.5f), 1e-5f);
            for (int i = 0; i < 10; i++) h = SoftGroundMath.Relax(h, 0.125f);
            Assert.AreEqual(0f, h);
        }

        [Test]
        public void Grid_MatchesTerrainMesh()
        {
            Assert.AreEqual(84, SoftGroundMath.CellsPerSide);
            Assert.AreEqual(21, SoftGroundMath.ChunksPerSide);
            Assert.AreEqual(0.5f, SoftGroundMath.FineStep, 1e-6f);
            Vector2Int c = SoftGroundMath.ChunkOf(-ValleyShape.HalfSize + 25f, -ValleyShape.HalfSize + 0.1f);
            Assert.AreEqual(new Vector2Int(2, 0), c);
            Assert.AreEqual(new Vector2(-ValleyShape.HalfSize + 20f, -ValleyShape.HalfSize), SoftGroundMath.ChunkOrigin(2, 0));
        }

        [Test]
        public void FineTriangles_NeverCrossTheCellDiagonal()
        {
            // Cada cuadrado fino partido con la diagonal de su celda cae entero de un lado de la diagonal gruesa.
            for (int parity = 0; parity < 2; parity++)
            {
                bool main = SoftGroundMath.MainDiagonal(parity, 0);
                for (int a = 0; a < SoftGroundMath.FinePerCell; a++)
                for (int b = 0; b < SoftGroundMath.FinePerCell; b++)
                {
                    float s = SoftGroundMath.FineStep;
                    Vector2 p00 = new Vector2(a * s, b * s), p01 = p00 + new Vector2(0f, s), p11 = p00 + new Vector2(s, s), p10 = p00 + new Vector2(s, 0f);
                    Vector2 t1 = main ? (p00 + p01 + p11) / 3f : (p00 + p01 + p10) / 3f;
                    Vector2 t2 = main ? (p00 + p11 + p10) / 3f : (p01 + p11 + p10) / 3f;
                    foreach (Vector2 c in new[] { t1, t2 })
                    {
                        // Lado de la diagonal gruesa (celda de 2,5 m con origen en 0).
                        float side = main ? c.y - c.x : c.y - (SoftGroundMath.Cell - c.x);
                        Assert.Greater(Mathf.Abs(side), 1e-3f, "el centro de un triángulo fino cae sobre la diagonal");
                    }
                }
            }
        }

        [Test]
        public void Barycentric_RecoversCorners()
        {
            Vector2 a = Vector2.zero, b = new Vector2(0f, 2.5f), c = new Vector2(2.5f, 2.5f);
            Assert.IsTrue(SoftGroundMath.Barycentric(new Vector2(0.5f, 2f), a, b, c, out Vector3 w));
            Assert.IsTrue(SoftGroundMath.Inside(w));
            Assert.AreEqual(1f, w.x + w.y + w.z, 1e-5f);
            SoftGroundMath.Barycentric(new Vector2(2f, 0.5f), a, b, c, out w);
            Assert.IsFalse(SoftGroundMath.Inside(w));
        }

        [Test]
        public void Allowed_NotOnPathsTowerLakeOrMountain_ButYesInOpenGrass()
        {
            Assert.IsFalse(SoftGroundMath.Allowed(ValleyShape.TowerCenter.x, ValleyShape.TowerCenter.y, 1f), "torre");
            Assert.IsFalse(SoftGroundMath.Allowed(ValleyShape.LakeCenter.x, ValleyShape.LakeCenter.y, 1f), "lago");
            Assert.IsFalse(SoftGroundMath.Allowed(0f, -ValleyShape.PlayableRadius, 1f), "montaña");
            Vector2 path = ValleyShape.Paths[0][3];
            Assert.IsFalse(SoftGroundMath.Allowed(path.x, path.y, 1f), "camino");
            // La parcela de pasto de la zona de bloques de F3 (elegida lejos de caminos y sin nada encima).
            Vector2 open = Signposts.EarthFieldCenter + new Vector2(9.75f, 7.25f);
            Assert.IsTrue(SoftGroundMath.Allowed(open.x, open.y, 1.2f), "pasto abierto");
        }

        [Test]
        public void HitSizes_GrowWithForce_AndStayInsideTheLimits()
        {
            SoftGroundMath.ImpactCrater(SoftGroundMath.MinImpactImpulse, out float r1, out float d1);
            SoftGroundMath.ImpactCrater(20000f, out float r2, out float d2);
            Assert.That(r1, Is.InRange(0.8f, 1.6f)); Assert.That(d1, Is.InRange(0.15f, 0.5f));
            Assert.AreEqual(1.6f, r2, 1e-5f); Assert.AreEqual(0.5f, d2, 1e-5f);
            SoftGroundMath.CrushCrater(1f, 1f, out float cr, out float cd);
            SoftGroundMath.CrushCrater(5f, 3f, out float cr2, out float cd2);
            Assert.AreEqual(1f, cr, 1e-5f); Assert.AreEqual(0.6f, cd, 1e-5f);
            Assert.AreEqual(2.2f, cr2, 1e-5f); Assert.AreEqual(0.9f, cd2, 1e-5f);
            Assert.LessOrEqual(cd2, SoftGroundMath.MaxDepth);
            SoftGroundMath.Mound(1f, 1f, out float mr, out float mh);
            Assert.AreEqual(0.9f, mr, 1e-5f); Assert.AreEqual(0.4f, mh, 1e-5f);
            Assert.LessOrEqual(mh, SoftGroundMath.MaxRaise);
        }

        [Test]
        public void Grass_FollowsTheRim_AndHidesInsideTheCrater()
        {
            Assert.AreEqual(0f, SoftGroundMath.GrassShift(0f));
            Assert.AreEqual(0.03f, SoftGroundMath.GrassShift(0.03f), 1e-6f, "en el borde sigue al suelo");
            // Adentro del cráter (tierra) el pasto, de 0,4 m como mucho, queda debajo del piso hundido.
            Assert.Less(SoftGroundMath.GrassShift(-0.3f) + 0.4f, -0.3f);
            Assert.Less(SoftGroundMath.GrassShift(0.4f) + 0.4f, 0.4f, "en un montículo también se entierra");
        }

        [Test]
        public void SoftTexture_TexelCentersSitOnTheFineVertices()
        {
            Vector4 rect = SoftGroundMath.SoftTexRect();
            Assert.AreEqual(421, SoftGroundMath.SoftTexSize);
            for (int i = 0; i < SoftGroundMath.SoftTexSize; i += 105)
            {
                float x = -ValleyShape.HalfSize + i * SoftGroundMath.FineStep;
                float texel = (x - rect.x) * rect.z * SoftGroundMath.SoftTexSize;
                Assert.AreEqual(i + 0.5f, texel, 1e-3f);
            }
        }

        [Test]
        public void DirtAmount_GrowsWithDepth()
        {
            Assert.AreEqual(0f, SoftGroundMath.DirtAmount(0.02f));
            Assert.AreEqual(1f, SoftGroundMath.DirtAmount(-0.5f));
            Assert.Greater(SoftGroundMath.DirtAmount(-0.2f), 0.2f);
        }
    }
}
