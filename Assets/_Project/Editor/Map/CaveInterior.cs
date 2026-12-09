using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Interior de la cueva (cueva-tierra18, Tamara: «sigue feo»). Las paredes y techos siguen chocando contra las cajas de
    /// <see cref="MapStructures"/> (colliders), pero ya no se dibujan: en su lugar va una cáscara de roca, un tubo de sección
    /// casi rectangular (superelipse) que sigue esas cajas, abollado con ruido y casi siempre hacia afuera, así la roca visible
    /// queda sobre el collider o detrás (nunca más de <see cref="MaxInward"/> adentro). Piso con relieve suave, peñascos y piedritas al
    /// pie de las paredes. Colores grises de poca saturación: el material de las piedras del mapa (StylizedRock) les pone la
    /// textura marrón con su mapa de normales. La luz cálida de la linterna se refuerza pintando más claros y tibios los vértices
    /// cercanos (sin luces nuevas: barato para el Quest). Todo en el espacio local de la estructura, con <c>f</c> = piso.
    /// </summary>
    public static class CaveInterior
    {
        // Huecos que dejan las cajas de MapStructures.Cave (caras interiores de los colliders).
        public const float ChamberHalfWidth = 3.2f, ChamberBack = -5.8f, ChamberCeiling = 3.3f;
        public const float CorridorHalfWidth = 1.2f, CorridorCeiling = 2.7f, CorridorFront = 3.3f;   // el tubo se mete en las rocas de la boca (z 3,0 a 4,4)
        /// <summary>La roca visible se mete a lo sumo esto hacia adentro del collider (m); el resto del abollado va hacia afuera.</summary>
        public const float MaxInward = 0.08f;
        public const float MaxOutward = 0.32f;
        private const int RingSegments = 16;
        private const float RingStep = 0.55f;

        private static readonly Color Wall = new Color(0.43f, 0.41f, 0.39f);
        private static readonly Color Floor = new Color(0.45f, 0.42f, 0.39f);
        private static readonly Color Moss = new Color(0.36f, 0.55f, 0.27f);

        /// <summary>Medio ancho del hueco a la altura z (camara atras, pasillo adelante desde z = 0).</summary>
        public static float HalfWidth(float z) => z < 0f ? ChamberHalfWidth : CorridorHalfWidth;

        /// <summary>Alto del techo (sobre el piso) a la altura z.</summary>
        public static float Ceiling(float z) => z < 0f ? ChamberCeiling : CorridorCeiling;

        /// <summary>Abollado de la pared (m, positivo = hacia afuera, dentro de la roca) para un ruido 0..1; en el pie nunca entra.</summary>
        public static float WallOffset(float noise01, bool foot)
        {
            float d = Mathf.Lerp(-MaxInward, MaxOutward, Mathf.Clamp01(noise01));
            return foot ? Mathf.Max(d, 0.04f) : d;
        }

        /// <summary>Arma todo el interior en <paramref name="b"/>. <paramref name="lantern"/> = linterna (luz cálida), local.</summary>
        public static void Build(LowPolyMesh b, float f, Vector3 lantern, int seed, IList<Vector2> keepClear)
        {
            Shell(b, f, lantern, seed);
            FloorSurface(b, f, lantern, seed, keepClear);
            Boulders(b, f, lantern, seed, keepClear);
        }

        // ---------------------------------------------------------------- cáscara

        private static void Shell(LowPolyMesh b, float f, Vector3 lantern, int seed)
        {
            var zs = new List<float>();
            for (float z = ChamberBack; z < -0.01f; z += RingStep) zs.Add(z);
            zs.Add(-0.001f);
            zs.Add(0f);   // anillo doble: la pared frontal de la camara (de 3,2 a 1,2 de medio ancho)
            for (float z = 0.5f; z < CorridorFront - 0.01f; z += RingStep) zs.Add(z);
            zs.Add(CorridorFront);

            var rings = new Vector3[zs.Count][];
            for (int r = 0; r < zs.Count; r++) rings[r] = Ring(zs[r], f, seed, zs[r]);
            for (int r = 0; r + 1 < rings.Length; r++)
                for (int k = 0; k < RingSegments; k++)
                {
                    Vector3 a = rings[r][k], c = rings[r][k + 1], d = rings[r + 1][k + 1], e = rings[r + 1][k];
                    float zc = (zs[r] + zs[r + 1]) * 0.5f;
                    Vector3 axis = new Vector3(0f, f + 1.4f, zc - 0.3f);
                    Face(b, a, c, d, axis, lantern, f, Wall, seed + r * 31 + k);
                    Face(b, a, d, e, axis, lantern, f, Wall, seed + r * 31 + k + 17);
                }
            // Fondo: abanico desde un centro hundido (la pared del fondo queda cóncava).
            Vector3[] back = rings[0];
            var center = new Vector3(0f, f + ChamberCeiling * 0.45f, ChamberBack - 0.4f);
            for (int k = 0; k < RingSegments; k++)
            {
                Vector3 axis = new Vector3(0f, f + 1.4f, ChamberBack + 2f);
                Face(b, back[k], back[k + 1], center, axis, lantern, f, Wall, seed + 900 + k);
            }
        }

        /// <summary>Anillo de la superelipse (exponente 4: casi rectangular con esquinas redondeadas) a la altura z, del piso derecho al izquierdo.</summary>
        private static Vector3[] Ring(float z, float f, int seed, float zNoise)
        {
            float w = HalfWidth(z), h = Ceiling(z) + 0.12f;
            var ring = new Vector3[RingSegments + 1];
            for (int k = 0; k <= RingSegments; k++)
            {
                float theta = Mathf.PI * k / RingSegments;
                float c = Mathf.Cos(theta), s = Mathf.Sin(theta);
                float x = w * Mathf.Sign(c) * Mathf.Sqrt(Mathf.Abs(c)), y = h * Mathf.Sqrt(Mathf.Abs(s));
                var n = new Vector2(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 1.5f) / w, Mathf.Pow(Mathf.Abs(s), 1.5f) / h).normalized;
                float arc = theta * (w + h) * 0.5f;
                float noise = ValleyShape.Fbm(arc * 0.55f + seed * 0.013f, zNoise * 0.55f + 3.1f, 3);
                bool foot = k == 0 || k == RingSegments;
                float d = WallOffset(noise, foot);
                ring[k] = new Vector3(x + n.x * d, f - 0.12f + y + n.y * d, z);
            }
            return ring;
        }

        // ---------------------------------------------------------------- piso

        private static void FloorSurface(LowPolyMesh b, float f, Vector3 lantern, int seed, IList<Vector2> keepClear)
        {
            const float sx = 0.55f, sz = 0.6f;
            int nx = Mathf.CeilToInt(ChamberHalfWidth * 2f / sx), nz = Mathf.CeilToInt((CorridorFront - ChamberBack) / sz);
            var y = new float[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j <= nz; j++)
                {
                    float x = -ChamberHalfWidth + i * sx, z = ChamberBack + j * sz;
                    y[i, j] = f + FloorBump(x, z, seed, keepClear);
                }
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    float x0 = -ChamberHalfWidth + i * sx, z0 = ChamberBack + j * sz;
                    float zc = z0 + sz * 0.5f;
                    if (Mathf.Abs(x0 + sx * 0.5f) > HalfWidth(zc) + 0.6f) continue;   // fuera del pasillo: debajo de la roca
                    var p00 = new Vector3(x0, y[i, j], z0);
                    var p10 = new Vector3(x0 + sx, y[i + 1, j], z0);
                    var p11 = new Vector3(x0 + sx, y[i + 1, j + 1], z0 + sz);
                    var p01 = new Vector3(x0, y[i, j + 1], z0 + sz);
                    Color tone = FloorTone(x0, zc, seed + i * 53 + j);
                    FaceUp(b, p00, p01, p11, Lit(tone, (p00 + p11) * 0.5f, lantern, f));
                    FaceUp(b, p00, p11, p10, Lit(tone, (p00 + p11) * 0.5f, lantern, f));
                }
        }

        /// <summary>Relieve del piso (m sobre el collider): ondas suaves de pocos cm y escombro junto a las paredes; plano cerca de los objetos.</summary>
        public static float FloorBump(float x, float z, int seed, IList<Vector2> keepClear)
        {
            float bump = 0.015f + 0.05f * ValleyShape.Smooth(0.35f, 0.8f, ValleyShape.Fbm(x * 0.7f + seed * 0.01f, z * 0.7f, 2));
            float wallDist = Mathf.Min(HalfWidth(z) - Mathf.Abs(x), z - ChamberBack);
            bump += 0.1f * (1f - ValleyShape.Smooth(0f, 0.7f, wallDist));
            if (keepClear != null)
                foreach (Vector2 p in keepClear)
                    bump = Mathf.Lerp(0.015f, bump, ValleyShape.Smooth(0.9f, 1.4f, Vector2.Distance(p, new Vector2(x, z))));
            return bump;
        }

        private static Color FloorTone(float x, float z, int seed)
        {
            Color c = LowPolyMesh.Jitter(Floor, 0.05f, seed);
            // Musgo en la boca, donde llega la luz de afuera.
            float moss = ValleyShape.Smooth(1.6f, 3f, z) * ValleyShape.Smooth(0.45f, 0.7f, ValleyShape.Fbm(x * 1.3f, z * 1.3f + 7f, 2));
            return Color.Lerp(c, Moss, moss);
        }

        // ---------------------------------------------------------------- peñascos y piedritas

        private static readonly Vector3[] BoulderSpots =
        {
            new Vector3(-1.6f, -5.75f, 0.42f), new Vector3(1.7f, -5.7f, 0.5f), new Vector3(-3.05f, -4.4f, 0.32f), new Vector3(3.05f, -2.6f, 0.38f),
            new Vector3(-3.05f, -1.2f, 0.28f), new Vector3(3f, -0.35f, 0.3f), new Vector3(-1.1f, 1.4f, 0.22f), new Vector3(1.1f, 2.4f, 0.26f),
            new Vector3(-1.05f, 2.8f, 0.18f),
        };

        private static void Boulders(LowPolyMesh b, float f, Vector3 lantern, int seed, IList<Vector2> keepClear)
        {
            for (int i = 0; i < BoulderSpots.Length; i++)
            {
                Vector3 s = BoulderSpots[i];
                Mesh rock = SpellSimulator.Output.RockSpell.BuildRock(seed * 7 + i * 7919);
                Vector3[] v = rock.vertices;
                int[] tri = rock.triangles;
                var m = Matrix4x4.TRS(new Vector3(s.x, f - s.z * 0.3f, s.y), Quaternion.Euler(0f, i * 67f, (i % 3 - 1) * 9f), Vector3.one * s.z);
                for (int k = 0; k < tri.Length; k += 3)
                {
                    Vector3 a = m.MultiplyPoint3x4(v[tri[k]]), c = m.MultiplyPoint3x4(v[tri[k + 1]]), d = m.MultiplyPoint3x4(v[tri[k + 2]]);
                    Vector3 centroid = (a + c + d) / 3f;
                    if (centroid.y < f - 0.02f) continue;   // lo enterrado no se dibuja
                    Color tone = LowPolyMesh.Jitter(Wall, 0.06f, seed + i * 97 + k);
                    if (centroid.y > f + s.z * 0.5f && s.y > 1.5f) tone = Color.Lerp(tone, Moss, 0.6f);   // musgo arriba, en la boca
                    Vector3 n = Vector3.Cross(c - a, d - a);
                    Vector3 outward = centroid - m.MultiplyPoint3x4(Vector3.zero);
                    if (Vector3.Dot(n, outward) < 0f) (c, d) = (d, c);
                    b.Tri(a, c, d, Lit(tone, centroid, lantern, f));
                }
                Object.DestroyImmediate(rock);
            }
            // Piedritas: octaedros chatos medio enterrados al pie de las paredes, lejos de los objetos.
            var rng = new System.Random(seed + 77);
            int placed = 0;
            for (int tries = 0; tries < 80 && placed < 18; tries++)
            {
                float z = Mathf.Lerp(ChamberBack + 0.2f, CorridorFront - 0.2f, (float)rng.NextDouble());
                float side = rng.Next(2) == 0 ? -1f : 1f;
                float x = side * (HalfWidth(z) - 0.15f - (float)rng.NextDouble() * 0.5f);
                bool clear = true;
                if (keepClear != null) foreach (Vector2 p in keepClear) if (Vector2.Distance(p, new Vector2(x, z)) < 1f) clear = false;
                if (!clear) continue;
                float r = 0.06f + (float)rng.NextDouble() * 0.08f;
                Pebble(b, new Vector3(x, f + 0.02f, z), r, rng, lantern, f);
                placed++;
            }
        }

        private static void Pebble(LowPolyMesh b, Vector3 at, float r, System.Random rng, Vector3 lantern, float f)
        {
            float J() => 0.75f + (float)rng.NextDouble() * 0.5f;
            var top = at + Vector3.up * r * 0.65f * J();
            var bottom = at - Vector3.up * r * 0.3f;
            float yaw = (float)rng.NextDouble() * Mathf.PI * 2f;
            var ring = new Vector3[4];
            for (int k = 0; k < 4; k++)
            {
                float a = yaw + k * Mathf.PI * 0.5f;
                ring[k] = at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r * J();
            }
            Color tone = Lit(LowPolyMesh.Jitter(Wall, 0.07f, (int)(at.x * 100f + at.z * 37f)), at, lantern, f);
            for (int k = 0; k < 4; k++)
            {
                Vector3 p = ring[k], q = ring[(k + 1) % 4];
                Oriented(b, p, q, top, (p + q + top) / 3f - at, tone);
                Oriented(b, p, q, bottom, (p + q + bottom) / 3f - at, tone);
            }
        }

        // ---------------------------------------------------------------- caras y luz

        /// <summary>Triangulo de pared mirando hacia el eje del hueco, con la luz de la linterna pintada en cada vértice.</summary>
        private static void Face(LowPolyMesh b, Vector3 a, Vector3 c, Vector3 d, Vector3 axis, Vector3 lantern, float f, Color baseTone, int seed)
        {
            Vector3 centroid = (a + c + d) / 3f;
            Vector3 n = Vector3.Cross(c - a, d - a);
            if (n.sqrMagnitude < 1e-10f) return;   // anillo doble: caras degeneradas
            if (Vector3.Dot(n, axis - centroid) < 0f) (c, d) = (d, c);
            Color tone = LowPolyMesh.Jitter(baseTone, 0.05f, seed);
            float ceiling = ValleyShape.Smooth(f + 1.8f, f + 3f, centroid.y);
            tone = Color.Lerp(tone, tone * 0.85f, ceiling);   // techo un poco más oscuro
            b.Tri(a, c, d, Lit(tone, a, lantern, f), Lit(tone, c, lantern, f), Lit(tone, d, lantern, f));
        }

        private static void FaceUp(LowPolyMesh b, Vector3 a, Vector3 c, Vector3 d, Color color) => Oriented(b, a, c, d, Vector3.up, color);

        private static void Oriented(LowPolyMesh b, Vector3 a, Vector3 c, Vector3 d, Vector3 want, Color color)
        {
            if (Vector3.Dot(Vector3.Cross(c - a, d - a), want) < 0f) (c, d) = (d, c);
            b.Tri(a, c, d, color);
        }

        /// <summary>
        /// Luz pintada: más claro y apenas tibio cerca de la linterna, más oscuro en los rincones lejanos y un poco más claro en la
        /// boca (luz de afuera). La saturación queda baja (&lt; 0,12) para que el shader siga poniendo piedra.
        /// </summary>
        public static Color Lit(Color tone, Vector3 p, Vector3 lantern, float f)
        {
            float d2 = (p - lantern).sqrMagnitude;
            float warm = Mathf.Exp(-d2 / (3.4f * 3.4f));
            float mouth = ValleyShape.Smooth(1f, 3f, p.z);
            float k = Mathf.Lerp(0.78f, 1.18f, warm) + 0.12f * mouth;
            var c = new Color(tone.r * k + 0.018f * warm, tone.g * k + 0.006f * warm, tone.b * k - 0.01f * warm, 1f);
            return c;
        }
    }
}
