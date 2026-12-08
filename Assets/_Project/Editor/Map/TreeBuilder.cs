using UnityEngine;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Arboles low-poly del valle (Docs/Arte/propuesta_arboles.md, opcion A): pino, roble y abedul, 3 variantes cada uno.
    /// Cada malla tiene dos submallas: 0 = tronco y ramas, 1 = copa (para que FISICAS pueda tratar la copa aparte). El
    /// GameObject, el collider y el perfil inflamable siguen iguales que con los pinos de antes.
    /// </summary>
    public static class TreeBuilder
    {
        public enum Species { Pine, Oak, Birch }

        public const int Variants = 3;

        // Elegir especie: pinos hacia las montañas, abedules cerca del agua y robles en manchones del valle.
        private const float MountainPineRadius = 66f;
        private const float BirchRiverDistance = 16f, BirchLakeFactor = 2.4f;
        private const float OakNoiseScale = 0.035f, OakNoiseThreshold = 0.47f;

        private static readonly Color PineTrunk = new Color(0.42f, 0.27f, 0.18f);
        private static readonly Color OakTrunk = new Color(0.36f, 0.24f, 0.16f);
        private static readonly Color BirchBark = new Color(0.88f, 0.85f, 0.78f);
        private static readonly Color BirchMark = new Color(0.22f, 0.2f, 0.19f);
        private static readonly Color[] PineGreens = { new Color(0.16f, 0.42f, 0.24f), new Color(0.2f, 0.5f, 0.27f), new Color(0.13f, 0.36f, 0.22f) };
        private static readonly Color[] OakGreens = { new Color(0.27f, 0.5f, 0.2f), new Color(0.33f, 0.56f, 0.22f), new Color(0.22f, 0.44f, 0.19f) };
        private static readonly Color[] BirchGreens = { new Color(0.4f, 0.58f, 0.25f), new Color(0.46f, 0.62f, 0.27f), new Color(0.36f, 0.54f, 0.23f) };

        /// <summary>Especie segun el lugar (determinista, sin consumir el rng del mapa: las rocas no se mueven).</summary>
        public static Species SpeciesAt(float x, float z)
        {
            if (new Vector2(x, z).magnitude > MountainPineRadius) return Species.Pine;
            if (ValleyShape.RiverDistance(x, z) < BirchRiverDistance || ValleyShape.LakeFactor(x, z) < BirchLakeFactor) return Species.Birch;
            return ValleyShape.Fbm(x * OakNoiseScale + 7f, z * OakNoiseScale - 3f, 2) > OakNoiseThreshold ? Species.Oak : Species.Pine;
        }

        /// <summary>Variante segun el lugar (determinista).</summary>
        public static int VariantAt(float x, float z) =>
            Mathf.Abs(Mathf.FloorToInt(x * 7.31f) * 73856093 ^ Mathf.FloorToInt(z * 5.17f) * 19349663) % Variants;

        /// <summary>Capsula del tronco (radio, alto) por especie, en metros a escala 1.</summary>
        public static Vector2 TrunkCapsule(Species s) => s switch
        {
            Species.Oak => new Vector2(0.4f, 3.2f),
            Species.Birch => new Vector2(0.22f, 3.2f),
            _ => new Vector2(0.35f, 4f),
        };

        public static string Name(Species s) => s switch { Species.Oak => "Oak", Species.Birch => "Birch", _ => "Pine" };

        public static LowPolyMesh Build(Species s, int variant)
        {
            variant = Mathf.Abs(variant) % Variants;
            var b = new LowPolyMesh();
            switch (s)
            {
                case Species.Oak: Oak(b, variant); break;
                case Species.Birch: Birch(b, variant); break;
                default: Pine(b, variant); break;
            }
            return b;
        }

        private static void Pine(LowPolyMesh b, int variant)
        {
            b.Frustum(Matrix4x4.identity, 0.28f, 0.2f, 0f, 2.6f, 6, PineTrunk);
            b.NextSubmesh();
            int tiers = 3 + variant % 2;
            float y = 1.6f, radius = 2.2f + 0.2f * variant;
            for (int t = 0; t < tiers; t++)
            {
                var m = Matrix4x4.Rotate(Quaternion.Euler(0f, 17f * t + variant * 11f, 0f));
                float height = 2.6f - t * 0.25f;
                b.Frustum(m, radius, 0f, y, y + height, 7, PineGreens[(t + variant) % PineGreens.Length], false, true);
                y += height * 0.55f;
                radius *= 0.76f;
            }
        }

        private static void Oak(LowPolyMesh b, int variant)
        {
            float trunkTop = 2.1f + 0.2f * variant;
            b.Frustum(Matrix4x4.identity, 0.34f, 0.24f, 0f, trunkTop, 7, OakTrunk);
            // Dos ramas gruesas que abren la copa.
            for (int k = 0; k < OakBranches; k++)
                b.Frustum(OakBranch(variant, k), 0.15f, 0.09f, 0f, OakBranchLength, 5, OakTrunk);
            b.NextSubmesh();
            var blobs = OakCrown(variant);
            for (int i = 0; i < blobs.Length; i++)
            {
                Vector4 blob = blobs[i];
                var center = new Vector3(blob.x, blob.y, blob.z);
                float r = blob.w;
                Blob(b, center, new Vector3(r, r * OakCrownSquash, r), OakGreens[(i + variant) % OakGreens.Length], variant * 10 + i);
            }
        }

        public const int OakBranches = 2;
        public const float OakBranchLength = 1.3f;

        /// <summary>Base y orientacion de la rama gruesa <paramref name="k"/> del roble (crece en su Y local).</summary>
        public static Matrix4x4 OakBranch(int variant, int k)
        {
            float trunkTop = 2.1f + 0.2f * variant;
            float yaw = 40f + 150f * k + 30f * variant;
            return Matrix4x4.TRS(new Vector3(0f, trunkTop - 0.3f, 0f), Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, -38f), Vector3.one);
        }

        /// <summary>Donde terminan las ramas gruesas del roble (ahi tiene que haber hojas: si no, el arbol parece roto).</summary>
        public static Vector3[] OakBranchTips(int variant)
        {
            variant = Mathf.Abs(variant) % Variants;
            var tips = new Vector3[OakBranches];
            for (int k = 0; k < OakBranches; k++) tips[k] = OakBranch(variant, k).MultiplyPoint3x4(Vector3.up * OakBranchLength);
            return tips;
        }

        /// <summary>Achatamiento vertical de cada manchon de la copa del roble.</summary>
        public const float OakCrownSquash = 0.85f;

        /// <summary>
        /// Manchones de la copa del roble (xyz = centro sobre el pie del tronco, w = radio). Los usan la copa facetada y la
        /// copa de tarjetas con hojas (FoliageCards), asi las dos ocupan el mismo volumen.
        /// </summary>
        public static Vector4[] OakCrown(int variant)
        {
            variant = Mathf.Abs(variant) % Variants;
            float trunkTop = 2.1f + 0.2f * variant;
            int count = 4 + variant % 2;
            var blobs = new Vector4[count];
            for (int i = 0; i < count; i++)
            {
                float a = (i * 360f / count + variant * 23f) * Mathf.Deg2Rad;
                float ring = i == 0 ? 0f : 1.05f;
                float y = trunkTop + 1.0f + (i == 0 ? 0.7f : 0f) + 0.25f * (i % 2);
                float r = i == 0 ? 1.45f : 1.15f + 0.1f * ((i + variant) % 3);
                blobs[i] = new Vector4(Mathf.Cos(a) * ring, y, Mathf.Sin(a) * ring, r);
            }
            return blobs;
        }

        private static void Birch(LowPolyMesh b, int variant)
        {
            // Tronco blanco por tramos con marcas oscuras finas (corteza de abedul).
            float y = 0f, r = 0.16f;
            const float segment = 0.55f;
            int segments = 8 + variant;
            for (int i = 0; i < segments; i++)
            {
                float r1 = r * 0.95f;
                bool mark = (i + variant) % 3 == 1;
                b.Frustum(Matrix4x4.identity, r, r1, y, y + segment * (mark ? 0.25f : 1f), 6, mark ? BirchMark : BirchBark, false);
                y += segment * (mark ? 0.25f : 1f);
                r = r1;
            }
            b.NextSubmesh();
            var blobs = BirchCrown(variant);
            for (int i = 0; i < blobs.Length; i++)
            {
                var center = new Vector3(blobs[i].x, blobs[i].y, blobs[i].z);
                float rr = blobs[i].w;
                Blob(b, center, new Vector3(rr, rr * BirchCrownStretch, rr), BirchGreens[(i + variant) % BirchGreens.Length], 50 + variant * 10 + i);
            }
        }

        /// <summary>Estiramiento vertical de cada manchon de la copa del abedul (copa alta y angosta).</summary>
        public const float BirchCrownStretch = 1.35f;

        /// <summary>Altura del tope del tronco del abedul (tramos de corteza y marcas, como Birch).</summary>
        public static float BirchTrunkTop(int variant)
        {
            variant = Mathf.Abs(variant) % Variants;
            float y = 0f;
            for (int i = 0; i < 8 + variant; i++) y += 0.55f * ((i + variant) % 3 == 1 ? 0.25f : 1f);
            return y;
        }

        /// <summary>Manchones de la copa del abedul (xyz centro, w radio horizontal; el alto es w * BirchCrownStretch).</summary>
        public static Vector4[] BirchCrown(int variant)
        {
            variant = Mathf.Abs(variant) % Variants;
            float top = BirchTrunkTop(variant);
            var blobs = new Vector4[3];
            for (int i = 0; i < blobs.Length; i++)
            {
                float a = (i * 120f + variant * 40f) * Mathf.Deg2Rad;
                float off = i == 0 ? 0f : 0.55f;
                blobs[i] = new Vector4(Mathf.Cos(a) * off, top - 0.2f - 0.75f * i, Mathf.Sin(a) * off, 0.78f - 0.08f * i + 0.06f * variant);
            }
            return blobs;
        }

        // Icosaedro deformado: un "manchon" de follaje facetado.
        private static readonly Vector3[] Ico = BuildIco();
        private static readonly int[] IcoFaces =
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
        };

        private static Vector3[] BuildIco()
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var v = new[]
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            for (int i = 0; i < v.Length; i++) v[i] = v[i].normalized;
            return v;
        }

        private static void Blob(LowPolyMesh b, Vector3 center, Vector3 size, Color color, int seed)
        {
            var p = new Vector3[Ico.Length];
            for (int i = 0; i < Ico.Length; i++)
            {
                float k = 1f + (Mathf.PerlinNoise(seed * 0.37f + i * 0.71f, seed * 0.19f) - 0.5f) * 0.3f;
                p[i] = center + Vector3.Scale(Ico[i] * k, size);
            }
            for (int f = 0; f < IcoFaces.Length; f += 3)
            {
                Vector3 a = p[IcoFaces[f]], c1 = p[IcoFaces[f + 1]], c2 = p[IcoFaces[f + 2]];
                Vector3 n = Vector3.Cross(c1 - a, c2 - a);
                // Arriba mas claro, abajo mas oscuro (volumen pintado).
                float shade = n.y > 0f ? 1.06f : 0.86f;
                b.Tri(a, c1, c2, LowPolyMesh.Jitter(color * shade, 0.06f, seed * 31 + f));
            }
        }
    }
}
