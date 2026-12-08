using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Piezas de un FBX multi-pieza que comparten una cara en el mismo plano y mirando para el mismo lado (ambiente 7, cajas con
    /// caras negras en Quest). En <c>SM_Caja_40</c>/<c>80</c> la diagonal esta al ras de las tablas de su costado, las tablas del
    /// fondo al ras de los esquineros y los zunchos de hierro de la grande al ras de las tapas de los esquineros: dos triangulos de
    /// distinto color en el mismo plano se pelean la profundidad (z-fighting) y cada ojo ve ganar a uno distinto, a parches que
    /// cambian al mover la cabeza; la madera oscura de los esquineros y el hierro asoman como manchas casi negras. Es el problema de
    /// los escalones y barandas de KI-187 («caras compartidas de dos colores»), pero dentro del FBX.
    /// Una «pieza» aca es cada bloque cerrado: triangulos unidos por aristas compartidas. Un objeto del FBX puede traer varios (cada
    /// costado <c>P_Lado_*</c> son sus tablas y la diagonal). <see cref="Separate"/> agranda <see cref="Gap"/> el bloque mas chico de
    /// cada par hacia afuera de su centro, por eje: su cara queda apenas delante (la diagonal sobre las tablas, el zuncho sobre la
    /// madera) y lo que estaba metido sigue metido.
    /// </summary>
    public static class PieceOverlap
    {
        /// <summary>Cuanto asoma el bloque mas chico (m, en el espacio del FBX: los muebles vienen en metros).</summary>
        public const float Gap = 0.0015f;

        private const float PlaneTolerance = 1e-4f;   // dos caras a menos de 0,1 mm cuentan como el mismo plano
        private const float SameNormal = 0.999f;

        private struct Tri
        {
            public Vector3 A, B, C, N;
            public float D;
        }

        /// <summary>Un bloque cerrado: sus triangulos (parte del FBX y posicion en su arreglo de indices).</summary>
        private sealed class Block
        {
            public Vector3[] Vertices;
            public readonly List<(int part, int start)> Corners = new List<(int, int)>();
            public readonly List<Tri> Tris = new List<Tri>();
            public Bounds Bounds;
            public float Area;
        }

        /// <summary>
        /// Piezas del FBX (<see cref="WhaProps.LoadPieces(string)"/>) ya separadas, y malla guardada igual que
        /// <see cref="WhaProps.PiecesMesh"/> (color de vertice del FBX, id de detalle por material, mismo origen).
        /// </summary>
        public static Mesh PiecesMesh(string model, string name)
        {
            var parts = WhaProps.LoadPieces(model);
            Separate(parts);
            var b = new LowPolyMesh();
            foreach (var p in parts)
            {
                var v = p.Vertices;
                var t = p.Triangles;
                bool painted = p.VertexColors != null && p.VertexColors.Length == v.Length;
                for (int i = 0; i < t.Length; i += 3)
                {
                    Color color = painted ? p.VertexColors[t[i]] : p.Color;
                    color.a = 1f;
                    b.SetDetail(WhaProps.DetailFor(p.Material, color));
                    b.Tri(v[t[i]], v[t[i + 1]], v[t[i + 2]], color);
                }
            }
            b.ClearDetail();
            return MapBuilder.SaveMesh(b.Build(name));
        }

        /// <summary>Pares de triangulos de bloques distintos en el mismo plano, mirando para el mismo lado y encimados (z-fighting).</summary>
        public static int CountOverlaps(List<WhaProps.Part> parts)
        {
            var blocks = Blocks(parts);
            int n = 0;
            for (int i = 0; i < blocks.Count; i++)
                for (int j = i + 1; j < blocks.Count; j++)
                    n += Overlaps(blocks[i], blocks[j], true);
            return n;
        }

        /// <summary>
        /// Agranda <see cref="Gap"/> el bloque mas chico (por area) de cada par encimado, hasta que no quede ninguno (3 pasadas como
        /// mucho: si dos bloques chicos se agrandan juntos, en la pasada siguiente el menor asoma otra vez). Los vertices del bloque
        /// se duplican al final del arreglo de su objeto (asi no arrastra a otro bloque que comparta un vertice) y sus triangulos
        /// pasan a usarlos; el orden de los triangulos no cambia. Devuelve cuantas veces agrando un bloque.
        /// </summary>
        public static int Separate(List<WhaProps.Part> parts)
        {
            int grown = 0;
            for (int pass = 0; pass < 3; pass++)
            {
                var blocks = Blocks(parts);
                var grow = new HashSet<Block>();
                for (int i = 0; i < blocks.Count; i++)
                    for (int j = i + 1; j < blocks.Count; j++)
                        if (Overlaps(blocks[i], blocks[j], false) > 0)
                            grow.Add(blocks[i].Area <= blocks[j].Area ? blocks[i] : blocks[j]);
                if (grow.Count == 0) break;

                // Por objeto del FBX (arreglo de vertices compartido por sus submallas): vertices y colores nuevos al final.
                var verts = new Dictionary<Vector3[], List<Vector3>>();
                var added = new Dictionary<Vector3[], List<int>>();   // indice original de cada vertice agregado (para su color)
                var tris = new Dictionary<int, int[]>();
                foreach (var block in grow)
                {
                    if (!verts.TryGetValue(block.Vertices, out var list))
                    {
                        list = new List<Vector3>(block.Vertices);
                        verts.Add(block.Vertices, list);
                        added.Add(block.Vertices, new List<int>());
                    }
                    Vector3 c = block.Bounds.center;
                    var remap = new Dictionary<int, int>();
                    foreach (var (part, start) in block.Corners)
                    {
                        if (!tris.TryGetValue(part, out var t)) { t = (int[])parts[part].Triangles.Clone(); tris.Add(part, t); }
                        for (int k = start; k < start + 3; k++)
                        {
                            int old = t[k];
                            if (!remap.TryGetValue(old, out int fresh))
                            {
                                Vector3 v = block.Vertices[old];
                                list.Add(v + new Vector3(Away(v.x - c.x), Away(v.y - c.y), Away(v.z - c.z)) * Gap);
                                added[block.Vertices].Add(old);
                                fresh = list.Count - 1;
                                remap.Add(old, fresh);
                            }
                            t[k] = fresh;
                        }
                    }
                    grown++;
                }
                for (int pi = 0; pi < parts.Count; pi++)
                {
                    var p = parts[pi];
                    if (!verts.TryGetValue(p.Vertices, out var list)) continue;
                    if (p.VertexColors != null && p.VertexColors.Length == p.Vertices.Length)
                    {
                        var colors = new List<Color>(p.VertexColors);
                        foreach (int old in added[p.Vertices]) colors.Add(p.VertexColors[old]);
                        p.VertexColors = colors.ToArray();
                    }
                    if (tris.TryGetValue(pi, out var t)) p.Triangles = t;
                    parts[pi] = p;
                }
                // Todas las submallas de un objeto pasan al mismo arreglo nuevo (Blocks las agrupa por referencia).
                var arrays = new Dictionary<Vector3[], Vector3[]>();
                for (int pi = 0; pi < parts.Count; pi++)
                {
                    var p = parts[pi];
                    if (!verts.TryGetValue(p.Vertices, out var list)) continue;
                    if (!arrays.TryGetValue(p.Vertices, out var arr)) { arr = list.ToArray(); arrays.Add(p.Vertices, arr); }
                    p.Vertices = arr;
                    parts[pi] = p;
                }
            }
            return grown;
        }

        private static float Away(float d) => d > 1e-6f ? 1f : d < -1e-6f ? -1f : 0f;

        /// <summary>Bloques cerrados: por objeto del FBX, los triangulos unidos por aristas con las mismas dos posiciones.</summary>
        private static List<Block> Blocks(List<WhaProps.Part> parts)
        {
            var corners = new List<(int part, int start)>();
            var owner = new List<Vector3[]>();
            for (int pi = 0; pi < parts.Count; pi++)
                for (int i = 0; i + 2 < parts[pi].Triangles.Length; i += 3) { corners.Add((pi, i)); owner.Add(parts[pi].Vertices); }

            var parent = new int[corners.Count];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int Find(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
            var edges = new Dictionary<(Vector3[], Vector3Int, Vector3Int), int>();
            for (int ti = 0; ti < corners.Count; ti++)
            {
                var (pi, s) = corners[ti];
                var v = parts[pi].Vertices;
                var t = parts[pi].Triangles;
                for (int k = 0; k < 3; k++)
                {
                    Vector3Int a = Key(v[t[s + k]]), b = Key(v[t[s + (k + 1) % 3]]);
                    var e = Less(a, b) ? (v, a, b) : (v, b, a);
                    if (edges.TryGetValue(e, out int other)) parent[Find(ti)] = Find(other);
                    else edges.Add(e, ti);
                }
            }

            var byRoot = new Dictionary<int, Block>();
            var list = new List<Block>();
            for (int ti = 0; ti < corners.Count; ti++)
            {
                var (pi, s) = corners[ti];
                var v = parts[pi].Vertices;
                var t = parts[pi].Triangles;
                Vector3 a = v[t[s]], b = v[t[s + 1]], c = v[t[s + 2]];
                Vector3 cross = Vector3.Cross(b - a, c - a);
                float area = cross.magnitude * 0.5f;
                int root = Find(ti);
                if (!byRoot.TryGetValue(root, out var block))
                {
                    block = new Block { Vertices = v, Bounds = new Bounds(a, Vector3.zero) };
                    byRoot.Add(root, block);
                    list.Add(block);
                }
                block.Corners.Add((pi, s));
                block.Bounds.Encapsulate(a);
                block.Bounds.Encapsulate(b);
                block.Bounds.Encapsulate(c);
                if (area < 1e-10f) continue;
                Vector3 n = cross.normalized;
                block.Area += area;
                block.Tris.Add(new Tri { A = a, B = b, C = c, N = n, D = Vector3.Dot(n, a) });
            }
            return list;
        }

        /// <summary>Posicion redondeada a 0,01 mm (los vertices que el FBX duplica por cara coinciden exactos o casi).</summary>
        private static Vector3Int Key(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 1e5f), Mathf.RoundToInt(p.y * 1e5f), Mathf.RoundToInt(p.z * 1e5f));

        private static bool Less(Vector3Int a, Vector3Int b) => a.x != b.x ? a.x < b.x : a.y != b.y ? a.y < b.y : a.z < b.z;

        /// <summary>Pares encimados entre dos bloques (con <paramref name="countAll"/> false corta en el primero).</summary>
        private static int Overlaps(Block p, Block q, bool countAll)
        {
            var bp = p.Bounds;
            bp.Expand(PlaneTolerance * 4f);
            if (!bp.Intersects(q.Bounds)) return 0;
            int n = 0;
            foreach (var s in p.Tris)
                foreach (var t in q.Tris)
                {
                    if (Vector3.Dot(s.N, t.N) < SameNormal || Mathf.Abs(s.D - t.D) > PlaneTolerance) continue;
                    if (!Encimados(s, t) && !Encimados(t, s)) continue;
                    if (!countAll) return 1;
                    n++;
                }
            return n;
        }

        /// <summary>Algun punto interior de <paramref name="s"/> cae adentro de <paramref name="t"/> (mismo plano).</summary>
        private static bool Encimados(in Tri s, in Tri t)
        {
            for (int k = 0; k < Samples.Length; k++)
            {
                Vector3 w = Samples[k];
                if (Inside(s.A * w.x + s.B * w.y + s.C * w.z, t)) return true;
            }
            return false;
        }

        private static readonly Vector3[] Samples =
        {
            new Vector3(1f / 3f, 1f / 3f, 1f / 3f),
            new Vector3(0.8f, 0.1f, 0.1f), new Vector3(0.1f, 0.8f, 0.1f), new Vector3(0.1f, 0.1f, 0.8f),
            new Vector3(0.45f, 0.45f, 0.1f), new Vector3(0.1f, 0.45f, 0.45f), new Vector3(0.45f, 0.1f, 0.45f),
        };

        /// <summary>El punto (ya en el plano de t) esta estrictamente adentro de t (los bordes compartidos no cuentan).</summary>
        private static bool Inside(Vector3 p, in Tri t)
        {
            const float eps = 1e-7f;
            return Vector3.Dot(Vector3.Cross(t.B - t.A, p - t.A), t.N) > eps
                && Vector3.Dot(Vector3.Cross(t.C - t.B, p - t.B), t.N) > eps
                && Vector3.Dot(Vector3.Cross(t.A - t.C, p - t.C), t.N) > eps;
        }
    }
}
