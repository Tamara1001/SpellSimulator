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
                default: PineWha(b, variant, false); break;
            }
            return b;
        }

        /// <summary>Variantes del pino (una más que las otras especies: la cuarta, de seis pisos, solo sale en la montaña).</summary>
        public const int PineVariants = 4;

        /// <summary>
        /// Pino del valle (plan de estructuras #2, elegido por Tamara el 2026-12-07). En vez de conos lisos, pisos de «falda» con
        /// puntas que caen y huecos entre ellas, girados entre sí, con la panza más oscura y el tronco que asoma abajo. Lo usa
        /// <see cref="Build"/>. Misma organización que antes: submalla 0 tronco, 1 copa; ~6,6–7,1 m de alto, así que el collider no cambia.
        /// </summary>
        public static LowPolyMesh BuildPineWha(int variant)
        {
            var b = new LowPolyMesh();
            PineWha(b, variant, false);
            return b;
        }

        /// <summary>
        /// El mismo pino para la ladera (<c>MapBuilder.BuildMountainPines</c>, sin collider y combinado): menos pisos (3–4),
        /// cinco puntas por piso, sin panza y sin tapas escondidas. Sale con ~45–55 tris, como el pino de conos de antes.
        /// </summary>
        public static LowPolyMesh BuildMountainPine(int variant)
        {
            var b = new LowPolyMesh();
            PineWha(b, variant, true);
            return b;
        }

        // ---------------------------------------------------------------- arboles del pack CC0 (variedad)

        /// <summary>
        /// Arboles del pack CC0 (Quaternius, <c>Tools/Blender/Trees</c>) como variedad entre robles y abedules; los pinos no se tocan.
        /// Se hornean desde la version liviana <c>Art/Models/Trees/Lite/*_Lite.fbx</c> (<c>Tools/Blender/Trees/arboles_cc0_lite.py</c>):
        /// tronco y ramas del original reducidos, y la copa en bloques facetados en lugar de las tarjetas de hojas con alfa (que no
        /// se pueden hornear a color de vertice). 0-2: comunes (~250-290 tris, 6,5-8,9 m); 3-4: retorcidos (~480 tris, a 10,5 m).
        /// </summary>
        public const int Cc0Variants = 5;
        public const string Cc0Folder = "Assets/_Project/Art/Models/Trees/Lite";
        private static readonly string[] Cc0Models = { "CommonTree_1_Lite", "CommonTree_3_Lite", "CommonTree_5_Lite", "TwistedTree_1_Lite", "TwistedTree_3_Lite" };
        private const float TwistedHeight = 10.5f;
        // De cada lugar de roble o abedul: ~22 % comun; retorcido solo en robles lejos del centro (~3,5 %). El tope lo pone MapBuilder.
        private const float Cc0CommonChance = 0.22f, Cc0TwistedChance = 0.035f, TwistedMinRadius = 38f;

        public static bool Cc0IsTwisted(int variant) => variant >= 3;

        /// <summary>Capsula del tronco (radio, alto) del arbol CC0, a escala 1.</summary>
        public static Vector2 Cc0Capsule(int variant) => Cc0IsTwisted(variant) ? new Vector2(0.6f, 4f) : new Vector2(0.35f, 3.2f);

        /// <summary>Que arbol CC0 va en un lugar (-1 = ninguno): solo en robles y abedules. Determinista, sin el rng del mapa.</summary>
        public static int Cc0At(float x, float z, Species s)
        {
            if (s == Species.Pine) return -1;
            float h = Hash01(x, z, 11);
            if (s == Species.Oak && h < Cc0TwistedChance && new Vector2(x, z).magnitude > TwistedMinRadius)
                return 3 + Mathf.Min(1, (int)(Hash01(x, z, 12) * 2f));
            if (h > 1f - Cc0CommonChance) return Mathf.Min(2, (int)(Hash01(x, z, 13) * 3f));
            return -1;
        }

        private static float Hash01(float x, float z, int k)
        {
            uint h = unchecked((uint)(Mathf.FloorToInt(x * 13.7f) * 73856093) ^ (uint)(Mathf.FloorToInt(z * 11.3f) * 19349663) ^ (uint)(k * 83492791));
            h ^= h >> 16; h = unchecked(h * 0x7FEB352Du); h ^= h >> 15; h = unchecked(h * 0x846CA68Bu); h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }

        /// <summary>
        /// Malla del arbol CC0 <paramref name="variant"/>: submalla 0 tronco y ramas (color de roble), 1 copa (los verdes del roble,
        /// uno por material <c>Leaves_0/1/2</c>). Origen en el pie del tronco (lo deja asi el script de Blender).
        /// </summary>
        public static LowPolyMesh BuildCc0(int variant)
        {
            variant = Mathf.Abs(variant) % Cc0Variants;
            string path = $"{Cc0Folder}/{Cc0Models[variant]}.fbx";
            var go = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null) throw new System.ArgumentException($"[TreeBuilder] no existe {path}");
            var mf = go.GetComponentInChildren<MeshFilter>();
            var mesh = mf.sharedMesh;
            if (!mesh.isReadable) throw new System.InvalidOperationException($"[TreeBuilder] {path} no es legible: reimportar (WhaModelImportRules)");
            Matrix4x4 toRoot = go.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            var verts = mesh.vertices;
            float minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < verts.Length; i++)
            {
                verts[i] = toRoot.MultiplyPoint3x4(verts[i]);
                minY = Mathf.Min(minY, verts[i].y);
                maxY = Mathf.Max(maxY, verts[i].y);
            }
            float k = Cc0IsTwisted(variant) ? TwistedHeight / Mathf.Max(0.01f, maxY - minY) : 1f;
            Matrix4x4 m = Matrix4x4.Scale(Vector3.one * k) * Matrix4x4.Translate(new Vector3(0f, -minY, 0f));
            var mats = mf.GetComponent<MeshRenderer>().sharedMaterials;
            var b = new LowPolyMesh();
            for (int pass = 0; pass < 2; pass++)   // 0 = tronco y ramas, 1 = copa
            {
                if (pass == 1) b.NextSubmesh();
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    string name = s < mats.Length && mats[s] != null ? mats[s].name : "";
                    int leaf = name.IndexOf("Leaves", System.StringComparison.OrdinalIgnoreCase) < 0 ? -1
                        : char.IsDigit(name[name.Length - 1]) ? name[name.Length - 1] - '0' : 0;
                    if ((leaf >= 0) != (pass == 1)) continue;
                    var t = mesh.GetTriangles(s);
                    for (int i = 0; i < t.Length; i += 3)
                    {
                        Color c = leaf >= 0 ? LowPolyMesh.Jitter(OakGreens[leaf % OakGreens.Length], 0.07f, variant * 977 + i)
                                            : LowPolyMesh.Jitter(OakTrunk, 0.06f, variant * 389 + i);
                        c.a = 1f;
                        b.Tri(m.MultiplyPoint3x4(verts[t[i]]), m.MultiplyPoint3x4(verts[t[i + 1]]), m.MultiplyPoint3x4(verts[t[i + 2]]), c);
                    }
                }
            }
            return b;
        }

        private static void PineWha(LowPolyMesh b, int variant, bool lite)
        {
            variant = Mathf.Abs(variant) % PineVariants;
            var rng = new System.Random(4211 + variant * 97);
            float R(float lo, float hi) => lo + (float)rng.NextDouble() * (hi - lo);

            b.Frustum(Matrix4x4.Rotate(Quaternion.Euler(0f, variant * 13f, 0f)), 0.3f, 0.13f, 0f, 3.2f, lite ? 5 : 7, PineTrunk, !lite);
            b.NextSubmesh();
            int tiers = (lite ? 3 : 5) + variant % 2;
            float y = 1.35f, radius = 2.25f + 0.12f * variant, height = lite ? 2.4f : 1.9f;
            float step = lite ? 0.55f : 0.52f;
            for (int t = 0; t < tiers; t++)
            {
                Color green = PineGreens[(t + variant) % PineGreens.Length];
                Color belly = green * 0.62f;
                belly.a = 1f;
                int spokes = lite ? 5 : t < 2 ? 8 : t < 4 ? 7 : 6;
                float yaw = R(0f, 360f);
                var apex = new Vector3(R(-0.05f, 0.05f), y + height, R(-0.05f, 0.05f));
                var under = new Vector3(0f, y + height * 0.32f, 0f);
                // Borde de abajo: punta (afuera y caída) y hueco (adentro y arriba), alternados.
                var rim = new Vector3[spokes * 2];
                for (int i = 0; i < rim.Length; i++)
                {
                    float a = (yaw + i * 180f / spokes + R(-6f, 6f)) * Mathf.Deg2Rad;
                    bool tip = (i & 1) == 0;
                    float r = tip ? radius * R(0.92f, 1.08f) : radius * R(0.58f, 0.68f);
                    float h = tip ? y - R(0.12f, 0.3f) : y + height * 0.22f;
                    rim[i] = new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r);
                }
                for (int i = 0; i < rim.Length; i++)
                {
                    Vector3 p0 = rim[i], p1 = rim[(i + 1) % rim.Length];
                    b.Tri(p0, apex, p1, LowPolyMesh.Jitter(green, 0.06f, t * 50 + i + variant * 500));   // cara de afuera
                    if (!lite) b.Tri(under, p0, p1, belly);                                                 // panza (se ve de abajo)
                }
                y += height * step;
                radius *= 0.76f;
                height *= 0.9f;
            }
            // Punta fina arriba.
            b.Frustum(Matrix4x4.identity, radius * 0.55f, 0f, y, y + height * 1.1f, 5, PineGreens[(tiers + variant) % PineGreens.Length], false, !lite);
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
