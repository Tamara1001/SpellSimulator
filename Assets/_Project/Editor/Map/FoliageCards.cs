using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Follaje de tarjetas con textura (estilo anime): planos con racimos de hojas pintados (atlas con fondo transparente),
    /// repartidos con huecos entre racimos, y flores como planos casi horizontales vistos desde arriba. Las copas llevan
    /// normales de esfera (mezcladas con las de cada racimo) para que el sombreado toon pinte un volumen suave y no cada plano
    /// suelto. El alfa del color de vertice elige la celda de erosion (polvo) de cada tarjeta. Material: StylizedFoliage.
    /// </summary>
    public static class FoliageCards
    {
        /// <summary>Margen dentro de cada celda del atlas para que el mipmap no tome la celda vecina.</summary>
        private const float CellInset = 0.012f;
        /// <summary>Cuanto de la normal sale de la esfera de toda la copa (el resto, del racimo propio).</summary>
        private const float CrownNormalWeight = 0.6f;

        /// <summary>Forma de una copa de tarjetas.</summary>
        public struct CrownShape
        {
            /// <summary>Tarjetas por racimo.</summary>
            public int CardsPerBlob;
            /// <summary>Lado de cada tarjeta (x radio del racimo).</summary>
            public float CardScale;
            /// <summary>Distancia de las tarjetas al centro del racimo (x radio): mas alto = racimo mas hueco.</summary>
            public float Shell;
            /// <summary>Achatamiento vertical de cada racimo.</summary>
            public float Squash;

            public static CrownShape Default => new CrownShape { CardsPerBlob = 8, CardScale = 1.35f, Shell = 0.5f, Squash = TreeBuilder.OakCrownSquash };
        }

        /// <summary>
        /// Racimos repartidos sobre un elipsoide de copa (radio horizontal <paramref name="radius"/>, alto
        /// <paramref name="height"/>, centro a <paramref name="centerY"/>), separados entre si para que queden huecos.
        /// Uno va arriba al centro; el resto en el casco, con mas peso hacia arriba y los costados (copa de paraguas).
        /// </summary>
        public static Vector4[] ScatterCrown(int seed, int count, float radius, float height, float centerY, float blobRadius, float minGap = 0.9f)
        {
            var rng = new System.Random(seed);
            var blobs = new List<Vector4> { new Vector4(0f, centerY + height * 0.55f, 0f, blobRadius * 1.1f) };
            float minDistance = blobRadius * minGap * 2f;
            for (int tries = 0; tries < count * 60 && blobs.Count < count; tries++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float y = Mathf.Lerp(-0.45f, 1f, Mathf.Sqrt((float)rng.NextDouble())); // mas racimos arriba que abajo
                float ring = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)) * Mathf.Lerp(0.7f, 1f, (float)rng.NextDouble());
                var p = new Vector3(Mathf.Cos(a) * ring * radius, centerY + y * height, Mathf.Sin(a) * ring * radius);
                bool free = true;
                foreach (var b in blobs)
                    if (Vector3.Distance(p, new Vector3(b.x, b.y, b.z)) < minDistance) { free = false; break; }
                if (!free) continue;
                float r = blobRadius * Mathf.Lerp(0.8f, 1.15f, (float)rng.NextDouble());
                blobs.Add(new Vector4(p.x, p.y, p.z, r));
            }
            return blobs.ToArray();
        }

        /// <summary>
        /// Une racimos sueltos a un nucleo: cada racimo de <paramref name="outer"/> tiene que tocar (solaparse con) el nucleo o
        /// un racimo ya unido; si queda flotando se lo acerca al unido mas cercano hasta solaparse en <paramref name="overlap"/>
        /// x la suma de radios. Devuelve nucleo + exteriores (el nucleo primero).
        /// </summary>
        public static Vector4[] ConnectCrown(Vector4[] core, Vector4[] outer, float overlap = 0.8f)
        {
            var result = new List<Vector4>(core);
            var pending = new List<Vector4>(outer);
            Vector3 coreCenter = Vector3.zero;
            foreach (var c in core) coreCenter += (Vector3)c;
            coreCenter /= Mathf.Max(1, core.Length);
            // Primero los mas cercanos al nucleo: los de afuera se cuelgan de ellos.
            pending.Sort((a, b) => Vector3.Distance(a, coreCenter).CompareTo(Vector3.Distance(b, coreCenter)));
            foreach (var blob in pending)
            {
                Vector3 p = blob;
                int nearest = 0;
                float best = float.MaxValue;
                for (int i = 0; i < result.Count; i++)
                {
                    float gap = Vector3.Distance(p, result[i]) - (blob.w + result[i].w);
                    if (gap < best) { best = gap; nearest = i; }
                }
                Vector3 anchor = result[nearest];
                float reach = (blob.w + result[nearest].w) * overlap;
                if (Vector3.Distance(p, anchor) > reach) p = anchor + (p - anchor).normalized * reach;
                result.Add(new Vector4(p.x, p.y, p.z, blob.w));
            }
            return result.ToArray();
        }

        /// <summary>True si todos los racimos forman un solo grupo de solapes (ninguno flota suelto).</summary>
        public static bool IsConnected(Vector4[] blobs)
        {
            if (blobs.Length == 0) return true;
            var linked = new bool[blobs.Length];
            var stack = new Stack<int>();
            linked[0] = true;
            stack.Push(0);
            while (stack.Count > 0)
            {
                int a = stack.Pop();
                for (int b = 0; b < blobs.Length; b++)
                {
                    if (linked[b] || Vector3.Distance(blobs[a], blobs[b]) > blobs[a].w + blobs[b].w) continue;
                    linked[b] = true;
                    stack.Push(b);
                }
            }
            foreach (bool l in linked) if (!l) return false;
            return true;
        }

        /// <summary>
        /// Hojas sueltas (atlas de hojas desperdigadas) que cosen los racimos: <paramref name="perBlob"/> tarjetas alrededor
        /// del borde de cada racimo y, para cada racimo exterior (indice >= <paramref name="coreCount"/>), dos en el medio del
        /// camino al racimo mas cercano. Miran hacia afuera de la copa; normales de esfera como el resto.
        /// </summary>
        public static Mesh BuildLooseCards(Vector4[] blobs, int coreCount, int seed, string name, int perBlob = 3,
            float cardSize = 1.2f, int atlasColumns = 2, float squash = 0.8f)
        {
            var rng = new System.Random(seed);
            var b = new Builder();
            Vector3 crown = Vector3.zero;
            foreach (var blob in blobs) crown += (Vector3)blob;
            crown /= Mathf.Max(1, blobs.Length);
            System.Func<Vector3, Vector3> normal = p => Ellipsoid(p - crown, squash);

            void Loose(Vector3 pos, Vector3 outward)
            {
                Vector3 facing = (outward + RandomUnit(rng) * 0.6f).normalized;
                float half = cardSize * 0.5f * Mathf.Lerp(0.8f, 1.15f, (float)rng.NextDouble());
                float erodeCell = (rng.Next(4) + 0.5f) / 4f;
                b.AddCard(pos, facing, half, (float)rng.NextDouble() * 360f, rng.Next(atlasColumns * atlasColumns), atlasColumns,
                    new Color(1f, 1f, 1f, erodeCell), normal);
            }

            for (int i = 0; i < blobs.Length; i++)
            {
                Vector3 c = blobs[i];
                for (int k = 0; k < perBlob; k++)
                {
                    Vector3 dir = RandomUnit(rng);
                    if (dir.y < 0f) dir.y *= -0.5f; // mas hacia arriba y los costados
                    Vector3 pos = c + Vector3.Scale(dir.normalized, new Vector3(1f, squash, 1f)) * blobs[i].w * Mathf.Lerp(0.8f, 1.05f, (float)rng.NextDouble());
                    Loose(pos, (pos - crown).normalized);
                }
                if (i < coreCount) continue;
                int nearest = -1;
                float best = float.MaxValue;
                for (int j = 0; j < blobs.Length; j++)
                {
                    if (j == i) continue;
                    float d = Vector3.Distance(c, blobs[j]);
                    if (d < best) { best = d; nearest = j; }
                }
                if (nearest < 0) continue;
                for (int k = 0; k < 2; k++)
                {
                    Vector3 pos = Vector3.Lerp(c, blobs[nearest], 0.35f + 0.3f * k) + RandomUnit(rng) * 0.25f;
                    Loose(pos, (pos - crown).normalized);
                }
            }
            return b.ToMesh(name);
        }

        /// <summary>Copa de tarjetas sobre los racimos <paramref name="blobs"/> (xyz centro, w radio).</summary>
        public static Mesh BuildCrown(Vector4[] blobs, int seed, string name, CrownShape shape, int atlasColumns = 2)
        {
            var b = new Builder();
            AddCrown(b, blobs, seed, shape, atlasColumns, Vector3.zero);
            return b.ToMesh(name);
        }

        /// <summary>Atajo con la forma por defecto (la copa compacta de la primera prueba).</summary>
        public static Mesh BuildCrown(Vector4[] blobs, int seed, string name, int cardsPerBlob = 8, float cardScale = 1.35f, int atlasColumns = 2)
        {
            var shape = CrownShape.Default;
            shape.CardsPerBlob = cardsPerBlob;
            shape.CardScale = cardScale;
            return BuildCrown(blobs, seed, name, shape, atlasColumns);
        }

        private static void AddCrown(Builder b, Vector4[] blobs, int seed, CrownShape shape, int atlasColumns, Vector3 offset)
        {
            var rng = new System.Random(seed);
            Vector3 crown = Vector3.zero;
            foreach (var blob in blobs) crown += new Vector3(blob.x, blob.y, blob.z);
            crown = crown / Mathf.Max(1, blobs.Length) + offset;
            float squash = shape.Squash;
            for (int i = 0; i < blobs.Length; i++)
            {
                var center = new Vector3(blobs[i].x, blobs[i].y, blobs[i].z) + offset;
                float r = blobs[i].w;
                float spin = (float)rng.NextDouble() * Mathf.PI * 2f;
                for (int k = 0; k < shape.CardsPerBlob; k++)
                {
                    Vector3 dir = Fibonacci(k, shape.CardsPerBlob, spin);
                    if (dir.y < -0.4f) dir = new Vector3(dir.x, dir.y * 0.5f, dir.z).normalized; // menos tarjetas mirando al piso
                    Vector3 pos = center + Vector3.Scale(dir, new Vector3(r, r * squash, r) * shape.Shell);
                    Vector3 facing = (dir + RandomUnit(rng) * 0.45f).normalized;
                    float half = r * shape.CardScale * 0.5f * Mathf.Lerp(0.85f, 1.1f, (float)rng.NextDouble());
                    float roll = (float)rng.NextDouble() * 360f;
                    int cell = rng.Next(atlasColumns * atlasColumns);
                    float tint = Mathf.Lerp(0.92f, 1.04f, (float)rng.NextDouble());
                    float erodeCell = (rng.Next(4) + 0.5f) / 4f;
                    b.AddCard(pos, facing, half, roll, cell, atlasColumns, new Color(tint, tint, tint, erodeCell),
                        p => Vector3.Lerp(Ellipsoid(p - center, squash), Ellipsoid(p - crown, squash), CrownNormalWeight).normalized);
                }
            }
        }

        /// <summary>
        /// Cuerpo de arbusto: esfera achatada con UVs que repiten el patron de hojas (<paramref name="repeats"/> vueltas), la
        /// base un poco enterrada. Normales de esfera.
        /// </summary>
        public static Mesh BuildBushBody(float radius, float squash, float repeats, string name, int rings = 8, int segments = 14)
        {
            var b = new Builder();
            float sink = radius * squash * 0.25f;
            for (int ring = 0; ring <= rings; ring++)
            {
                float v = ring / (float)rings;
                float phi = Mathf.Lerp(0f, Mathf.PI, v);
                for (int seg = 0; seg <= segments; seg++)
                {
                    float u = seg / (float)segments;
                    float theta = u * Mathf.PI * 2f;
                    var n = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                    var p = new Vector3(n.x * radius, n.y * radius * squash + radius * squash - sink, n.z * radius);
                    b.Vertex(p, Ellipsoid(new Vector3(n.x, n.y * squash, n.z), squash), new Vector2(u * repeats, (1f - v) * repeats * 0.5f), new Color(1f, 1f, 1f, 0f));
                }
            }
            int stride = segments + 1;
            for (int ring = 0; ring < rings; ring++)
            for (int seg = 0; seg < segments; seg++)
            {
                int a = ring * stride + seg, c = a + stride;
                b.Triangle(a, a + 1, c + 1);
                b.Triangle(a, c + 1, c);
            }
            return b.ToMesh(name);
        }

        /// <summary>Tarjetas de hojas que sobresalen del cuerpo del arbusto (mismo centro y radio que BuildBushBody).</summary>
        public static Mesh BuildBushCards(float radius, float squash, int cards, int seed, string name, int atlasColumns = 2)
        {
            float sink = radius * squash * 0.25f;
            var blob = new Vector4(0f, radius * squash - sink, 0f, radius);
            var shape = new CrownShape { CardsPerBlob = cards, CardScale = 0.85f, Shell = 1.0f, Squash = squash };
            return BuildCrown(new[] { blob }, seed, name, shape, atlasColumns);
        }

        /// <summary>Puntos para flores sobre la mitad de arriba de un arbusto (espacio local, como BuildBushBody).</summary>
        public static List<Vector3> BushFlowerHeads(float radius, float squash, int count, int seed)
        {
            var rng = new System.Random(seed);
            float sink = radius * squash * 0.25f;
            var heads = new List<Vector3>(count);
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Fibonacci(i, count * 3, (float)rng.NextDouble() * 6.28f); // solo el casquete de arriba (k < n/3)
                var surface = new Vector3(dir.x * radius, dir.y * radius * squash + radius * squash - sink, dir.z * radius);
                heads.Add(surface + Ellipsoid(new Vector3(dir.x, dir.y * squash, dir.z), squash) * 0.07f); // apenas afuera de las hojas
            }
            return heads;
        }

        /// <summary>
        /// Flores dibujadas desde arriba: un plano casi horizontal por flor en cada punto de <paramref name="heads"/>, con
        /// giro, inclinacion y tamaño al azar. <paramref name="cells"/> = celdas del atlas permitidas (grupo de color; null =
        /// todas). Normal hacia arriba (se iluminan como el pasto).
        /// </summary>
        public static Mesh BuildFlowerPatch(IList<Vector3> heads, int seed, string name, int atlasColumns = 4,
            float minSize = 0.16f, float maxSize = 0.28f, float maxTiltDegrees = 22f, int[] cells = null, IList<int[]> groups = null)
        {
            var rng = new System.Random(seed);
            var b = new Builder();
            for (int i = 0; i < heads.Count; i++)
            {
                float tilt = (float)rng.NextDouble() * maxTiltDegrees;
                float yaw = (float)rng.NextDouble() * 360f;
                Vector3 facing = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(tilt, 0f, 0f) * Vector3.up;
                float half = Mathf.Lerp(minSize, maxSize, (float)rng.NextDouble()) * 0.5f;
                int[] allowed = groups != null ? groups[i] : cells;
                int cell = allowed != null && allowed.Length > 0 ? allowed[rng.Next(allowed.Length)] : rng.Next(atlasColumns * atlasColumns);
                b.AddCard(heads[i], facing, half, (float)rng.NextDouble() * 360f, cell, atlasColumns, Color.white, _ => Vector3.up);
            }
            return b.ToMesh(name);
        }

        /// <summary>Punto k de n repartido parejo sobre la esfera (espiral de Fibonacci), girado <paramref name="spin"/> en Y.</summary>
        public static Vector3 Fibonacci(int k, int n, float spin)
        {
            float y = 1f - 2f * (k + 0.5f) / n;
            float radius = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            float a = k * 2.39996323f + spin;
            return new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);
        }

        private static Vector3 Ellipsoid(Vector3 offset, float squash)
        {
            var v = new Vector3(offset.x, offset.y / Mathf.Max(squash, 0.01f), offset.z);
            return v.sqrMagnitude > 1e-8f ? v.normalized : Vector3.up;
        }

        private static Vector3 RandomUnit(System.Random rng)
        {
            var v = new Vector3((float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 2f - 1f);
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.up;
        }

        private sealed class Builder
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector3> normals = new List<Vector3>();
            private readonly List<Vector2> uvs = new List<Vector2>();
            private readonly List<Color> colors = new List<Color>();
            private readonly List<int> triangles = new List<int>();

            public void Vertex(Vector3 p, Vector3 n, Vector2 uv, Color c)
            {
                vertices.Add(p); normals.Add(n); uvs.Add(uv); colors.Add(c);
            }

            public void Triangle(int a, int b, int c)
            {
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
            }

            public void AddCard(Vector3 pos, Vector3 facing, float half, float rollDegrees, int cell, int columns, Color color,
                System.Func<Vector3, Vector3> normalAt)
            {
                Vector3 reference = Mathf.Abs(facing.y) > 0.95f ? Vector3.forward : Vector3.up;
                Vector3 right = Vector3.Cross(reference, facing).normalized;
                Vector3 up = Vector3.Cross(facing, right);
                var roll = Quaternion.AngleAxis(rollDegrees, facing);
                right = roll * right * half;
                up = roll * up * half;

                float size = 1f / columns;
                float u0 = (cell % columns) * size + CellInset, v0 = (cell / columns) * size + CellInset;
                float u1 = u0 + size - CellInset * 2f, v1 = v0 + size - CellInset * 2f;

                int start = vertices.Count;
                Vector3[] corners = { pos - right - up, pos + right - up, pos + right + up, pos - right + up };
                Vector2[] cornerUv = { new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1) };
                for (int c = 0; c < 4; c++) Vertex(corners[c], normalAt(corners[c]), cornerUv[c], color);
                Triangle(start, start + 2, start + 1);
                Triangle(start, start + 3, start + 2);
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
