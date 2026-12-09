using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Ambientacion del interior de la torre (pedido de Tamara 2026-12-07: «quedo medio triste»): cuadros, apliques con velas, plantas,
    /// alfombras, estantes con libros, un rincon de lectura y macetones en la terraza. Va despues de TowerProps y MapTutorial.
    /// Reglas (acordadas con las sesiones de tutoriales y de altura):
    /// - nada en los tutoriales: estaciones del piso 1 (arco sur 230-345, r 3-4,6) y del piso 2 (arco sur 198-345, r 2,5-5, con su sendero), carteles de pared (piso 1: 342, 306 y 234;
    ///   piso 2: 342 y 198; planta baja: 342), caballetes y sus lineas de tiro, tela de 195, pila de cajas, cajas de practica, diana;
    /// - nada en el disco central de paso, en el arco de la puerta (261-279) ni sobre la rampa (r 4,1-5,75 donde pasa);
    /// - sin luces nuevas (Quest): velas y faroles con vidrio HDR (TowerBuilder.LanternGlow), que brillan por el bloom;
    /// - colliders solo de caja, contra el muro, sin salientes a la altura de la cabeza; alfombras y cuadros sin collider.
    /// Angulos como TowerBuilder.Polar (0 = este, 90 = norte); todo en coordenadas locales de la torre.
    /// </summary>
    public static class TowerDecor
    {
        private static readonly Color Frame = new Color(0.42f, 0.26f, 0.15f);
        private static readonly Color FrameGold = new Color(0.78f, 0.6f, 0.3f);
        private static readonly Color Iron = new Color(0.2f, 0.19f, 0.21f);
        private static readonly Color Wax = new Color(0.95f, 0.9f, 0.78f);
        private static readonly Color Terracotta = new Color(0.72f, 0.4f, 0.26f);
        private static readonly Color TerracottaDark = new Color(0.55f, 0.29f, 0.19f);
        private static readonly Color Soil = new Color(0.27f, 0.19f, 0.13f);
        private static readonly Color Leaf = new Color(0.3f, 0.55f, 0.28f);
        private static readonly Color LeafLight = new Color(0.45f, 0.68f, 0.33f);
        private static readonly Color[] Blooms = { new Color(0.92f, 0.45f, 0.5f), new Color(0.98f, 0.85f, 0.4f), new Color(0.6f, 0.55f, 0.9f) };
        private static readonly Color[] BookColors =
        {
            new Color(0.7f, 0.2f, 0.18f), new Color(0.2f, 0.35f, 0.6f), new Color(0.25f, 0.48f, 0.3f), new Color(0.78f, 0.6f, 0.25f), new Color(0.5f, 0.3f, 0.2f),
        };
        // Alfombras: tres juegos de tonos (borde, campo, centro).
        private static readonly Color[][] RugTones =
        {
            new[] { new Color(0.45f, 0.2f, 0.18f), new Color(0.75f, 0.55f, 0.32f), new Color(0.62f, 0.25f, 0.2f) },
            new[] { new Color(0.2f, 0.28f, 0.45f), new Color(0.82f, 0.74f, 0.55f), new Color(0.3f, 0.45f, 0.6f) },
            new[] { new Color(0.3f, 0.4f, 0.25f), new Color(0.8f, 0.68f, 0.45f), new Color(0.6f, 0.3f, 0.22f) },
        };

        /// <summary>Apotema de la cara interior del muro (las caras estan centradas en los multiplos de 18 grados).</summary>
        private static float Apothem => TowerBuilder.InnerRadius * Mathf.Cos(0.5f * 360f / TowerBuilder.Sides * Mathf.Deg2Rad);

        public static void Build(Material material)
        {
            var tower = GameObject.Find("Tower");
            if (tower == null) { Debug.LogWarning("[TowerDecor] sin Tower"); return; }
            var old = tower.transform.Find("TowerDecor");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject("TowerDecor").transform;
            root.SetParent(tower.transform, false);
            bloomHeads.Clear();
            bloomGroups.Clear();
            leafBlobs.Clear();
            float h = TowerBuilder.FloorHeight;
            int tris = 0;

            // ---------------- planta baja (biblioteca), piso en 0,05
            {
                const float y = 0.05f;
                var b = new LowPolyMesh();
                TowerBuilder.Shelf(root, material, 180f, 0f, TowerBuilder.WallRadius(180f, 0.45f));    // pared libre del oeste (la rampa pasa a 4,5 m)
                Sconce(b, 180f, y + 2.85f, -0.62f);
                Sconce(b, 180f, y + 2.85f, 0.62f);
                Painting(b, 252f, y + 2.0f, 1.0f, 0.75f, 0, 1);                                         // pared libre junto a la puerta
                Sconce(b, 252f, y + 2.05f, 0.74f);
                Plant(b, root, Wall(198f, 0.42f, y), 0.75f, 11);                                        // bajo las ventanas (cortinas hasta ~1 m)
                Plant(b, root, Wall(306f, 0.42f, y), 0.7f, 12);
                Rug(b, TowerBuilder.Polar(3.0f, 205f, y + 0.003f), 0.75f, RugTones[1]);                // entre la alfombra del escritorio y el estante de 216
                // Rincon de lectura bajo la rampa (150-170, techo a mas de 3,7 m): silla, pila de libros y farol en el piso.
                TowerBuilder.Chair(root, material, TowerBuilder.Polar(4.75f, 163f, y - 0.05f), FacingCenterYaw(163f));
                BookStack(b, TowerBuilder.Polar(5.25f, 156f, y), 5, 21);
                WhaProps.CocoLanternInto(b, TowerBuilder.Polar(5.3f, 170f, y), 0.5f, TowerBuilder.LanternGlow);
                tris += Finish(root, b, material, "TowerDecor_Piso0");
            }

            // ---------------- piso 1 (estudio)
            {
                float y = h;
                var b = new LowPolyMesh();
                Painting(b, 270f, y + 2.1f, 1.2f, 0.85f, 1, 2);                                         // pared libre del sur
                Sconce(b, 270f, y + 2.2f, -0.78f);
                Sconce(b, 270f, y + 2.2f, 0.78f);
                // Luz calida junto a los carteles de 306, 342 y 234: apliques al costado de las ventanas vecinas (no encima de los carteles).
                Sconce(b, 288f, y + 1.75f, 0.7f);
                Sconce(b, 324f, y + 1.75f, 0.7f);
                Sconce(b, 252f, y + 1.75f, -0.7f);
                Plant(b, root, Wall(288f, 0.42f, y), 0.7f, 13);
                Plant(b, root, Wall(324f, 0.42f, y), 0.65f, 14);
                Rug(b, new Vector3(0.6f, y + 0.003f, 0.4f), 1.25f, RugTones[0]);                      // bajo la mesa del estudio (llega a r 2,0 < 2,4)
                tris += Finish(root, b, material, "TowerDecor_Piso1");
            }

            // ---------------- piso 2
            {
                float y = 2f * h;
                var b = new LowPolyMesh();
                Rug(b, new Vector3(0f, y + 0.003f, 0f), 1.9f, RugTones[2]);                           // centro libre (el sendero del tutorial va a r 2,8)
                TowerBuilder.Shelf(root, material, 270f, y, TowerBuilder.WallRadius(270f, 0.45f));     // pared libre del sur
                Painting(b, 252f, y + 2.0f, 1.0f, 0.75f, 2, 3);
                Painting(b, 306f, y + 2.0f, 1.0f, 0.75f, 3, 4);
                Sconce(b, 252f, y + 2.05f, -0.74f);
                Sconce(b, 306f, y + 2.05f, 0.74f);
                // piso-agarre21: sin la planta de 234 (ahi va el cartel de la diana, a r 4,9).
                foreach (float a in new[] { 288f, 324f })
                    Plant(b, root, Wall(a, 0.42f, y), 0.68f, 15 + (int)a);
                // Rincon de lectura en el disco NORTE (r 2-3), fuera del recorrido del tutorial (piso-agarre21: el sendero y las estaciones van por el
                // sur, de 0 a 198): silla mirando al centro y pila de libros. Sin farol en el piso (tutorial17, Tamara: era una lampara tiesa,
                // horneada en la malla estatica: parecia agarrable y no se movia).
                TowerBuilder.Chair(root, material, TowerBuilder.Polar(2.7f, 100f, y), FacingCenterYaw(100f));
                BookStack(b, TowerBuilder.Polar(2.85f, 86f, y), 4, 31);
                tris += Finish(root, b, material, "TowerDecor_Piso2");
            }

            // ---------------- terraza: macetones entre los postes del techo (cada 36 grados desde 0), fuera del paso
            {
                float y = TowerBuilder.TerraceY;
                var b = new LowPolyMesh();
                foreach (float a in new[] { 198f, 234f, 270f, 306f })
                    Planter(b, root, a, y);
                tris += Finish(root, b, material, "TowerDecor_Terraza");
            }
            // Flores de las macetas y macetones: sprites de Lucio (piedras-flores14), en el mismo espacio que las mallas de arriba.
            tris += FlowerSprites.Place(root, "TowerDecor_FlowerHeads", bloomHeads, bloomGroups, 41, root.position, root.rotation);
            // torre17: el follaje de las macetas tambien es de Lucio (tarjetas del atlas de hojas de los arbustos), ya no laminas de color.
            tris += FlowerSprites.PlaceLeaves(root, "TowerDecor_Leaves", leafBlobs, 43, root.position, root.rotation);
            Debug.Log($"[TowerDecor] ambientacion de la torre: {tris} tris en mallas visuales (mas estantes y sillas)");
        }

        // ---------------------------------------------------------------- ubicacion

        /// <summary>Punto pegado a la cara del muro en ese angulo (multiplo de 18), para algo de <paramref name="depth"/> m de fondo.</summary>
        private static Vector3 Wall(float angle, float depth, float y) => TowerBuilder.Polar(TowerBuilder.WallRadius(angle, depth), angle, y);

        /// <summary>Yaw para que el +Z local mire al centro de la torre desde ese angulo.</summary>
        private static float FacingCenterYaw(float angle) => Quaternion.LookRotation(-Out(angle)).eulerAngles.y;

        private static Vector3 Out(float angle) => new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), 0f, Mathf.Sin(angle * Mathf.Deg2Rad));

        /// <summary>
        /// Marco sobre la cara del muro: origen en el muro (u a lo largo de la cara hacia angulos crecientes, v arriba desde <paramref name="y"/>),
        /// +Z hacia el centro de la torre.
        /// </summary>
        private static Matrix4x4 OnWall(float angle, float y, float u)
        {
            Vector3 o = Out(angle), t = new Vector3(-o.z, 0f, o.x);
            return Matrix4x4.TRS(o * Apothem + t * u + Vector3.up * y, Quaternion.LookRotation(-o, Vector3.up), Vector3.one);
        }

        // ---------------------------------------------------------------- piezas

        private static int Finish(Transform root, LowPolyMesh b, Material material, string name)
        {
            var go = MapBuilder.Place(name, root, MapBuilder.SaveMesh(b.Build(name)), material, root.position, root.rotation);
            go.isStatic = true;
            return b.TriangleCount;
        }

        /// <summary>
        /// Cuadro colgado (sin collider): marco de madera con filete dorado y una escena pintada con cuadrilateros de color. Motivos:
        /// 0 valle con montañas y sol, 1 la torre de noche con luna, 2 circulo de glifo sobre pergamino, 3 lamina de hojas.
        /// </summary>
        private static void Painting(LowPolyMesh b, float angle, float centerY, float w, float hgt, int motif, int seed)
        {
            Matrix4x4 m = OnWall(angle, centerY, 0f);
            const float depth = 0.05f;
            b.Box(m * Matrix4x4.Translate(new Vector3(0f, 0f, depth * 0.5f + 0.005f)), new Vector3(w + 0.12f, hgt + 0.12f, depth), Frame);
            b.Box(m * Matrix4x4.Translate(new Vector3(0f, 0f, depth + 0.008f)), new Vector3(w + 0.03f, hgt + 0.03f, 0.008f), FrameGold);
            float z = depth + 0.014f;
            // Rectangulo pintado en coordenadas del lienzo (-0,5..0,5).
            void Paint(float x0, float y0, float x1, float y1, Color c, float lift = 0f) =>
                Face(b, m, new Vector3(x0 * w, y0 * hgt, z + lift), new Vector3(x1 * w, y0 * hgt, z + lift), new Vector3(x1 * w, y1 * hgt, z + lift), new Vector3(x0 * w, y1 * hgt, z + lift), c);
            void Tri(Vector2 a, Vector2 c, Vector2 d, Color col, float lift) =>
                FaceTri(b, m, new Vector3(a.x * w, a.y * hgt, z + lift), new Vector3(c.x * w, c.y * hgt, z + lift), new Vector3(d.x * w, d.y * hgt, z + lift), col);
            void Disc(Vector2 c, float r, Color col, float lift)
            {
                for (int i = 0; i < 10; i++)
                {
                    float a0 = i * Mathf.PI * 0.2f, a1 = (i + 1) * Mathf.PI * 0.2f;
                    Tri(c, c + new Vector2(Mathf.Cos(a0) * r * hgt / w, Mathf.Sin(a0) * r), c + new Vector2(Mathf.Cos(a1) * r * hgt / w, Mathf.Sin(a1) * r), col, lift);
                }
            }
            var parchment = new Color(0.93f, 0.86f, 0.7f);
            switch (motif)
            {
                case 0:
                    Paint(-0.5f, -0.05f, 0.5f, 0.5f, new Color(0.62f, 0.82f, 0.92f));
                    Paint(-0.5f, -0.5f, 0.5f, -0.05f, new Color(0.45f, 0.66f, 0.36f));
                    Tri(new Vector2(-0.5f, -0.05f), new Vector2(-0.18f, 0.32f), new Vector2(0.12f, -0.05f), new Color(0.5f, 0.55f, 0.65f), 0.001f);
                    Tri(new Vector2(-0.05f, -0.05f), new Vector2(0.25f, 0.24f), new Vector2(0.5f, -0.05f), new Color(0.42f, 0.47f, 0.58f), 0.0015f);
                    Tri(new Vector2(-0.26f, 0.22f), new Vector2(-0.18f, 0.32f), new Vector2(-0.1f, 0.22f), new Color(0.95f, 0.96f, 1f), 0.002f);
                    Disc(new Vector2(0.32f, 0.36f), 0.08f, new Color(0.98f, 0.85f, 0.45f), 0.001f);
                    Paint(-0.06f, -0.5f, 0.06f, -0.05f, new Color(0.78f, 0.66f, 0.45f), 0.001f);   // camino
                    break;
                case 1:
                    Paint(-0.5f, -0.5f, 0.5f, 0.5f, new Color(0.15f, 0.18f, 0.35f));
                    Paint(-0.5f, -0.5f, 0.5f, -0.3f, new Color(0.2f, 0.32f, 0.25f), 0.001f);
                    Paint(-0.09f, -0.3f, 0.09f, 0.18f, new Color(0.82f, 0.76f, 0.66f), 0.001f);      // torre
                    Tri(new Vector2(-0.13f, 0.18f), new Vector2(0f, 0.4f), new Vector2(0.13f, 0.18f), new Color(0.72f, 0.28f, 0.22f), 0.0015f);
                    Paint(-0.025f, -0.05f, 0.025f, 0.03f, new Color(1f, 0.8f, 0.4f), 0.002f);         // ventana encendida
                    Disc(new Vector2(-0.3f, 0.3f), 0.1f, new Color(0.96f, 0.94f, 0.82f), 0.001f);
                    for (int i = 0; i < 6; i++)
                    {
                        var s = new Vector2(0.4f - 0.13f * i, 0.42f - 0.07f * ((i * 3) % 4));
                        Disc(s, 0.012f, Color.white, 0.001f);
                    }
                    break;
                case 2:
                    Paint(-0.5f, -0.5f, 0.5f, 0.5f, parchment);
                    for (int i = 0; i < 16; i++)
                    {
                        float a0 = i * Mathf.PI / 8f, a1 = (i + 1) * Mathf.PI / 8f;
                        float rx = 0.36f * hgt / w, ry = 0.36f, k = 0.86f;
                        var p0 = new Vector2(Mathf.Cos(a0) * rx, Mathf.Sin(a0) * ry); var p1 = new Vector2(Mathf.Cos(a1) * rx, Mathf.Sin(a1) * ry);
                        Tri(p0, p1, p1 * k, new Color(0.25f, 0.22f, 0.45f), 0.001f);
                        Tri(p0, p1 * k, p0 * k, new Color(0.25f, 0.22f, 0.45f), 0.001f);
                    }
                    for (int i = 0; i < 5; i++)
                    {
                        float a = Mathf.PI * 0.5f + i * Mathf.PI * 0.4f, b2 = a + Mathf.PI * 0.8f;
                        var p0 = new Vector2(Mathf.Cos(a) * 0.28f * hgt / w, Mathf.Sin(a) * 0.28f);
                        var p1 = new Vector2(Mathf.Cos(b2) * 0.28f * hgt / w, Mathf.Sin(b2) * 0.28f);
                        Vector2 n = new Vector2(-(p1 - p0).y, (p1 - p0).x).normalized * 0.012f;
                        Tri(p0 - n, p1 - n, p1 + n, new Color(0.7f, 0.3f, 0.25f), 0.0015f);
                        Tri(p0 - n, p1 + n, p0 + n, new Color(0.7f, 0.3f, 0.25f), 0.0015f);
                    }
                    break;
                default:
                    Paint(-0.5f, -0.5f, 0.5f, 0.5f, parchment);
                    for (int i = 0; i < 3; i++)
                    {
                        float x = -0.3f + 0.3f * i;
                        Paint(x - 0.006f, -0.38f, x + 0.006f, 0.25f, new Color(0.35f, 0.42f, 0.25f), 0.001f);
                        for (int k = 0; k < 4; k++)
                        {
                            float yy = -0.25f + k * 0.15f, side = (k % 2 == 0 ? 1f : -1f) * 0.1f;
                            Tri(new Vector2(x, yy), new Vector2(x + side, yy + 0.1f), new Vector2(x + side * 0.4f, yy + 0.16f), k % 2 == 0 ? Leaf : LeafLight, 0.0015f);
                        }
                        Disc(new Vector2(x, 0.3f), 0.05f, Blooms[(seed + i) % Blooms.Length], 0.0015f);
                    }
                    break;
            }
        }

        /// <summary>Aplique de pared (sin collider): placa y brazo de hierro, platillo, vela y llama HDR (brilla por bloom, sin luz real).</summary>
        private static void Sconce(LowPolyMesh b, float angle, float y, float u)
        {
            Matrix4x4 m = OnWall(angle, y, u);
            b.Box(m * Matrix4x4.Translate(new Vector3(0f, 0f, 0.012f)), new Vector3(0.09f, 0.2f, 0.024f), Iron);
            b.Box(m * Matrix4x4.Translate(new Vector3(0f, -0.05f, 0.1f)), new Vector3(0.025f, 0.025f, 0.17f), Iron);
            Vector3 cup = new Vector3(0f, -0.04f, 0.19f);
            b.Frustum(m * Matrix4x4.Translate(cup), 0.035f, 0.055f, 0f, 0.02f, 8, Iron, true, true);
            b.Frustum(m * Matrix4x4.Translate(cup + Vector3.up * 0.02f), 0.022f, 0.02f, 0f, 0.13f, 8, Wax, true);
            b.ClearDetail();
            b.Frustum(m * Matrix4x4.Translate(cup + Vector3.up * 0.15f), 0.012f, 0.018f, 0f, 0.02f, 6, TowerBuilder.LanternGlow, false, true);
            b.Frustum(m * Matrix4x4.Translate(cup + Vector3.up * 0.17f), 0.018f, 0f, 0f, 0.045f, 6, TowerBuilder.LanternGlow, false);
        }

        /// <summary>
        /// Maceta de barro con planta frondosa (y alguna flor). Collider de caja chato solo en la maceta: queda contra el muro, bajo la
        /// ventana. <paramref name="height"/> total (bajo el antepecho: menos de 0,9 m).
        /// </summary>
        private static void Plant(LowPolyMesh b, Transform root, Vector3 at, float height, int seed)
        {
            float pot = height * 0.42f, r = 0.17f;
            b.Frustum(Matrix4x4.Translate(at), r * 0.75f, r, 0f, pot, 10, Terracotta, false, true);
            b.Frustum(Matrix4x4.Translate(at + Vector3.up * (pot - 0.03f)), r + 0.02f, r + 0.02f, 0f, 0.05f, 10, TerracottaDark, false);
            b.Frustum(Matrix4x4.Translate(at + Vector3.up * (pot - 0.03f)), r - 0.01f, r - 0.01f, 0f, 0.025f, 10, Soil, true);
            var rng = new System.Random(seed);
            float R(float lo, float hi) => lo + (float)rng.NextDouble() * (hi - lo);
            // Mata frondosa: un racimo central y dos chicos corridos (tarjetas de Lucio, ver PlaceLeaves al final del Build).
            float foliage = height - pot;
            leafBlobs.Add(new Vector4(at.x, at.y + pot + foliage * 0.42f, at.z, foliage * 0.5f));
            for (int i = 0; i < 2; i++)
            {
                float a = R(0f, Mathf.PI * 2f);
                leafBlobs.Add(new Vector4(at.x + Mathf.Cos(a) * 0.09f, at.y + pot + foliage * R(0.25f, 0.4f), at.z + Mathf.Sin(a) * 0.09f, foliage * 0.32f));
            }
            for (int i = 0; i < 3; i++)
            {
                float a = R(0f, Mathf.PI * 2f), d = R(0.04f, 0.1f);
                Vector3 p = at + new Vector3(Mathf.Cos(a) * d, height * R(0.88f, 1f), Mathf.Sin(a) * d);
                Bloom(p + Vector3.up * 0.02f, (seed + i) % Blooms.Length);
            }
            var go = new GameObject("TowerDecor_Pot");
            go.transform.SetParent(root, false);
            go.transform.localPosition = at + Vector3.up * pot * 0.5f;
            go.AddComponent<BoxCollider>().size = new Vector3(r * 2f, pot, r * 2f);
            go.isStatic = true;
        }

        // Cabezas de flor de las macetas (punto y color de Blooms): van como sprites al final del Build (FlowerSprites).
        private static readonly System.Collections.Generic.List<Vector3> bloomHeads = new System.Collections.Generic.List<Vector3>();
        private static readonly System.Collections.Generic.List<int[]> bloomGroups = new System.Collections.Generic.List<int[]>();
        // Racimos de hojas de las macetas y macetones (centro xyz, radio w), en el espacio de root (torre17).
        private static readonly System.Collections.Generic.List<Vector4> leafBlobs = new System.Collections.Generic.List<Vector4>();

        private static void Bloom(Vector3 head, int color)
        {
            bloomHeads.Add(head);
            bloomGroups.Add(FlowerSprites.ByColor[color % FlowerSprites.ByColor.Length]);
        }

        /// <summary>Alfombra redonda chata (sin collider), tres anillos de color; a 3-9 mm del piso para no pelear con el.</summary>
        private static void Rug(LowPolyMesh b, Vector3 center, float radius, Color[] tones)
        {
            var m = Matrix4x4.Translate(center);
            b.Frustum(m, radius, radius, 0f, 0.004f, 24, tones[0], true, false);
            b.Frustum(m, radius * 0.88f, radius * 0.88f, 0f, 0.006f, 24, tones[1], true, false);
            b.Frustum(m, radius * 0.55f, radius * 0.55f, 0f, 0.008f, 16, tones[2], true, false);
            b.Frustum(m, radius * 0.2f, radius * 0.2f, 0f, 0.009f, 10, tones[1], true, false);
        }

        /// <summary>Pila de libros en el piso (sin collider: baja, contra el muro).</summary>
        private static void BookStack(LowPolyMesh b, Vector3 at, int count, int seed)
        {
            float y = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = 0.04f + 0.015f * ((seed + i) % 3);
                var m = Matrix4x4.TRS(at + Vector3.up * (y + t * 0.5f), Quaternion.Euler(0f, (seed * 13 + i * 37) % 50 - 25, 0f), Vector3.one);
                b.Box(m, new Vector3(0.24f - 0.02f * (i % 2), t, 0.32f - 0.03f * (i % 3)), BookColors[(seed + i) % BookColors.Length]);
                b.Box(m * Matrix4x4.Translate(new Vector3(0.012f, 0f, 0f)), new Vector3(0.22f - 0.02f * (i % 2), t * 0.8f, 0.3f - 0.03f * (i % 3)), Wax);
                y += t;
            }
        }

        /// <summary>Macetón de piedra con flores en la terraza, a r 7,15 (entre los postes y la baranda), con collider de caja bajo.</summary>
        private static void Planter(LowPolyMesh b, Transform root, float angle, float y)
        {
            Vector3 at = TowerBuilder.Polar(7.15f, angle, y);
            var rot = Quaternion.LookRotation(Out(angle));
            var m = Matrix4x4.TRS(at, rot, Vector3.one);
            b.Box(m * Matrix4x4.Translate(new Vector3(0f, 0.22f, 0f)), new Vector3(0.9f, 0.44f, 0.45f), MapStructures.StoneB, MapStructures.StoneA);
            b.Box(m * Matrix4x4.Translate(new Vector3(0f, 0.445f, 0f)), new Vector3(0.82f, 0.01f, 0.37f), Soil);
            var rng = new System.Random((int)angle);
            for (int i = 0; i < 9; i++)
            {
                float x = -0.34f + 0.085f * i, z = (float)rng.NextDouble() * 0.2f - 0.1f, hh = 0.15f + (float)rng.NextDouble() * 0.15f;
                Bloom(m.MultiplyPoint3x4(new Vector3(x, 0.45f + hh + 0.02f, z)), i % Blooms.Length);
            }
            // Follaje: tres racimos bajos a lo largo del macetón (tarjetas de Lucio).
            for (int i = 0; i < 3; i++)
            {
                Vector3 c = m.MultiplyPoint3x4(new Vector3(-0.27f + 0.27f * i, 0.58f, 0f));
                leafBlobs.Add(new Vector4(c.x, c.y, c.z, 0.17f));
            }
            var go = new GameObject("TowerDecor_Planter");
            go.transform.SetParent(root, false);
            go.transform.SetLocalPositionAndRotation(at + Vector3.up * 0.22f, rot);
            go.AddComponent<BoxCollider>().size = new Vector3(0.9f, 0.44f, 0.45f);
            go.isStatic = true;
        }

        // ---------------------------------------------------------------- caras que miran al centro (+Z del marco del muro)

        private static void Face(LowPolyMesh b, Matrix4x4 m, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Color c)
        {
            FaceTri(b, m, p0, p1, p2, c);
            FaceTri(b, m, p0, p2, p3, c);
        }

        private static void FaceTri(LowPolyMesh b, Matrix4x4 m, Vector3 a, Vector3 c, Vector3 d, Color col)
        {
            Vector3 wa = m.MultiplyPoint3x4(a), wc = m.MultiplyPoint3x4(c), wd = m.MultiplyPoint3x4(d);
            Vector3 facing = m.MultiplyVector(Vector3.forward);
            // Unity: cara visible con orden horario visto desde la camara; la normal de Cross(c - a, d - a) apunta hacia quien la ve.
            if (Vector3.Dot(Vector3.Cross(wc - wa, wd - wa), facing) >= 0f) b.Tri(wa, wc, wd, col);
            else b.Tri(wa, wd, wc, col);
        }
    }
}
