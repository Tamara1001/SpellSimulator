using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Core;
using SpellSimulator.Glyphs;
using SpellSimulator.World;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Estructuras chicas del modo Libre (bloque 6 del plan): torre de vigia, dos cabanas, cueva, cuatro peñascos de
    /// cobertura, circulo de piedras, santuario con estacion de reciclaje, puesto de suministros y los cuatro portales
    /// (estudio de la torre, vigia, circulo y cueva). Dan puntos de reaparicion (cofres, bandejas), tinteros fijos,
    /// coberturas y alturas para PvP, libros de aprendizaje y terminales de portal.
    /// Los sitios salen solo de <see cref="ValleyShape"/> (deterministas, <see cref="Sites"/>): lejos del lago, el arroyo, la
    /// loma de la torre, el campo, los caminos y las zonas de practica; se limpian los pinos y rocas que caen encima.
    /// Todo cuelga de Map/Structs (se rehace con el mapa). Lo llama MapBuilder.Build despues de CanvasDesigns.
    /// Presupuesto Quest/WebGL: una malla por estructura con el material compartido, una luz tenue en la cueva y una por
    /// portal (apagada hasta que se abre). Los portales son anillos de piedra con disco animado (PortalVisuals).
    /// </summary>
    public static partial class MapStructures
    {
        public const string RootName = "Structs";
        private const string Prefix = "Struct_";
        private const string PortalMaterialPath = "Assets/_Project/Materials/PortalSurface.mat";

        // Reaparicion (s). Ninguna estructura regala oro: solo el relicario del santuario, lento.
        private const float PaperCooldown = 25f, StoneCooldown = 45f, MetalCooldown = 90f, GoldCooldown = 600f;

        // Paleta compartida con MapLab (internal): madera, piedra, revoque, tela y laton.
        internal static readonly Color WoodA = new Color(0.45f, 0.3f, 0.19f);
        internal static readonly Color WoodB = new Color(0.33f, 0.21f, 0.13f);
        internal static readonly Color Plank = new Color(0.58f, 0.41f, 0.26f);
        internal static readonly Color StoneA = new Color(0.68f, 0.64f, 0.57f);
        internal static readonly Color StoneB = new Color(0.52f, 0.49f, 0.44f);
        private static readonly Color Rock = new Color(0.58f, 0.55f, 0.52f);
        internal static readonly Color Moss = new Color(0.36f, 0.55f, 0.27f);
        private static readonly Color CaveWall = new Color(0.3f, 0.28f, 0.28f);
        private static readonly Color CaveFloor = new Color(0.36f, 0.33f, 0.3f);
        internal static readonly Color Plaster = new Color(0.88f, 0.82f, 0.7f);
        private static readonly Color Roof = new Color(0.66f, 0.27f, 0.2f);
        private static readonly Color RoofDark = new Color(0.5f, 0.19f, 0.15f);
        internal static readonly Color Shutter = new Color(0.27f, 0.45f, 0.5f);
        internal static readonly Color Cloth = new Color(0.75f, 0.2f, 0.16f);
        internal static readonly Color ClothLight = new Color(0.95f, 0.9f, 0.78f);
        internal static readonly Color Iron = new Color(0.2f, 0.19f, 0.2f);
        internal static readonly Color Brass = new Color(0.8f, 0.62f, 0.28f);
        private static readonly Color Inlay = new Color(0.32f, 0.36f, 0.62f);
        private static readonly Color Rope = new Color(0.62f, 0.52f, 0.36f);
        private static readonly Vector2[] MenhirProfile = { new Vector2(-0.5f, 1f), new Vector2(-0.15f, 0.97f), new Vector2(0.28f, 0.8f), new Vector2(0.42f, 0.52f) };
        private static readonly Vector2[] MenhirStraight = { new Vector2(-0.5f, 1f), new Vector2(-0.1f, 0.98f), new Vector2(0.34f, 0.93f), new Vector2(0.43f, 0.78f) };
        private static readonly Color Crystal = new Color(0.55f, 0.85f, 0.95f);
        private static readonly Color CaveCrystal = new Color(0.62f, 0.93f, 1f);
        private static readonly Color CaveCrystalDeep = new Color(0.42f, 0.74f, 0.92f);
        private static readonly Color CaveCrystalTip = new Color(0.9f, 0.98f, 1f);
        private static readonly Color Cushion = new Color(0.55f, 0.16f, 0.2f);
        private static readonly Color PortalDark = new Color(0.09f, 0.07f, 0.16f);

        /// <summary>
        /// Mesas del campo VIEJO (estampas, herramientas, artilugios): se dejan libres. Se mantiene a proposito en su lugar de
        /// siempre: moverlo cambiaria los sitios de las demas estructuras y el frente del laboratorio (Docs/LABORATORIO_V3_PLAN.md, riesgo 1).
        /// El entrenamiento nuevo se protege aparte con <see cref="TrainingKeepOut"/>.
        /// </summary>
        private static readonly Vector2 StampArea = new Vector2(28f, -16.5f);

        /// <summary>
        /// Sitios preferidos de la cabaña 1 y del puesto de suministros: al NORTE de la torre, en la zona libre entre la cueva,
        /// la cabaña del bosque, la torre de vigía y el peñasco 4. Antes estaban al sur, en (12, -40) y (8, -22): se mudaron
        /// para dejarle lugar al entrenamiento (ValleyShape.TrainingOrigin). Find puede correrlos unos metros si el piso no es plano.
        /// </summary>
        public static readonly Vector2 CabinNorthPreferred = new Vector2(-8f, 46f), SupplyStallPreferred = new Vector2(10f, 48f);

        /// <summary>Radio (m) alrededor de <see cref="ValleyShape.TrainingOrigin"/> que la pista del laboratorio no puede pisar.</summary>
        public const float TrainingKeepOut = 12f;

        /// <summary>
        /// Laboratorio (Docs/MAPA_FLUJO_PLAN.md, D4 y paso 1): sitio FIJO en la pradera, a 20 m del nexo, con la pista hacia el este
        /// (hacia el circulo de piedras). No pasa por Find ni elige frente: la pradera es llana (desnivel medido 0,49 m en r = 10)
        /// y las reglas de Clear (campo, nexo, caminos) lo descartarian. Antes estaba en (47, -27) con el frente calculado.
        /// </summary>
        public static readonly Vector2 LaboratorySite = new Vector2(20f, -8f), LaboratoryFacing = new Vector2(1f, 0f);
        private const float LaboratoryRadius = 8f;
        public const float LaboratoryPlatformRadius = 5.2f;
        /// <summary>Pista delante de la plataforma (largo y ancho, m) que tiene que quedar despejada al elegir el frente.</summary>
        public const float LaboratoryTrackStart = 5.4f, LaboratoryTrackLength = 12f, LaboratoryTrackWidth = 10f;

        private static Material lit;
        private static Transform map;
        private static readonly StringBuilder report = new StringBuilder();

        // ---------------------------------------------------------------- sitios

        private struct Site
        {
            public Vector2 Pos;
            public Vector2 Front;
            public float Radius;
            /// <summary>Tiene piso propio (cabana, cueva): el pasto no crece adentro.</summary>
            public bool Floor;
            /// <summary>Radio del piso propio (0 = <see cref="Radius"/>): el laboratorio solo tapa el pasto bajo la plataforma.</summary>
            public float FloorRadius;
        }

        private static Dictionary<string, Site> sites;

        /// <summary>Sitios de las estructuras (centro, frente, radio). Puro y determinista: solo depende de ValleyShape.</summary>
        private static Dictionary<string, Site> Sites()
        {
            if (sites != null) return sites;
            var result = new Dictionary<string, Site>();
            var taken = new List<Site>();
            void Add(string name, Vector2 pos, Vector2 lookAt, float radius, bool floor, float floorRadius = 0f)
            {
                Vector2 front = lookAt - pos;
                var s = new Site { Pos = pos, Front = front.sqrMagnitude > 1e-4f ? front.normalized : Vector2.up, Radius = radius, Floor = floor, FloorRadius = floorRadius };
                result[name] = s;
                taken.Add(s);
            }

            // Torre de vigia: el punto mas alto con piso razonable al noreste (la rampa baja hacia el campo).
            Vector2 best = Polar(50f, 52f);
            float bestHeight = float.MinValue;
            for (float a = 25f; a <= 75f; a += 5f)
                for (float r = 46f; r <= 60f; r += 2f)
                {
                    Vector2 p = Polar(a, r);
                    Vector2 front = (ValleyShape.FieldCenter - p).normalized;
                    if (!Clear(p, 4.5f, false, taken) || Delta(p, 3f) > 1.6f) continue;
                    if (!Clear(p + front * 10f, 2f, false, taken)) continue;
                    float h = ValleyShape.Height(p.x, p.y);
                    if (h > bestHeight) { bestHeight = h; best = p; }
                }
            if (bestHeight == float.MinValue) Debug.LogWarning("[Estructuras] sin sitio ideal para la torre de vigia: se usa el preferido.");
            Add("Watchtower", best, ValleyShape.FieldCenter, 4.5f, false);

            Add("Cave", Find(Polar(122f, 61f), 6f, 6.5f, 1.4f, true, taken), Vector2.zero, 6.5f, true);
            Add("Cabin_1", Find(CabinNorthPreferred, 7f, 3.6f, 0.7f, false, taken), ValleyShape.Spawn, 3.6f, true);
            Add("Cabin_2", Find(new Vector2(-28f, 34f), 7f, 3.6f, 0.7f, false, taken), ValleyShape.TowerCenter, 3.6f, true);
            Add("StoneCircle", Find(new Vector2(50f, -10f), 6f, 5.8f, 0.8f, false, taken), ValleyShape.FieldCenter, 5.8f, false);
            // Campos de fuego y viento: sitios FIJOS (terreno aplanado en ValleyShape.Height). Se registran antes del santuario y los
            // penascos para que se corran ellos: el santuario pasa a (44, -38) y el penasco 1 a la zona este (Docs/MAPA_FLUJO_PLAN.md, paso 6).
            // Archivo (rotonda abierta, centro del anillo): fijo y con piso propio de 9 m (el pasto no crece adentro). Mira al norte, hacia el nexo.
            Add("Archive", ValleyShape.ArchiveCenter, ValleyShape.Spawn, 9f, true);
            Add("FireField", ValleyShape.FireFieldCenter, ValleyShape.ArchiveCenter, ValleyShape.ElementFieldRadius, true, ValleyShape.ElementFieldRadius * 0.7f);
            Add("WindField", ValleyShape.WindFieldCenter, ValleyShape.FieldCenter, ValleyShape.ElementFieldRadius, false);
            Add("Shrine", Find(new Vector2(44f, -38f), 6f, 3.8f, 0.6f, false, taken), ValleyShape.FieldCenter, 3.8f, false);
            Add("SupplyStall", Find(SupplyStallPreferred, 5f, 2.8f, 0.4f, false, taken), ValleyShape.Spawn, 2.8f, false);
            // El peñasco 3 estaba en (-6, -40), encima del Archivo y sus caminos: se mudo al sitio viejo del laboratorio (Docs/MAPA_FLUJO_PLAN.md, D15).
            // El peñasco 1 sale de (20, -28) (decision 2026-11-24): quedaba a 8,5 m del campo de viento. Se busca al noreste de la torre (28, 17): el este ya esta ocupado por el laboratorio, el circulo y el peñasco 3.
            Vector2[] crags = { new Vector2(28f, 17f), new Vector2(44f, 10f), new Vector2(47f, -27f), new Vector2(22f, 30f) };
            for (int i = 0; i < crags.Length; i++)
                Add("Crag_" + (i + 1), Find(crags[i], 7f, 6f, 1.8f, false, taken), ValleyShape.FieldCenter, 6f, false);

            // Tutoriales nuevos (al final: no mueven los sitios anteriores).
            // Campos de tierra y agua (paso 4-5 del rework, Docs/MAPA_FLUJO_PLAN.md): el taller de piedra pasa al sureste del Archivo, de cara al
            // sureste (hacia la montaña: lo que rompe o lanza no apunta al campo de viento ni al Archivo); el laboratorio del lago, a la orilla sur.
            Add("EarthWorkshop", Find(new Vector2(20f, -50f), 6f, 6f, 1.0f, false, taken), new Vector2(44f, -62f), 6f, false);
            Add("WaterLab", FindLakeside(5f, taken, 300f, 1.2f, 1.38f), ValleyShape.LakeCenter, 5f, false);   // tutoext30 fase B: pegado a la orilla (k de 1,38 hacia el agua; antes arrancaba en 1,7 y quedaba a ~10 m)

            // Laboratorio (al final: no mueve nada): sitio y frente fijos en la pradera; el pasto no atraviesa la plataforma.
            Add("Laboratory", LaboratorySite, LaboratorySite + LaboratoryFacing, LaboratoryRadius, true, LaboratoryPlatformRadius);

            sites = result;
            return sites;
        }

        /// <summary>True si (x, z) cae dentro del piso de una estructura cerrada (lo usa el pasto de MapDetails).</summary>
        public static bool Covers(float x, float z)
        {
            var p = new Vector2(x, z);
            foreach (var s in Sites().Values)
                if (s.Floor && Vector2.Distance(p, s.Pos) < (s.FloorRadius > 0f ? s.FloorRadius : s.Radius)) return true;
            return false;
        }

        /// <summary>Centro y frente (unitario, en XZ) de un sitio. Lo usa MapBuilder para el Laboratorio (MapLab).</summary>
        public static bool TryGetSite(string name, out Vector2 position, out Vector2 front)
        {
            if (Sites().TryGetValue(name, out Site s))
            {
                position = s.Pos;
                front = s.Front;
                return true;
            }
            position = Vector2.zero;
            front = Vector2.up;
            return false;
        }

        private static Vector2 Polar(float angleDeg, float radius) =>
            new Vector2(Mathf.Cos(angleDeg * Mathf.Deg2Rad), Mathf.Sin(angleDeg * Mathf.Deg2Rad)) * radius;

        /// <summary>Primer punto libre y con poco desnivel en anillos alrededor del preferido.</summary>
        private static Vector2 Find(Vector2 preferred, float search, float radius, float maxDelta, bool mountain, List<Site> taken)
        {
            for (float d = 0f; d <= search + 0.01f; d += 1.5f)
            {
                int n = d < 0.1f ? 1 : Mathf.Max(6, Mathf.RoundToInt(2f * Mathf.PI * d / 1.5f));
                for (int k = 0; k < n; k++)
                {
                    float a = k * Mathf.PI * 2f / n;
                    Vector2 p = preferred + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                    if (Clear(p, radius, mountain, taken) && Delta(p, radius * 0.8f) <= maxDelta) return p;
                }
            }
            Debug.LogWarning($"[Estructuras] sin sitio libre cerca de {preferred}: se usa el preferido.");
            return preferred;
        }

        /// <summary>
        /// Sitio junto a la orilla del lago (los demas sitios se alejan de el): prueba los angulos libres de zonas de practica
        /// (CanvasDesigns.LakeSpots) acercandose al agua hasta encontrar piso firme y plano.
        /// </summary>
        private static Vector2 FindLakeside(float radius, List<Site> taken, float firstAngle = float.NaN, float minLakeFactor = float.NaN, float startK = 1.7f)
        {
            var angles = new List<float> { 112f, 242f, 300f, 172f, 62f, 12f };
            if (!float.IsNaN(firstAngle)) { angles.Remove(firstAngle); angles.Insert(0, firstAngle); }
            foreach (float angle in angles)
                for (float k = startK; k >= Mathf.Min(1.25f, startK - 0.2f); k -= 0.05f)
                {
                    float a = angle * Mathf.Deg2Rad;
                    Vector2 p = ValleyShape.LakeCenter + new Vector2(Mathf.Cos(a) * ValleyShape.LakeRadii.x * k, Mathf.Sin(a) * ValleyShape.LakeRadii.y * k);
                    if (p.magnitude + radius > 63f) continue;
                    if (ValleyShape.LakeFactor(p.x, p.y) < (float.IsNaN(minLakeFactor) ? 1.2f + radius / 12f : minLakeFactor)) continue;
                    if (Vector2.Distance(p, ValleyShape.TowerCenter) < ValleyShape.HillRadius + 1f + radius) continue;
                    if (ValleyShape.RiverDistance(p.x, p.y) < ValleyShape.RiverHalfWidth + 3f + radius) continue;
                    if (ValleyShape.PathDistance(p.x, p.y) < ValleyShape.PathWidth + 1f + radius) continue;
                    bool free = true;
                    foreach (var t in taken)
                        if (Vector2.Distance(p, t.Pos) < t.Radius + radius + 3f) { free = false; break; }
                    if (free && Delta(p, radius * 0.7f) <= 0.6f) return p;
                }
            Debug.LogWarning("[Estructuras] sin sitio junto al lago para el laboratorio de agua: se usa uno aproximado.");
            return ValleyShape.LakeCenter + new Vector2(0f, -ValleyShape.LakeRadii.y * 1.7f);
        }

        /// <summary>Lejos del lago y sus zonas de practica, el arroyo, la loma, el campo, el spawn, los caminos y las otras estructuras.</summary>
        private static bool Clear(Vector2 p, float radius, bool mountain, List<Site> taken)
        {
            if (p.magnitude + radius > (mountain ? 70f : 63f)) return false;
            if (Vector2.Distance(p, ValleyShape.TowerCenter) < ValleyShape.HillRadius + 1f + radius) return false;
            if (Vector2.Distance(p, ValleyShape.FieldCenter) < ValleyShape.FieldRadius + 4f + radius) return false;
            if (Vector2.Distance(p, StampArea) < 5f + radius) return false;
            if (Vector2.Distance(p, ValleyShape.Spawn) < 8f + radius) return false;
            if (ValleyShape.LakeFactor(p.x, p.y) < 2.5f) return false;
            if (ValleyShape.RiverDistance(p.x, p.y) < ValleyShape.RiverHalfWidth + 4f + radius) return false;
            if (ValleyShape.PathDistance(p.x, p.y) < ValleyShape.PathWidth + 1f + radius) return false;
            // Zonas de practica junto a los senderos torre-lago y torre-campo (CanvasDesigns.PathSpots, hasta 7 m de la recta).
            if (Segment(p, ValleyShape.TowerCenter, ValleyShape.LakeCenter) < 8f + radius) return false;
            if (Segment(p, ValleyShape.TowerCenter, ValleyShape.FieldCenter) < 8f + radius) return false;
            foreach (var t in taken)
                if (Vector2.Distance(p, t.Pos) < t.Radius + radius + 3f) return false;
            return true;
        }

        /// <summary>Desnivel (m) del terreno en un cuadrado de semilado half.</summary>
        private static float Delta(Vector2 p, float half)
        {
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i <= 4; i++)
                for (int j = 0; j <= 4; j++)
                {
                    float h = ValleyShape.Height(p.x + Mathf.Lerp(-half, half, i / 4f), p.y + Mathf.Lerp(-half, half, j / 4f));
                    min = Mathf.Min(min, h);
                    max = Mathf.Max(max, h);
                }
            return max - min;
        }

        private static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return Vector2.Distance(p, a + ab * t);
        }

        // ---------------------------------------------------------------- entrada

        public static void Build(Transform mapRoot, Material material)
        {
            lit = material;
            map = mapRoot;
            report.Clear();
            portalRecipes = null;
            glyphDictionary = null;
            // Idempotente: Map se rehace entero, pero por las dudas se borran restos sueltos con el prefijo.
            foreach (var go in mapRoot.gameObject.scene.GetRootGameObjects())
                if (go.name.StartsWith(Prefix) || go.name == RootName) Object.DestroyImmediate(go);
            var old = mapRoot.Find(RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            if (GameObject.Find("PaperCanvas") == null || GameObject.Find("Inkwell") == null)
                Debug.LogWarning("[Estructuras] faltan PaperCanvas o Inkwell en la escena: sin papeles, placas ni tinteros.");

            var root = new GameObject(RootName).transform;
            root.SetParent(mapRoot, false);
            // Entrenamiento base: pinos y rocas fuera del area (el azar de los pinos no cambia: CanPlantTree queda igual).
            ClearVegetation(MapBuilder.Ground(ValleyShape.TrainingOrigin.x, ValleyShape.TrainingOrigin.y), TrainingKeepOut);
            var s = Sites();
            Watchtower(root, s["Watchtower"]);
            Cabin(root, s["Cabin_1"], 1, null, "Cabaña del norte");   // sin libro hasta que haya libros avanzados (paso 7)
            Cabin(root, s["Cabin_2"], 2, "spells-siege", "Cabaña del bosque");
            Cave(root, s["Cave"]);
            for (int i = 1; i <= 4; i++) Crag(root, s["Crag_" + i], i);
            StoneCircle(root, s["StoneCircle"]);
            Shrine(root, s["Shrine"]);
            SupplyStall(root, s["SupplyStall"]);
            EarthWorkshop(root, s["EarthWorkshop"]);
            WaterLab(root, s["WaterLab"]);
            // Vegetacion: los campos de elemento se despejan a 10 m (CanPlantTree no cambia: el azar del bosque queda igual).
            ClearVegetation(MapBuilder.Ground(ValleyShape.FireFieldCenter.x, ValleyShape.FireFieldCenter.y), 10f);
            ClearVegetation(MapBuilder.Ground(ValleyShape.WindFieldCenter.x, ValleyShape.WindFieldCenter.y), 10f);
            ClearVegetation(MapBuilder.Ground(ValleyShape.ArchiveCenter.x, ValleyShape.ArchiveCenter.y), 17f);
            Archive(root, s["Archive"]);
            FireField(root, s["FireField"]);
            WindField(root, s["WindField"]);
            StudyPortal(root);
            Debug.Log("[Estructuras] posiciones:\n" + report);
        }

        // ---------------------------------------------------------------- torre de vigia

        /// <summary>Plataforma de madera a ~4 m con baranda, techo a cuatro aguas y rampa hacia el campo. Arriba: portal, cofre de piedra y pizarra.</summary>
        private static void Watchtower(Transform parent, Site site)
        {
            var t = StructRoot(parent, "Watchtower", site);
            const float post = 2.3f, edge = 2.45f, gap = 0.75f;
            HeightRange(t, -2.6f, 2.6f, -2.6f, 2.6f, out float min, out float max);
            float deck = max + 4.2f;
            var b = new LowPolyMesh();

            // Postes con zapata de piedra y cruces en los cuatro lados.
            var corners = new[] { new Vector2(-post, -post), new Vector2(post, -post), new Vector2(post, post), new Vector2(-post, post) };
            var feet = new float[4];
            for (int i = 0; i < 4; i++)
            {
                Vector2 c = corners[i];
                feet[i] = Rel(t, c.x, c.y);
                float g = feet[i] - 0.4f;
                Solid(b, t, new Vector3(c.x, (g + deck) * 0.5f, c.y), new Vector3(0.34f, deck - g, 0.34f), WoodB);
                B(b, new Vector3(c.x, feet[i] + 0.1f, c.y), new Vector3(0.6f, 0.4f, 0.6f), StoneB);
                Solid(b, t, new Vector3(c.x, deck + 1.75f, c.y), new Vector3(0.2f, 3.5f, 0.2f), WoodA);
            }
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                Vector2 a = corners[i], c = corners[j];
                Beam(b, new Vector3(a.x, feet[i] + 0.6f, a.y), new Vector3(c.x, deck - 0.45f, c.y), 0.12f, WoodB);
                Beam(b, new Vector3(c.x, feet[j] + 0.6f, c.y), new Vector3(a.x, deck - 0.45f, a.y), 0.12f, WoodB);
            }

            // Piso de tablas con vigas.
            Solid(b, t, new Vector3(0f, deck - 0.1f, 0f), new Vector3(5.2f, 0.2f, 5.2f), WoodB, Plank);
            for (int k = -4; k <= 4; k++) B(b, new Vector3(k * 0.55f, deck + 0.002f, 0f), new Vector3(0.025f, 0.006f, 5.1f), WoodB);
            foreach (float z in new[] { -1.2f, 1.2f }) B(b, new Vector3(0f, deck - 0.32f, z), new Vector3(5f, 0.24f, 0.2f), WoodB);

            // Baranda con hueco al frente (llegada de la rampa).
            foreach (float y in new[] { deck + 0.5f, deck + 1f })
            {
                B(b, new Vector3(0f, y, -edge), new Vector3(4.98f, 0.08f, 0.08f), WoodA);
                B(b, new Vector3(-edge, y, 0f), new Vector3(0.08f, 0.08f, 4.98f), WoodA);
                B(b, new Vector3(edge, y, 0f), new Vector3(0.08f, 0.08f, 4.98f), WoodA);
                foreach (float sx in new[] { -1f, 1f })
                    B(b, new Vector3(sx * (gap + edge) * 0.5f, y, edge), new Vector3(edge - gap, 0.08f, 0.08f), WoodA);
            }
            // Balaustres torneados (plan de estructuras #5, perfil como el de la escalera de la torre). Las esquinas las ponen
            // las filas de atrás y de adelante; los costados, solo los del medio.
            for (int k = 0; k <= 6; k++)
            {
                float u = -edge + k * (2f * edge / 6f);
                Baluster(b, new Vector3(u, deck, -edge), 1.04f, WoodB);
                if (k > 0 && k < 6)
                {
                    Baluster(b, new Vector3(-edge, deck, u), 1.04f, WoodB);
                    Baluster(b, new Vector3(edge, deck, u), 1.04f, WoodB);
                }
                if (Mathf.Abs(u) >= gap - 0.01f) Baluster(b, new Vector3(u, deck, edge), 1.04f, WoodB);
            }
            foreach (float sx in new[] { -1f, 1f }) B(b, new Vector3(sx * gap, deck + 0.6f, edge), new Vector3(0.12f, 1.2f, 0.12f), WoodB);
            // Colision de la baranda, mas gruesa que los listones. barandas23: a la altura de una baranda que se salta (antes 1,7 m, una
            // pared invisible sobre la madera de 1,04 m). El hueco del frente (llegada de la rampa) queda libre.
            // La cara de adentro queda donde estaba (edge - 0.06): la pizarra fija sigue delante del collider.
            const float railHeight = TowerBuilder.JumpableRail, railThick = 0.2f;
            float railAt = edge - 0.06f + railThick * 0.5f;
            Col(t, new Vector3(0f, deck + railHeight * 0.5f, -railAt), new Vector3(5.1f, railHeight, railThick));
            Col(t, new Vector3(-railAt, deck + railHeight * 0.5f, 0f), new Vector3(railThick, railHeight, 5.1f));
            Col(t, new Vector3(railAt, deck + railHeight * 0.5f, 0f), new Vector3(railThick, railHeight, 5.1f));
            foreach (float sx in new[] { -1f, 1f })
                Col(t, new Vector3(sx * (gap + edge) * 0.5f, deck + railHeight * 0.5f, railAt), new Vector3(edge - gap, railHeight, railThick));

            // Techo a cuatro aguas (cubre del fuego que cae): cuerpo oscuro y, encima, tejas rojas con el material de la torre.
            const float eaveRise = 3.45f, roofRise = 1.7f, roofHalf = 3.04f; // 4.3 m al vertice, girado 45 grados
            b.Frustum(Matrix4x4.TRS(new Vector3(0f, deck + eaveRise, 0f), Quaternion.Euler(0f, 45f, 0f), Vector3.one), 4.3f, 0f, 0f, roofRise, 4, RoofDark, false, true);
            var apex = new Vector3(0f, deck + eaveRise + roofRise, 0f);
            var eaves = new[] { new Vector3(-roofHalf, deck + eaveRise, -roofHalf), new Vector3(roofHalf, deck + eaveRise, -roofHalf),
                new Vector3(roofHalf, deck + eaveRise, roofHalf), new Vector3(-roofHalf, deck + eaveRise, roofHalf) };
            var tiles = new LowPolyMesh();
            for (int i = 0; i < 4; i++)
            {
                Vector3 e0 = eaves[i], e1 = eaves[(i + 1) % 4];
                Vector3 n = Vector3.Cross(apex - e0, e1 - e0).normalized;
                if (n.y < 0f) n = -n;
                UpTri(tiles, e0 + n * 0.012f, apex + n * 0.012f, e1 + n * 0.012f, Roof);
                Beam(b, e0 + Vector3.up * 0.04f, apex + Vector3.up * 0.04f, 0.1f, RoofDark); // cumbreras de las cuatro aristas
                Beam(b, e0 + Vector3.down * 0.07f, e1 + Vector3.down * 0.07f, 0.12f, WoodB);  // tabla del alero
            }
            PyramidRoofTiles(t, tiles, "Struct_Watchtower_Tejas", apex.y, roofRise / Mathf.Sqrt(roofRise * roofRise + roofHalf * roofHalf));
            // Remate de laton: base, bola facetada y aguja.
            b.Frustum(Matrix4x4.Translate(apex), 0.12f, 0.09f, 0f, 0.12f, 6, Brass);
            b.Frustum(Matrix4x4.Translate(apex + Vector3.up * 0.12f), 0.07f, 0.11f, 0f, 0.09f, 6, Brass, false);
            b.Frustum(Matrix4x4.Translate(apex + Vector3.up * 0.21f), 0.11f, 0.06f, 0f, 0.09f, 6, Brass, false);
            b.Frustum(Matrix4x4.Translate(apex + Vector3.up * 0.3f), 0.06f, 0f, 0f, 0.3f, 6, Brass, false);
            // Banderín (plan #5): mástil fino sobre la aguja y un gallardete rojo de dos caras, con una ondita.
            b.Frustum(Matrix4x4.Translate(apex + Vector3.up * 0.5f), 0.022f, 0.016f, 0f, 1.05f, 5, Brass);
            Pennant(b, apex + Vector3.up * 1.5f, 0.38f, 0.95f, Cloth);
            // Linterna de Coco colgada en el centro, bajo el techo (vidrio HDR, sin luz real): de noche se ve la atalaya de lejos.
            WhaProps.CocoLanternInto(b, new Vector3(0f, deck + 2.55f, 0f), 0.38f, TowerBuilder.LanternGlow, eaveRise - 2.55f - 0.38f);

            // Marco de la pizarra fija, sobre la baranda izquierda.
            Solid(b, t, new Vector3(-edge + 0.06f, deck + 1.3f, -0.6f), new Vector3(0.06f, 0.86f, 1.16f), WoodB);

            // Rampa de 30 grados hacia el frente, con listones, pasamanos y patas.
            float tan = Mathf.Tan(30f * Mathf.Deg2Rad);
            const float zTop = 2.55f;
            float run = deck / tan;
            for (int i = 0; i < 2; i++) run = Mathf.Max(3f, (deck - Rel(t, 0f, zTop + run)) / tan);
            var top = new Vector3(0f, deck, zTop);
            var bottom = new Vector3(0f, Rel(t, 0f, zTop + run), zTop + run);
            Vector3 dir = (bottom - top).normalized;
            float len = Vector3.Distance(top, bottom);
            Quaternion r = Quaternion.LookRotation(dir);
            Vector3 mid = (top + bottom + dir * 0.4f) * 0.5f + r * new Vector3(0f, -0.07f, 0f);
            var rampSize = new Vector3(1.3f, 0.14f, len + 0.4f);
            b.Box(Matrix4x4.TRS(mid, r, Vector3.one), rampSize, WoodB, Plank);
            RotCol(t, "RampCollider", mid, r, rampSize);
            for (float s = 0.35f; s < len - 0.2f; s += 0.45f)
                b.Box(Matrix4x4.TRS(top + dir * s + r * new Vector3(0f, 0.02f, 0f), r, Vector3.one), new Vector3(1.2f, 0.04f, 0.06f), WoodB);
            foreach (float sx in new[] { -0.62f, 0.62f })
            {
                Vector3 side = r * new Vector3(sx, 0f, 0f);
                foreach (float s in new[] { 0.25f, len * 0.5f, len - 0.25f })
                    B(b, top + dir * s + side + Vector3.up * 0.47f, new Vector3(0.07f, 0.95f, 0.07f), WoodA);
                Beam(b, top + dir * 0.25f + side + Vector3.up * 0.95f, top + dir * (len - 0.25f) + side + Vector3.up * 0.95f, 0.07f, WoodA);
                // Colision del pasamanos (un tramo por lado): caminando no se cae por el costado; barandas23: a la altura de una baranda
                // que se salta (antes 1,2 m, sobre el pasamanos de 0,95).
                Vector3 railMid = top + dir * (len * 0.5f) + side + r * new Vector3(0f, TowerBuilder.JumpableRail * 0.5f, 0f);
                RotCol(t, "RampRailCollider", railMid, r, new Vector3(0.1f, TowerBuilder.JumpableRail, len - 0.5f));
                foreach (float s in new[] { len * 0.35f, len * 0.7f })
                {
                    Vector3 p = top + dir * s + r * new Vector3(sx * 0.8f, -0.14f, 0f);
                    float g = Rel(t, p.x, p.z) - 0.2f;
                    B(b, new Vector3(p.x, (p.y + g) * 0.5f, p.z), new Vector3(0.16f, Mathf.Max(0.1f, p.y - g), 0.16f), WoodB);
                }
            }
            Finish(t, b, "Struct_Watchtower");
            ClearVegetation(t.TransformPoint(new Vector3(0f, 0f, zTop + run * 0.5f)), run * 0.5f + 1.2f);

            BuildPortal(t, "watchtower", new Vector3(0f, deck, -1.55f), 0f, PortalBase.Floor);
            StandBook(t, "portals-heights", new Vector2(1.8f, 1.5f), Vector2.zero, deck);
            var chest = Chest(t, "SupplyChest_Watchtower", new Vector3(-1.6f, deck, 0.9f), 90f, true, out float chestTop);
            Supply(chest, MapContraptions.CreateRune(RuneKind.Stone, "RuneTemplate_Stone", chest.position, lit), chestTop + 0.07f, StoneCooldown, 2, "watchtower-stone");
            // Pizarra fija: la cara mira a la plataforma y el hechizo sale hacia afuera (lejos de quien dibuja).
            FixedCanvas(t, "Slate_Watchtower", t.TransformPoint(new Vector3(-edge + 0.1f, deck + 1.3f, -0.6f)), t.rotation * Quaternion.LookRotation(Vector3.left),
                1f, 0.7f, EmissionSide.AwayFromViewer);
            CanvasDesigns.Sign(t, lit, "Sign_Struct_Watchtower", t.TransformPoint(new Vector3(1.9f, 0f, zTop + run + 0.6f)), t.forward,
                "Torre de vigía", "Subí por la rampa:\naltura, portal\ny runas de piedra");
        }

        // ---------------------------------------------------------------- cabanas

        /// <summary>
        /// Cabana de entramado con techo a dos aguas, puerta abierta y una ventana. Adentro: mesa, tintero fijo, bandeja de papeles y un libro.
        /// casitas22 (propuesta B, elegida por Tamara 2026-12-09, estilo casa de Coco): zocalo de piedra, techo mas empinado, ojo de buey
        /// en el hastial, puerta en arco y una torrecita redonda con techo conico de tejas y banderin en la esquina del frente izquierda.
        /// </summary>
        private static void Cabin(Transform parent, Site site, int index, string bookId, string title)
        {
            string name = "Cabin_" + index;
            var t = StructRoot(parent, name, site);
            float yaw = t.eulerAngles.y;
            // La huella incluye la torrecita (sale por la esquina del frente izquierda).
            HeightRange(t, CabinTowerCenter.x - CabinTowerRadius, 2.7f, -2.2f, CabinTowerCenter.y + CabinTowerRadius, out float min, out float max);
            const float wall = 2.5f, rise = CabinRoofRise;
            float f = max + 0.2f, top = f + wall, ridge = top + rise, wy = f + wall * 0.5f, fb = min - 0.4f;
            var b = new LowPolyMesh();

            // Cimiento de piedra con piso de tablas.
            Solid(b, t, new Vector3(0f, (f + fb) * 0.5f, 0f), new Vector3(5.4f, f - fb, 4.4f), StoneB, Plank);
            for (int k = -4; k <= 4; k++) B(b, new Vector3(k * 0.55f, f + 0.002f, 0f), new Vector3(0.02f, 0.006f, 4f), WoodB);
            // casitas22: zocalo de piedra por fuera del revoque (4-6 cm, cada lado con otro espesor: sin caras coplanares).
            float plinthY = f + CabinPlinth * 0.5f;
            B(b, new Vector3(0f, plinthY, -2.125f), new Vector3(5.0f, CabinPlinth, 0.05f), StoneB, StoneA);
            B(b, new Vector3(-2.62f, plinthY, 0f), new Vector3(0.04f, CabinPlinth, 3.9f), StoneB, StoneA);
            B(b, new Vector3(2.62f, plinthY, 0f), new Vector3(0.04f, CabinPlinth, 3.9f), StoneB, StoneA);
            foreach (float sx in new[] { -1f, 1f }) B(b, new Vector3(sx * 1.575f, plinthY, 2.13f), new Vector3(1.75f, CabinPlinth, 0.06f), StoneB, StoneA);

            // Paredes: fondo e izquierda enteras; derecha con ventana; frente con puerta.
            Solid(b, t, new Vector3(0f, wy, -2f), new Vector3(5.2f, wall, 0.2f), Plaster);
            Solid(b, t, new Vector3(-2.5f, wy, 0f), new Vector3(0.2f, wall, 3.8f), Plaster);
            Solid(b, t, new Vector3(2.5f, f + 0.5f, 0f), new Vector3(0.2f, 1f, 3.8f), Plaster);
            Solid(b, t, new Vector3(2.5f, f + 2.2f, 0f), new Vector3(0.2f, 0.6f, 3.8f), Plaster);
            Solid(b, t, new Vector3(2.5f, f + 1.45f, -1.2f), new Vector3(0.2f, 0.9f, 1.4f), Plaster);
            Solid(b, t, new Vector3(2.5f, f + 1.45f, 1.2f), new Vector3(0.2f, 0.9f, 1.4f), Plaster);
            B(b, new Vector3(2.5f, f + 1.45f, 0f), new Vector3(0.24f, 0.06f, 1f), WoodB);
            B(b, new Vector3(2.5f, f + 1.45f, 0f), new Vector3(0.24f, 0.9f, 0.06f), WoodB);
            B(b, new Vector3(2.63f, f + 0.97f, 0f), new Vector3(0.14f, 0.06f, 1.15f), WoodB);
            // Postigos rojos como los de la torre (plan #3) y jardinera con flores bajo la ventana.
            foreach (float sz in new[] { -1f, 1f }) B(b, new Vector3(2.63f, f + 1.45f, sz * 0.8f), new Vector3(0.04f, 0.95f, 0.55f), CabinShutter);
            B(b, new Vector3(2.76f, f + 0.86f, 0f), new Vector3(0.22f, 0.16f, 1.05f), WoodB, Soil);
            var flowerHeads = new System.Collections.Generic.List<Vector3>();   // piedras-flores14: cabezas de sprite de Lucio
            var flowerGroups = new System.Collections.Generic.List<int[]>();
            for (int k = 0; k < 7; k++)
            {
                float z = -0.42f + k * 0.14f, hgt = 0.08f + 0.05f * ((k * 37) % 3);
                B(b, new Vector3(2.76f, f + 0.94f + hgt * 0.5f, z), new Vector3(0.06f, hgt, 0.04f), Leaf);
                flowerHeads.Add(new Vector3(2.76f, f + 0.99f + hgt, z));
                flowerGroups.Add(FlowerSprites.ByColor[k % FlowerSprites.ByColor.Length]);
            }
            // Vano de la puerta: x en [-0.65, 0.65] y hasta f + 2.1. El marco va metido en el vano (los montantes entran 6 cm en
            // la pared y no comparten cara con ella; el cabezal es menos profundo que los montantes): sin caras coplanares.
            Solid(b, t, new Vector3(-1.6f, wy, 2f), new Vector3(1.9f, wall, 0.2f), Plaster);
            Solid(b, t, new Vector3(1.6f, wy, 2f), new Vector3(1.9f, wall, 0.2f), Plaster);
            Solid(b, t, new Vector3(0f, f + 2.3f, 2f), new Vector3(1.3f, 0.4f, 0.2f), Plaster);
            foreach (float sx in new[] { -1f, 1f }) B(b, new Vector3(sx * 0.6f, f + 1.08f, 2f), new Vector3(0.13f, 2.16f, 0.28f), WoodB);
            B(b, new Vector3(0f, f + 2.12f, 2f), new Vector3(1.2f, 0.1f, 0.25f), WoodB);
            CabinDoorArch(b, f);
            // Puerta abierta hacia adentro, contra la pared del frente (bisagra junto al montante derecho).
            Solid(b, t, new Vector3(0.49f, f + 1.03f, 1.35f), new Vector3(0.06f, 2f, 1f), WoodA);
            B(b, new Vector3(0.445f, f + 1f, 0.95f), new Vector3(0.04f, 0.06f, 0.06f), Brass);
            // Entramado: esquineros y soleras (las soleras de los costados son mas chicas que las del frente y el fondo para
            // no compartir caras en las esquinas).
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    B(b, new Vector3(sx * 2.55f, wy, sz * 2.05f), new Vector3(0.28f, wall + 0.05f, 0.28f), WoodB);
            foreach (float sz in new[] { -1f, 1f }) B(b, new Vector3(0f, top + 0.06f, sz * 2.05f), new Vector3(5.4f, 0.14f, 0.26f), WoodB);
            foreach (float sx in new[] { -1f, 1f }) B(b, new Vector3(sx * 2.55f, top + 0.055f, 0f), new Vector3(0.22f, 0.12f, 4.3f), WoodB);
            // Entramado por fuera (plan #3): viga a media altura y cruces en el fondo y en el costado izquierdo. Van 5 cm por fuera
            // del revoque (la cara de atrás de cada viga queda tapada contra la pared, sin caras coplanares hacia afuera).
            // casitas22: el entramado arranca sobre el zocalo.
            CabinTimber(b, new Vector3(0f, 0f, -2.1f), Vector3.right, Vector3.back, 4.82f, f + CabinPlinth, wall - CabinPlinth);
            CabinTimber(b, new Vector3(-2.6f, 0f, 0f), Vector3.forward, Vector3.left, 3.82f, f + CabinPlinth, wall - CabinPlinth);

            // Hastiales (de dos caras) y techo a dos aguas con cumbrera y chimenea.
            foreach (float sx in new[] { -1f, 1f })
            {
                var a = new Vector3(sx * 2.5f, top, -2.1f);
                var c = new Vector3(sx * 2.5f, top, 2.1f);
                var p = new Vector3(sx * 2.5f, ridge, 0f);
                b.Tri(a, p, c, Plaster);
                b.Tri(c, p, a, Plaster);
            }
            // casitas22: ojo de buey en el hastial de la ventana (+X): aro de madera y vidrio tibio, por fuera del hastial.
            var porthole = Matrix4x4.TRS(new Vector3(2.5f, top + rise * 0.4f, 0f), Quaternion.Euler(0f, 0f, -90f), Vector3.one);
            b.Frustum(porthole, 0.34f, 0.34f, 0f, 0.06f, 8, WoodB);
            b.Frustum(porthole, 0.24f, 0.24f, 0.06f, 0.075f, 8, CabinGlass);
            float slope = Mathf.Atan2(rise, 2.1f);
            float len = (2.1f + 0.45f) / Mathf.Cos(slope);
            // Plan #3: tejas rojas con el material de la torre (StylizedRoof, UV de teja) en una malla aparte, 1,2 cm sobre la losa del techo.
            var tiles = new LowPolyMesh();
            foreach (float s in new[] { -1f, 1f })
            {
                var d = new Vector3(0f, -Mathf.Sin(slope), s * Mathf.Cos(slope));
                Quaternion r = Quaternion.LookRotation(d);
                Vector3 c = new Vector3(0f, ridge, 0f) + d * (len * 0.5f) + r * new Vector3(0f, 0.08f, 0f);
                var size = new Vector3(6f, 0.16f, len);
                b.Box(Matrix4x4.TRS(c, r, Vector3.one), size, RoofDark, RoofDark);
                RotCol(t, "RoofCollider", c, r, size);
                Vector3 T(float x, float z) => c + r * new Vector3(x, 0.08f + 0.012f, z);
                UpQuad(tiles, T(-3f, -len * 0.5f), T(3f, -len * 0.5f), T(3f, len * 0.5f), T(-3f, len * 0.5f), Roof);
            }
            CabinRoofTiles(t, tiles, "Struct_" + name + "_Tejas", ridge, slope);
            B(b, new Vector3(0f, ridge + 0.12f, 0f), new Vector3(6.1f, 0.16f, 0.2f), RoofDark);
            // Chimenea de piedra con remate (losa que sobresale y boca oscura).
            B(b, new Vector3(-1.4f, ridge - 0.45f, -0.9f), new Vector3(0.5f, 2.1f, 0.5f), StoneA);   // casitas22: mas alta, el techo es mas empinado
            B(b, new Vector3(-1.4f, ridge + 0.66f, -0.9f), new Vector3(0.62f, 0.12f, 0.62f), StoneB);
            B(b, new Vector3(-1.4f, ridge + 0.73f, -0.9f), new Vector3(0.3f, 0.02f, 0.3f), new Color(0.12f, 0.1f, 0.1f));
            // Linterna de Coco colgada de un brazo junto a la puerta (vidrio encendido por color HDR, sin luz real: Quest).
            B(b, new Vector3(0.98f, f + 2.25f, 2.3f), new Vector3(0.05f, 0.05f, 0.42f), WoodB);
            B(b, new Vector3(0.98f, f + 2.1f, 2.13f), new Vector3(0.06f, 0.36f, 0.06f), WoodB);
            WhaProps.CocoLanternInto(b, new Vector3(0.98f, f + 1.72f, 2.47f), 0.38f, TowerBuilder.LanternGlow, 0.13f);

            CabinTower(t, b, f, fb, top);

            // Atril con el libro (mira al centro de la cabana).
            var lectern = Matrix4x4.TRS(new Vector3(1.5f, f, -1.2f), Quaternion.Euler(0f, 180f, 0f), Vector3.one);
            b.Frustum(lectern, 0.25f, 0.12f, 0f, 0.1f, 6, WoodB);
            b.Box(lectern * Matrix4x4.Translate(new Vector3(0f, 0.6f, 0f)), new Vector3(0.1f, 1.1f, 0.1f), WoodB);
            b.Box(lectern * Matrix4x4.TRS(new Vector3(0f, 1.15f, 0f), Quaternion.Euler(-25f, 0f, 0f), Vector3.one), new Vector3(0.6f, 0.04f, 0.45f), WoodA);
            Col(t, new Vector3(1.5f, f + 0.6f, -1.2f), new Vector3(0.5f, 1.2f, 0.5f));
            Steps(b, t, 0f, 2.2f, 1.4f, f, StoneA);
            Finish(t, b, "Struct_" + name);
            FlowerSprites.Place(t, "FlowerHeads", flowerHeads, flowerGroups, 50 + index, t.position, t.rotation);

            TowerBuilder.Table(t, lit, "CabinTable", t.rotation * new Vector3(-1.2f, f, -1.35f), yaw, 1.6f, 0.7f);
            TowerBuilder.Chair(t, lit, t.rotation * new Vector3(-1.2f, f, -0.55f), yaw + 180f);
            float desk = f + 0.82f;
            FixedInkwell(t, "Inkwell_" + name, t.TransformPoint(new Vector3(-1.75f, desk, -1.45f)), yaw);
            var tray = Tray(t, "PaperTray_" + name, new Vector3(-0.75f, desk, -1.35f));
            Supply(tray, PaperTemplate("PaperTemplate"), 0.08f, PaperCooldown, 2, "cabin" + index + "-paper");
            // Easter eggs de WHA (pluma de Coco, varita de tinta, libro ilustrado) en la cabaña sin libro: pedido de Tamara, 2026-12-07.
            if (index == 1) MapEasterEggs.Place(t, lit, desk);
            Matrix4x4 bookAt = lectern * Matrix4x4.TRS(new Vector3(0f, 1.17f, 0f), Quaternion.Euler(-25f, 0f, 0f), Vector3.one);
            if (!string.IsNullOrEmpty(bookId)) Book(t, bookId, t.TransformPoint(bookAt.GetColumn(3)), t.rotation * bookAt.rotation);
            CanvasDesigns.Sign(t, lit, "Sign_Struct_" + name, t.TransformPoint(new Vector3(2.3f, 0f, 3.4f)), t.forward,
                title, string.IsNullOrEmpty(bookId) ? "Mesa con tinta\ny papeles" : "Mesa con tinta,\npapeles y un libro");
        }

        // Plan de estructuras #3 (cabañas): colores y piezas.
        private static readonly Color CabinShutter = new Color(0.62f, 0.17f, 0.15f);

        // ---------------------------------------------------------------- casitas22 (propuesta B: casa de Coco simplificada)

        /// <summary>Alto del techo a dos aguas sobre la solera (antes 1,4 m: el techo de Coco es mas empinado).</summary>
        public const float CabinRoofRise = 2.1f;
        /// <summary>Alto del zocalo de piedra por fuera de las paredes.</summary>
        public const float CabinPlinth = 0.8f;
        /// <summary>Centro (x, z local) y radio de la torrecita, en la esquina del frente izquierda, por fuera del cuarto.</summary>
        public static readonly Vector2 CabinTowerCenter = new Vector2(-3.0f, 2.5f);
        public const float CabinTowerRadius = 0.7f;
        /// <summary>Cuanto sube el cuerpo de la torrecita sobre la solera, y alto del cono.</summary>
        public const float CabinTowerAbove = 1.4f, CabinTowerCone = 1.9f;
        /// <summary>Lados de la torrecita y del cono (barato para el Quest).</summary>
        public const int CabinTowerSides = 8;
        /// <summary>Esquina interior del cuarto (revoque de adentro) mas cercana a la torrecita: la torrecita no se mete en el cuarto.</summary>
        public static readonly Vector2 CabinInnerCorner = new Vector2(-2.4f, 1.9f);
        /// <summary>Medio ancho del vano de la puerta entre montantes y altura del arranque del arco sobre el piso.</summary>
        public const float CabinDoorHalf = 0.535f, CabinArchTop = 2.07f;
        private static readonly Color CabinGlass = new Color(0.98f, 0.82f, 0.48f);

        /// <summary>
        /// Puerta en arco: enjutas de revoque (escalonadas en tres franjas) en las esquinas de arriba del vano y un arco de madera
        /// de seis tramos. Solo visual: el paso sigue libre (en el centro, el arco llega a la misma altura que el cabezal).
        /// </summary>
        private static void CabinDoorArch(LowPolyMesh b, float f)
        {
            float r = CabinDoorHalf, spring = f + CabinArchTop - r;
            const int bands = 3;
            for (int k = 0; k < bands; k++)
            {
                float y0 = spring + r * k / bands, y1 = spring + r * (k + 1) / bands, dy = (y0 + y1) * 0.5f - spring;
                float inner = Mathf.Sqrt(Mathf.Max(0f, r * r - dy * dy));
                foreach (float sx in new[] { -1f, 1f })
                    B(b, new Vector3(sx * (inner + r) * 0.5f, (y0 + y1) * 0.5f, 2f), new Vector3(r - inner, y1 - y0, 0.16f), Plaster);
            }
            const int segs = 6;
            for (int i = 0; i < segs; i++)
            {
                float a0 = Mathf.PI * i / segs, a1 = Mathf.PI * (i + 1) / segs;
                var p0 = new Vector3(Mathf.Cos(a0) * r, spring + Mathf.Sin(a0) * r, 2.12f);
                var p1 = new Vector3(Mathf.Cos(a1) * r, spring + Mathf.Sin(a1) * r, 2.12f);
                b.Box(Matrix4x4.TRS((p0 + p1) * 0.5f, Quaternion.LookRotation(Vector3.forward, Vector3.Cross(Vector3.forward, p1 - p0)), Vector3.one),
                    new Vector3((p1 - p0).magnitude + 0.03f, 0.07f, 0.05f), WoodB);
            }
        }

        /// <summary>
        /// Torrecita redonda (8 lados) en la esquina del frente izquierda: base de piedra hasta el zocalo, cuerpo de revoque con dos
        /// ventanitas encendidas (frente y costado), alero de madera, cono de tejas con el material del techo de la torre, remate de
        /// laton y banderin. Collider: una caja que envuelve el cuerpo (el cono no lo necesita). Sin luces reales.
        /// </summary>
        private static void CabinTower(Transform t, LowPolyMesh b, float f, float fb, float top)
        {
            var c = new Vector3(CabinTowerCenter.x, 0f, CabinTowerCenter.y);
            float bodyTop = top + CabinTowerAbove, apexY = bodyTop + CabinTowerCone, r = CabinTowerRadius;
            var axis = Matrix4x4.TRS(c, Quaternion.Euler(0f, 180f / CabinTowerSides, 0f), Vector3.one);   // caras planas hacia +Z y -X
            b.Frustum(axis, r + 0.06f, r + 0.06f, fb, f + CabinPlinth, CabinTowerSides, StoneB);
            b.Frustum(axis, r + 0.08f, r + 0.08f, f + CabinPlinth - 0.06f, f + CabinPlinth + 0.02f, CabinTowerSides, StoneA);
            b.Frustum(axis, r, r, f + CabinPlinth, bodyTop, CabinTowerSides, Plaster, false);
            b.Frustum(axis, r + 0.1f, r + 0.1f, bodyTop - 0.12f, bodyTop, CabinTowerSides, WoodB);
            Col(t, new Vector3(c.x, (fb + bodyTop) * 0.5f, c.z), new Vector3(r * 2f, bodyTop - fb, r * 2f));

            // Ventanitas: marco de madera y vidrio tibio sobre las caras +Z (frente) y -X (costado).
            float apothem = r * Mathf.Cos(Mathf.PI / CabinTowerSides);
            foreach (var dir in new[] { Vector3.forward, Vector3.left })
                foreach (float wy in new[] { f + 1.45f, top + 0.55f })
                {
                    var rot = Quaternion.LookRotation(dir);
                    b.Box(Matrix4x4.TRS(c + dir * (apothem + 0.01f) + Vector3.up * wy, rot, Vector3.one), new Vector3(0.36f, 0.6f, 0.02f), WoodB);
                    b.Box(Matrix4x4.TRS(c + dir * (apothem + 0.025f) + Vector3.up * wy, rot, Vector3.one), new Vector3(0.24f, 0.46f, 0.02f), CabinGlass);
                }

            // Cono: cuerpo oscuro y tejas rojas 1,2 cm por encima (material del techo de la torre).
            float eaveR = r + 0.28f;
            var coneAxis = Matrix4x4.TRS(c + Vector3.up * bodyTop, Quaternion.Euler(0f, 180f / CabinTowerSides, 0f), Vector3.one);
            b.Frustum(coneAxis, eaveR, 0f, 0f, CabinTowerCone, CabinTowerSides, RoofDark, false, true);
            var apex = c + Vector3.up * apexY;
            var tiles = new LowPolyMesh();
            for (int i = 0; i < CabinTowerSides; i++)
            {
                float a0 = i * Mathf.PI * 2f / CabinTowerSides, a1 = (i + 1) * Mathf.PI * 2f / CabinTowerSides;
                Vector3 e0 = coneAxis.MultiplyPoint3x4(new Vector3(Mathf.Cos(a0) * eaveR, 0f, Mathf.Sin(a0) * eaveR));
                Vector3 e1 = coneAxis.MultiplyPoint3x4(new Vector3(Mathf.Cos(a1) * eaveR, 0f, Mathf.Sin(a1) * eaveR));
                Vector3 n = Vector3.Cross(apex - e0, e1 - e0).normalized;
                if (n.y < 0f) n = -n;
                UpTri(tiles, e0 + n * 0.012f, apex + n * 0.012f, e1 + n * 0.012f, Roof);
            }
            float slant = Mathf.Sqrt(CabinTowerCone * CabinTowerCone + eaveR * eaveR);
            PyramidRoofTiles(t, tiles, "Struct_" + t.name + "_TejasTorrecita", apexY, CabinTowerCone / slant);
            // Remate de laton, mastil y banderin rojo (como la atalaya).
            b.Frustum(Matrix4x4.Translate(apex), 0.08f, 0.05f, -0.05f, 0.1f, 6, Brass);
            b.Frustum(Matrix4x4.Translate(apex + Vector3.up * 0.1f), 0.018f, 0.014f, 0f, 0.75f, 5, Brass);
            Pennant(b, apex + Vector3.up * 0.82f, 0.26f, 0.62f, Cloth);
            ClearVegetation(t.TransformPoint(c), r + 0.6f);   // la torrecita sale del radio del sitio
        }
        private static readonly Color Soil = new Color(0.3f, 0.2f, 0.13f);
        private static readonly Color Leaf = new Color(0.27f, 0.5f, 0.24f);
        private static readonly Color[] Flowers = { new Color(0.86f, 0.36f, 0.42f), new Color(0.95f, 0.82f, 0.36f), new Color(0.6f, 0.5f, 0.85f) };
        /// <summary>Metros de teja por repetición de la textura (a lo ancho y a lo largo de la caída), parecido a la torre.</summary>
        private const float CabinTileU = 2.5f, CabinTileV = 1.8f;

        /// <summary>
        /// Entramado por fuera de una pared (cabaña): viga a media altura y dos cruces, apoyados en el plano <paramref name="face"/>
        /// (normal <paramref name="normal"/> hacia afuera). Cada pieza tiene otro espesor para que sus caras de afuera no coincidan.
        /// </summary>
        private static void CabinTimber(LowPolyMesh b, Vector3 face, Vector3 along, Vector3 normal, float length, float floor, float wall)
        {
            Quaternion inWall = Quaternion.LookRotation(-normal, Vector3.up);   // +Z local hacia la pared, +X local a lo largo
            if (Vector3.Dot(inWall * Vector3.right, along) < 0f) inWall = Quaternion.LookRotation(normal, Vector3.up);
            Vector3 At(float s, float y, float depth) => face + along * s + Vector3.up * y + normal * (depth * 0.5f);
            float y0 = floor + 0.12f, y1 = floor + wall - 0.06f, mid = floor + wall * 0.5f;
            b.Box(Matrix4x4.TRS(At(0f, mid, 0.07f), inWall, Vector3.one), new Vector3(length, 0.14f, 0.07f), WoodB);
            float q = length * 0.25f;
            foreach (float cx in new[] { -q, q })
            {
                float run = q * 1.7f, diag = Mathf.Sqrt(run * run + (y1 - y0) * (y1 - y0)), angle = Mathf.Atan2(y1 - y0, run) * Mathf.Rad2Deg;
                for (int k = 0; k < 2; k++)
                {
                    float depth = k == 0 ? 0.05f : 0.06f;
                    var rot = inWall * Quaternion.Euler(0f, 0f, k == 0 ? angle : -angle);
                    b.Box(Matrix4x4.TRS(At(cx, (y0 + y1) * 0.5f, depth), rot, Vector3.one), new Vector3(diag, 0.11f, depth), WoodB);
                }
            }
        }

        /// <summary>Cuadrilátero de una cara que mira hacia arriba (se invierte el orden si hace falta).</summary>
        private static void UpQuad(LowPolyMesh b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Color color)
        {
            if (Vector3.Cross(p2 - p0, p3 - p1).y >= 0f) b.Quad(p0, p1, p2, p3, color);
            else b.Quad(p0, p3, p2, p1, color);
        }

        /// <summary>Triángulo de una cara que mira hacia arriba (se invierte el orden si hace falta).</summary>
        private static void UpTri(LowPolyMesh b, Vector3 p0, Vector3 p1, Vector3 p2, Color color)
        {
            if (Vector3.Cross(p1 - p0, p2 - p0).y >= 0f) b.Tri(p0, p1, p2, color);
            else b.Tri(p0, p2, p1, color);
        }

        /// <summary>
        /// Malla de tejas de la cabaña con el material del techo de la torre (StylizedRoof, modo _UV_TEX): UV0.xy en metros/repetición
        /// (a lo ancho y a lo largo de la caída desde la cumbrera), UV0.z = 1 (teja). Hijo de la raíz, sin collider (los RoofCollider siguen).
        /// </summary>
        private static void CabinRoofTiles(Transform t, LowPolyMesh tiles, string name, float ridge, float slope)
        {
            Mesh mesh = tiles.Build(name);
            var v = mesh.vertices;
            var uv = new List<Vector4>(v.Length);
            foreach (var p in v)
            {
                float down = Mathf.Sqrt((ridge - p.y) * (ridge - p.y) + p.z * p.z);
                uv.Add(new Vector4(p.x / CabinTileU, down / CabinTileV, 1f, 0f));
            }
            RoofTileChild(t, mesh, uv, name);
        }

        /// <summary>
        /// Tejas de un techo piramidal (atalaya): por cara, U en metros a lo largo del alero y V en metros por la caída desde el vértice.
        /// <paramref name="slopeSin"/> es el seno de la pendiente (alto / largo de la caída).
        /// </summary>
        private static void PyramidRoofTiles(Transform t, LowPolyMesh tiles, string name, float apexY, float slopeSin)
        {
            Mesh mesh = tiles.Build(name);
            var v = mesh.vertices;
            var tri = mesh.triangles;
            var uv = new List<Vector4>(new Vector4[v.Length]);
            for (int k = 0; k < tri.Length; k += 3)
            {
                Vector3 n = Vector3.Cross(v[tri[k + 1]] - v[tri[k]], v[tri[k + 2]] - v[tri[k]]);
                Vector3 along = Vector3.Cross(Vector3.up, new Vector3(n.x, 0f, n.z)).normalized;
                for (int j = 0; j < 3; j++)
                {
                    Vector3 p = v[tri[k + j]];
                    uv[tri[k + j]] = new Vector4(Vector3.Dot(p, along) / CabinTileU, (apexY - p.y) / slopeSin / CabinTileV, 1f, 0f);
                }
            }
            RoofTileChild(t, mesh, uv, name);
        }

        /// <summary>Hijo estático de la raíz con la malla de tejas y el material del techo de la torre (sin collider).</summary>
        private static void RoofTileChild(Transform t, Mesh mesh, List<Vector4> uv, string name)
        {
            mesh.SetUVs(0, uv);
            var go = new GameObject(name);
            go.transform.SetParent(t, false);
            go.AddComponent<MeshFilter>().sharedMesh = MapBuilder.SaveMesh(mesh);
            var roofMat = AssetDatabase.LoadAssetAtPath<Material>(TowerBuilder.RoofMaterialPath);
            go.AddComponent<MeshRenderer>().sharedMaterial = roofMat != null ? roofMat : lit;
            go.isStatic = true;
        }

        // ---------------------------------------------------------------- cueva

        /// <summary>
        /// Cueva al pie de la montaña: boca de roca con arco, pasillo corto y camara (portal, cofre de runas de metal y
        /// tintero fijo). Interior en tonos oscuros (el ambiente no se ocluye) y una sola luz tenue.
        /// </summary>
        private static void Cave(Transform parent, Site site)
        {
            var t = StructRoot(parent, "Cave", site);
            HeightRange(t, -5f, 5f, -7.5f, 4.5f, out float min, out float max);
            float f = max + 0.1f, bot = min - 0.5f;
            var b = new LowPolyMesh();
            int seed = 5300;

            // Piso, paredes y techos interiores: los colliders siguen siendo estas cajas, pero solo se dibuja la losa del piso (sus costados
            // asoman bajo la boca). Lo que se ve adentro es la roca de CaveInterior (cueva-tierra18: «nada de cajas visibles»).
            Solid(b, t, new Vector3(0f, (f + bot) * 0.5f, -1.4f), new Vector3(9f, f - bot, 10.6f), CaveWall, CaveFloor);
            Col(t, new Vector3(0f, f + 1.9f, -6.4f), new Vector3(9f, 3.8f, 1.2f));
            foreach (float sx in new[] { -1f, 1f })
            {
                Col(t, new Vector3(sx * 3.8f, f + 1.9f, -2.9f), new Vector3(1.2f, 3.8f, 7f));
                Col(t, new Vector3(sx * 2.6f, f + 1.9f, 0.5f), new Vector3(2.8f, 3.8f, 1f));
                Col(t, new Vector3(sx * 1.8f, f + 1.6f, 2.1f), new Vector3(1.2f, 3.2f, 2.2f));
            }
            Col(t, new Vector3(0f, f + 3.8f, -2.9f), new Vector3(8.8f, 1f, 7f));
            Col(t, new Vector3(0f, f + 3.2f, 1.6f), new Vector3(3.6f, 1f, 3.2f));
            var caveLantern = new Vector3(0f, f + 2.62f, -2.8f);
            CaveInterior.Build(b, f, caveLantern, seed, new[]
            {
                new Vector2(0f, -4.9f), new Vector2(-2.4f, -2.2f), new Vector2(2.5f, -1.6f),   // portal, cofre, tintero
                new Vector2(-2.7f, -5.4f), new Vector2(2.8f, -5.2f), new Vector2(-2.9f, -0.5f), new Vector2(2.9f, -3.6f),   // cristales
            });

            // modelos31: por fuera, la cueva es un solo modelo (SM_Cueva_Monte: peñas talladas en las mismas cajas que estos bloques, con el pie
            // enterrado). Los colliders no cambian. Sin el FBX quedan los bloques.
            bool mountain = TowerBuilder.HasFurniture("SM_Cueva_Monte");
            void Outside(LowPolyMesh mesh, Vector3 center, Vector3 size, float yaw, int chunkSeed, Color side, Color top)
            {
                if (!mountain) Chunk(mesh, center, size, yaw, chunkSeed, side, top);
            }
            if (mountain)
            {
                WhaProps.BakePieces(b, WhaProps.Furniture + "SM_Cueva_Monte", Matrix4x4.Translate(new Vector3(0f, f, 0f)));
                if (f - bot > CaveRockDepth) Debug.LogWarning($"[Estructuras] las rocas de la cueva bajan {CaveRockDepth} m y hacen falta {f - bot:0.0}: subir CUEVA_PIE en props31.py.");
            }

            // Boca: dos rocas y un dintel.
            foreach (float sx in new[] { -1f, 1f })
            {
                float h = f + 3.4f - bot;
                Outside(b, new Vector3(sx * 2f, bot + h * 0.5f, 3.7f), new Vector3(1.6f, h, 1.4f), sx * 6f, seed + (sx > 0f ? 1 : 2), Rock, Moss);
                Col(t, new Vector3(sx * 2f, bot + h * 0.5f, 3.7f), new Vector3(1.3f, h, 1.1f));
            }
            Outside(b, new Vector3(0f, f + 3.3f, 3.7f), new Vector3(5.6f, 1.4f, 1.7f), 0f, seed + 3, Rock, Moss);
            Col(t, new Vector3(0f, f + 3.4f, 3.7f), new Vector3(5f, 1.2f, 1.4f));

            // Monte: rocas grandes que tapan las cajas y se apoyan en la ladera.
            Outside(b, new Vector3(0f, f + 4.9f, -2.6f), new Vector3(10.5f, 2.2f, 9.6f), 4f, seed + 4, Rock, Moss);
            Col(t, new Vector3(0f, f + 4.9f, -2.6f), new Vector3(9.2f, 2f, 8.4f));
            foreach (float sx in new[] { -1f, 1f })
            {
                float h = f + 4.8f - bot;
                Outside(b, new Vector3(sx * 5.7f, bot + h * 0.5f, -2.4f), new Vector3(3.6f, h, 10f), sx * 3f, seed + (sx > 0f ? 5 : 6), Rock, Moss);
                Col(t, new Vector3(sx * 5.7f, bot + h * 0.5f, -2.4f), new Vector3(3.1f, h, 8.8f));
                float hs = f + 3f - bot;
                Outside(b, new Vector3(sx * 4.3f, bot + hs * 0.5f, 2.2f), new Vector3(2.8f, hs, 3.2f), sx * 10f, seed + (sx > 0f ? 7 : 8), Rock, Moss);
                Col(t, new Vector3(sx * 4.3f, bot + hs * 0.5f, 2.2f), new Vector3(2.4f, hs, 2.7f));
            }
            float hb = f + 5f - bot;
            Outside(b, new Vector3(0f, bot + hb * 0.5f, -8.4f), new Vector3(12.5f, hb, 3.6f), -3f, seed + 9, Rock, Moss);
            Col(t, new Vector3(0f, bot + hb * 0.5f, -8.4f), new Vector3(11f, hb, 3.1f));
            Outside(b, new Vector3(0f, f + 4.1f, 1.9f), new Vector3(5.2f, 1.6f, 3.8f), 2f, seed + 10, Rock, Moss);

            // Estalactitas colgando del techo (conos invertidos, fuera del paso del portal y del altar).
            var drips = new[] { new Vector3(-2.4f, 0f, -3.9f), new Vector3(-1.6f, 0f, -1.2f), new Vector3(1.4f, 0f, -4.6f), new Vector3(2.2f, 0f, -3.1f),
                new Vector3(-0.9f, 0f, -5.6f), new Vector3(0.9f, 0f, -0.6f), new Vector3(-2.6f, 0f, -5.5f), new Vector3(2.6f, 0f, -0.9f) };
            for (int k = 0; k < drips.Length; k++)
            {
                float len = 0.35f + 0.25f * ((k * 5) % 4) / 3f, r = 0.1f + 0.05f * (k % 3);
                // Nacen dentro de la roca del techo (que se abolla hasta 0,32 m hacia arriba): no quedan colgando sueltas.
                var m = Matrix4x4.TRS(new Vector3(drips[k].x, f + 3.62f, drips[k].z), Quaternion.Euler(180f, 37f * k, 0f), Vector3.one);
                b.Frustum(m, r * 1.2f, 0f, 0f, len + 0.3f, 5, LowPolyMesh.Jitter(CaveWall, 0.04f, seed + 20 + k), false);
            }

            // Cristales en los rincones: racimos más grandes, celestes con puntas casi blancas (color de vertice, sin emision).
            foreach (var at in new[] { new Vector3(-2.7f, f, -5.4f), new Vector3(2.8f, f, -5.2f), new Vector3(-2.9f, f, -0.5f), new Vector3(2.9f, f, -3.6f) })
                for (int k = 0; k < 4; k++)
                {
                    var cm = Matrix4x4.TRS(at + new Vector3(0.13f * k - 0.2f, 0f, 0.09f * ((k * 3) % 4) - 0.12f), Quaternion.Euler(14f * (k - 1.5f), 47f * k, 10f * (k % 2 == 0 ? 1 : -1)), Vector3.one);
                    float cr = 0.1f + 0.035f * k, ch = 0.4f + 0.17f * k;
                    b.Frustum(cm, cr, cr * 0.85f, 0f, ch * 0.75f, 6, k % 2 == 0 ? CaveCrystal : CaveCrystalDeep, false);
                    b.Frustum(cm, cr * 0.85f, 0f, ch * 0.75f, ch, 6, CaveCrystalTip, false);
                }
            // Pedestal del tintero: un bloque de roca tallada (antes una caja).
            Chunk(b, new Vector3(2.5f, f + 0.38f, -1.6f), new Vector3(0.66f, 0.84f, 0.62f), 12f, seed + 30, StoneB, StoneA, 0.08f);
            Col(t, new Vector3(2.5f, f + 0.4f, -1.6f), new Vector3(0.6f, 0.8f, 0.6f));
            Steps(b, t, 0f, 3.9f, 2.4f, f, CaveFloor);
            // Linterna Coco colgada del techo: es la fuente de la CaveLight (cálida), una sola luz.
            WhaProps.CocoLanternInto(b, caveLantern, 0.38f, TowerBuilder.LanternGlow, 0.32f);
            // Material de las piedras del mapa: las caras grises toman la piedra marrón con normales, las verdes el musgo; cristales y
            // linterna (color saturado) quedan igual.
            Finish(t, b, "Struct_Cave", MapBuilder.RockMaterial());

            BuildPortal(t, "cave", new Vector3(0f, f, -4.9f), 0f, PortalBase.Floor);
            FixedInkwell(t, "Inkwell_Cave", t.TransformPoint(new Vector3(2.5f, f + 0.8f, -1.6f)), t.eulerAngles.y);
            var chest = Chest(t, "SupplyChest_Cave", new Vector3(-2.4f, f, -2.2f), 90f, true, out float chestTop);
            Supply(chest, MapContraptions.CreateRune(RuneKind.Metal, "RuneTemplate_Metal", chest.position, lit), chestTop + 0.08f, MetalCooldown, 2, "cave-metal");

            var lightGo = new GameObject("CaveLight");
            lightGo.transform.SetParent(t, false);
            lightGo.transform.localPosition = new Vector3(0f, f + 2.78f, -2.8f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.76f, 0.5f);
            light.range = 8.5f;   // llega a los rincones de la cámara (sigue siendo una sola luz, sin sombras)
            light.intensity = 1.25f;
            light.shadows = LightShadows.None;

            CanvasDesigns.Sign(t, lit, "Sign_Struct_Cave", t.TransformPoint(new Vector3(3.6f, 0f, 6.2f)), t.forward,
                "Cueva", "Portal, tinta\ny runas de metal\nen la cámara");
        }

        /// <summary>Cuánto bajan las rocas de SM_Cueva_Monte por debajo del piso (CUEVA_PIE en Tools/Blender/WHA/props31.py).</summary>
        private const float CaveRockDepth = 3f;

        // ---------------------------------------------------------------- peñascos

        /// <summary>Peñasco de cobertura: roca grande escalonada (se sube saltando) y un muro bajo de piedra al costado.</summary>
        private static void Crag(Transform parent, Site site, int index)
        {
            var t = StructRoot(parent, "Crag_" + index, site);
            float k = 1f + 0.12f * (index % 3);
            int seed = 7100 + index * 131;
            int turn = index % 2 * 180;   // modelos31: el mismo juego de peñas, de frente o de espaldas
            var b = new LowPolyMesh();
            RockBlock(b, t, new Vector2(0f, 0f), new Vector2(3.4f * k, 2.8f * k), 2.8f * k, 8f, seed, 'A', turn);
            RockBlock(b, t, new Vector2(2f * k, 1f * k), new Vector2(1.6f, 1.6f), 1.8f * k, -12f, seed + 1, 'B', 90 + turn);
            RockBlock(b, t, new Vector2(3f * k, 2.1f * k), new Vector2(1.3f, 1.3f), 0.9f, 20f, seed + 2, 'C', 180 + turn);
            RockBlock(b, t, new Vector2(-1.3f * k, -1.7f * k), new Vector2(1.6f, 1.4f), 1.4f, 30f, seed + 3, 'C', turn);

            // Muro bajo (dos hiladas) del lado izquierdo.
            float x0 = -1.9f * k - 0.3f;
            for (int i = 0; i < 4; i++)
            {
                float x = x0 - 0.42f - i * 0.82f;
                WallStone(b, new Vector3(x, Rel(t, x, 2f) + 0.2f, 2f), new Vector3(0.8f, 0.8f, 0.62f), 3f * i, i, seed + 10 + i, StoneA);
            }
            for (int i = 0; i < 3; i++)
            {
                float x = x0 - 0.83f - i * 0.82f;
                WallStone(b, new Vector3(x, Rel(t, x, 2f) + 0.82f, 2f), new Vector3(0.78f, 0.45f, 0.56f), -4f * i, i, seed + 20 + i, Moss);
            }
            float wallMid = x0 - 1.65f;
            Col(t, new Vector3(wallMid, Rel(t, wallMid, 2f) + 0.35f, 2f), new Vector3(3.3f, 1.4f, 0.6f));
            Finish(t, b, "Struct_Crag_" + index, MapBuilder.RockMaterial());
        }

        /// <summary>Piedra del muro bajo: SM_Penasco_D (una sí y una no, de espaldas) o el bloque de antes.</summary>
        private static void WallStone(LowPolyMesh b, Vector3 center, Vector3 size, float yaw, int i, int seed, Color top)
        {
            if (!CarvedRock(b, 'D', center, size, yaw, i % 2 * 180, StoneB, top)) Chunk(b, center, size, yaw, seed, StoneB, top, 0.08f);
        }

        /// <summary>
        /// modelos31: peña tallada SM_Penasco_A..D (caja unidad centrada) estirada a la caja pedida; <paramref name="spin"/> (múltiplo de 90)
        /// la muestra de otro lado sin cambiar la caja. El tono de cada cara (pie, bisel) se conserva sobre el color pedido. False si no está el FBX.
        /// </summary>
        private static bool CarvedRock(LowPolyMesh b, char kind, Vector3 center, Vector3 size, float yaw, int spin, Color side, Color top)
        {
            string model = "SM_Penasco_" + kind;
            if (!TowerBuilder.HasFurniture(model)) return false;
            Vector3 box = spin % 180 != 0 ? new Vector3(size.z, size.y, size.x) : size;
            WhaProps.BakePieces(b, WhaProps.Furniture + model, Matrix4x4.TRS(center, Quaternion.Euler(0f, yaw + spin, 0f), box),
                (part, own) => part.StartsWith("WHA_Musgo") ? top * (own.g / Moss.g) : side * (own.r / Rock.r));
            return true;
        }

        private static void RockBlock(LowPolyMesh b, Transform t, Vector2 at, Vector2 size, float height, float yaw, int seed, char kind, int spin)
        {
            float g = Rel(t, at.x, at.y), low = g;
            for (int i = 0; i < 4; i++)
                low = Mathf.Min(low, Rel(t, at.x + ((i & 1) == 0 ? -0.5f : 0.5f) * size.x, at.y + ((i & 2) == 0 ? -0.5f : 0.5f) * size.y));
            float bottom = low - 0.4f, top = g + height;
            Vector3 center = new Vector3(at.x, (top + bottom) * 0.5f, at.y), box = new Vector3(size.x, top - bottom, size.y);
            if (!CarvedRock(b, kind, center, box, yaw, spin, Rock, Moss)) Boulder(b, center, box, yaw, seed, Rock, Moss);
            Col(t, new Vector3(at.x, (top - 0.08f + bottom) * 0.5f, at.y), new Vector3(size.x * 0.84f, top - 0.08f - bottom, size.y * 0.84f));
        }

        /// <summary>
        /// Roca facetada de los peñascos (plan de estructuras #1): en vez de una caja, un prisma de 7 lados en 4 anillos con ruido
        /// (pie, panza, hombro y copete) y una cumbre. Panza más clara (estrato), pie más oscuro y musgo en lo que mira para arriba.
        /// Cabe en la misma caja que la de antes (<paramref name="size"/>), así el collider de RockBlock sigue sirviendo.
        /// <paramref name="profile"/>: anillos (altura relativa, radio relativo) propios; el último es el copete bajo la cumbre.
        /// </summary>
        private static Vector3[,] Boulder(LowPolyMesh b, Vector3 center, Vector3 size, float yaw, int seed, Color side, Color top, Vector2[] profile = null)
        {
            const int sides = 7;
            var rng = new System.Random(seed);
            float R(float lo, float hi) => lo + (float)rng.NextDouble() * (hi - lo);
            var rot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 h = size * 0.5f;
            // (altura relativa -0,5..0,5, radio relativo) de cada anillo.
            // Con profile (p. ej. los menhires) se usan esos anillos; si no, el perfil de peñasco.
            Vector2[] rings = profile ?? new[] { new Vector2(-0.5f, 0.93f), new Vector2(-0.08f, 1f), new Vector2(R(0.22f, 0.32f), R(0.8f, 0.88f)), new Vector2(R(0.4f, 0.46f), R(0.45f, 0.6f)) };
            float phase = R(0f, 360f);
            var p = new Vector3[rings.Length, sides];
            for (int r = 0; r < rings.Length; r++)
                for (int i = 0; i < sides; i++)
                {
                    float a = (phase + i * 360f / sides + R(-14f, 14f)) * Mathf.Deg2Rad;
                    float k = rings[r].y * R(0.86f, 1f);
                    float y = rings[r].x + (r == 0 ? 0f : R(-0.05f, 0.05f));
                    p[r, i] = center + rot * new Vector3(Mathf.Cos(a) * h.x * k, y * size.y, Mathf.Sin(a) * h.z * k);
                }
            Vector3 crown = center + rot * new Vector3(R(-0.08f, 0.08f) * h.x, (0.5f + R(-0.03f, 0.02f)) * size.y, R(-0.08f, 0.08f) * h.z);
            int face = 0;
            Color Tone(Color c, float k) => LowPolyMesh.Jitter(c * k, 0.08f, seed * 7 + face++);
            float[] band = { 0.84f, 1.06f, 0.95f };   // pie oscuro, estrato claro, hombro
            for (int r = 0; r < rings.Length - 1; r++)
                for (int i = 0; i < sides; i++)
                {
                    Vector3 b0 = p[r, i], b1 = p[r, (i + 1) % sides], t0 = p[r + 1, i], t1 = p[r + 1, (i + 1) % sides];
                    foreach (var (x, y, z) in new[] { (b0, t0, t1), (b0, t1, b1) })
                    {
                        float up = Mathf.Abs(Vector3.Cross(y - x, z - x).normalized.y);
                        Color c = r >= 1 && up > 0.6f ? Tone(top, 1f) : Tone(side, band[r]);
                        c.a = 1f;
                        b.Tri(x, y, z, c);
                    }
                }
            Vector3 sole = center + Vector3.down * (0.5f * size.y);
            for (int i = 0; i < sides; i++)
            {
                Color c = Tone(top, 1f);
                c.a = 1f;
                b.Tri(p[rings.Length - 1, i], crown, p[rings.Length - 1, (i + 1) % sides], c);
                // Base cerrada (se ve en las rocas que no están enterradas, como el dintel de la cueva).
                Color under = Tone(side, 0.7f);
                under.a = 1f;
                b.Tri(sole, p[0, i], p[0, (i + 1) % sides], under);
            }
            return p;
        }

        // ---------------------------------------------------------------- detalles (plan de estructuras #5 y #6, arte-mapa5)

        // Perfil del balaustre de la atalaya (fraccion de alto, radio), como el de la escalera de la torre pero un poco mas grueso.
        private static readonly Vector2[] RailBaluster = { new Vector2(0f, 0.05f), new Vector2(0.14f, 0.03f), new Vector2(0.44f, 0.052f), new Vector2(0.6f, 0.03f), new Vector2(1f, 0.042f) };
        private static readonly Color RuneGlow = new Color(1.25f, 0.92f, 0.42f);   // dorado tenue, apenas HDR (como los grabados de los portales)
        private static readonly Color Crack = new Color(0.22f, 0.2f, 0.18f);
        private static readonly Color VineStem = new Color(0.25f, 0.36f, 0.16f);
        private static readonly Color VineLeaf = new Color(0.3f, 0.52f, 0.22f);

        /// <summary>Balaustre torneado de 6 lados sin tapas, parado en <paramref name="foot"/>.</summary>
        private static void Baluster(LowPolyMesh b, Vector3 foot, float height, Color color)
        {
            var at = Matrix4x4.TRS(foot, Quaternion.Euler(0f, 30f, 0f), Vector3.one);
            for (int i = 0; i + 1 < RailBaluster.Length; i++)
                b.Frustum(at, RailBaluster[i].y, RailBaluster[i + 1].y, RailBaluster[i].x * height, RailBaluster[i + 1].x * height, 6, color, false);
        }

        /// <summary>Quad que mira hacia <paramref name="normal"/> (da vuelta el orden si hace falta).</summary>
        private static void FacingQuad(LowPolyMesh b, Vector3 q0, Vector3 q1, Vector3 q2, Vector3 q3, Vector3 normal, Color color)
        {
            if (Vector3.Dot(Vector3.Cross(q1 - q0, q2 - q0), normal) >= 0f) b.Quad(q0, q1, q2, q3, color);
            else b.Quad(q3, q2, q1, q0, color);
        }

        /// <summary>Gallardete de dos caras colgado del mástil en <paramref name="top"/>, hacia +x local, con una onda en z.</summary>
        private static void Pennant(LowPolyMesh b, Vector3 top, float drop, float length, Color color)
        {
            Vector3 p0 = top, p1 = top + Vector3.down * drop;
            Vector3 m0 = top + new Vector3(length * 0.5f, -drop * 0.12f, 0.07f), m1 = top + new Vector3(length * 0.5f, -drop * 0.72f, 0.07f);
            Vector3 tip = top + new Vector3(length, -drop * 0.5f, -0.03f);
            Color back = color * 0.85f;
            back.a = 1f;
            b.Quad(p0, m0, m1, p1, color);
            b.Tri(m0, tip, m1, color);
            b.Quad(p1, m1, m0, p0, back);
            b.Tri(m1, tip, m0, back);
        }

        // Runas (trazos en celdas de -0,5..0,5, y para arriba), al estilo de las futhark.
        private static readonly Vector2[][][] Runes =
        {
            new[] { new[] { new Vector2(-0.2f, -0.5f), new Vector2(-0.2f, 0.5f) }, new[] { new Vector2(-0.2f, 0.1f), new Vector2(0.3f, 0.45f) }, new[] { new Vector2(-0.2f, -0.15f), new Vector2(0.3f, 0.2f) } },
            new[] { new[] { new Vector2(0f, -0.5f), new Vector2(0f, 0.5f) }, new[] { new Vector2(-0.3f, 0.15f), new Vector2(0f, 0.5f), new Vector2(0.3f, 0.15f) } },
            new[] { new[] { new Vector2(0f, -0.5f), new Vector2(0f, 0.5f) }, new[] { new Vector2(-0.3f, 0.45f), new Vector2(0f, 0.05f), new Vector2(0.3f, 0.45f) } },
            new[] { new[] { new Vector2(0f, 0.5f), new Vector2(0.3f, 0f), new Vector2(0f, -0.5f), new Vector2(-0.3f, 0f), new Vector2(0f, 0.5f) } },
            new[] { new[] { new Vector2(0.25f, 0.5f), new Vector2(-0.2f, 0.1f), new Vector2(0.2f, -0.1f), new Vector2(-0.25f, -0.5f) } },
            new[] { new[] { new Vector2(0.25f, 0.45f), new Vector2(-0.2f, 0f), new Vector2(0.25f, -0.45f) } },
        };

        /// <summary>
        /// Graba una columna de 2-3 runas en la cara del medio del menhir que mira hacia <paramref name="inward"/> (anillos 1 y 2 de
        /// <see cref="Boulder"/>). Cada punto se apoya en los dos triangulos de la cara y sale 1,2 cm por su normal: no se hunde.
        /// </summary>
        private static void RunesOnFace(LowPolyMesh b, Vector3[,] ring, Vector3 inward, int seed)
        {
            int sides = ring.GetLength(1), best = 0;
            Vector3 axis = Vector3.zero;
            for (int i = 0; i < sides; i++) axis += ring[1, i] + ring[2, i];
            axis /= 2f * sides;
            float bestDot = float.MinValue;
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                float d = Vector3.Dot((ring[1, i] + ring[1, j] + ring[2, i] + ring[2, j]) * 0.25f - axis, inward);
                if (d > bestDot) { bestDot = d; best = i; }
            }
            Vector3 b0 = ring[1, best], b1 = ring[1, (best + 1) % sides], t0 = ring[2, best], t1 = ring[2, (best + 1) % sides];
            Vector3 nA = Vector3.Cross(t0 - b0, t1 - b0).normalized, nB = Vector3.Cross(t1 - b0, b1 - b0).normalized;
            if (Vector3.Dot(nA, inward) < 0f) nA = -nA;
            if (Vector3.Dot(nB, inward) < 0f) nB = -nB;
            float width = Vector3.Distance(b0, b1), height = Vector3.Distance(b0, t0);
            // (u, v) en 0..1 sobre la cara: triangulo A (b0, t0, t1) si v >= u, si no B (b0, t1, b1). Sale por la normal.
            Vector3 Surface(float u, float v) => v >= u
                ? b0 + (t0 - b0) * (v - u) + (t1 - b0) * u + nA * 0.012f
                : b0 + (b1 - b0) * (u - v) + (t1 - b0) * v + nB * 0.012f;
            const float cellW = 0.15f, cellH = 0.19f, stroke = 0.022f, stepLen = 0.05f;
            var rng = new System.Random(seed);
            int count = 2 + rng.Next(2);
            Vector3 n = (nA + nB).normalized;
            for (int g = 0; g < count; g++)
            {
                var rune = Runes[rng.Next(Runes.Length)];
                float vc = 0.72f - g * (cellH + 0.07f) / Mathf.Max(0.3f, height);
                foreach (var line in rune)
                    for (int s = 0; s + 1 < line.Length; s++)
                    {
                        // Trazo en metros sobre la cara (x a lo ancho, y a lo alto), partido en tramos cortos que siguen la superficie.
                        Vector2 a = new Vector2(line[s].x * cellW, line[s].y * cellH), c = new Vector2(line[s + 1].x * cellW, line[s + 1].y * cellH);
                        Vector2 side = new Vector2(-(c - a).y, (c - a).x).normalized * (stroke * 0.5f);
                        int pieces = Mathf.Max(1, Mathf.CeilToInt((c - a).magnitude / stepLen));
                        Vector2 ext = (c - a).normalized * (stroke * 0.5f);   // tapa las uniones de los quiebres
                        for (int k = 0; k < pieces; k++)
                        {
                            Vector2 e0 = Vector2.Lerp(a, c, k / (float)pieces) - (k == 0 ? ext : Vector2.zero);
                            Vector2 e1 = Vector2.Lerp(a, c, (k + 1) / (float)pieces) + (k == pieces - 1 ? ext : Vector2.zero);
                            Vector3 P(Vector2 m) => Surface(0.5f + m.x / width, vc + m.y / height);
                            FacingQuad(b, P(e0 - side), P(e0 + side), P(e1 + side), P(e1 - side), n, RuneGlow);
                        }
                    }
            }
        }

        /// <summary>Punto en el fuste de 10 caras de <see cref="ShrineColumn"/> (angulo en grados, alto sobre el pie), afuera por <paramref name="lift"/>.</summary>
        private static Vector3 ShaftPoint(Vector3 foot, float shaftTop, float deg, float y, float lift, out Vector3 normal)
        {
            float r = Mathf.Lerp(0.31f, 0.27f, Mathf.InverseLerp(0.42f, shaftTop, y));
            int face = Mathf.FloorToInt(Mathf.Repeat(deg, 360f) / 36f);
            float a0 = face * 36f * Mathf.Deg2Rad, a1 = (face + 1) * 36f * Mathf.Deg2Rad, t = (Mathf.Repeat(deg, 360f) - face * 36f) / 36f;
            float mid = (face * 36f + 18f) * Mathf.Deg2Rad;
            normal = new Vector3(Mathf.Cos(mid), 0f, Mathf.Sin(mid));
            Vector3 onFace = Vector3.Lerp(new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)), t) * r;
            return foot + onFace + Vector3.up * y + normal * lift;
        }

        /// <summary>Tira fina de <paramref name="from"/> a <paramref name="to"/> que mira hacia <paramref name="normal"/>.</summary>
        private static void Strip(LowPolyMesh b, Vector3 from, Vector3 to, Vector3 normal, float width, Color color)
        {
            Vector3 side = Vector3.Cross(normal, to - from).normalized * (width * 0.5f);
            FacingQuad(b, from - side, from + side, to + side, to - side, normal, color);
        }

        /// <summary>Hoja romboidal de dos caras que sale de <paramref name="at"/> hacia <paramref name="dir"/>, un poco despegada por <paramref name="normal"/>.</summary>
        private static void VineLeafQuad(LowPolyMesh b, Vector3 at, Vector3 dir, Vector3 normal, float size, Color color)
        {
            dir = dir.normalized;
            Vector3 side = Vector3.Cross(normal, dir).normalized * (size * 0.28f);
            Vector3 mid = at + dir * (size * 0.45f) + normal * 0.012f, tip = at + dir * size + normal * 0.03f;
            Color back = color * 0.8f;
            back.a = 1f;
            FacingQuad(b, at, mid + side, tip, mid - side, normal, color);
            FacingQuad(b, at, mid - side, tip, mid + side, -normal, back);
        }

        /// <summary>
        /// Santuario (plan #6): grietas oscuras en el fuste de la columna entera y en la cara del dintel, una enredadera que baja del
        /// dintel por la columna (por encima del capitel) y una guía que cuelga de la punta rota del dintel. Solo malla, sin collider.
        /// </summary>
        private static void ShrineCracksAndVines(LowPolyMesh b, Vector3 foot, float shaftTop)
        {
            // Grietas del fuste: un rayo que baja zigzagueando por la cara del frente (90°) con una rama.
            float[,] crack = { { 96f, 2.35f }, { 88f, 2.1f }, { 95f, 1.85f }, { 86f, 1.55f }, { 92f, 1.25f } };
            for (int i = 0; i + 1 < crack.GetLength(0); i++)
            {
                Vector3 p = ShaftPoint(foot, shaftTop, crack[i, 0], crack[i, 1], 0.006f, out Vector3 n);
                Vector3 q = ShaftPoint(foot, shaftTop, crack[i + 1, 0], crack[i + 1, 1], 0.006f, out _);
                Strip(b, p, q, n, 0.022f - i * 0.003f, Crack);
            }
            {
                Vector3 p = ShaftPoint(foot, shaftTop, 95f, 1.85f, 0.006f, out Vector3 n);
                Strip(b, p, ShaftPoint(foot, shaftTop, 104f, 1.68f, 0.006f, out _), n, 0.014f, Crack);
            }
            // Grieta del dintel (caja centrada en x +0,55 del pie, cara de adelante en z +0,35).
            Vector3 lintel = foot + new Vector3(0.55f, 3.52f, 0.35f + 0.006f);
            Vector2[] lc = { new Vector2(0.15f, 0.22f), new Vector2(0.08f, 0.08f), new Vector2(0.18f, -0.04f), new Vector2(0.1f, -0.2f) };
            for (int i = 0; i + 1 < lc.Length; i++)
                Strip(b, lintel + (Vector3)lc[i], lintel + (Vector3)lc[i + 1], Vector3.forward, 0.024f - i * 0.004f, Crack);

            // Enredadera: tallo por la cara del dintel, salta el capitel y baja por el fuste hasta ~1 m; hojas alternadas.
            var stem = new System.Collections.Generic.List<(Vector3 p, Vector3 n)>
            {
                (foot + new Vector3(-0.22f, 3.74f, 0.365f), Vector3.forward),
                (foot + new Vector3(-0.12f, 3.6f, 0.365f), Vector3.forward),
                (foot + new Vector3(-0.17f, 3.45f, 0.365f), Vector3.forward),
                (foot + new Vector3(-0.08f, 3.33f, 0.37f), Vector3.forward),
                (foot + new Vector3(-0.06f, shaftTop + 0.22f, 0.445f), Vector3.forward),
                (foot + new Vector3(-0.03f, shaftTop + 0.07f, 0.40f), Vector3.forward),
            };
            for (float y = shaftTop - 0.05f; y > 1f; y -= 0.22f)
            {
                float deg = 90f + Mathf.Sin(y * 3.1f) * 22f;
                Vector3 p = ShaftPoint(foot, shaftTop, deg, y, 0.014f, out Vector3 n);
                stem.Add((p, n));
            }
            for (int i = 0; i + 1 < stem.Count; i++)
            {
                Strip(b, stem[i].p, stem[i + 1].p, stem[i].n, 0.028f, VineStem);
                Vector3 down = stem[i + 1].p - stem[i].p;
                Vector3 across = Vector3.Cross(stem[i].n, down).normalized * (i % 2 == 0 ? 1f : -1f);
                VineLeafQuad(b, stem[i].p, across + down.normalized * 0.6f, stem[i].n, 0.12f + 0.03f * (i % 3), i % 3 == 0 ? Moss : VineLeaf);
            }
            // Guía que cuelga de la punta rota del dintel (x +1,5 del pie), en el aire, con hojas a los dos lados.
            Vector3 hang = foot + new Vector3(1.38f, 3.3f, 0.3f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = hang + new Vector3(Mathf.Sin(i * 1.7f) * 0.03f, -0.17f * i, 0f), q = hang + new Vector3(Mathf.Sin((i + 1) * 1.7f) * 0.03f, -0.17f * (i + 1), 0f);
                Strip(b, p, q, Vector3.forward, 0.022f, VineStem);
                Strip(b, q, p, Vector3.back, 0.022f, VineStem);
                VineLeafQuad(b, p, new Vector3(i % 2 == 0 ? 1f : -1f, -0.7f, 0f), Vector3.forward, 0.1f, VineLeaf);
            }
        }

        /// <summary>
        /// Columna del santuario sobre el suelo <paramref name="foot"/>: basa cuadrada con musgo, fuste de 10 caras levemente cónico y,
        /// si está entera, collarín y capitel hasta <paramref name="shaftTop"/> + 0,25 (donde apoya el dintel). Quebrada: el fuste
        /// termina en un muñón inclinado con la rotura musgosa.
        /// </summary>
        private static void ShrineColumn(LowPolyMesh b, Vector3 foot, float shaftTop, bool whole, int seed)
        {
            Color stone = LowPolyMesh.Jitter(StoneA, 0.04f, seed);
            b.Box(Matrix4x4.Translate(foot + new Vector3(0f, 0.05f, 0f)), new Vector3(0.9f, 0.5f, 0.9f), StoneB, Moss);
            b.Frustum(Matrix4x4.Translate(foot + new Vector3(0f, 0.3f, 0f)), 0.38f, 0.31f, 0f, 0.12f, 10, StoneB, false);
            b.Frustum(Matrix4x4.Translate(foot + new Vector3(0f, 0.42f, 0f)), 0.31f, 0.27f, 0f, shaftTop - 0.42f, 10, stone, !whole);
            if (whole)
            {
                b.Frustum(Matrix4x4.Translate(foot + new Vector3(0f, shaftTop, 0f)), 0.29f, 0.29f, 0f, 0.05f, 10, StoneB, false);
                b.Frustum(Matrix4x4.Translate(foot + new Vector3(0f, shaftTop + 0.05f, 0f)), 0.27f, 0.4f, 0f, 0.1f, 10, stone, false);
                b.Box(Matrix4x4.Translate(foot + new Vector3(0f, shaftTop + 0.2f, 0f)), new Vector3(0.84f, 0.1f, 0.84f), StoneB, StoneA);
            }
            else
            {
                var tilt = Quaternion.Euler(14f, 30f, -9f);
                b.Frustum(Matrix4x4.TRS(foot + new Vector3(0.03f, shaftTop - 0.06f, 0f), tilt, Vector3.one), 0.27f, 0.19f, 0f, 0.36f, 10, stone, false);
                b.Frustum(Matrix4x4.TRS(foot + new Vector3(0.03f, shaftTop - 0.06f, 0f), tilt, Vector3.one), 0.19f, 0f, 0.36f, 0.44f, 10, Moss, false);
            }
        }

        // ---------------------------------------------------------------- circulo de piedras

        /// <summary>Ocho menhires en ronda (dos trilitos con dintel al fondo) y el portal del campo en el centro, mirando al campo.</summary>
        private static void StoneCircle(Transform parent, Site site)
        {
            var t = StructRoot(parent, "StoneCircle", site);
            var b = new LowPolyMesh();
            var runes = new LowPolyMesh();   // runas grabadas en dorado tenue (plan #6), aparte: van con el material del mapa (HDR)
            const float radius = 4.6f;
            // Grados en el plano local (90 = frente): el hueco del frente es la entrada.
            float[] angles = { 130f, 170f, 210f, 250f, 290f, 330f, 10f, 50f };
            var tops = new Vector3[angles.Length];
            for (int i = 0; i < angles.Length; i++)
            {
                float a = angles[i] * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                float g = Rel(t, p.x, p.z), bottom = g - 0.45f;
                bool trilith = i >= 2 && i <= 5;
                float h = trilith ? 2.6f : 1.7f + 0.8f * Mathf.PerlinNoise(i * 0.73f, 3.1f);
                float yaw = Mathf.Atan2(-Mathf.Cos(a), -Mathf.Sin(a)) * Mathf.Rad2Deg;
                // Menhir facetado (plan de estructuras #6): más ancho al pie, hombros caídos y musgo en la cumbre; los del trilito, más rectos.
                var rings = Boulder(b, new Vector3(p.x, (bottom + g + h) * 0.5f, p.z), new Vector3(0.95f, g + h - bottom, 0.6f), yaw, 6200 + i, StoneA, Moss,
                    trilith ? MenhirStraight : MenhirProfile);
                RunesOnFace(runes, rings, new Vector3(-p.x, 0f, -p.z).normalized, 6200 + i);
                var cap = t.gameObject.AddComponent<CapsuleCollider>();
                cap.direction = 1;
                cap.radius = 0.42f;
                cap.height = g + h - bottom;
                cap.center = new Vector3(p.x, (bottom + g + h) * 0.5f, p.z);
                tops[i] = new Vector3(p.x, g + h, p.z);
                // Losa del sendero interior.
                var flag = new Vector3(Mathf.Cos(a) * 3f, 0f, Mathf.Sin(a) * 3f);
                B(b, new Vector3(flag.x, Rel(t, flag.x, flag.z) + 0.02f, flag.z), new Vector3(0.7f, 0.08f, 0.5f), StoneB);
            }
            foreach (var (i, j) in new[] { (2, 3), (4, 5) })
            {
                Vector3 a = tops[i], c = tops[j];
                Vector3 across = new Vector3(c.x - a.x, 0f, c.z - a.z);
                var center = new Vector3((a.x + c.x) * 0.5f, Mathf.Max(a.y, c.y) + 0.2f, (a.z + c.z) * 0.5f);
                Quaternion r = Quaternion.LookRotation(across.normalized);
                var size = new Vector3(0.62f, 0.45f, across.magnitude + 1f);
                b.Box(Matrix4x4.TRS(center, r, Vector3.one), size, StoneB, StoneA);
                RotCol(t, "LintelCollider", center, r, size);
            }
            Finish(t, b, "Struct_StoneCircle", MapBuilder.RockMaterial());
            var runeGo = MapBuilder.Place("StoneCircle_Runas", t, MapBuilder.SaveMesh(runes.Build("Struct_StoneCircle_Runas")), lit, t.position, t.rotation);
            runeGo.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            runeGo.isStatic = true;

            HeightRange(t, -1.5f, 1.5f, -1f, 1f, out _, out float max);
            BuildPortal(t, "field-circle", new Vector3(0f, max + 0.15f, 0f), 0f, PortalBase.Terrain);
            StandBook(t, "portals-valley", new Vector2(-1.9f, -1.9f), Vector2.zero);
            CanvasDesigns.Sign(t, lit, "Sign_Struct_StoneCircle", t.TransformPoint(new Vector3(2.6f, 0f, 6.4f)), t.forward,
                "Círculo de piedras", "Dibujá el sello\ndel portal en la placa\npara viajar");
        }

        // ---------------------------------------------------------------- santuario

        /// <summary>Arco en ruinas con el altar de reciclaje (circulo de entrada en el piso, salida sobre el altar) y el relicario de la runa de oro.</summary>
        private static void Shrine(Transform parent, Site site)
        {
            var t = StructRoot(parent, "Shrine", site);
            float yaw = t.eulerAngles.y;
            var b = new LowPolyMesh();

            // Pilar entero con el muñon del dintel, pilar quebrado y el dintel caido. Columnas con basa y capitel (plan de estructuras #6);
            // los colliders siguen siendo las mismas cajas.
            float gl = Rel(t, -1.7f, -1.9f), gr = Rel(t, 1.7f, -1.9f);
            ShrineColumn(b, new Vector3(-1.7f, gl, -1.9f), 3.05f, true, 6400);
            Col(t, new Vector3(-1.7f, gl + 1.45f, -1.9f), new Vector3(0.62f, 3.7f, 0.62f));
            Solid(b, t, new Vector3(-1.15f, gl + 3.52f, -1.9f), new Vector3(1.9f, 0.44f, 0.7f), StoneB, StoneA);
            ShrineColumn(b, new Vector3(1.7f, gr, -1.9f), 1.2f, false, 6401);
            Col(t, new Vector3(1.7f, gr + 0.55f, -1.9f), new Vector3(0.62f, 1.9f, 0.62f));
            float gf = Rel(t, 2.9f, 0.4f);
            ShrineCracksAndVines(b, new Vector3(-1.7f, gl, -1.9f), 3.05f);
            Boulder(b, new Vector3(2.9f, gf + 0.15f, 0.4f), new Vector3(2f, 0.5f, 0.65f), 35f, 6402, StoneB, Moss);
            Col(t, new Vector3(2.9f, gf + 0.15f, 0.4f), new Vector3(1.5f, 0.5f, 1.1f));
            // Tambor de la columna quebrada, caído junto al dintel.
            float gd = Rel(t, 2.35f, 1.45f);
            var drumRot = Quaternion.Euler(0f, 35f, 90f);
            var drumAt = new Vector3(2.35f, gd + 0.24f, 1.45f);
            b.Frustum(Matrix4x4.TRS(drumAt + drumRot * new Vector3(0f, -0.32f, 0f), drumRot, Vector3.one), 0.29f, 0.28f, 0f, 0.64f, 10, LowPolyMesh.Jitter(StoneA, 0.05f, 6405), true, true);
            RotCol(t, "DrumCollider", drumAt, Quaternion.Euler(0f, 35f, 0f), new Vector3(0.64f, 0.5f, 0.5f));
            for (int i = 0; i < 3; i++)
            {
                var at = new Vector2(-2.6f + i * 0.5f, -0.6f + i * 0.7f);
                Boulder(b, new Vector3(at.x, Rel(t, at.x, at.y) + 0.1f, at.y), new Vector3(0.45f, 0.4f, 0.4f), 20f * i, 6410 + i, StoneB, Moss);
            }
            Finish(t, b, "Struct_Shrine", MapBuilder.RockMaterial());

            // Altar de reciclaje (objeto propio con la estacion) y su circulo de entrada adelante.
            float ga = Rel(t, 0f, -0.5f);
            var altar = new GameObject("RecyclingAltar").transform;
            altar.SetParent(t, false);
            altar.localPosition = new Vector3(0f, ga, -0.5f);
            var a = new LowPolyMesh();
            foreach (float sx in new[] { -1f, 1f })
                Solid(a, altar, new Vector3(sx * 0.65f, 0.19f, 0f), new Vector3(0.35f, 1.18f, 0.7f), StoneB);
            Solid(a, altar, new Vector3(0f, 0.85f, 0f), new Vector3(1.8f, 0.14f, 0.9f), StoneB, StoneA);
            a.Frustum(Matrix4x4.Translate(new Vector3(0f, 0.92f, 0f)), 0.3f, 0.3f, 0f, 0.004f, 12, Inlay);
            float zoneTop = Rel(t, 0f, 1f) - ga + 0.08f;
            Solid(a, altar, new Vector3(0f, zoneTop - 0.15f, 1.5f), new Vector3(1.5f, 0.3f, 1.5f), StoneB, StoneA);
            a.Frustum(Matrix4x4.Translate(new Vector3(0f, zoneTop, 1.5f)), 0.58f, 0.58f, 0f, 0.006f, 14, Inlay);
            a.Frustum(Matrix4x4.Translate(new Vector3(0f, zoneTop + 0.001f, 1.5f)), 0.47f, 0.47f, 0f, 0.006f, 14, StoneA);
            for (int i = 0; i < 4; i++)
            {
                float ang = (45f + 90f * i) * Mathf.Deg2Rad;
                a.Box(Matrix4x4.TRS(new Vector3(Mathf.Cos(ang) * 0.62f, zoneTop + 0.004f, 1.5f + Mathf.Sin(ang) * 0.62f), Quaternion.Euler(0f, 45f, 0f), Vector3.one),
                    new Vector3(0.08f, 0.008f, 0.08f), Inlay);
            }
            Finish(altar, a, "RecyclingAltar");

            var drop = new GameObject("DropZone").transform;
            drop.SetParent(altar, false);
            drop.localPosition = new Vector3(0f, zoneTop + 0.55f, 1.5f);
            var trigger = drop.gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(1.3f, 1.1f, 1.3f);
            var output = new GameObject("OutputAnchor").transform;
            output.SetParent(altar, false);
            output.localPosition = new Vector3(0f, 0.92f + 0.08f, 0f);
            output.rotation = Quaternion.Euler(90f, yaw, 0f);

            var station = altar.gameObject.AddComponent<RecyclingStation>();
            station.Configure(drop, output);
            foreach (var kind in new[] { RuneKind.Stone, RuneKind.Metal, RuneKind.Gold })
            {
                var rune = MapContraptions.CreateRune(kind, "RuneTemplate_" + kind, output.position, lit);
                if (rune == null) continue;
                Park(rune, altar, output);
                station.AddRecipe(kind, rune);
            }
            var paper = PaperTemplate("PaperTemplate");
            if (paper != null)
            {
                Park(paper, altar, output);
                station.SetPaperTemplate(paper);
            }

            // Relicario: la unica fuente de runas de oro del mapa, una cada 10 minutos.
            float gq = Rel(t, 1.55f, -0.9f);
            var q = new LowPolyMesh();
            Matrix4x4 id = Matrix4x4.identity;
            q.Frustum(id, 0.26f, 0.24f, -0.4f, 0.1f, 8, StoneB, true, false);
            q.Frustum(id, 0.14f, 0.12f, 0.1f, 0.8f, 8, StoneA, false);
            q.Frustum(id, 0.16f, 0.16f, 0.42f, 0.46f, 8, Brass, false);
            q.Frustum(id, 0.12f, 0.2f, 0.8f, 0.88f, 8, StoneB, false);
            q.Frustum(id, 0.2f, 0.22f, 0.88f, 0.95f, 8, Brass, true);
            q.Frustum(id, 0.17f, 0.15f, 0.95f, 0.99f, 8, Cushion, true);
            var reliquary = MapBuilder.Place("GoldReliquary", t, MapBuilder.SaveMesh(q.Build("GoldReliquary")), lit, t.TransformPoint(new Vector3(1.55f, gq, -0.9f)), t.rotation);
            var rc = reliquary.AddComponent<BoxCollider>();
            rc.center = new Vector3(0f, 0.3f, 0f);
            rc.size = new Vector3(0.42f, 1.4f, 0.42f);
            reliquary.isStatic = true;
            Supply(reliquary.transform, MapContraptions.CreateRune(RuneKind.Gold, "RuneTemplate_Gold", reliquary.transform.position, lit), 0.99f + 0.09f, GoldCooldown, 1, "shrine-gold");

            StandBook(t, "spells-crystal", new Vector2(3.4f, -2.3f), new Vector2(0.5f, 0f));
            CanvasDesigns.Sign(t, lit, "Sign_Struct_Shrine", t.TransformPoint(new Vector3(-2.6f, 0f, 2.6f)), t.forward,
                "Santuario", "Dejá runas gastadas\no papeles en el círculo:\nel altar te da otros.\nEl relicario: runa de oro");
        }

        // ---------------------------------------------------------------- puesto de suministros

        /// <summary>Caja y barril sueltos del puesto de suministros (estandares24): nombres y lugar (x, z locales del puesto).</summary>
        public const string SupplyCrateName = "SupplyStall_Crate", SupplyBarrelName = "SupplyStall_Barrel";
        public static readonly Vector2 SupplyCrateAt = new Vector2(-0.9f, -1.1f), SupplyBarrelAt = new Vector2(0.9f, -1.1f);

        /// <summary>Puesto con toldo a rayas: mostrador con un cofre de papeles y uno de runas de piedra.</summary>
        private static void SupplyStall(Transform parent, Site site)
        {
            var t = StructRoot(parent, "SupplyStall", site);
            float yaw = t.eulerAngles.y;
            HeightRange(t, -1.6f, 1.6f, -1.4f, 1.3f, out float min, out _);
            var b = new LowPolyMesh();
            // Postes, vigas y toldo a rayas: FBX (pivot a la altura del piso, postes 0,3 m enterrados). Los colliders, como antes.
            WhaProps.BakePieces(b, WhaProps.Furniture + "SM_Puesto_Suministros", Matrix4x4.Translate(new Vector3(0f, min, 0f)));
            foreach (float sx in new[] { -1f, 1f })
                foreach (var (z, h) in new[] { (-0.65f, 2.7f), (0.85f, 2.25f) })
                {
                    float g = Rel(t, sx * 1.35f, z);
                    float top = min + h;
                    Col(t, new Vector3(sx * 1.35f, (g - 0.3f + top) * 0.5f, z), new Vector3(0.1f, top - g + 0.3f, 0.1f));
                }
            // Mercadería al costado. estandares24: la caja y el barril son los estandar (MovablesSetup.Prop: agarrables, con fisica), ya no
            // horneados en el puesto; la canasta queda horneada en el piso, al lado de la caja.
            float gc = Rel(t, SupplyCrateAt.x, SupplyCrateAt.y), gk = Rel(t, SupplyBarrelAt.x, SupplyBarrelAt.y);
            float gb = Rel(t, -0.35f, -1.25f);
            BakeFitted(b, "SM_Canasta", 0.28f, new Vector3(-0.35f, gb, -1.25f), -20f);
            MovablesSetup.Prop(parent, lit, SupplyCrateName, MovablesSetup.Kind.SmallBox, t.TransformPoint(new Vector3(SupplyCrateAt.x, gc + 0.02f, SupplyCrateAt.y)), yaw + 8f);
            MovablesSetup.Prop(parent, lit, SupplyBarrelName, MovablesSetup.Kind.Barrel, t.TransformPoint(new Vector3(SupplyBarrelAt.x, gk + 0.02f, SupplyBarrelAt.y)), yaw + 30f);
            // Linterna de Coco colgada bajo el toldo, en la esquina del frente (vidrio HDR, sin luz real).
            WhaProps.CocoLanternInto(b, new Vector3(1.12f, min + 1.72f, 0.8f), 0.34f, TowerBuilder.LanternGlow, 0.12f);
            Finish(t, b, "Struct_SupplyStall");

            TowerBuilder.Table(t, lit, "StallCounter", t.rotation * new Vector3(0f, min, 0.15f), yaw, 2.4f, 0.8f);
            float counter = min + 0.82f;
            var paperChest = Chest(t, "SupplyChest_Paper", new Vector3(-0.6f, counter, 0.15f), 0f, false, out float paperTop);
            Supply(paperChest, PaperTemplate("PaperTemplate"), paperTop + 0.06f, 20f, 3, "stall-paper");
            var runeChest = Chest(t, "SupplyChest_Stone", new Vector3(0.6f, counter, 0.15f), 0f, false, out float runeTop);
            Supply(runeChest, MapContraptions.CreateRune(RuneKind.Stone, "RuneTemplate_Stone", runeChest.position, lit), runeTop + 0.07f, StoneCooldown, 2, "stall-stone");
            CanvasDesigns.Sign(t, lit, "Sign_Struct_SupplyStall", t.TransformPoint(new Vector3(2.4f, 0f, 1.6f)), t.forward,
                "Suministros", "Papeles y runas\nde piedra: se reponen\ncon el tiempo");
        }

        // ---------------------------------------------------------------- taller de piedra (tutorial de tierra)

        /// <summary>
        /// Patio de practica de tierra: muro de piedra como blanco (para el signo Crush, que lo abre), cajas para lanzar, un mostrador con papeles y
        /// tintero fijo, y cuatro carteles que explican roca, muro/puente, lanzar/flotar y romper. Se dibuja en el piso (terreno rayable).
        /// </summary>
        private static void EarthWorkshop(Transform parent, Site site)
        {
            var t = StructRoot(parent, "EarthWorkshop", site);
            float yaw = t.eulerAngles.y;
            HeightRange(t, -4f, 4f, -3f, 6.5f, out float min, out _);
            var b = new LowPolyMesh();
            // Muro de practica al fondo (piedra con tapa clara) y dos pilas de piedra bajas a los lados.
            float wg = Rel(t, 0f, 5.6f);
            // Muro de pirca (hiladas de piedras sueltas con tapa de lajas) sobre un núcleo oscuro; el collider es la caja de siempre.
            StoneCourses(b, new Vector3(0f, wg, 5.6f), new Vector3(5.2f, 2.6f, 0.9f), 6500);
            Col(t, new Vector3(0f, wg + 1.3f, 5.6f), new Vector3(5.2f, 2.6f, 0.9f));
            foreach (float sx in new[] { -3.4f, 3.4f })
            {
                float g = Rel(t, sx, 5.6f);
                Boulder(b, new Vector3(sx, g + 0.45f, 5.6f), new Vector3(1.1f, 0.9f, 0.9f), sx * 9f, 6520 + (sx > 0f ? 1 : 0), StoneA, Moss);
                Col(t, new Vector3(sx, g + 0.45f, 5.6f), new Vector3(1.1f, 0.9f, 0.9f));
            }
            // Toldo a rayas sobre el mostrador (como el de las tiendas): dos postes atrás, caída hacia el patio y faldón con picos.
            StripedAwning(b, t, min, new Vector2(-4.1f, -2.3f), -2.3f, -0.95f, 2.45f, 2.1f);
            Finish(t, b, "Struct_EarthWorkshop");

            // Mostrador con papeles y tintero fijo (a la izquierda del patio).
            TowerBuilder.Table(t, lit, "WorkshopTable", t.rotation * new Vector3(-3.2f, min, -1.6f), yaw, 1.6f, 0.7f);
            float desk = min + 0.82f;
            FixedInkwell(t, "Inkwell_EarthWorkshop", t.TransformPoint(new Vector3(-3.75f, desk, -1.7f)), yaw);
            var tray = Tray(t, "PaperTray_EarthWorkshop", new Vector3(-2.75f, desk, -1.6f));
            Supply(tray, PaperTemplate("PaperTemplate"), 0.08f, PaperCooldown, 2, "earthshop-paper");

            // Cajas delante del muro: para lanzarles rocas.
            // Libro de hechizos de tierra (paso 7), a la derecha del patio, de cara al centro.
            StandBook(t, "spells-earth", new Vector2(2.6f, -1.8f), Vector2.zero);

            MovablesSetup.Prop(t, lit, "EarthCrate_A", MovablesSetup.Kind.BigBox, t.TransformPoint(new Vector3(-1.3f, 0f, 3.6f)), yaw + 8f, true);
            MovablesSetup.Prop(t, lit, "EarthCrate_B", MovablesSetup.Kind.SmallBox, t.TransformPoint(new Vector3(0.2f, 0f, 3.9f)), yaw - 12f, true);
            MovablesSetup.Prop(t, lit, "EarthCrate_C", MovablesSetup.Kind.BigBox, t.TransformPoint(new Vector3(1.6f, 0f, 3.5f)), yaw + 20f, true);

            // Carteles a los lados del patio, de cara al centro.
            Vector3 toLeft = t.right, toRight = -t.right;
            CanvasDesigns.Sign(t, lit, "Sign_EarthShop_1", t.TransformPoint(new Vector3(-3.9f, 0f, 0.8f)), toLeft,
                "1 · Roca", "<b>Tierra</b> en el suelo\ny cerrá el anillo:\ncrece una roca.\nAnillo grande, roca grande");
            CanvasDesigns.Sign(t, lit, "Sign_EarthShop_2", t.TransformPoint(new Vector3(-3.9f, 0f, 3.0f)), toLeft,
                "2 · Muro y puente", "Tierra + <b>columna</b>:\nen el suelo, un muro;\nen una pared, un puente.\n<b>Convergencia</b>: queda fijo\n<size=80%>Si no, se hunde en 60 s</size>");
            CanvasDesigns.Sign(t, lit, "Sign_EarthShop_3", t.TransformPoint(new Vector3(3.9f, 0f, 0.8f)), toRight,
                "3 · Lanzar y flotar", "Tierra + <b>región</b>:\nla roca sale disparada.\nCon <b>levitación</b> flota:\nagarrala");
            CanvasDesigns.Sign(t, lit, "Sign_EarthShop_4", t.TransformPoint(new Vector3(3.9f, 0f, 3.0f)), toRight,
                "4 · Romper", "Tierra + <b>aplastar</b> apuntado:\nla roca se hace polvo\ny el murito se abre.\nEn el pasto, hunde el suelo\n<size=80%>No rompe libros ni portales</size>");
        }

        // ---------------------------------------------------------------- laboratorio del lago (tutorial avanzado de agua)

        /// <summary>
        /// Tarima junto al lago con el caballete de siempre (movible, con slot y boton de invertir) mirando a tierra: quien dibuja se para del
        /// lado de tierra, mirando al lago, y el hechizo sale por detras del caballete hacia el agua; se gira el caballete para apuntar
        /// (antes era una pizarra fija que no apuntaba a las cajas, KI-150). Cajas en la orilla, en la linea de tiro, y tres carteles.
        /// </summary>
        private static void WaterLab(Transform parent, Site site)
        {
            var t = StructRoot(parent, "WaterLab", site);
            float yaw = t.eulerAngles.y;
            HeightRange(t, -3.2f, 3.2f, -2.5f, 2.5f, out float min, out float max);
            float f = max + 0.14f, fb = min - 0.4f;
            var b = new LowPolyMesh();
            Solid(b, t, new Vector3(0f, (f + fb) * 0.5f, 0f), new Vector3(6.4f, f - fb, 5f), StoneB, Plank);
            for (int k = -5; k <= 5; k++) B(b, new Vector3(k * 0.55f, f + 0.002f, 0f), new Vector3(0.02f, 0.006f, 4.9f), WoodB);
            // Muelle de madera: pilotes alrededor, viga de borde y dos bolardos; farol con linterna de Coco en la esquina izquierda del lago
            // (fuera de la línea de tiro del caballete, x ~ 0).
            float pile = f - fb + 0.1f;
            for (int k = 0; k <= 5; k++)
            {
                float x = -3.1f + k * 1.24f, z = -2.4f + k * 0.96f;
                foreach (float s in new[] { -1f, 1f })
                {
                    B(b, new Vector3(x, fb + pile * 0.5f, s * 2.56f), new Vector3(0.2f, pile, 0.2f), LowPolyMesh.Jitter(WoodB, 0.05f, 6540 + k * 2 + (s > 0f ? 1 : 0)));
                    B(b, new Vector3(s * 3.26f, fb + pile * 0.5f, z), new Vector3(0.2f, pile, 0.2f), LowPolyMesh.Jitter(WoodB, 0.05f, 6560 + k * 2 + (s > 0f ? 1 : 0)));
                }
            }
            foreach (float s in new[] { -1f, 1f })
            {
                B(b, new Vector3(0f, f - 0.1f, s * 2.53f), new Vector3(6.5f, 0.16f, 0.1f), WoodA);
                B(b, new Vector3(s * 3.23f, f - 0.1f, 0f), new Vector3(0.1f, 0.16f, 5.1f), WoodA);
                b.Frustum(Matrix4x4.Translate(new Vector3(s * 1.4f, f, 2.3f)), 0.12f, 0.1f, 0f, 0.42f, 8, WoodB);
                b.Frustum(Matrix4x4.Translate(new Vector3(s * 1.4f, f + 0.3f, 2.3f)), 0.135f, 0.135f, 0f, 0.05f, 8, Rope, false);
            }
            Solid(b, t, new Vector3(-2.95f, f + 1.05f, 2.2f), new Vector3(0.14f, 2.1f, 0.14f), WoodB);
            B(b, new Vector3(-2.75f, f + 2.02f, 2.2f), new Vector3(0.5f, 0.08f, 0.08f), WoodB);
            WhaProps.CocoLanternInto(b, new Vector3(-2.55f, f + 1.56f, 2.2f), 0.34f, TowerBuilder.LanternGlow, 0.08f);
            Finish(t, b, "Struct_WaterLab");

            // Caballete INVERTIDO de arranque (un caballete dispara por la cara escrita, hacia quien dibuja): el lienzo mira a tierra (-Z local) y
            // el hechizo sale por detras, hacia el lago (+Z local). El boton de la base lo vuelve a lo normal. El lienzo conserva el nombre
            // de la vieja pizarra (lo buscan el harness y las pruebas).
            var easelTemplate = GameObject.Find("PaperCanvas");
            if (easelTemplate != null)
            {
                CanvasDesigns.Easel(easelTemplate, lit, "Easel_WaterLab", t.TransformPoint(new Vector3(0f, f, 0.2f)), yaw + 180f, true, 1.0f, 1.0f, "Slate_WaterLab", reversed: true);
                var easel = GameObject.Find("Easel_WaterLab");
                if (easel != null) easel.transform.SetParent(t, true);
            }
            else Debug.LogWarning("[Estructuras] falta PaperCanvas: el laboratorio del lago queda sin caballete.");

            // Mesa con papeles y tintero, en la tarima.
            TowerBuilder.Table(t, lit, "LabTable", t.rotation * new Vector3(-2.2f, f, -1.5f), yaw, 1.6f, 0.7f);
            float desk = f + 0.82f;
            FixedInkwell(t, "Inkwell_WaterLab", t.TransformPoint(new Vector3(-2.75f, desk, -1.6f)), yaw);
            var tray = Tray(t, "PaperTray_WaterLab", new Vector3(-1.75f, desk, -1.5f));
            Supply(tray, PaperTemplate("PaperTemplate"), 0.08f, PaperCooldown, 2, "waterlab-paper");

            // Libro de hechizos de agua (paso 7), sobre la tarima, a la derecha de la pizarra.
            StandBook(t, "spells-water", new Vector2(2.2f, -1.4f), new Vector2(2.2f, -2.4f), f);

            // Blancos en la orilla, en la linea de tiro del caballete (x ~ 0): el chorro recto las alcanza sin girarlo.
            MovablesSetup.Prop(t, lit, "LabCrate_A", MovablesSetup.Kind.SmallBox, t.TransformPoint(new Vector3(-0.3f, 0f, 4.2f)), yaw + 10f, true);
            MovablesSetup.Prop(t, lit, "LabCrate_B", MovablesSetup.Kind.BigBox, t.TransformPoint(new Vector3(0.5f, 0f, 5.4f)), yaw - 15f, true);
            MovablesSetup.Prop(t, lit, "LabBarrel", MovablesSetup.Kind.Barrel, t.TransformPoint(new Vector3(1.4f, 0f, 4.5f)), 0f, true);

            Vector3 toLeft = t.right, toRight = -t.right;
            CanvasDesigns.Sign(t, lit, "Sign_WaterLab_1", t.TransformPoint(new Vector3(-3.7f, 0f, 1.0f)), toLeft,
                "Laboratorio del lago", "Caballete <b>invertido</b>:\nel hechizo sale por detrás.\nDibujá mirando al lago\ny giralo hacia las cajas");
            CanvasDesigns.Sign(t, lit, "Sign_WaterLab_2", t.TransformPoint(new Vector3(3.7f, 0f, 0.4f)), toRight,
                "1 · Columna", "Agua + <b>columna</b>:\nun chorro recto.\nDos opuestas lo alargan.\n<b>Convergencia</b>: más fino");
            CanvasDesigns.Sign(t, lit, "Sign_WaterLab_3", t.TransformPoint(new Vector3(3.7f, 0f, 2.4f)), toRight,
                "2 · Dispersión", "Agua + <b>dispersión</b>:\nlluvia en abanico.\n<b>Atracción</b> trae el agua");
        }

        /// <summary>Caja del FBX multi-pieza (todas sus piezas visibles) en el espacio del modelo.</summary>
        private static Bounds PiecesBounds(string model)
        {
            bool any = false;
            var bb = new Bounds();
            foreach (var p in WhaProps.LoadPieces(model))
                foreach (int i in p.Triangles)
                {
                    if (!any) { bb = new Bounds(p.Vertices[i], Vector3.zero); any = true; }
                    else bb.Encapsulate(p.Vertices[i]);
                }
            return bb;
        }

        /// <summary>Mueble WHA (Muebles/) con la base centrada en <paramref name="at"/>, <paramref name="height"/> m de alto y girado <paramref name="yaw"/>.</summary>
        private static void BakeFitted(LowPolyMesh b, string model, float height, Vector3 at, float yaw)
        {
            string path = WhaProps.Furniture + model;
            var bb = PiecesBounds(path);
            float k = height / Mathf.Max(1e-4f, bb.size.y);
            WhaProps.BakePieces(b, path, Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), Vector3.one * k) * Matrix4x4.Translate(new Vector3(-bb.center.x, -bb.min.y, -bb.center.z)));
        }

        /// <summary>
        /// Muro de pirca en la caja (<paramref name="foot"/> = centro del pie, <paramref name="size"/>): núcleo oscuro, hiladas de piedras
        /// de largo y tono variados (cada una un poco más chica que su hueco, así se lee la junta) y una tapa de lajas claras.
        /// </summary>
        private static void StoneCourses(LowPolyMesh b, Vector3 foot, Vector3 size, int seed)
        {
            var rng = new System.Random(seed);
            float R(float lo, float hi) => lo + (float)rng.NextDouble() * (hi - lo);
            const int rows = 6;
            float capH = 0.16f, rowH = (size.y - capH) / rows, half = size.x * 0.5f;
            B(b, foot + new Vector3(0f, size.y * 0.5f, 0f), new Vector3(size.x - 0.06f, size.y - 0.04f, size.z - 0.08f), new Color(0.27f, 0.25f, 0.23f));
            for (int r = 0; r < rows; r++)
            {
                float x = -half + (r % 2 == 0 ? 0f : R(0.2f, 0.45f)) - (r % 2 == 0 ? 0f : 0.5f);
                while (x < half - 0.01f)
                {
                    float len = R(0.55f, 1.05f);
                    float x0 = Mathf.Max(x, -half), x1 = Mathf.Min(x + len, half);
                    if (x1 - x0 > 0.12f)
                    {
                        Color c = LowPolyMesh.Jitter(Color.Lerp(StoneB, StoneA, R(0f, 1f)), 0.05f, seed + r * 31 + (int)(x * 10f));
                        float d = size.z + R(-0.05f, 0.04f);
                        B(b, foot + new Vector3((x0 + x1) * 0.5f, (r + 0.5f) * rowH, R(-0.02f, 0.02f)), new Vector3(x1 - x0 - 0.04f, rowH - 0.04f, d), c);
                    }
                    x += len;
                }
            }
            for (float x = -half; x < half - 0.01f;)
            {
                float len = R(0.7f, 1.2f), x1 = Mathf.Min(x + len, half);
                B(b, foot + new Vector3((x + x1) * 0.5f, size.y - capH * 0.5f, 0f), new Vector3(x1 - x - 0.03f, capH, size.z + 0.1f),
                    LowPolyMesh.Jitter(StoneA, 0.04f, seed + 900 + (int)(x * 10f)), Moss);
                x = x1;
            }
        }

        /// <summary>
        /// Toldo a rayas apoyado en dos postes atrás (x de <paramref name="posts"/>, en z = <paramref name="backZ"/>) que cae hacia
        /// <paramref name="frontZ"/>: alto <paramref name="backH"/> atrás y <paramref name="frontH"/> adelante (sobre <paramref name="floor"/>),
        /// con ménsulas, rayas rojas y crema y un faldón con picos. Solo los postes tienen collider.
        /// </summary>
        private static void StripedAwning(LowPolyMesh b, Transform t, float floor, Vector2 posts, float backZ, float frontZ, float backH, float frontH)
        {
            float top = floor + backH;
            foreach (float x in new[] { posts.x, posts.y })
            {
                float g = Rel(t, x, backZ);
                Solid(b, t, new Vector3(x, (g - 0.3f + top) * 0.5f, backZ), new Vector3(0.12f, top - g + 0.3f, 0.12f), WoodB);
                Beam(b, new Vector3(x, top - 0.55f, backZ), new Vector3(x, floor + frontH - 0.04f, frontZ + 0.1f), 0.08f, WoodA);
            }
            B(b, new Vector3((posts.x + posts.y) * 0.5f, top - 0.04f, backZ), new Vector3(Mathf.Abs(posts.y - posts.x) + 0.4f, 0.1f, 0.12f), WoodA);
            float x0 = Mathf.Min(posts.x, posts.y) - 0.25f, x1 = Mathf.Max(posts.x, posts.y) + 0.25f;
            const int stripes = 8;
            float w = (x1 - x0) / stripes, yb = top + 0.02f, yf = floor + frontH;
            for (int i = 0; i < stripes; i++)
            {
                float a = x0 + i * w, c = a + w;
                Color col = i % 2 == 0 ? Cloth : ClothLight;
                UpQuad(b, new Vector3(a, yb, backZ - 0.05f), new Vector3(c, yb, backZ - 0.05f), new Vector3(c, yf, frontZ), new Vector3(a, yf, frontZ), col);
                // Faldón: franja que cuelga del borde, con un pico al medio (doble cara para que se vea desde adentro).
                var p0 = new Vector3(a, yf, frontZ); var p1 = new Vector3(c, yf, frontZ);
                var q0 = new Vector3(a, yf - 0.14f, frontZ); var q1 = new Vector3(c, yf - 0.14f, frontZ);
                var tip = new Vector3((a + c) * 0.5f, yf - 0.26f, frontZ);
                b.Quad(q0, p0, p1, q1, col); b.Quad(q1, p1, p0, q0, col);
                b.Tri(q0, q1, tip, col); b.Tri(q1, q0, tip, col);
            }
        }

        // ---------------------------------------------------------------- portal del estudio

        /// <summary>
        /// Portal del estudio de la torre (primer piso), en el lado oeste del area central: el anillo exterior del piso es el
        /// hueco de la rampa de abajo y la rampa de arriba, asi que no hay pared libre sin tocar TowerBuilder. Version
        /// compacta (zocalos angostos, placa chica) para no pisar la mesa de dibujo ni la mesa de trabajo.
        /// </summary>
        private static void StudyPortal(Transform parent)
        {
            var holder = new GameObject(Prefix + "PortalStudy").transform;
            holder.SetParent(parent, false);
            // Fuera de la torre (el interior es el tutorial): en el pasto del lazo de caminos Nexo-laboratorio, mirando al norte.
            holder.SetPositionAndRotation(MapBuilder.Ground(ValleyShape.StudyPortal.x, ValleyShape.StudyPortal.y), Quaternion.LookRotation(Vector3.forward));
            report.AppendLine($"{holder.name}: {Fmt(holder.position)}");
            BuildPortal(holder, "tower-study", Vector3.zero, 0f, PortalBase.Floor, compact: true);
        }

        // ---------------------------------------------------------------- portal

        private enum PortalBase { Floor, Terrain }

        // Anillos del Windowway (m): hueco de 1.02 m de radio, bandas de 0.14 (0.12 la compacta). Sin marco: el aro de afuera
        // apoya en un pie bajo (FootTop) y se cruza por dos escalones adelante y atrás (PlayerMovement sube hasta 0.35 por escalón).
        private const float DialHole = 1.02f, DialDepth = 0.16f, FootTop = 0.06f, FootGap = 0.02f, StairWidth = 1.2f, StairTread = 0.3f;
        private const float DialBand = 0.14f, DialBandCompact = 0.12f;
        /// <summary>Tamaño máximo y separación de los glifos del código grabado en el escalón (m).</summary>
        private const float StepCodeSize = 0.17f, StepCodeSpacing = 0.34f;
        private const float GlyphStroke = 0.016f, GlyphRelief = 0.012f, GlyphMinSegment = 0.012f;
        private const string GlyphMaterialPath = "Assets/_Project/Materials/PortalGlyph.mat";
        private const string PortalShaderName = "SpellSimulator/PortalSurface";
        private static readonly Color GlyphGold = new Color(0.62f, 0.48f, 0.22f);
        // Un color por aro, como los Windowway del anime (de afuera hacia adentro); el dorado de los símbolos contrasta con todos.
        private static readonly Color[] RingColors =
        {
            new Color(0.30f, 0.40f, 0.62f),   // azul
            new Color(0.68f, 0.38f, 0.30f),   // terracota
            new Color(0.38f, 0.56f, 0.42f),   // verde salvia
            new Color(0.56f, 0.44f, 0.66f),   // lila
        };
        private static readonly Color RimColor = new Color(0.44f, 0.36f, 0.26f);

        private static Casting.PortalRecipes portalRecipes;
        private static GlyphDictionary glyphDictionary;

        /// <summary>
        /// Portal «Windowway» (como en Witch Hat Atelier): solo el círculo. Anillos concéntricos de colores que giran (sigilos
        /// afuera, signos adentro) con todos los símbolos de portals.json grabados; el que queda arriba, bajo la aguja dorada del
        /// aro fijo exterior, es el elegido. En reposo muestran el código del portal; girarlos hasta el código de otro abre la
        /// ruta (PortalDials + Portal). Apoya en un pie bajo, con dos escalones adelante y atrás para cruzar el hueco. Disco con
        /// el shader PortalSurface, trigger fino para cruzar, llegada a 1.5 m al frente mirando hacia afuera, ancla de efectos y
        /// una luz. Frente = +Z local.
        /// </summary>
        private static void BuildPortal(Transform parent, string id, Vector3 local, float localYaw, PortalBase style, bool compact = false)
        {
            var root = new GameObject("Portal_" + id).transform;
            root.SetParent(parent, false);
            root.localPosition = local;
            root.localRotation = Quaternion.Euler(0f, localYaw, 0f);

            if (portalRecipes == null) portalRecipes = Casting.PortalRecipes.LoadDefault();
            var layout = Casting.PortalDialMath.Layout(portalRecipes.Identities);
            int ringCount = Mathf.Max(1, layout.RingCount);
            float band = compact ? DialBandCompact : DialBand;
            const float rd = DialHole, depth = DialDepth;
            float ro = rd + ringCount * band;
            float sill = FootTop + FootGap + ringCount * band;   // borde de abajo del hueco: se pisa al cruzar
            float cy = sill + rd;
            int stairs = Mathf.Max(1, Mathf.CeilToInt(sill / 0.3f));
            float riser = sill / stairs, stairStart = depth * 0.5f + 0.03f, stairEnd = stairStart + stairs * StairTread;
            var b = new LowPolyMesh();

            float bottom = 0f;
            if (style == PortalBase.Terrain)
            {
                float min = 0f;
                for (int i = 0; i <= 4; i++)
                    for (int j = 0; j <= 4; j++)
                        min = Mathf.Min(min, Rel(root, Mathf.Lerp(-ro, ro, i / 4f), Mathf.Lerp(-stairEnd, stairEnd, j / 4f)));
                bottom = min - 0.3f;
            }
            // Pie: losa baja bajo el final del aro de afuera (no toca los anillos: queda FootGap debajo).
            Solid(b, root, new Vector3(0f, (bottom + FootTop) * 0.5f, 0f), new Vector3(StairWidth + 0.3f, FootTop - bottom, stairEnd * 2f + 0.1f), StoneB, StoneA);
            // Escalones adelante y atrás hasta el borde del hueco (sobre el pie, fuera del grosor de los anillos). KI-187: cada escalón es
            // solo su huella (antes eran cajas encimadas que compartían caras laterales y traseras: parpadeo de colores y detalle).
            foreach (float side in new[] { 1f, -1f })
                for (int k = 1; k <= stairs; k++)
                {
                    float z1 = stairStart + (stairs - k + 1) * StairTread, z0 = k == stairs ? stairStart : z1 - StairTread;
                    float yTop = FootTop + (sill - FootTop) * k / stairs;
                    Solid(b, root, new Vector3(0f, (FootTop + yTop) * 0.5f, side * (z0 + z1) * 0.5f), new Vector3(StairWidth, yTop - FootTop, z1 - z0),
                        k % 2 == 0 ? StoneA : StoneB, StoneA);
                }
            Finish(root, b, "Struct_Portal_" + id);
            StepCode(root, id, stairStart + StairTread, sill - (sill - FootTop) / stairs, sill);

            // Aro fijo exterior (apoya en el pie) con la aguja dorada que marca el símbolo elegido, adelante y atrás.
            var rimGo = new GameObject("DialRim");
            rimGo.transform.SetParent(root, false);
            rimGo.transform.localPosition = new Vector3(0f, cy, 0f);
            var fb = new LowPolyMesh();
            fb.SetDetail(SpellSimulator.Rendering.DetailClassifier.Metal);   // latón: aro fijo y aguja
            DialBandMesh(fb, ro + 0.006f, ro + 0.06f, depth + 0.02f, RimColor, 69);
            float needleTop = ro + 0.1f, needleBottom = rd - 0.02f;
            foreach (float z in new[] { depth * 0.5f + 0.018f, -depth * 0.5f - 0.018f })
            {
                fb.Box(Matrix4x4.TRS(new Vector3(0f, (needleTop + needleBottom) * 0.5f, z), Quaternion.identity, Vector3.one),
                    new Vector3(0.028f, needleTop - needleBottom, 0.012f), GlyphGold);
                fb.Box(Matrix4x4.TRS(new Vector3(0f, needleTop + 0.03f, z), Quaternion.Euler(0f, 0f, 45f), Vector3.one),
                    new Vector3(0.1f, 0.1f, 0.012f), GlyphGold);
            }
            var rimMesh = MapBuilder.SaveMesh(fb.Build("PortalRim_" + id));
            rimGo.AddComponent<MeshFilter>().sharedMesh = rimMesh;
            rimGo.AddComponent<MeshRenderer>().sharedMaterial = lit;

            // Anillos que giran (de afuera hacia adentro: sigilos, signos...).
            var dictionary = GlyphDictionaryOrNull();
            if (dictionary == null) Debug.LogWarning("[Estructuras] no se encontro el GlyphDictionaryAsset: anillos sin símbolos.");
            var own = new int[ringCount];
            var definition = portalRecipes.Find(id);
            if (definition == null || !Casting.PortalDialMath.DefaultSlots(layout, definition.Identity, own))
                Debug.LogWarning($"[Estructuras] el portal {id} no tiene identidad en portals.json: anillos en 0.");
            var rings = new World.PortalRing[ringCount];
            var glyphRenderers = new List<Renderer>(ringCount);
            for (int r = 0; r < ringCount; r++)
            {
                float r1 = ro - r * band, r0 = r1 - band + 0.012f;
                string[] symbols = layout.RingCount > 0 ? layout.Slots(r) : new string[0];
                int slots = Mathf.Max(1, symbols.Length);
                var ringGo = new GameObject("DialRing_" + r);
                ringGo.transform.SetParent(root, false);
                ringGo.transform.localPosition = new Vector3(0f, cy, 0f);
                ringGo.transform.localRotation = Quaternion.Euler(0f, 0f, Casting.PortalDialMath.AngleFor(Mathf.Max(0, own[r]), slots));
                var rb = new LowPolyMesh();
                rb.SetDetail(SpellSimulator.Rendering.DetailClassifier.Wood);   // madera pintada, veta recta (aro recortado de una tabla)
                DialBandMesh(rb, r0, r1, depth, RingColors[r % RingColors.Length], 70 + r);
                var ringMesh = MapBuilder.SaveMesh(rb.Build($"PortalRing_{id}_{r}"));
                ringGo.AddComponent<MeshFilter>().sharedMesh = ringMesh;
                ringGo.AddComponent<MeshRenderer>().sharedMaterial = lit;
                ringGo.AddComponent<MeshCollider>().sharedMesh = ringMesh;
                rings[r] = ringGo.AddComponent<World.PortalRing>();

                if (dictionary == null || symbols.Length == 0) continue;
                var gb = new LowPolyMesh();
                float rm = (r0 + r1) * 0.5f, size = (r1 - r0) * 0.72f;
                for (int k = 0; k < symbols.Length; k++)
                {
                    var strokes = dictionary.Get(symbols[k]).TemplateStrokes;
                    if (strokes == null || strokes.Count == 0) { Debug.LogWarning($"[Estructuras] el glifo {symbols[k]} no tiene plantilla."); continue; }
                    float a = Casting.PortalDialMath.SlotAngle(k, slots);
                    // GlyphMesh espeja X (plantilla vista de frente): el centro y el giro se pasan espejados.
                    var center = new Vector2(-Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * rm;
                    GlyphMesh(strokes, center, 90f - a, size, 0f, depth * 0.5f, gb);
                }
                var glyphs = MapBuilder.Place("Glyphs", ringGo.transform, MapBuilder.SaveMesh(gb.Build($"PortalRingGlyphs_{id}_{r}")), GlyphMaterial(),
                    ringGo.transform.position, ringGo.transform.rotation);
                var gr = glyphs.GetComponent<MeshRenderer>();
                gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                glyphRenderers.Add(gr);
            }

            // Disco (dos caras por shader, sin collider).
            var surface = new GameObject("PortalSurface");
            surface.transform.SetParent(root, false);
            surface.AddComponent<MeshFilter>().sharedMesh = MapBuilder.SaveMesh(DiscMesh("PortalDisc_" + id, rd + 0.01f, cy));
            var sr = surface.AddComponent<MeshRenderer>();
            sr.sharedMaterial = PortalMaterial();
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sr.receiveShadows = false;

            // Trigger para atravesar el disco (el jugador sube el escalón y camina a traves).
            var crossGo = new GameObject("CrossTrigger");
            crossGo.transform.SetParent(root, false);
            crossGo.transform.localPosition = new Vector3(0f, sill + 0.95f, 0f);
            var cross = crossGo.AddComponent<BoxCollider>();
            cross.isTrigger = true;
            cross.size = new Vector3(1.5f, 1.9f, 0.25f);

            var anchor = new GameObject("EffectAnchor").transform;
            anchor.SetParent(root, false);
            anchor.localPosition = new Vector3(0f, cy, 0f);
            var arrival = new GameObject("Arrival").transform;
            arrival.SetParent(root, false);
            arrival.localPosition = new Vector3(0f, 0.05f, stairEnd + 0.9f);
            arrival.localRotation = Quaternion.identity;
            if (style == PortalBase.Terrain)
            {
                Vector3 w = arrival.position;
                arrival.position = new Vector3(w.x, ValleyShape.Height(w.x, w.z) + 0.05f, w.z);
            }

            // Una sola luz por portal, tenue y apagada hasta que se abre (la maneja PortalVisuals).
            var lightGo = new GameObject("PortalLight");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localPosition = new Vector3(0f, cy, 0.4f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = PortalVisualCurve.TintFor(id);
            light.range = 3.5f;
            light.intensity = 0f;
            light.shadows = LightShadows.None;
            light.enabled = false;

            root.gameObject.AddComponent<Portal>().Configure(id, null, arrival, anchor, cross);
            var dials = root.gameObject.AddComponent<World.PortalDials>();
            for (int r = 0; r < ringCount; r++) rings[r].Configure(dials, r, Mathf.Max(1, layout.RingCount > 0 ? layout.Slots(r).Length : 1));
            dials.Configure(rings);
            root.gameObject.AddComponent<PortalVisuals>().Configure(id, sr, glyphRenderers.ToArray(), light);
        }

        /// <summary>
        /// Código propio del portal (sigilo y signos, de izquierda a derecha) en relieve dorado sobre la contrahuella del escalón
        /// de arriba, adelante y atrás: es lo que hay que marcar en los anillos de otro portal para venir acá.
        /// </summary>
        private static void StepCode(Transform root, string id, float face, float y0, float y1)
        {
            var dictionary = GlyphDictionaryOrNull();
            var signs = new List<string>();
            if (dictionary == null || !PortalIdentity(id, out string sigil, signs)) return;
            signs.Insert(0, sigil);
            float height = y1 - y0, size = Mathf.Min(StepCodeSize, height * 0.8f);
            float spacing = Mathf.Min(StepCodeSpacing, (StairWidth - 0.2f) / signs.Count);
            var gb = new LowPolyMesh();
            for (int k = 0; k < signs.Count; k++)
            {
                var strokes = dictionary.Get(signs[k]).TemplateStrokes;
                if (strokes == null || strokes.Count == 0) continue;
                // GlyphMesh espeja X: centro negativo = a la izquierda de quien mira el frente.
                GlyphMesh(strokes, new Vector2((k - (signs.Count - 1) * 0.5f) * spacing, 0f), 0f, size, (y0 + y1) * 0.5f, face, gb);
            }
            Mesh mesh = MapBuilder.SaveMesh(gb.Build("PortalStepCode_" + id));
            foreach (float yaw in new[] { 0f, 180f })
            {
                var go = MapBuilder.Place(yaw == 0f ? "StepCode_Front" : "StepCode_Back", root, mesh, GlyphMaterial(),
                    root.position, root.rotation * Quaternion.Euler(0f, yaw, 0f));
                go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>Banda de un anillo (corona de radios r0..r1, grosor depth, centrada en el origen), en tramos de color alterno.</summary>
        private static void DialBandMesh(LowPolyMesh b, float r0, float r1, float depth, Color color, int seed)
        {
            const int seg = 48;
            float zf = depth * 0.5f, zb = -depth * 0.5f;
            Vector3 P(float r, int i, float z) { float a = i * Mathf.PI * 2f / seg; return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z); }
            for (int i = 0; i < seg; i++)
            {
                Color c = LowPolyMesh.Jitter(color, 0.05f, seed * 100 + i / 4);
                b.Quad(P(r0, i, zf), P(r1, i, zf), P(r1, i + 1, zf), P(r0, i + 1, zf), c);           // frente (+Z)
                b.Quad(P(r0, i, zb), P(r0, i + 1, zb), P(r1, i + 1, zb), P(r1, i, zb), c);           // fondo (-Z)
                b.Quad(P(r1, i, zf), P(r1, i, zb), P(r1, i + 1, zb), P(r1, i + 1, zf), c * 0.92f);   // afuera
                b.Quad(P(r0, i, zf), P(r0, i + 1, zf), P(r0, i + 1, zb), P(r0, i, zb), c * 0.85f);   // adentro
            }
        }

        /// <summary>
        /// Malla de un glifo en relieve. Plantilla en [0,1] (Y arriba) -> plano de quien mira el frente (+Z local), que tiene
        /// la derecha en -X local: por eso X se espeja. Los puntos se ralean a GlyphMinSegment para no inflar la malla.
        /// </summary>
        private static LowPolyMesh GlyphMesh(List<List<Vector2>> strokes, Vector2 center, float rotationDeg, float size, float cy, float face, LowPolyMesh into = null)
        {
            var b = into ?? new LowPolyMesh();
            float rad = rotationDeg * Mathf.Deg2Rad, cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
            float z = face + GlyphRelief * 0.5f - 0.002f;
            foreach (var stroke in strokes)
            {
                if (stroke == null || stroke.Count == 0) continue;
                Vector3 prev = default;
                for (int i = 0; i < stroke.Count; i++)
                {
                    Vector2 q = stroke[i] - new Vector2(0.5f, 0.5f);
                    q = new Vector2(q.x * cos - q.y * sin, q.x * sin + q.y * cos) * size + center;
                    var p = new Vector3(-q.x, cy + q.y, z);
                    if (i == 0) { prev = p; continue; }
                    Vector3 d = p - prev;
                    if (d.magnitude < GlyphMinSegment && i < stroke.Count - 1) continue;
                    float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    b.Box(Matrix4x4.TRS((p + prev) * 0.5f, Quaternion.Euler(0f, 0f, ang), Vector3.one),
                        new Vector3(d.magnitude + GlyphStroke, GlyphStroke, GlyphRelief), GlyphGold);
                    prev = p;
                }
                // Trazo de un solo punto: un puntito.
                if (stroke.Count == 1)
                    b.Box(Matrix4x4.Translate(prev), new Vector3(GlyphStroke * 1.5f, GlyphStroke * 1.5f, GlyphRelief), GlyphGold);
            }
            return b;
        }

        /// <summary>Identidad del portal (sigilo + signos) segun portals.json; false si no hay.</summary>
        private static bool PortalIdentity(string id, out string sigil, List<string> signs)
        {
            sigil = null;
            signs.Clear();
            if (portalRecipes == null) portalRecipes = Casting.PortalRecipes.LoadDefault();
            var def = portalRecipes != null ? portalRecipes.Find(id) : null;
            if (def == null) return false;
            var identity = def.Identity;
            sigil = identity.Sigil;
            if (identity.Signs != null)
                foreach (var s in identity.Signs)
                    if (!string.IsNullOrEmpty(s)) signs.Add(s);
            return !string.IsNullOrEmpty(sigil);
        }

        private static GlyphDictionary GlyphDictionaryOrNull()
        {
            if (glyphDictionary != null) return glyphDictionary;
            foreach (string guid in AssetDatabase.FindAssets("t:GlyphDictionaryAsset"))
            {
                var asset = AssetDatabase.LoadAssetAtPath<GlyphDictionaryAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset == null) continue;
                glyphDictionary = asset.Dictionary;
                break;
            }
            return glyphDictionary;
        }

        /// <summary>Disco del portal (abanico con UV radial: centro 0.5, borde a 0.5 del centro), recortado en y = 0 (el piso).</summary>
        private static Mesh DiscMesh(string name, float radius, float cy)
        {
            const int sides = 48;
            var vertices = new List<Vector3>(sides + 2) { new Vector3(0f, cy, 0f) };
            var uvs = new List<Vector2>(sides + 2) { new Vector2(0.5f, 0.5f) };
            var normals = new List<Vector3>(sides + 2) { Vector3.forward };
            var triangles = new List<int>(sides * 3);
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                var p = new Vector3(Mathf.Cos(a) * radius, Mathf.Max(0f, cy + Mathf.Sin(a) * radius), 0f);
                vertices.Add(p);
                uvs.Add(new Vector2(p.x / (2f * radius) + 0.5f, (p.y - cy) / (2f * radius) + 0.5f));
                normals.Add(Vector3.forward);
                if (i > 0)
                {
                    triangles.Add(0);
                    triangles.Add(i + 1);
                    triangles.Add(i);
                }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Cartelito de la placa (TextMeshPro sobre la tablilla de abajo, mira hacia quien dibuja).</summary>
        /// <summary>Material del disco (shader propio en Resources). Si existe con otro shader (version vieja: Lit), se migra.</summary>
        private static Material PortalMaterial()
        {
            var shader = Shader.Find(PortalShaderName);
            var m = AssetDatabase.LoadAssetAtPath<Material>(PortalMaterialPath);
            if (shader == null)
            {
                Debug.LogError($"[Estructuras] falta el shader {PortalShaderName} (Resources/PortalSurface.shader).");
                return m;
            }
            if (m != null && m.shader == shader) return m;
            if (m == null)
            {
                m = new Material(shader) { name = "PortalSurface" };
                AssetDatabase.CreateAsset(m, PortalMaterialPath);
            }
            else m.shader = shader;
            m.SetColor("_Tint", new Color(0.6f, 0.5f, 1f));
            m.SetColor("_Dark", PortalDark);
            m.SetFloat("_State", 0f);
            m.SetFloat("_Open", 0f);
            m.SetFloat("_Rim", PortalVisualCurve.DormantRim);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Material dorado de los grabados (URP Lit, emision tenue; PortalVisuals la sube con la carga). Se crea una vez.</summary>
        private static Material GlyphMaterial()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(GlyphMaterialPath);
            if (m != null) return m;
            // Auditoría M3: Simple Lit con brillo dorado (antes URP Lit metálico); PortalVisuals sube _EmissionColor por MaterialPropertyBlock.
            return SimpleLitMaterials.Create(GlyphMaterialPath, "PortalGlyph", GlyphGold,
                new Color(1f, 0.78f, 0.38f) * (2.2f * PortalVisualCurve.DormantGlyphs), specular: true, smoothness: 0.55f);
        }

        // ---------------------------------------------------------------- objetos de juego

        /// <summary>Lienzo FIJO (sin PhysicalCanvas ni Respawnable, kinematico) clonado de PaperCanvas: placas y pizarras.</summary>
        private static DrawingCanvas FixedCanvas(Transform parent, string name, Vector3 position, Quaternion rotation, float width, float height, EmissionSide side)
        {
            var src = GameObject.Find("PaperCanvas");
            if (src == null) return null;
            var go = Object.Instantiate(src, position, rotation);
            go.name = name;
            go.transform.localScale = new Vector3(width, height, src.transform.localScale.z);
            var grab = go.GetComponent<PhysicalCanvas>();
            if (grab != null) Object.DestroyImmediate(grab);
            var respawn = go.GetComponent<Respawnable>();
            if (respawn != null) Object.DestroyImmediate(respawn);
            var rb = go.GetComponent<Rigidbody>();
            if (rb != null) { rb.isKinematic = true; rb.useGravity = false; }
            var canvas = go.GetComponent<DrawingCanvas>();
            if (canvas != null)
            {
                var so = new SerializedObject(canvas);
                so.FindProperty("emissionSide").enumValueIndex = (int)side;
                so.ApplyModifiedProperties();
            }
            go.transform.SetParent(parent, true);
            return canvas;
        }

        /// <summary>
        /// Papel agarrable (clon de PaperCanvas, con fisica y Respawnable): plantilla de reaparicion y de reciclaje. estandares24: hoja S de
        /// CanvasRules (35 cm), que entra en la bandeja de 50 × 38 (la de 45 cm la desbordaba y no era ningun preset).
        /// </summary>
        private static GameObject PaperTemplate(string name)
        {
            var src = GameObject.Find("PaperCanvas");
            if (src == null) return null;
            var go = Object.Instantiate(src);
            go.name = name;
            float side = CanvasRules.SheetSquare[(int)CanvasSize.S];
            go.transform.localScale = new Vector3(side, side, src.transform.localScale.z);
            var rb = go.GetComponent<Rigidbody>();
            if (rb != null) { rb.isKinematic = false; rb.useGravity = true; }
            var grab = go.GetComponent<PhysicalCanvas>();
            if (grab != null)
            {
                var so = new SerializedObject(grab);
                var floating = so.FindProperty("startFloating");
                if (floating != null) floating.boolValue = false;
                so.ApplyModifiedProperties();
            }
            if (go.GetComponent<Respawnable>() == null) go.AddComponent<Respawnable>();
            return go;
        }

        /// <summary>Deja una plantilla desactivada como hija de host, en la pose del ancla.</summary>
        private static void Park(GameObject template, Transform host, Transform anchor)
        {
            template.transform.SetParent(host, true);
            template.transform.SetPositionAndRotation(anchor.position, anchor.rotation);
            template.SetActive(false);
        }

        /// <summary>Punto de reaparicion: ancla a height sobre host (acostado, como los papeles) y la plantilla desactivada como hija.</summary>
        private static void Supply(Transform host, GameObject template, float height, float cooldown, int maxLive, string id)
        {
            if (template == null)
            {
                Debug.LogWarning($"[Estructuras] sin plantilla para el punto {id}.");
                return;
            }
            var anchor = new GameObject("SpawnAnchor").transform;
            anchor.SetParent(host, false);
            anchor.localPosition = new Vector3(0f, height, 0f);
            anchor.rotation = Quaternion.Euler(90f, host.eulerAngles.y, 0f);
            Park(template, host, anchor);
            host.gameObject.AddComponent<SupplyPoint>().Configure(template, anchor, cooldown, maxLive, id);
        }

        /// <summary>Tintero FIJO (clon del de la mesa del campo, normal, kinematico) apoyado en position.</summary>
        private static void FixedInkwell(Transform parent, string name, Vector3 position, float yaw)
        {
            var src = GameObject.Find("Inkwell");
            if (src == null) return;
            var clone = Object.Instantiate(src, position, Quaternion.Euler(0f, yaw, 0f));
            clone.name = name;
            ToolModels.MakeInkwell(clone, lit, InkKind.Normal, false);
            var respawn = clone.GetComponent<Respawnable>();
            if (respawn != null) Object.DestroyImmediate(respawn);
            clone.AddComponent<Respawnable>();
            clone.transform.SetParent(parent, true);
            // plumas26: al lado de cada tintero fijo, una pluma en su bandejita (larga hacia el fondo de la mesa, para no salirse del borde).
            PenRests.OnDesk(parent, lit, name, position + Quaternion.Euler(0f, yaw, 0f) * new Vector3(InkwellPenSide, 0f, 0f), yaw + 90f);
        }

        /// <summary>plumas26: distancia (m) del tintero fijo al centro del portaplumas que lo acompaña.</summary>
        private const float InkwellPenSide = 0.17f;

        /// <summary>
        /// Atril suelto con un libro encima, apoyado en el terreno: el atril de libro estándar (atriles25, D: CanvasDesigns.BookLectern),
        /// el mismo de todos los libros. local: posicion en la raiz; toward: punto local hacia donde mira quien lee (el atril se gira para
        /// dejarle el libro de frente).
        /// </summary>
        private static void StandBook(Transform t, string id, Vector2 local, Vector2 toward, float? floorY = null)
        {
            float y = floorY ?? Rel(t, local.x, local.y);
            Vector2 v = (toward - local).normalized;
            float yaw = Mathf.Atan2(-v.x, -v.y) * Mathf.Rad2Deg;
            var b = new LowPolyMesh();
            var (bookLocal, bookRot) = CanvasDesigns.BookLectern(b, Matrix4x4.identity);
            var stand = MapBuilder.Place("Lectern_" + id, t, MapBuilder.SaveMesh(b.Build("Lectern_" + id)), lit,
                t.TransformPoint(new Vector3(local.x, y, local.y)), t.rotation * Quaternion.Euler(0f, yaw, 0f));
            var col = stand.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, CanvasDesigns.BookLecternY * 0.5f, 0f);
            col.size = new Vector3(0.5f, CanvasDesigns.BookLecternY, 0.5f);
            Book(t, id, stand.transform.TransformPoint(bookLocal), stand.transform.rotation * bookRot);
            MapBeacons.BookLantern(t, lit, id, stand.transform);   // farolito que se prende al leerlo (paso 11, D27)
        }

        /// <summary>Libro de aprendizaje (mismo modelo que los de la torre).</summary>
        private static void Book(Transform parent, string id, Vector3 position, Quaternion rotation)
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Lore/glifos.json");
            var info = asset != null ? Learning.GlyphLore.FromJson(asset.text).Book(id) : null;
            if (info == null)
            {
                Debug.LogWarning($"[Estructuras] no existe el libro {id}.");
                return;
            }
            // Solo la tapa y el lomo (blanco y gris en el FBX) toman el color del libro.
            Color cover = info.Color;
            Mesh mesh = WhaProps.PiecesMesh(WhaProps.Writing + "SM_Book", $"Book_{id}",
                (material, color) => material.StartsWith("WHA_BookCover") ? color * cover : color);
            var go = MapBuilder.Place($"Book_{id}", parent, mesh, lit, position, rotation);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.03f, 0f);
            col.size = new Vector3(0.3f, 0.12f, 0.38f);
            go.AddComponent<Learning.LibraryBook>().SetBook(id);
        }

        /// <summary>Cofre cerrado con flejes y cerradura (lo de arriba reaparece sobre la tapa). large: 80 cm; si no, 50 cm.</summary>
        private static Transform Chest(Transform parent, string name, Vector3 local, float localYaw, bool large, out float height)
        {
            Vector3 size = large ? new Vector3(0.8f, 0.45f, 0.5f) : new Vector3(0.5f, 0.3f, 0.36f);
            height = size.y;
            var mesh = WhaProps.PiecesMesh(WhaProps.Furniture + (large ? "SM_Baul_Grande" : "SM_Baul_Chico"), large ? "SupplyChest_L" : "SupplyChest_S");
            var go = MapBuilder.Place(name, parent, mesh, lit, parent.TransformPoint(local), parent.rotation * Quaternion.Euler(0f, localYaw, 0f));
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, size.y * 0.5f, 0f);
            col.size = size;
            go.isStatic = true;
            return go.transform;
        }

        /// <summary>Bandeja de papeles con reborde, sobre una mesa.</summary>
        private static Transform Tray(Transform parent, string name, Vector3 local)
        {
            var b = new LowPolyMesh();
            B(b, new Vector3(0f, 0.015f, 0f), new Vector3(0.5f, 0.03f, 0.38f), WoodB);
            foreach (float sx in new[] { -1f, 1f }) B(b, new Vector3(sx * 0.235f, 0.045f, 0f), new Vector3(0.03f, 0.04f, 0.38f), WoodA);
            foreach (float sz in new[] { -1f, 1f }) B(b, new Vector3(0f, 0.045f, sz * 0.175f), new Vector3(0.5f, 0.04f, 0.03f), WoodA);
            var go = MapBuilder.Place(name, parent, MapBuilder.SaveMesh(b.Build("PaperTray")), lit, parent.TransformPoint(local), parent.rotation);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.015f, 0f);
            col.size = new Vector3(0.5f, 0.03f, 0.38f);
            go.isStatic = true;
            return go.transform;
        }

        /// <summary>Escalones de piedra (de 20 cm como mucho) desde un piso elevado hacia +Z local, hasta el terreno.</summary>
        private static void Steps(LowPolyMesh b, Transform t, float x, float z0, float width, float floorTop, Color color)
        {
            float g = Rel(t, x, z0 + 0.6f);
            float rise = floorTop - g;
            if (rise <= 0.22f) return;
            int n = Mathf.CeilToInt(rise / 0.2f);
            float h = rise / n;
            for (int k = 1; k < n; k++)
            {
                float stepTop = floorTop - h * k;
                float z = z0 + 0.15f + 0.3f * (k - 1);
                float bottom = Mathf.Min(g, Rel(t, x, z)) - 0.3f;
                Solid(b, t, new Vector3(x, (stepTop + bottom) * 0.5f, z), new Vector3(width, stepTop - bottom, 0.3f), StoneB, color);
            }
        }

        // ---------------------------------------------------------------- utilidades

        private static Transform StructRoot(Transform parent, string name, Site site)
        {
            var t = new GameObject(Prefix + name).transform;
            t.SetParent(parent, false);
            t.SetPositionAndRotation(MapBuilder.Ground(site.Pos.x, site.Pos.y), Quaternion.LookRotation(new Vector3(site.Front.x, 0f, site.Front.y)));
            ClearVegetation(t.position, site.Radius);
            WarnPractice(t.position, site.Radius);
            report.AppendLine($"{t.name}: {Fmt(t.position)}");
            return t;
        }

        private static string Fmt(Vector3 p) => $"({p.x:F1}, {p.y:F1}, {p.z:F1})";

        /// <summary>Saca pinos y rocas que caen sobre la estructura (con margen por la copa de los pinos).</summary>
        private static void ClearVegetation(Vector3 center, float radius)
        {
            foreach (string group in new[] { "Trees", "Rocks" })
            {
                var g = map.Find(group);
                if (g == null) continue;
                for (int i = g.childCount - 1; i >= 0; i--)
                {
                    var c = g.GetChild(i);
                    float reach = radius + (group == "Rocks" ? c.localScale.x : 2f);
                    float dx = c.position.x - center.x, dz = c.position.z - center.z;
                    if (dx * dx + dz * dz < reach * reach) Object.DestroyImmediate(c.gameObject);
                }
            }
        }

        private static void WarnPractice(Vector3 center, float radius)
        {
            foreach (string group in new[] { "Practice", "Props_Field" })
            {
                var g = GameObject.Find(group);
                if (g == null) continue;
                foreach (Transform c in g.transform)
                {
                    float dx = c.position.x - center.x, dz = c.position.z - center.z;
                    if (dx * dx + dz * dz < (radius + 0.5f) * (radius + 0.5f))
                        Debug.LogWarning($"[Estructuras] {c.name} ({group}) queda dentro de una estructura en {Fmt(center)}.");
                }
            }
        }

        /// <summary>Altura del terreno relativa a la raiz, en coordenadas locales de la raiz.</summary>
        private static float Rel(Transform root, float x, float z)
        {
            Vector3 w = root.TransformPoint(new Vector3(x, 0f, z));
            return ValleyShape.Height(w.x, w.z) - root.position.y;
        }

        private static void HeightRange(Transform root, float x0, float x1, float z0, float z1, out float min, out float max)
        {
            min = float.MaxValue;
            max = float.MinValue;
            for (int i = 0; i <= 6; i++)
                for (int j = 0; j <= 6; j++)
                {
                    float h = Rel(root, Mathf.Lerp(x0, x1, i / 6f), Mathf.Lerp(z0, z1, j / 6f));
                    min = Mathf.Min(min, h);
                    max = Mathf.Max(max, h);
                }
        }

        private static void Finish(Transform t, LowPolyMesh b, string meshName, Material material = null)
        {
            var mesh = MapBuilder.SaveMesh(b.Build(meshName));
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material != null ? material : lit;
            if (t.name.Contains("Portal")) { t.gameObject.isStatic = true; return; } // los portales no se rompen
            // La tierra con Crush (Wall Breaker) puede abrir huecos: sin batching estatico (con el, la malla deja de ser legible en juego).
            t.gameObject.AddComponent<World.Breakable>();
            UnityEditor.GameObjectUtility.SetStaticEditorFlags(t.gameObject, (UnityEditor.StaticEditorFlags)~0 & ~UnityEditor.StaticEditorFlags.BatchingStatic);
        }

        private static void B(LowPolyMesh b, Vector3 center, Vector3 size, Color color, Color? top = null) =>
            b.Box(Matrix4x4.Translate(center), size, color, top);

        private static void Col(Transform t, Vector3 center, Vector3 size)
        {
            var col = t.gameObject.AddComponent<BoxCollider>();
            col.center = center;
            col.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
        }

        /// <summary>Caja visible con su collider (en el espacio local de t, sin rotacion propia).</summary>
        private static void Solid(LowPolyMesh b, Transform t, Vector3 center, Vector3 size, Color color, Color? top = null)
        {
            B(b, center, size, color, top);
            Col(t, center, size);
        }

        /// <summary>Collider girado (techos, rampas, dinteles): un hijo vacio con su BoxCollider.</summary>
        private static void RotCol(Transform t, string name, Vector3 localCenter, Quaternion localRotation, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(t, false);
            go.transform.localPosition = localCenter;
            go.transform.localRotation = localRotation;
            go.AddComponent<BoxCollider>().size = size;
            go.isStatic = true;
        }

        private static void Beam(LowPolyMesh b, Vector3 from, Vector3 to, float thickness, Color color)
        {
            Vector3 axis = to - from;
            b.Box(Matrix4x4.TRS((from + to) * 0.5f, Quaternion.FromToRotation(Vector3.up, axis), Vector3.one), new Vector3(thickness, axis.magnitude, thickness), color);
        }

        /// <summary>
        /// Roca facetada: caja con las esquinas de arriba metidas hacia adentro (al azar, determinista), tapa en cuatro
        /// triangulos con una cresta y tono por cara. Solo achica: nunca invade el volumen de al lado.
        /// </summary>
        private static void Chunk(LowPolyMesh b, Vector3 center, Vector3 size, float yaw, int seed, Color side, Color top, float jitter = 0.16f)
        {
            var rng = new System.Random(seed);
            var rot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 h = size * 0.5f;
            var p = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                float sx = (i & 1) == 0 ? -1f : 1f, sy = (i & 2) == 0 ? -1f : 1f, sz = (i & 4) == 0 ? -1f : 1f;
                float shrink = sy > 0f ? 0.06f + (float)rng.NextDouble() * jitter * 1.6f : (float)rng.NextDouble() * jitter * 0.4f;
                float kx = 1f - shrink * (0.6f + 0.8f * (float)rng.NextDouble());
                float kz = 1f - shrink * (0.6f + 0.8f * (float)rng.NextDouble());
                float ky = sy > 0f ? 1f - (float)rng.NextDouble() * jitter * 0.6f : 1f;
                p[i] = center + rot * new Vector3(sx * h.x * kx, sy * h.y * ky, sz * h.z * kz);
            }
            Vector3 P(int x, int y, int z) => p[(x > 0 ? 1 : 0) | (y > 0 ? 2 : 0) | (z > 0 ? 4 : 0)];
            int face = 0;
            Color Tone(Color c) => LowPolyMesh.Jitter(c, 0.1f, seed * 7 + face++);

            Vector3 t0 = P(-1, 1, -1), t1 = P(-1, 1, 1), t2 = P(1, 1, 1), t3 = P(1, 1, -1);
            Vector3 crown = (t0 + t1 + t2 + t3) * 0.25f + Vector3.up * size.y * (0.03f + (float)rng.NextDouble() * jitter * 0.25f);
            b.Tri(t0, t1, crown, Tone(top));
            b.Tri(t1, t2, crown, Tone(top));
            b.Tri(t2, t3, crown, Tone(top));
            b.Tri(t3, t0, crown, Tone(top));
            b.Quad(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), Tone(side));
            b.Quad(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1), Tone(side));
            b.Quad(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1), Tone(side));
            b.Quad(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), Tone(side));
            b.Quad(P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), Tone(side));
        }
    }
}
