using System.Collections.Generic;
using NUnit.Framework;
using SpellSimulator.Canvas;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpellSimulator.Tests
{
    /// <summary>
    /// rendimiento26 (C1): la goma y el deshacer redibujan con una sola malla de quads (<see cref="InkStampBatch"/>) en lugar de un
    /// DrawTexture por sello. Este test dibuja el mismo trazo de las dos formas en dos texturas y compara los píxeles.
    /// </summary>
    public class InkStampBatchTests
    {
        private const int Size = 256;

        [Test]
        public void Esquinas_SonLasDelRectDeDrawTexture()
        {
            var rect = new Rect(0.2f, 0.3f, 0.1f, 0.05f);
            InkStampBatch.Corners(rect, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 d);
            Assert.That(Vector3.Distance(new Vector3(0.2f, 0.35f, 0f), a), Is.LessThan(1e-5f));
            Assert.That(Vector3.Distance(new Vector3(0.2f, 0.3f, 0f), b), Is.LessThan(1e-5f));
            Assert.That(Vector3.Distance(new Vector3(0.3f, 0.3f, 0f), c), Is.LessThan(1e-5f));
            Assert.That(Vector3.Distance(new Vector3(0.3f, 0.35f, 0f), d), Is.LessThan(1e-5f));
        }

        [Test]
        public void Malla_DaLaMismaTintaQueSelloPorSello()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Sin GPU (-nographics): no se puede dibujar.");
            Shader shader = Shader.Find(InkStampBatch.BatchableShader);
            if (shader == null) Assert.Ignore("Falta el shader " + InkStampBatch.BatchableShader);
            var material = new Material(shader);
            Assert.IsTrue(InkStampBatch.Batchable(material));

            // Un anillo y una diagonal, con sellos superpuestos como los de un trazo real (espaciado de un quinto del pincel).
            var rects = new List<Rect>();
            const float stamp = 0.03f;
            for (int i = 0; i < 400; i++)
            {
                float t = i / 400f * Mathf.PI * 2f;
                rects.Add(StampRect(new Vector2(0.5f + Mathf.Cos(t) * 0.3f, 0.5f + Mathf.Sin(t) * 0.3f), stamp));
            }
            for (int i = 0; i < 150; i++) rects.Add(StampRect(Vector2.Lerp(new Vector2(0.15f, 0.2f), new Vector2(0.85f, 0.8f), i / 149f), stamp * 1.6f));

            Color32[] oneByOne = Render(rects, material, false);
            Color32[] batched = Render(rects, material, true);
            int worst = 0, inked = 0;
            for (int p = 0; p < oneByOne.Length; p++)
            {
                worst = Mathf.Max(worst, Mathf.Abs(oneByOne[p].r - batched[p].r), Mathf.Abs(oneByOne[p].g - batched[p].g),
                    Mathf.Abs(oneByOne[p].b - batched[p].b), Mathf.Abs(oneByOne[p].a - batched[p].a));
                if (oneByOne[p].r < 200) inked++;
            }
            Object.DestroyImmediate(material);
            Assert.Greater(inked, 500, "el trazo tiene tinta");
            Assert.LessOrEqual(worst, 2, "diferencia máxima por canal (de 255)");
        }

        private static Rect StampRect(Vector2 uv, float size) => new Rect(uv.x - size * 0.5f, 1f - uv.y - size * 0.5f, size, size);

        private static Color32[] Render(List<Rect> rects, Material material, bool batched)
        {
            var rt = new RenderTexture(Size, Size, 0, RenderTextureFormat.ARGB32);
            rt.Create();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = rt;
            GL.Clear(true, true, Color.white);
            material.SetPass(0);
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, 1, 1, 0);
            var batch = new InkStampBatch();
            for (int i = 0; i < rects.Count; i++)
            {
                if (batched) batch.Add(rects[i], material);
                else Graphics.DrawTexture(rects[i], Texture2D.whiteTexture, material);
            }
            batch.Flush();
            batch.Dispose();
            GL.PopMatrix();
            var read = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            read.Apply();
            RenderTexture.active = previous;
            Color32[] pixels = read.GetPixels32();
            Object.DestroyImmediate(read);
            rt.Release();
            Object.DestroyImmediate(rt);
            return pixels;
        }
    }
}
