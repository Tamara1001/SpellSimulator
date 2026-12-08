using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Corta una malla de tela en filas horizontales (planos y = k · step en el espacio del objeto) para que flamee entera
    /// (ambiente 5). El shader (StylizedLit, ApplyClothOS) desplaza la tela con una curva lineal por tramos entre esas mismas
    /// filas: con la malla cortada ahi, cada triangulo queda dentro de una fila y su superficie sigue exacto la curva. Asi la
    /// tela y lo que lleva encima (emblema, franjas, el Glow del estandarte) se mueven juntos, sin despegarse. Antes la tela era
    /// una caja con vertices solo en las esquinas (se movia como una plancha rigida) y los adornos, con vertices en el medio,
    /// seguian la onda de verdad: parecian flamear a otro ritmo.
    /// Copia todos los atributos (normal, tangent = normal del contorno de tinta, color, UV0/UV2/UV3) interpolados en los cortes.
    /// </summary>
    public static class ClothSlicer
    {
        /// <summary>Tolerancia (m) para considerar que un vertice ya esta sobre una fila (no se vuelve a cortar).</summary>
        private const float Epsilon = 1e-4f;

        private struct V
        {
            public Vector3 P, N;
            public Vector4 T, Uv0, Uv2, Uv3;
            public Color C;

            public static V Lerp(V a, V b, float k)
            {
                var t = Vector4.Lerp(a.T, b.T, k);
                var tn = new Vector3(t.x, t.y, t.z);
                if (tn.sqrMagnitude > 1e-12f) tn.Normalize();
                return new V
                {
                    P = Vector3.Lerp(a.P, b.P, k),
                    N = Vector3.Lerp(a.N, b.N, k).normalized,
                    T = new Vector4(tn.x, tn.y, tn.z, a.T.w),
                    Uv0 = Vector4.Lerp(a.Uv0, b.Uv0, k),
                    Uv2 = Vector4.Lerp(a.Uv2, b.Uv2, k),
                    Uv3 = Vector4.Lerp(a.Uv3, b.Uv3, k),
                    C = Color.Lerp(a.C, b.C, k),
                };
            }
        }

        /// <summary>Fila (indice entero) que contiene la altura <paramref name="y"/>; los bordes cuentan para las dos filas.</summary>
        public static int Row(float y, float step) => Mathf.FloorToInt(y / step);

        /// <summary>True si ningun triangulo cruza una fila (ya cortada; cortarla de nuevo no cambia nada).</summary>
        public static bool IsSliced(Mesh mesh, float step)
        {
            var p = mesh.vertices;
            var t = mesh.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                float lo = Mathf.Min(p[t[i]].y, Mathf.Min(p[t[i + 1]].y, p[t[i + 2]].y));
                float hi = Mathf.Max(p[t[i]].y, Mathf.Max(p[t[i + 1]].y, p[t[i + 2]].y));
                if (FirstCut(lo, hi, step, out _)) return false;
            }
            return true;
        }

        /// <summary>Primer plano de fila estrictamente dentro de (lo, hi), con margen <see cref="Epsilon"/>.</summary>
        private static bool FirstCut(float lo, float hi, float step, out float cut)
        {
            cut = Mathf.Ceil((lo + Epsilon) / step) * step;
            return cut < hi - Epsilon;
        }

        /// <summary>
        /// Malla nueva (mismo nombre, mismas submallas y vueltas) con cada triangulo cortado en las filas y = k · step. Los
        /// vertices no se comparten (las telas son de normales planas). No toca <paramref name="source"/>.
        /// </summary>
        public static Mesh Slice(Mesh source, float step)
        {
            var pos = source.vertices;
            var nor = source.normals;
            var tan = source.tangents;
            var col = source.colors;
            var uv0 = new List<Vector4>(); source.GetUVs(0, uv0);
            var uv2 = new List<Vector4>(); source.GetUVs(2, uv2);
            var uv3 = new List<Vector4>(); source.GetUVs(3, uv3);
            bool hasN = nor.Length == pos.Length, hasT = tan.Length == pos.Length, hasC = col.Length == pos.Length;
            bool has0 = uv0.Count == pos.Length, has2 = uv2.Count == pos.Length, has3 = uv3.Count == pos.Length;

            V Get(int i) => new V
            {
                P = pos[i],
                N = hasN ? nor[i] : Vector3.forward,
                T = hasT ? tan[i] : Vector4.zero,
                C = hasC ? col[i] : Color.white,
                Uv0 = has0 ? uv0[i] : Vector4.zero,
                Uv2 = has2 ? uv2[i] : Vector4.zero,
                Uv3 = has3 ? uv3[i] : Vector4.zero,
            };

            var outV = new List<V>();
            var subTris = new List<List<int>>();
            var poly = new List<V>(8);
            for (int s = 0; s < source.subMeshCount; s++)
            {
                var tris = new List<int>();
                var t = source.GetTriangles(s);
                for (int i = 0; i < t.Length; i += 3)
                {
                    poly.Clear();
                    poly.Add(Get(t[i])); poly.Add(Get(t[i + 1])); poly.Add(Get(t[i + 2]));
                    Emit(poly, step, outV, tris);
                }
                subTris.Add(tris);
            }

            var mesh = new Mesh { name = source.name };
            if (outV.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            var vp = new Vector3[outV.Count];
            for (int i = 0; i < vp.Length; i++) vp[i] = outV[i].P;
            mesh.vertices = vp;
            if (hasN) { var a = new Vector3[outV.Count]; for (int i = 0; i < a.Length; i++) a[i] = outV[i].N; mesh.normals = a; }
            if (hasT) { var a = new Vector4[outV.Count]; for (int i = 0; i < a.Length; i++) a[i] = outV[i].T; mesh.tangents = a; }
            if (hasC) { var a = new Color[outV.Count]; for (int i = 0; i < a.Length; i++) a[i] = outV[i].C; mesh.colors = a; }
            if (has0) { var a = new List<Vector4>(outV.Count); foreach (var v in outV) a.Add(v.Uv0); mesh.SetUVs(0, a); }
            if (has2) { var a = new List<Vector4>(outV.Count); foreach (var v in outV) a.Add(v.Uv2); mesh.SetUVs(2, a); }
            if (has3) { var a = new List<Vector4>(outV.Count); foreach (var v in outV) a.Add(v.Uv3); mesh.SetUVs(3, a); }
            mesh.subMeshCount = subTris.Count;
            for (int s = 0; s < subTris.Count; s++) mesh.SetTriangles(subTris[s], s);
            if (!hasN) mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Corta el poligono convexo en el primer plano de fila que lo cruza y sigue con cada mitad; si no cruza ninguno, lo triangula en abanico.</summary>
        private static void Emit(List<V> poly, float step, List<V> outV, List<int> tris)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var v in poly) { lo = Mathf.Min(lo, v.P.y); hi = Mathf.Max(hi, v.P.y); }
            if (!FirstCut(lo, hi, step, out float cut))
            {
                int b = outV.Count;
                outV.AddRange(poly);
                for (int k = 1; k + 1 < poly.Count; k++) { tris.Add(b); tris.Add(b + k); tris.Add(b + k + 1); }
                return;
            }
            var below = new List<V>(poly.Count + 2);
            var above = new List<V>(poly.Count + 2);
            for (int i = 0; i < poly.Count; i++)
            {
                V a = poly[i], c = poly[(i + 1) % poly.Count];
                bool aBelow = a.P.y <= cut, cBelow = c.P.y <= cut;
                if (aBelow) below.Add(a); else above.Add(a);
                if (aBelow != cBelow)
                {
                    V x = V.Lerp(a, c, (cut - a.P.y) / (c.P.y - a.P.y));
                    x.P.y = cut;
                    below.Add(x);
                    above.Add(x);
                }
            }
            if (below.Count >= 3) Emit(below, step, outV, tris);
            if (above.Count >= 3) Emit(above, step, outV, tris);
        }
    }
}
