using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Reactions;

namespace SpellSimulator.Tests
{
    /// <summary>Matematica pura de fractura y desprendimiento de piezas (<see cref="FractureMath"/>).</summary>
    public class FractureMathTests
    {
        private const int FlatCubeVertexCount = 24;
        private const int FlatCubeIndexCount = 36;
        private const int FlatCubeTriCount = 12;

        /// <summary>
        /// Construye un cubo con flat shading (6 caras, 4 vertices exclusivos por cara = 24 vertices, 12 triangulos)
        /// sin indices compartidos entre caras.
        /// </summary>
        private static void AppendFlatCube(
            Vector3 center,
            Vector3 size,
            Vector3[] vertices,
            int vertOffset,
            int[] triangles,
            int triOffset)
        {
            Vector3 h = size * 0.5f;
            Vector3 p000 = center + new Vector3(-h.x, -h.y, -h.z);
            Vector3 p100 = center + new Vector3( h.x, -h.y, -h.z);
            Vector3 p010 = center + new Vector3(-h.x,  h.y, -h.z);
            Vector3 p110 = center + new Vector3( h.x,  h.y, -h.z);
            Vector3 p001 = center + new Vector3(-h.x, -h.y,  h.z);
            Vector3 p101 = center + new Vector3( h.x, -h.y,  h.z);
            Vector3 p011 = center + new Vector3(-h.x,  h.y,  h.z);
            Vector3 p111 = center + new Vector3( h.x,  h.y,  h.z);

            int v = vertOffset;
            int t = triOffset;
            AddQuad(vertices, triangles, ref v, ref t, p000, p010, p110, p100); // -Z
            AddQuad(vertices, triangles, ref v, ref t, p101, p111, p011, p001); // +Z
            AddQuad(vertices, triangles, ref v, ref t, p001, p011, p010, p000); // -X
            AddQuad(vertices, triangles, ref v, ref t, p100, p110, p111, p101); // +X
            AddQuad(vertices, triangles, ref v, ref t, p001, p000, p100, p101); // -Y
            AddQuad(vertices, triangles, ref v, ref t, p010, p011, p111, p110); // +Y
        }

        private static void AddQuad(
            Vector3[] vertices,
            int[] triangles,
            ref int v,
            ref int t,
            Vector3 a,
            Vector3 b,
            Vector3 c,
            Vector3 d)
        {
            int i0 = v;
            vertices[v++] = a;
            vertices[v++] = b;
            vertices[v++] = c;
            vertices[v++] = d;

            triangles[t++] = i0;
            triangles[t++] = i0 + 1;
            triangles[t++] = i0 + 2;
            triangles[t++] = i0;
            triangles[t++] = i0 + 2;
            triangles[t++] = i0 + 3;
        }

        [Test]
        public void Islands_SingleFlatShadedCube_WeldsByPositionIntoOneIsland()
        {
            var vertices = new Vector3[FlatCubeVertexCount];
            var triangles = new int[FlatCubeIndexCount];
            var triangleIsland = new int[FlatCubeTriCount];

            AppendFlatCube(Vector3.zero, Vector3.one, vertices, 0, triangles, 0);

            int count = FractureMath.Islands(vertices, triangles, triangleIsland);

            Assert.AreEqual(1, count);
            for (int i = 0; i < FlatCubeTriCount; i++)
                Assert.AreEqual(0, triangleIsland[i]);
        }

        [Test]
        public void Islands_TwoSeparatedCubes_ReturnsTwoIslands()
        {
            var vertices = new Vector3[FlatCubeVertexCount * 2];
            var triangles = new int[FlatCubeIndexCount * 2];
            var triangleIsland = new int[FlatCubeTriCount * 2];

            AppendFlatCube(Vector3.zero, Vector3.one, vertices, 0, triangles, 0);
            AppendFlatCube(new Vector3(5f, 0f, 0f), Vector3.one, vertices, FlatCubeVertexCount, triangles, FlatCubeIndexCount);

            int count = FractureMath.Islands(vertices, triangles, triangleIsland);

            Assert.AreEqual(2, count);
            for (int i = 0; i < FlatCubeTriCount; i++)
                Assert.AreEqual(0, triangleIsland[i]);
            for (int i = FlatCubeTriCount; i < FlatCubeTriCount * 2; i++)
                Assert.AreEqual(1, triangleIsland[i]);
        }

        [Test]
        public void IslandBounds_SecondCube_MatchesExpectedCenterAndSize()
        {
            var vertices = new Vector3[FlatCubeVertexCount * 2];
            var triangles = new int[FlatCubeIndexCount * 2];
            var triangleIsland = new int[FlatCubeTriCount * 2];

            Vector3 secondCenter = new Vector3(4f, 2f, -3f);
            Vector3 secondSize = new Vector3(2f, 4f, 6f);

            AppendFlatCube(Vector3.zero, Vector3.one, vertices, 0, triangles, 0);
            AppendFlatCube(secondCenter, secondSize, vertices, FlatCubeVertexCount, triangles, FlatCubeIndexCount);

            int count = FractureMath.Islands(vertices, triangles, triangleIsland);
            Assert.AreEqual(2, count);

            Bounds b = FractureMath.IslandBounds(vertices, triangles, triangleIsland, 1);
            Assert.AreEqual(secondCenter.x, b.center.x, 1e-4f);
            Assert.AreEqual(secondCenter.y, b.center.y, 1e-4f);
            Assert.AreEqual(secondCenter.z, b.center.z, 1e-4f);
            Assert.AreEqual(secondSize.x, b.size.x, 1e-4f);
            Assert.AreEqual(secondSize.y, b.size.y, 1e-4f);
            Assert.AreEqual(secondSize.z, b.size.z, 1e-4f);
        }

