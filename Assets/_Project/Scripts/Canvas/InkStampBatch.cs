using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Canvas
{
    /// <summary>
    /// rendimiento26 (C1 de la auditoría de CPU): junta los sellos de tinta de un redibujo en un solo lote de quads dibujado en modo inmediato
    /// (GL.Begin(GL.QUADS), un solo SetPass), en lugar de un <see cref="Graphics.DrawTexture(Rect, Texture, Material)"/>
    /// por sello (un sello completo son 1.000-3.000 llamadas al borrar con la goma o deshacer). El pincel (SpellSimulator/InkBrush) solo
    /// usa la posición y las UV del quad (disco suave con BlendOp Min/Max), así que la malla da los mismos píxeles: lo compara
    /// <c>InkStampBatchTests</c>. Un material con otro shader (que podría leer <c>_MainTex</c> o el color de vértice que pone
    /// DrawTexture) sigue sellando uno por uno. Se usa con la textura activa y la matriz de píxeles ya puestas (GL.LoadPixelMatrix(0,1,1,0)).
    /// Sin allocations una vez que las listas crecieron.
    /// </summary>
    public sealed class InkStampBatch
    {
        /// <summary>Shader que se puede juntar en una malla.</summary>
        public const string BatchableShader = "SpellSimulator/InkBrush";
        /// <summary>Sellos por lote antes de vaciarlo.</summary>
        public const int MaxStamps = 16000;

        private readonly List<Vector3> vertices = new List<Vector3>(4 * 1024);
        private readonly List<Vector2> uvs = new List<Vector2>(4 * 1024);
        private Material material;

        /// <summary>Sellos juntados que todavía no se dibujaron.</summary>
        public int Pending => vertices.Count / 4;

        /// <summary>¿Este material se puede juntar? (el pincel de tinta).</summary>
        public static bool Batchable(Material m) => m != null && m.shader != null && m.shader.name == BatchableShader;

        /// <summary>
        /// Esquinas del quad de un sello, en el mismo espacio que el <c>Rect</c> de DrawTexture con la matriz de píxeles (0..1, y hacia
        /// abajo): abajo-izquierda, arriba-izquierda, arriba-derecha, abajo-derecha. Pura (la usa el test).
        /// </summary>
        public static void Corners(Rect rect, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 d)
        {
            a = new Vector3(rect.xMin, rect.yMax, 0f);
            b = new Vector3(rect.xMin, rect.yMin, 0f);
            c = new Vector3(rect.xMax, rect.yMin, 0f);
            d = new Vector3(rect.xMax, rect.yMax, 0f);
        }

        /// <summary>Suma un sello con <paramref name="m"/>; si el material cambia o se llena la malla, dibuja lo juntado antes.</summary>
        public void Add(Rect rect, Material m)
        {
            if (material != m || Pending >= MaxStamps) Flush();
            material = m;
            Corners(rect, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 d);
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(0f, 1f)); uvs.Add(new Vector2(1f, 1f)); uvs.Add(new Vector2(1f, 0f));
        }

        /// <summary>Dibuja lo juntado (con la textura y la matriz que estén activas) y vacía el lote.</summary>
        public void Flush()
        {
            if (vertices.Count == 0 || material == null)
            {
                Clear();
                return;
            }
            // GL inmediato (un SetPass y un solo lote de quads) y no Graphics.DrawMeshNow: en URP, DrawMeshNow toma la matriz de vista y
            // proyección de la última cámara y no la de GL.LoadPixelMatrix, así que según el estado del Editor no dibujaba nada (la goma
            // borraba toda la tinta). Lo detectó InkStampBatchTests en la PC2 (2026-12-10).
            material.SetPass(0);
            GL.Begin(GL.QUADS);
            for (int i = 0; i < vertices.Count; i++)
            {
                Vector2 uv = uvs[i];
                Vector3 p = vertices[i];
                GL.TexCoord2(uv.x, uv.y);
                GL.Vertex3(p.x, p.y, p.z);
            }
            GL.End();
            Clear();
        }

        private void Clear()
        {
            vertices.Clear();
            uvs.Clear();
        }

        /// <summary>Libera la malla (al destruir el lienzo).</summary>
        public void Dispose()
        {
            Clear();
            material = null;
        }
    }
}
