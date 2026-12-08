using UnityEditor;
using UnityEngine;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Arte-mapa4 (Tamara, 2026-12-07: «Me encanta el piso de cristal y las decoraciones!»): la terraza de la torre se viste de fiesta.
    /// El centro es un disco de cristal con un círculo dorado grabado, que tapa el agujero de la losa (<see cref="TowerBuilder.TerraceGlassRadius"/>)
    /// y se rompe de un piedrazo (física, fisica10: <see cref="MapGlass.MakeBreakable"/> con ImpactBreakable, esquirlas del DebrisPool y reinicio); si se rompe, se cae al piso 2 sin daño.
    /// Además: un farol de Coco colgado de una ménsula en cada uno de los 10 postes del techo, una arañita de velas sobre el centro, banderines
    /// del centro a los postes y la baranda interior torneada (los colliders siguen en <c>MapTutorial.Terrace</c>), con el paso al centro de
    /// <see cref="GateFrom"/>..<see cref="GateTo"/> (<c>TerraceRules.CenterGate*</c>; durante el tutorial lo tapa la barrera de luz de altura,
    /// <c>TerraceCenterBarrier</c>, hasta agacharse y saltar). Todo lo alto queda sobre <see cref="ClearHeight"/> (los carteles de los postes, el salto) y sin collider.
    /// </summary>
    public static class TowerTerrace
    {
        public const string GlassName = "TerraceGlass";
        /// <summary>Paso al centro en la baranda interior (grados; 0 = este): el de altura5, después del muro de salto (325) y antes de la reja (195).</summary>
        public const float GateFrom = TerraceRules.CenterGateAngle - TerraceRules.CenterGateHalfArc, GateTo = TerraceRules.CenterGateAngle + TerraceRules.CenterGateHalfArc;
        /// <summary>Nada colgado baja de acá (m sobre la terraza): cabeza 1,8 + salto 1 m.</summary>
        public const float ClearHeight = 2.8f;
        /// <summary>Espesor del cristal y hueco bajo la cara de arriba de la losa (la cara de arriba del cristal queda 1 cm abajo, sin escalón).</summary>
        public const float GlassThickness = 0.08f, GlassDrop = 0.01f;
        /// <summary>Cielorraso de la terraza: la tapa de abajo del aro dorado del techo (TowerBuilder.RoofMesh: TerraceY + RoofPostHeight − 0,4).</summary>
        public const float CeilingHeight = TowerBuilder.RoofPostHeight - 0.4f;
        public const string GlassMaterialPath = "Assets/_Project/Materials/TerraceGlass.mat";

        private const float RailHeight = MapTutorial.RailHeight;
        /// <summary>Boca de la escalera que sube del piso 2 (ahí ya está su baranda torneada: no se repite). Igual que MapTutorial.StairRailFrom.</summary>
        private const float StairFrom = 146f, StairTo = TowerBuilder.RampTurn + 1f;
        private const float BalusterSpacing = 0.24f;

        private static readonly Color Wood = new Color(0.5f, 0.33f, 0.2f);
        private static readonly Color WoodLight = new Color(0.6f, 0.41f, 0.25f);
        private static readonly Color WoodDark = new Color(0.3f, 0.19f, 0.12f);
        private static readonly Color Iron = new Color(0.2f, 0.2f, 0.23f);
        private static readonly Color Brass = new Color(0.78f, 0.6f, 0.3f);
        /// <summary>Grabado del cristal: dorado apenas encendido (HDR leve, el bloom lo hace brillar sin encandilar).</summary>
        private static readonly Color Engraving = new Color(1.35f, 1.02f, 0.45f);
        private static readonly Color Wax = new Color(0.95f, 0.9f, 0.78f);
        private static readonly Color Flame = new Color(3.2f, 2f, 0.7f);
        private static readonly Color Rope = new Color(0.55f, 0.45f, 0.32f);
        private static readonly Color[] Pennants =
        {
            new Color(0.78f, 0.24f, 0.2f), new Color(0.93f, 0.86f, 0.66f), new Color(0.2f, 0.5f, 0.56f), new Color(0.88f, 0.66f, 0.22f),
        };

        /// <summary>Arma todo bajo la torre (<paramref name="tower"/> = objeto "Tower", origen en la base). Devuelve los triángulos.</summary>
        public static int Build(Transform tower, Material material)
        {
            if (tower == null) { Debug.LogError("[Mapa] TowerTerrace: falta la torre"); return 0; }
            int tris = 0;
            tris += Glass(tower, material);
            tris += Visual(tower, material, "Terrace_RailTurned", TurnedRail());
            tris += Visual(tower, material, "Terrace_Lanterns", Lanterns());
            tris += Visual(tower, material, "Terrace_Chandelier", Chandelier());
            tris += Visual(tower, material, "Terrace_Pennants", PennantStrings());
            var light = new GameObject("Terrace_ChandelierLight").AddComponent<Light>();
            light.transform.SetParent(tower, false);
            light.transform.localPosition = new Vector3(0f, TowerBuilder.TerraceY + ClearHeight + 0.3f, 0f);
            light.type = LightType.Point;
            light.color = TowerBuilder.WarmLight;
            light.range = 7f;
            light.intensity = 1.6f;
            light.shadows = LightShadows.None;
            Debug.Log($"[Mapa] terraza: cristal rompible (fisica10), 10 faroles, araña, banderines y baranda torneada ({tris} tris)");
            return tris;
        }

        private static int Visual(Transform parent, Material material, string name, LowPolyMesh b)
        {
            var mesh = MapBuilder.SaveMesh(b.Build(name));
            MapBuilder.Place(name, parent, mesh, material, parent.position, Quaternion.identity).isStatic = true;
            return b.TriangleCount;
        }

        // ---------------------------------------------------------------- cristal

        private const int GlassSides = TowerBuilder.Sides * 2;

        /// <summary>
        /// Disco de cristal (submalla 0, material transparente) con el grabado dorado encima (submalla 1, material del mapa): así al romperse
        /// se apagan juntos. Collider convexo del mismo prisma (sólido, 10 cm). La rotura (perfil Vidrio, ImpactBreakable, sonido) la agrega
        /// <see cref="MapGlass.MakeBreakable"/> de física; las esquirlas salen del DebrisPool con el material del cristal (submalla 0).
        /// </summary>
        private static int Glass(Transform tower, Material material)
        {
            float top = TowerBuilder.TerraceY - GlassDrop, bottom = top - GlassThickness;
            const float r = TowerBuilder.TerraceGlassRadius - 0.01f;
            var b = new LowPolyMesh();
            Prism(b, r, 0f, 360f, 0f, r, bottom, top);
            b.NextSubmesh();
            EngravingInto(b, 0f, r, 0f, 360f, top);
            var glassMaterial = GlassMaterial();
            var go = MapBuilder.Place(GlassName, tower, MapBuilder.SaveMesh(b.Build(GlassName)), glassMaterial, tower.position, Quaternion.identity);
            go.GetComponent<MeshRenderer>().sharedMaterials = new[] { glassMaterial, material };

            var hull = new LowPolyMesh();
            Prism(hull, r, 0f, 360f, 0f, r, top - 0.1f, top, TowerBuilder.Sides);
            var col = go.AddComponent<MeshCollider>();
            col.sharedMesh = MapBuilder.SaveMesh(hull.Build(GlassName + "_Collider"));
            col.convex = true;

            // Marco de bronce: un aro fino sobre el borde de la losa (tapa la junta del cristal con la piedra).
            var frame = new LowPolyMesh();
            const float f0 = TowerBuilder.TerraceGlassRadius - 0.08f, f1 = TowerBuilder.RampInner - 0.12f;
            float fy = TowerBuilder.TerraceY;
            for (int i = 0; i < GlassSides; i++)
            {
                float a0 = i * 360f / GlassSides, a1 = (i + 1) * 360f / GlassSides;
                frame.Quad(TowerBuilder.Polar(f0, a0, fy + 0.015f), TowerBuilder.Polar(f0, a1, fy + 0.015f), TowerBuilder.Polar(f1, a1, fy + 0.015f), TowerBuilder.Polar(f1, a0, fy + 0.015f), Brass);
                frame.Quad(TowerBuilder.Polar(f0, a1, top - 0.02f), TowerBuilder.Polar(f0, a1, fy + 0.015f), TowerBuilder.Polar(f0, a0, fy + 0.015f), TowerBuilder.Polar(f0, a0, top - 0.02f), Brass * 0.8f);
                frame.Quad(TowerBuilder.Polar(f1, a0, fy), TowerBuilder.Polar(f1, a0, fy + 0.015f), TowerBuilder.Polar(f1, a1, fy + 0.015f), TowerBuilder.Polar(f1, a1, fy), Brass * 0.8f);
            }
            int tris = b.TriangleCount + Visual(tower, material, "TerraceGlass_Frame", frame);

            MapGlass.MakeBreakable(go);
            return tris;
        }

        /// <summary>Prisma (o cuña) entre dos ángulos y dos radios (rIn 0 = con centro). <paramref name="sides"/>: lados del arco.</summary>
        private static void Prism(LowPolyMesh b, float rMax, float a0, float a1, float rIn, float rOut, float y0, float y1, int sides = -1)
        {
            if (sides < 0) sides = Mathf.Max(1, Mathf.RoundToInt((a1 - a0) / 360f * GlassSides));
            Color c = Color.white;
            for (int i = 0; i < sides; i++)
            {
                float s0 = Mathf.Lerp(a0, a1, (float)i / sides), s1 = Mathf.Lerp(a0, a1, (float)(i + 1) / sides);
                Vector3 o0 = TowerBuilder.Polar(rOut, s0, 0f), o1 = TowerBuilder.Polar(rOut, s1, 0f);
                Vector3 i0 = TowerBuilder.Polar(rIn, s0, 0f), i1 = TowerBuilder.Polar(rIn, s1, 0f);
                Vector3 up = Vector3.up * y1, dn = Vector3.up * y0;
                b.Quad(i0 + up, i1 + up, o1 + up, o0 + up, c);                 // arriba
                b.Quad(i1 + dn, i0 + dn, o0 + dn, o1 + dn, c);                 // abajo
                b.Quad(o0 + dn, o0 + up, o1 + up, o1 + dn, c);                 // canto externo
                if (rIn > 0.01f) b.Quad(i1 + dn, i1 + up, i0 + up, i0 + dn, c); // canto interno
            }
            if (a1 - a0 < 359.9f)
            {
                // Caras de corte (las piezas): de rIn a rOut en a0 y en a1.
                Vector3 up = Vector3.up * y1, dn = Vector3.up * y0;
                b.Quad(TowerBuilder.Polar(rIn, a0, 0f) + dn, TowerBuilder.Polar(rIn, a0, 0f) + up, TowerBuilder.Polar(rOut, a0, 0f) + up, TowerBuilder.Polar(rOut, a0, 0f) + dn, c);
                b.Quad(TowerBuilder.Polar(rOut, a1, 0f) + dn, TowerBuilder.Polar(rOut, a1, 0f) + up, TowerBuilder.Polar(rIn, a1, 0f) + up, TowerBuilder.Polar(rIn, a1, 0f) + dn, c);
            }
        }

        /// <summary>
        /// Grabado dorado (el «círculo dorado» de la propuesta): dos aros concéntricos, 8 marcas entre ellos y una estrella de 8 puntas
        /// en el medio, 3 mm sobre el cristal (solo lo que cae entre esos radios y ángulos).
        /// </summary>
        private static void EngravingInto(LowPolyMesh b, float rIn, float rOut, float a0, float a1, float top)
        {
            float y = top + 0.003f;
            const int steps = 72;
            void Ring(float r0, float r1)
            {
                if (r1 <= rIn || r0 >= rOut) return;
                float lo = Mathf.Max(r0, rIn), hi = Mathf.Min(r1, rOut);
                for (int i = 0; i < steps; i++)
                {
                    float s0 = i * 360f / steps, s1 = (i + 1) * 360f / steps;
                    if (!Inside((s0 + s1) * 0.5f, a0, a1)) continue;
                    b.Quad(TowerBuilder.Polar(lo, s0, y), TowerBuilder.Polar(lo, s1, y), TowerBuilder.Polar(hi, s1, y), TowerBuilder.Polar(hi, s0, y), Engraving);
                }
            }
            Ring(3.05f, 3.2f);
            Ring(2.2f, 2.28f);
            Ring(0.62f, 0.68f);
            // Marcas radiales entre los aros (cada 45°, corridas 22,5° de la estrella).
            for (int k = 0; k < 8; k++)
            {
                float a = 22.5f + k * 45f;
                if (!Inside(a, a0, a1) || 2.3f < rIn || 3.03f > rOut) continue;
                b.Quad(TowerBuilder.Polar(2.3f, a - 1.2f, y), TowerBuilder.Polar(2.3f, a + 1.2f, y), TowerBuilder.Polar(3.03f, a + 0.9f, y), TowerBuilder.Polar(3.03f, a - 0.9f, y), Engraving);
            }
            // Estrella: 8 rombos finos del aro chico al aro mediano.
            for (int k = 0; k < 8; k++)
            {
                float a = k * 45f;
                if (!Inside(a, a0, a1) || 0.7f < rIn || 2.18f > rOut) continue;
                Vector3 tip = TowerBuilder.Polar(2.18f, a, y), root = TowerBuilder.Polar(0.7f, a, y);
                Vector3 l = TowerBuilder.Polar(1.05f, a - 6f, y), rr = TowerBuilder.Polar(1.05f, a + 6f, y);
                b.Tri(root, tip, l, Engraving);
                b.Tri(root, rr, tip, Engraving);
            }
        }

        private static bool Inside(float angle, float a0, float a1) => Mathf.Repeat(angle - a0, 360f) < (a1 - a0) || a1 - a0 >= 359.9f;

        /// <summary>Cristal: URP Lit transparente, celeste muy leve y muy liso. Se crea una vez.</summary>
        private static Material GlassMaterial()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(GlassMaterialPath);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "TerraceGlass" };
            m.SetColor("_BaseColor", new Color(0.78f, 0.92f, 1f, 0.24f));
            m.SetFloat("_Smoothness", 0.95f);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", 5f); m.SetFloat("_DstBlend", 10f); m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            AssetDatabase.CreateAsset(m, GlassMaterialPath);
            return m;
        }

        // ---------------------------------------------------------------- baranda torneada

        /// <summary>
        /// Baranda interior (r = RampInner) torneada: balaustres cada <see cref="BalusterSpacing"/> m, pasamanos redondeado y zócalo, pilares con
        /// perilla en las puntas. Salta la boca de la escalera y el paso al centro. Solo se ve: los colliders son los de MapTutorial.
        /// </summary>
        private static LowPolyMesh TurnedRail()
        {
            var b = new LowPolyMesh();
            float y = TowerBuilder.TerraceY;
            RailArc(b, StairTo, GateFrom, y);
            RailArc(b, GateTo, 360f + StairFrom, y);
            return b;
        }

        private static void RailArc(LowPolyMesh b, float from, float to, float y)
        {
            const float r = TowerBuilder.RampInner;
            float length = (to - from) * Mathf.Deg2Rad * r;
            int balusters = Mathf.Max(1, Mathf.RoundToInt(length / BalusterSpacing));
            for (int i = 1; i < balusters; i++)
            {
                float a = Mathf.Lerp(from, to, (float)i / balusters);
                Baluster(b, TowerBuilder.Polar(r, a, 0f), y + 0.09f, y + RailHeight - 0.05f, WoodLight);
            }
            Newel(b, TowerBuilder.Polar(r, from, 0f), y);
            Newel(b, TowerBuilder.Polar(r, to, 0f), y);
            int segments = Mathf.Max(2, Mathf.CeilToInt((to - from) / 4f));
            for (int i = 0; i < segments; i++)
            {
                float a0 = Mathf.Lerp(from, to, (float)i / segments), a1 = Mathf.Lerp(from, to, (float)(i + 1) / segments);
                Vector3 p0 = TowerBuilder.Polar(r, a0, 0f), p1 = TowerBuilder.Polar(r, a1, 0f);
                Vector3 mid = (p0 + p1) * 0.5f, d = p1 - p0;
                var rot = Quaternion.LookRotation(d.normalized);
                float len = d.magnitude + 0.01f;
                // Pasamanos: caja ancha con una tapa angosta encima (se lee redondeado) y zócalo abajo.
                b.Box(Matrix4x4.TRS(mid + Vector3.up * (y + RailHeight - 0.04f), rot, Vector3.one), new Vector3(0.11f, 0.06f, len), Wood);
                b.Box(Matrix4x4.TRS(mid + Vector3.up * (y + RailHeight - 0.0f), rot, Vector3.one), new Vector3(0.07f, 0.03f, len), WoodLight);
                b.Box(Matrix4x4.TRS(mid + Vector3.up * (y + 0.06f), rot, Vector3.one), new Vector3(0.09f, 0.06f, len), WoodDark);
            }
        }

        // Perfiles torneados (fracción de alto, radio), como los de la escalera de TowerBuilder.
        private static readonly Vector2[] BalusterProfile =
        {
            new Vector2(0f, 0.034f), new Vector2(0.1f, 0.022f), new Vector2(0.3f, 0.02f), new Vector2(0.42f, 0.036f),
            new Vector2(0.54f, 0.02f), new Vector2(0.88f, 0.018f), new Vector2(1f, 0.03f),
        };
        private static readonly Vector2[] KnobProfile = { new Vector2(0f, 0.03f), new Vector2(0.35f, 0.065f), new Vector2(0.7f, 0.055f), new Vector2(1f, 0f) };

        private static void Baluster(LowPolyMesh b, Vector3 at, float y0, float y1, Color color) => Turned(b, at, y0, y1, BalusterProfile, color);

        private static void Newel(LowPolyMesh b, Vector3 at, float y)
        {
            var m = Matrix4x4.TRS(at, Quaternion.Euler(0f, 45f, 0f), Vector3.one);
            float top = y + RailHeight + 0.12f;
            b.Frustum(m, 0.075f, 0.075f, y, top, 4, WoodDark, false);
            b.Frustum(m, 0.1f, 0.1f, top, top + 0.05f, 4, WoodDark, true, true);
            Turned(b, at, top + 0.05f, top + 0.2f, KnobProfile, Brass);
        }

        private static void Turned(LowPolyMesh b, Vector3 center, float y0, float y1, Vector2[] profile, Color color)
        {
            var at = Matrix4x4.TRS(center, Quaternion.Euler(0f, 30f, 0f), Vector3.one);
            float height = y1 - y0;
            for (int i = 0; i + 1 < profile.Length; i++)
                b.Frustum(at, profile[i].y, profile[i + 1].y, y0 + profile[i].x * height, y0 + profile[i + 1].x * height, 6, color, false);
        }

        // ---------------------------------------------------------------- faroles, araña y banderines

        private const float LanternHeight = 0.36f, LanternRadius = TowerBuilder.PostRadius - 0.5f;
        private static float BracketY => TowerBuilder.TerraceY + CeilingHeight - 0.15f;

        /// <summary>
        /// Un farol de Coco en cada poste del techo: ménsula de hierro con tornapunta hacia el centro, cadena corta y la linterna encendida
        /// (vidrio HDR, sin luz propia: diez luces serían caras en Quest; alumbra la araña). La base queda sobre <see cref="ClearHeight"/>.
        /// </summary>
        private static LowPolyMesh Lanterns()
        {
            var b = new LowPolyMesh();
            float hook = BracketY;
            float bottom = TowerBuilder.TerraceY + ClearHeight + 0.06f;
            float chain = hook - bottom - LanternHeight;
            for (int p = 0; p < TowerBuilder.RoofPosts; p++)
            {
                float a = p * 360f / TowerBuilder.RoofPosts;
                Vector3 post = TowerBuilder.Polar(TowerBuilder.PostRadius - 0.16f, a, hook);
                Vector3 tip = TowerBuilder.Polar(LanternRadius - 0.04f, a, hook);
                var rot = Quaternion.LookRotation((tip - post).normalized);
                b.Box(Matrix4x4.TRS((post + tip) * 0.5f, rot, Vector3.one), new Vector3(0.04f, 0.04f, Vector3.Distance(post, tip) + 0.04f), Iron);
                // Tornapunta: del poste, 0,3 m más abajo, a la mitad del brazo.
                Vector3 low = post + Vector3.down * 0.3f, mid = Vector3.Lerp(post, tip, 0.55f);
                b.Box(Matrix4x4.TRS((low + mid) * 0.5f, Quaternion.LookRotation((mid - low).normalized), Vector3.one), new Vector3(0.03f, 0.03f, Vector3.Distance(low, mid)), Iron);
                // Voluta en la punta del brazo y aro del poste.
                b.Frustum(Matrix4x4.Translate(tip), 0.035f, 0.035f, -0.03f, 0.03f, 6, Brass, true, true);
                b.Frustum(Matrix4x4.Translate(TowerBuilder.Polar(TowerBuilder.PostRadius, a, hook)), 0.185f, 0.185f, -0.04f, 0.04f, 6, Iron, true, true);
                WhaProps.CocoLanternInto(b, TowerBuilder.Polar(LanternRadius - 0.04f, a, bottom), LanternHeight, TowerBuilder.LanternGlow, Mathf.Max(0f, chain));
            }
            return b;
        }

        private static float HubY => TowerBuilder.TerraceY + CeilingHeight - 0.12f;

        /// <summary>
        /// Arañita de velas sobre el centro del cristal: florón en el cielorraso, vara con cadena, aro de bronce de 8 brazos con velas
        /// encendidas y una perilla abajo. Lo más bajo queda sobre <see cref="ClearHeight"/>.
        /// </summary>
        private static LowPolyMesh Chandelier()
        {
            var b = new LowPolyMesh();
            float ceiling = TowerBuilder.TerraceY + CeilingHeight;
            float ringY = TowerBuilder.TerraceY + ClearHeight + 0.22f;   // perilla de abajo: ringY − 0,2
            b.Frustum(Matrix4x4.identity, 0.22f, 0.12f, ceiling - 0.05f, ceiling - 0.001f, 8, Brass, false, true);   // florón
            b.Box(Matrix4x4.Translate(new Vector3(0f, (ceiling + ringY) * 0.5f, 0f)), new Vector3(0.03f, ceiling - ringY, 0.03f), Iron);
            b.Frustum(Matrix4x4.Translate(new Vector3(0f, HubY, 0f)), 0.06f, 0.06f, -0.03f, 0.03f, 8, Brass, true, true);   // nudo de los banderines
            const float ringR = 0.55f;
            // Aro: 16 tramos.
            for (int i = 0; i < 16; i++)
            {
                Vector3 q0 = TowerBuilder.Polar(ringR, i * 22.5f, ringY), q1 = TowerBuilder.Polar(ringR, (i + 1) * 22.5f, ringY);
                b.Box(Matrix4x4.TRS((q0 + q1) * 0.5f, Quaternion.LookRotation((q1 - q0).normalized), Vector3.one), new Vector3(0.035f, 0.035f, Vector3.Distance(q0, q1) + 0.02f), Brass);
            }
            // Cuenco central y perilla de abajo.
            b.Frustum(Matrix4x4.Translate(new Vector3(0f, ringY, 0f)), 0.06f, 0.16f, -0.12f, 0.03f, 8, Brass, true, false);
            b.Frustum(Matrix4x4.Translate(new Vector3(0f, ringY - 0.12f, 0f)), 0.06f, 0f, 0f, -0.08f, 8, Brass, false);
            for (int k = 0; k < 8; k++)
            {
                float a = k * 45f + 11.25f;
                Vector3 c = TowerBuilder.Polar(ringR, a, ringY);
                Vector3 hub = new Vector3(0f, ringY, 0f);
                b.Box(Matrix4x4.TRS((c + hub) * 0.5f, Quaternion.LookRotation((c - hub).normalized), Vector3.one), new Vector3(0.025f, 0.025f, ringR), Brass);   // brazo
                b.Frustum(Matrix4x4.Translate(c), 0.03f, 0.05f, 0.015f, 0.05f, 6, Brass, true, true);                                                         // platillo
                b.Frustum(Matrix4x4.Translate(c), 0.022f, 0.022f, 0.05f, 0.17f, 6, Wax);                                                                      // vela
                b.Frustum(Matrix4x4.Translate(c), 0.016f, 0f, 0.175f, 0.235f, 5, Flame, false);                                                               // llama
                // Cadenitas del aro al nudo.
                if ((k & 1) == 0)
                {
                    Vector3 top = new Vector3(0f, ceiling - 0.06f, 0f);
                    b.Box(Matrix4x4.TRS((c + top) * 0.5f, Quaternion.LookRotation((top - c).normalized), Vector3.one), new Vector3(0.012f, 0.012f, Vector3.Distance(c, top)), Iron);
                }
            }
            return b;
        }

        /// <summary>
        /// Banderines: diez cuerdas del nudo de la araña a la ménsula de cada poste, con una panza leve, y triangulitos de tela de dos caras
        /// alternando rojo, crema, verde agua y mostaza. La punta más baja queda sobre <see cref="ClearHeight"/>.
        /// </summary>
        private static LowPolyMesh PennantStrings()
        {
            var b = new LowPolyMesh();
            const float sag = 0.18f, flagHeight = 0.17f, flagWidth = 0.2f, spacing = 0.36f;
            Vector3 start = new Vector3(0f, HubY, 0f);
            int seq = 0;
            for (int p = 0; p < TowerBuilder.RoofPosts; p++)
            {
                float a = p * 360f / TowerBuilder.RoofPosts;
                Vector3 end = TowerBuilder.Polar(TowerBuilder.PostRadius - 0.2f, a, BracketY + 0.08f);
                Vector3 At(float t) => Vector3.Lerp(start, end, t) + Vector3.down * (sag * 4f * t * (1f - t));
                const int ropeSegments = 10;
                for (int i = 0; i < ropeSegments; i++)
                {
                    Vector3 q0 = At((float)i / ropeSegments), q1 = At((float)(i + 1) / ropeSegments);
                    b.Box(Matrix4x4.TRS((q0 + q1) * 0.5f, Quaternion.LookRotation((q1 - q0).normalized), Vector3.one), new Vector3(0.012f, 0.012f, Vector3.Distance(q0, q1) + 0.005f), Rope);
                }
                float length = Vector3.Distance(start, end);
                int flags = Mathf.FloorToInt((length - 0.5f) / spacing);
                for (int f = 0; f < flags; f++)
                {
                    float t0 = (0.35f + f * spacing) / length, t1 = t0 + flagWidth / length;
                    Vector3 l = At(t0), r = At(t1);
                    Vector3 tip = (l + r) * 0.5f + Vector3.down * flagHeight;
                    Color c = Pennants[seq++ % Pennants.Length];
                    b.Tri(l, r, tip, c);
                    b.Tri(r, l, tip, c * 0.85f);
                }
            }
            return b;
        }
    }
}