        [Test]
        public void SplitCount_RespectsMinSizeAndClampsBetweenTwoAndThree()
        {
            Assert.AreEqual(1, FractureMath.SplitCount(new Vector3(0.5f, 0.1f, 0.1f)));
            Assert.AreEqual(2, FractureMath.SplitCount(new Vector3(1.2f, 0.1f, 0.1f)));
            Assert.AreEqual(3, FractureMath.SplitCount(new Vector3(5f, 0.1f, 0.1f)));
        }

        [Test]
        public void LongestAxis_ReturnsLargestAxis_AndLowestIndexOnTie()
        {
            Assert.AreEqual(0, FractureMath.LongestAxis(new Vector3(3f, 2f, 1f)));
            Assert.AreEqual(1, FractureMath.LongestAxis(new Vector3(1f, 4f, 2f)));
            Assert.AreEqual(2, FractureMath.LongestAxis(new Vector3(1f, 2f, 5f)));
            Assert.AreEqual(0, FractureMath.LongestAxis(new Vector3(2f, 2f, 2f)));
            Assert.AreEqual(0, FractureMath.LongestAxis(new Vector3(2f, 1f, 2f)));
            Assert.AreEqual(1, FractureMath.LongestAxis(new Vector3(1f, 3f, 3f)));
        }

        [Test]
        public void ReleaseThreshold_AndReleasedCount_ProgressAcrossBurn()
        {
            Assert.AreEqual(1f, FractureMath.ReleaseThreshold(0, 0), 1e-5f);
            Assert.AreEqual(0.25f, FractureMath.ReleaseThreshold(0, 3), 1e-5f);
            Assert.AreEqual(0.50f, FractureMath.ReleaseThreshold(1, 3), 1e-5f);
            Assert.AreEqual(0.75f, FractureMath.ReleaseThreshold(2, 3), 1e-5f);

            Assert.AreEqual(0, FractureMath.ReleasedCount(0.24f, 3));
            Assert.AreEqual(1, FractureMath.ReleasedCount(0.25f, 3));
            Assert.AreEqual(2, FractureMath.ReleasedCount(0.50f, 3));
            Assert.AreEqual(3, FractureMath.ReleasedCount(1f, 3));
        }

        [Test]
        public void PieceMass_ScalesWithVolume_EnforcesMinimum_AndHandlesZeroTotalVolume()
        {
            Assert.AreEqual(2.5f, FractureMath.PieceMass(10f, 1f, 4f), 1e-5f);
            Assert.AreEqual(0.05f, FractureMath.PieceMass(1f, 0.001f, 10f), 1e-5f);
            Assert.AreEqual(3f, FractureMath.PieceMass(3f, 1f, 0f), 1e-5f);
            Assert.AreEqual(0.05f, FractureMath.PieceMass(0.01f, 1f, 0f), 1e-5f);
        }

        [Test]
        public void OldestDynamic_IgnoresNonDynamic_AndReturnsMinusOneWhenNone()
        {
            float[] times = { 1f, 5f, 2f, 3f };
            bool[] dynamicFlags = { false, true, true, true };
            Assert.AreEqual(2, FractureMath.OldestDynamic(times, dynamicFlags, 4));

            bool[] noneDynamic = { false, false, false, false };
            Assert.AreEqual(-1, FractureMath.OldestDynamic(times, noneDynamic, 4));
            Assert.AreEqual(-1, FractureMath.OldestDynamic(times, dynamicFlags, 0));
        }

        [Test]
        public void WindLoosenImpact_CeroDebajoDelUmbralYMasPesadoAguantaMas()
        {
            Assert.AreEqual(0f, FractureMath.WindLoosenImpact(0.5f, 5f));
            Assert.AreEqual(FractureMath.WindLoosenGain, FractureMath.WindLoosenImpact(1f, 5f), 1e-5f);
            Assert.AreEqual(FractureMath.WindLoosenGain, FractureMath.WindLoosenImpact(1f, FractureMath.WindLoosenReferenceMass), 1e-5f);
            Assert.AreEqual(FractureMath.WindLoosenGain / 2f, FractureMath.WindLoosenImpact(1f, FractureMath.WindLoosenReferenceMass * 2f), 1e-5f);
            Assert.Less(FractureMath.WindLoosenImpact(0.8f, 5f), FractureMath.WindLoosenImpact(1f, 5f));
        }
    }
}
