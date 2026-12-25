using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using SpellSimulator.Canvas;
using SpellSimulator.Compiler;
using SpellSimulator.Output;
using SpellSimulator.Reactions;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Detalles del mapa (M5): cascada + arroyo, pasto y flores, ambiente de la torre (velas, motas magicas, atril),
    /// papeles fijos y agarrables, y post-proceso. Lo llama MapBuilder despues de la geometria principal.
    /// </summary>
    public static class MapDetails
    {
        // ---------------------------------------------------------------- cascada y arroyo

        public static void BuildWaterfall(Transform map, SpellOutputController output)
        {
            var root = new GameObject("Waterfall").transform;
            root.SetParent(map, false);

            // La cinta termina en el pozo del pie (FallFoot), hundida bajo el agua; el arroyo sale de ahi hacia el lago.
            Vector2 top = ValleyShape.WaterfallTop, bottom = ValleyShape.FallFoot;
            Vector2 dir = (bottom - top).normalized;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            const int samples = 40;
            const float width = 4.5f;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i <= samples; i++)
            {
                float t = i / (float)samples;
                Vector2 p = Vector2.Lerp(top, bottom, t);
                // Se ensancha al caer.
                float w = width * Mathf.Lerp(0.6f, 1.1f, t);
                foreach (float side in new[] { -0.5f, 0.5f })
                {
                    Vector2 q = p + perp * w * side;
                    verts.Add(new Vector3(q.x, ValleyShape.WaterfallRibbonY(t, SurfaceY(q)), q.y));
                    uvs.Add(new Vector2(side + 0.5f, t));
                }
                if (i == 0) continue;
                int a = verts.Count - 4;
                tris.Add(a); tris.Add(a + 2); tris.Add(a + 1);
                tris.Add(a + 1); tris.Add(a + 2); tris.Add(a + 3);
            }
            var mesh = new Mesh { name = "Waterfall" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh = MapBuilder.SaveMesh(mesh);
            var fall = MapBuilder.Place("WaterfallRibbon", root, mesh, Material("Waterfall", "SpellSimulator/Waterfall"), Vector3.zero, Quaternion.identity);
            fall.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Arroyo: franja de agua del pie de la cascada al lago, con su volumen (moja, hace flotar).
            Vector2 riverFrom = bottom - dir * 2.5f, riverTo = ValleyShape.RiverEnd + (ValleyShape.RiverEnd - bottom).normalized * 4f;
            Vector2 riverDir = (riverTo - riverFrom).normalized, riverPerp = new Vector2(-riverDir.y, riverDir.x);
            float riverWidth = (ValleyShape.RiverHalfWidth + 1.6f) * 2f;
            var r = new Mesh { name = "River" };
            Vector3 V(Vector2 p) => new Vector3(p.x, ValleyShape.WaterLevel, p.y);
            r.SetVertices(new List<Vector3>
            {
                V(riverFrom - riverPerp * riverWidth / 2f), V(riverFrom + riverPerp * riverWidth / 2f),
                V(riverTo - riverPerp * riverWidth / 2f), V(riverTo + riverPerp * riverWidth / 2f)
            });
            r.SetTriangles(new[] { 0, 1, 2, 2, 1, 3 }, 0);
            r.RecalculateNormals();
            if (r.normals[0].y < 0f) r.SetTriangles(new[] { 0, 2, 1, 2, 3, 1 }, 0);
            r.RecalculateNormals();
            r = MapBuilder.SaveMesh(r);
            var waterMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Water.mat");
            var river = MapBuilder.Place("River", root, r, waterMat, Vector3.zero, Quaternion.identity);
            river.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var volume = new GameObject("RiverVolume");
            volume.transform.SetParent(root, false);
            Vector2 mid = (riverFrom + riverTo) / 2f;
            volume.transform.SetPositionAndRotation(new Vector3(mid.x, ValleyShape.WaterLevel, mid.y),
                Quaternion.LookRotation(new Vector3(riverDir.x, 0f, riverDir.y)));
            var box = volume.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, -1.5f, 0f);
            box.size = new Vector3(riverWidth, 3f, Vector2.Distance(riverFrom, riverTo));
            var water = volume.AddComponent<WaterVolume>();
            var so = new SerializedObject(water);
            so.FindProperty("surface").objectReferenceValue = river.GetComponent<MeshRenderer>();
            so.FindProperty("output").objectReferenceValue = output;
            so.ApplyModifiedProperties();

            // Espuma y bruma al pie.
            if (output == null) return;
            Vector3 foot = new Vector3(bottom.x, ValleyShape.WaterLevel + 0.2f, bottom.y);
            var fallAudio = new GameObject("FallAudio");
            fallAudio.transform.SetParent(root, false);
            fallAudio.transform.position = foot + Vector3.up * 2f;
            fallAudio.AddComponent<SpellSimulator.Audio.AmbientEmitter>();
            FallFoot(root, foot, water);
        }

        private const string ParticleMaterials = "Assets/_Project/Materials/";

        /// <summary>
        /// Pie de la cascada con el arte del equipo: gotas que saltan (vfx_water_drops), espuma acostada en el agua que se
        /// abre (vfx_water_foam), vapor blanco que sube (puffs de humo en tonos claros, SpellMist) y ondas chicas en la
        /// superficie (WaterfallRipples). Reemplaza a FallSplash/FallMist (looks viejos de agua y viento).
        /// </summary>
        public static void FallFoot(Transform root, Vector3 foot, WaterVolume water)
        {
            foreach (string old in new[] { "FallSplash", "FallMist", "FallDrops", "FallFoam", "FallSpray", "FallRipples" })
            {
                var t = root.Find(old);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }

            // Gotas: saltan del pie en abanico y caen.
            var drops = FootSystem("FallDrops", root, foot, ParticleMaterial("SpellWaterDrops"), 140);
            {
                var main = drops.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.3f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.6f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
                main.startColor = new Color(0.85f, 0.96f, 1f, 1f);
                main.gravityModifier = 0.85f;
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                var emission = drops.emission;
                emission.rateOverTime = 35f;
                var shape = drops.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 32f;
                shape.radius = 1.1f;
                FadeOut(drops, 0.75f);
            }

            // Espuma: manchas acostadas sobre el agua que se abren desde el pie y se disuelven.
            var foam = FootSystem("FallFoam", root, foot + Vector3.down * 0.05f, ParticleMaterial("SpellWaterFoam"), 40);
            {
                var main = foam.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 2.8f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.8f);
                main.startColor = new Color(0.95f, 0.99f, 1f, 0.9f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                var emission = foam.emission;
                emission.rateOverTime = 10f;
                var shape = foam.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = 1.2f;
                var size = foam.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.4f)));
                FadeOut(foam, 0.55f);
                var foamRenderer = foam.GetComponent<ParticleSystemRenderer>();
                foamRenderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                foamRenderer.sortingFudge = -20f;   // encima de la superficie del agua (las dos son transparentes)
            }

            // Vapor: puffs blancos que suben y se disuelven con ruido.
            var spray = FootSystem("FallSpray", root, foot + Vector3.up * 0.4f, MistMaterial(), 30);
            {
                var main = spray.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(2.6f, 3.8f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.8f);
                main.startSize = new ParticleSystem.MinMaxCurve(1.8f, 3.4f);
                main.startColor = new Color(1f, 1f, 1f, 0.75f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.gravityModifier = -0.03f;
                var emission = spray.emission;
                emission.rateOverTime = 8f;
                var shape = spray.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 55f;
                shape.radius = 1.4f;
                var size = spray.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 1.5f)));
                var noise = spray.noise;
                noise.enabled = true;
                noise.strength = 0.35f;
                noise.frequency = 0.3f;
                noise.scrollSpeed = 0.2f;
            }

            if (water != null)
            {
                var ripples = new GameObject("FallRipples");
                ripples.transform.SetParent(root, false);
                ripples.transform.position = foot;
                var r = ripples.AddComponent<WaterfallRipples>();
                var so = new SerializedObject(r);
                so.FindProperty("water").objectReferenceValue = water;
                so.ApplyModifiedProperties();
            }
        }

        private static Material ParticleMaterial(string name) => AssetDatabase.LoadAssetAtPath<Material>(ParticleMaterials + name + ".mat");

        /// <summary>Vapor de la cascada: el material de puffs del humo (SmokePuff) en blancos y celestes.</summary>
        private static Material MistMaterial()
        {
            string path = ParticleMaterials + "SpellMist.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                var smoke = ParticleMaterial("SpellSmokePuff");
                if (smoke == null) return null;
                m = new Material(smoke);
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_ColorLight", new Color(1f, 1f, 1f, 1f));
            m.SetColor("_ColorShadow", new Color(0.78f, 0.88f, 0.98f, 1f));
            EditorUtility.SetDirty(m);
            return m;
        }

        private static ParticleSystem FootSystem(string name, Transform parent, Vector3 at, Material material, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.up));
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (material != null) ElementVfx.ConfigureFlipbook(ps, material);
            return ps;
        }

        private static void FadeOut(ParticleSystem ps, float fadeStart)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(1f, fadeStart), new GradientAlphaKey(0f, 1f) });
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(g);
        }

        /// <summary>
        /// Altura real de la malla del terreno (no la teorica: en laderas empinadas los triangulos de 2.5 m se apartan
        /// varios metros de ValleyShape.Height y taparian la cascada).
        /// </summary>
        private static float SurfaceY(Vector2 p)
        {
            Physics.SyncTransforms();
            float best = Mathf.Max(ValleyShape.Height(p.x, p.y), ValleyShape.WaterLevel);
            foreach (var hit in Physics.RaycastAll(new Vector3(p.x, 200f, p.y), Vector3.down, 400f, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.name == "Terrain") best = Mathf.Max(hit.point.y, ValleyShape.WaterLevel);
            return best;
        }

        /// <summary>Particulas en bucle (cascada, velas, motas): un sistema simple con el look de un elemento.</summary>
        public static ParticleSystem Loop(string name, Transform parent, Vector3 at, ElementLook look, float rate, Vector2 size, Vector2 speed,
            float gravity, float lifetime, float coneAngle, float shapeRadius = 0.6f, Gradient tint = null)
        {
            if (look == null) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.up));
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.maxParticles = 300;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime * 1.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.gravityModifier = gravity;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = coneAngle;
            shape.radius = shapeRadius;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(tint ?? look.color);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = look.material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        // ---------------------------------------------------------------- hojas al viento

        /// <summary>Hojas que cruzan el mapa con el viento de vez en cuando (AmbientLeaves, arte vfx_wind_leaf).</summary>
        public static void AmbientLeaves(Transform map)
        {
            var old = map.Find("AmbientLeaves");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var go = new GameObject("AmbientLeaves");
            go.transform.SetParent(map, false);
            var leaves = go.AddComponent<SpellSimulator.World.AmbientLeaves>();
            var so = new SerializedObject(leaves);
            so.FindProperty("leafMaterial").objectReferenceValue = ParticleMaterial("SpellWindLeaf");
            so.ApplyModifiedProperties();
        }

        // ---------------------------------------------------------------- pasto y flores

        // Pastitos (pedido de Tamara 2026-12-07): toman el color de la textura de pasto del piso en su base y se aclaran hacia la
        // punta, se iluminan como el piso (normales hacia arriba) y van en manchones. Flores en parches de pradera. Para no
        // pesar en Quest/WebGL: material propio sin el pase de contorno, sin sombras, 4 hojas de un triangulo por mata.
        private const float GrassChunk = 20f;
        private const int GrassAttemptsPerChunk = 270;
        private const float ClumpNoiseScale = 0.06f, ClumpLow = 0.38f, ClumpHigh = 0.6f;   // manchones de pasto
        private const float FlowerNoiseScale = 0.045f, FlowerPatch = 0.56f;                 // parches de flores
        private const float FlowerInPatch = 0.45f, FlowerElsewhere = 0.03f;
        private const float GroundGrassTone = 0.18f;   // _GrassTone de StylizedGround.mat (manchas claras/oscuras del pasto)
        private static readonly Color GrassFallback = new Color(0.42f, 0.6f, 0.27f).linear;

        public static int BuildGrass(Transform map, Material material, System.Random rng)
        {
            var root = new GameObject("Grass").transform;
            root.SetParent(map, false);
            Material grassMaterial = GrassMaterial(material);
            Color groundGrass = GroundGrassColor();
            int tris = 0, tufts = 0, flowers = 0;
            for (float cx = -60f; cx < 60f; cx += GrassChunk)
            for (float cz = -60f; cz < 60f; cz += GrassChunk)
            {
                var b = new LowPolyMesh { UpNormals = true };
                b.SetDetail(SpellSimulator.Rendering.DetailClassifier.None);
                for (int k = 0; k < GrassAttemptsPerChunk; k++)
                {
                    float x = cx + (float)rng.NextDouble() * GrassChunk, z = cz + (float)rng.NextDouble() * GrassChunk;
                    float clump = ValleyShape.Smooth(ClumpLow, ClumpHigh, ValleyShape.Fbm(x * ClumpNoiseScale + 11f, z * ClumpNoiseScale - 5f, 2));
                    float roll = (float)rng.NextDouble();
                    if (roll > clump || !GrassAllowed(x, z)) continue;
                    // Sobre el triángulo del terreno que se ve, no sobre la curva (suavizado13: en lomas y barrancas flotaba).
                    Vector3 basePoint = MapBuilder.Surface(x, z) - Vector3.up * 0.02f;
                    // El mismo tono que el piso en este punto (ValleyShape.GroundWeights.w y _GrassTone del shader del suelo).
                    float tone = ValleyShape.Fbm(x * 0.08f, z * 0.08f, 2);
                    Color root0 = groundGrass * (1f + (tone - 0.5f) * 2f * GroundGrassTone);
                    Color tip = Color.Lerp(root0 * 1.6f, new Color(0.45f, 0.62f, 0.12f), 0.15f);
                    float nearPath = ValleyShape.Smooth(ValleyShape.PathWidth, ValleyShape.PathWidth + 2.5f, ValleyShape.PathDistance(x, z));
                    float height = (0.18f + (float)rng.NextDouble() * 0.22f) * (0.55f + 0.45f * clump) * (0.6f + 0.4f * nearPath);
                    Tuft(b, basePoint, height, root0, tip, rng);
                    tufts++;

                    float patch = ValleyShape.Fbm(x * FlowerNoiseScale - 20f, z * FlowerNoiseScale + 9f, 2);
                    bool meadow = patch > FlowerPatch || ValleyShape.LakeFactor(x, z) < 1.9f;
                    if (rng.NextDouble() < (meadow ? FlowerInPatch : FlowerElsewhere))
                    {
                        int kind = Mathf.Abs(Mathf.FloorToInt(ValleyShape.Fbm(x * 0.12f + 3f, z * 0.12f, 1) * 7f)) % 3;
                        Flower(b, basePoint, height + 0.05f + (float)rng.NextDouble() * 0.08f, kind, root0, rng);
                        flowers++;
                    }
                }
                if (b.TriangleCount == 0) continue;
                var mesh = MapBuilder.SaveMesh(b.Build($"Grass_{Mathf.RoundToInt(cx)}_{Mathf.RoundToInt(cz)}"));
                var go = MapBuilder.Place("GrassChunk", root, mesh, grassMaterial, Vector3.zero, Quaternion.identity);
                go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                go.isStatic = true;
                tris += b.TriangleCount;
            }
            Debug.Log($"[Mapa] pastitos: {tufts} matas y {flowers} flores, {tris} triangulos");
            return tris;
        }

        /// <summary>Mata de 4 hojas (un triangulo de dos caras cada una), base del color del piso y punta clara.</summary>
        private static void Tuft(LowPolyMesh b, Vector3 basePoint, float height, Color root0, Color tip, System.Random rng)
        {
            for (int s = 0; s < 4; s++)
            {
                float yaw = (float)rng.NextDouble() * Mathf.PI;
                float width = 0.05f + (float)rng.NextDouble() * 0.04f;
                Vector3 side = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw)) * width;
                Vector3 offset = new Vector3(((float)rng.NextDouble() - 0.5f) * 0.22f, 0f, ((float)rng.NextDouble() - 0.5f) * 0.22f);
                // Las hojas se abren hacia afuera de la mata (no todas derechas).
                Vector3 lean = offset.normalized * (0.05f + (float)rng.NextDouble() * 0.1f) * height / 0.3f;
                float h = height * (0.7f + 0.3f * (float)rng.NextDouble());
                Vector3 a = basePoint + offset - side, c = basePoint + offset + side, t = basePoint + offset + Vector3.up * h + lean;
                b.Tri(a, t, c, root0, tip, root0);
                b.Tri(c, t, a, root0, tip, root0);
            }
        }

        internal static readonly Color DaisyPetal = new Color(1f, 0.97f, 0.9f), DaisyCenter = new Color(1f, 0.78f, 0.2f);
        internal static readonly Color Bluebell = new Color(0.48f, 0.55f, 0.95f), Poppy = new Color(0.95f, 0.32f, 0.25f), PoppyCenter = new Color(0.25f, 0.15f, 0.12f);

        /// <summary>Flor con tallo: 0 margarita, 1 campanita azul, 2 amapola. ~10 triangulos.</summary>
        private static void Flower(LowPolyMesh b, Vector3 basePoint, float height, int kind, Color stem, System.Random rng)
        {
            Vector3 head = basePoint + Vector3.up * height + new Vector3(((float)rng.NextDouble() - 0.5f) * 0.06f, 0f, ((float)rng.NextDouble() - 0.5f) * 0.06f);
            Vector3 side = new Vector3(0.012f, 0f, 0f);
            b.Tri(basePoint - side, head, basePoint + side, stem);
            b.Tri(basePoint + side, head, basePoint - side, stem);
            float spin = (float)rng.NextDouble() * Mathf.PI * 2f;
            if (kind == 1)
            {
                // Campanita: cono abierto hacia abajo.
                b.Frustum(Matrix4x4.TRS(head, Quaternion.Euler(0f, spin * Mathf.Rad2Deg, 0f), Vector3.one), 0.07f, 0.015f, -0.09f, 0f, 5, Bluebell, false);
                return;
            }
            Color petal = kind == 0 ? DaisyPetal : Poppy, center = kind == 0 ? DaisyCenter : PoppyCenter;
            float radius = kind == 0 ? 0.11f : 0.1f;
            const int petals = 5;
            for (int i = 0; i < petals; i++)
            {
                float a0 = spin + i * Mathf.PI * 2f / petals;
                Vector3 l = head + new Vector3(Mathf.Cos(a0 - 0.5f), 0.012f, Mathf.Sin(a0 - 0.5f)) * radius;
                Vector3 r = head + new Vector3(Mathf.Cos(a0 + 0.5f), 0.012f, Mathf.Sin(a0 + 0.5f)) * radius;
                b.Tri(head, r, l, petal);
            }
            Vector3 top = head + Vector3.up * 0.03f;
            for (int i = 0; i < 3; i++)
            {
                float a0 = spin + i * Mathf.PI * 2f / 3f, a1 = a0 + Mathf.PI * 2f / 3f;
                b.Tri(top, head + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * 0.035f, head + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * 0.035f, center);
            }
        }

        /// <summary>Copia del material estilizado sin el pase de contorno de tinta (los pastitos no se dibujan dos veces).</summary>
        private static Material GrassMaterial(Material lit)
        {
            const string path = "Assets/_Project/Materials/StylizedGrass.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(lit);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = lit.shader;
            m.CopyPropertiesFromMaterial(lit);
            m.SetShaderPassEnabled("SRPDefaultUnlit", false);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Color medio de la textura de pasto del piso (StylizedGround.mat), leido por GPU (la textura no es legible).</summary>
        private static Color GroundGrassColor()
        {
            var ground = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/StylizedGround.mat");
            var tex = ground != null && ground.HasProperty("_GrassTex") ? ground.GetTexture("_GrassTex") : null;
            if (tex == null) return GrassFallback;
            const int size = 32;
            var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(tex, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var read = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
            read.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            read.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            Color sum = Color.black;
            foreach (var c in read.GetPixels()) sum += c;
            Object.DestroyImmediate(read);
            sum /= size * size;
            sum.a = 1f;
            // La RT es sRGB: el promedio queda en gamma y el color de vertice se usa como lineal.
            return sum.maxColorComponent > 0.05f ? sum.linear : GrassFallback;
        }

        /// <summary>Radio (m) sin pasto alrededor del laboratorio.</summary>
        public const float LabGrassClearRadius = 11f;

        /// <summary>Radio sin pasto alrededor del centro de la torre: el talud de la base (8,2 m) mas un margen de 0,6 m (torre17).</summary>
        public const float TowerGrassClearRadius = TowerBuilder.BaseRadius + 0.6f;

        internal static bool GrassAllowed(float x, float z)
        {
            if (new Vector2(x, z).magnitude > ValleyShape.PlayableRadius - 4f) return false;
            if (ValleyShape.LakeFactor(x, z) < 1.2f || ValleyShape.RiverDistance(x, z) < ValleyShape.RiverHalfWidth + 2.5f) return false;
            // Con la mascara pintada manda el arte (caminos, arena, roca); si no, los caminos calculados.
            if (GroundSplat.Available) { if (GroundSplat.IsPaintedGround(x, z)) return false; }
            else if (ValleyShape.PathDistance(x, z) < ValleyShape.PathWidth) return false;
            // torre17: libre hasta el pie del talud de la base (BaseRadius 8,2) y un margen; antes cortaba en 6,5 y las matas entre
            // 6,5 y 8,2 asomaban por la piedra inclinada del talud y el zaguan de la puerta (pastitos «flotando» desde adentro).
            if (Vector2.Distance(new Vector2(x, z), ValleyShape.TowerCenter) < TowerGrassClearRadius) return false;
            if (MapStructures.Covers(x, z)) return false;   // pisos de cabanas y cueva: el pasto no los atraviesa
            if (BlockTerrainZone.Covers(x, z)) return false; // terreno por bloques (F3): flotaria sobre el hueco
            // El laboratorio y su alrededor van limpios (pedido de arte: el pasto tapaba las mesas y la plataforma).
            if (Vector2.Distance(new Vector2(x, z), MapStructures.LaboratorySite) < LabGrassClearRadius) return false;
            const float e = 0.8f;
            float dx = ValleyShape.Height(x + e, z) - ValleyShape.Height(x - e, z);
            float dz = ValleyShape.Height(x, z + e) - ValleyShape.Height(x, z - e);
            return Mathf.Sqrt(dx * dx + dz * dz) / (2f * e) < 0.45f;
        }

        // ---------------------------------------------------------------- torre: ambiente

        /// <summary>Angulo (muro) del atril de la planta baja con el libro del viento.</summary>
        public const float LecternAngle = 324f;

        public static void TowerAmbience(Transform tower, Material material, SpellOutputController output)
        {
            var root = new GameObject("Ambience").transform;
            root.SetParent(tower, false);
            Vector3 o = tower.position;

            // Sin velas sueltas (flotaban sobre mesas que ya no existen). Un atril PEGADO al muro (cara de 324 grados), con el libro de los
            // viento mirando al centro. El libro de la tierra va sobre la mesa del centro del piso 1 (no hay atril ahi).
            // atriles25: el atril de libro estándar (D, CanvasDesigns.BookStand: el del grimorio), con la tabla a la altura del piso de dibujo.
            var b = new LowPolyMesh();
            foreach (var (angle, y) in new[] { (LecternAngle, 0f) })
            {
                var lectern = Matrix4x4.TRS(TowerBuilder.Polar(TowerBuilder.WallRadius(angle, 0.5f), angle, y), Quaternion.Euler(0f, 90f - angle, 0f), Vector3.one);
                CanvasDesigns.BookLectern(b, lectern);
            }
            var mesh = MapBuilder.SaveMesh(b.Build("TowerProps"));
            MapBuilder.Place("TowerProps", root, mesh, material, o, Quaternion.identity);

            // Motas magicas flotando en la biblioteca y el estudio.
            if (output == null) return;
            var light = output.LookFor(ElementType.Light);
            // Motas chicas blanco-doradas (el color violeta del elemento Light se veia como mancha).
            var gold = MoteGold();
            Loop("MagicMotes", root, o + Vector3.up * 0.5f, light, 6f, new Vector2(0.03f, 0.06f), new Vector2(0.05f, 0.2f), -0.02f, 6f, 70f, 3f, gold);
            Loop("MagicMotesStudy", root, o + Vector3.up * (TowerBuilder.FloorHeight + 0.5f), light, 4f, new Vector2(0.03f, 0.06f), new Vector2(0.05f, 0.2f), -0.02f, 6f, 70f, 2.5f, gold);
        }

        /// <summary>Gradiente de las motas: blanco calido que se desvanece al morir.</summary>
        private static Gradient MoteGold()
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.93f, 0.72f), 0f), new GradientColorKey(new Color(1f, 0.85f, 0.5f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.15f), new GradientAlphaKey(0.7f, 0.7f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        // ---------------------------------------------------------------- libros de la biblioteca

        /// <summary>
        /// Libros que enseñan glifos (Data/Lore/glifos.json): atril de la entrada, escritorio, mesa del estudio y un
        /// pedestal en la terraza (premio por subir).
        /// </summary>
        public static void LibraryBooks(Transform tower, Material material)
        {
            var lore = Learning.GlyphLore.FromJson(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Lore/glifos.json").text);
            var root = new GameObject("LibraryBooks").transform;
            root.SetParent(tower, false);
            Vector3 o = tower.position;
            float floor = TowerBuilder.FloorHeight;
            // atriles24: el libro del viento apoyado en la cara de la tabla del atril de libro (TowerAmbience), que subio de 1,17 a 1,20 m.
            Vector3 lecternAt = TowerBuilder.Polar(TowerBuilder.WallRadius(LecternAngle, 0.5f), LecternAngle, CanvasDesigns.BookLecternY);
            // pisos22: el libro «Cómo se arma un hechizo» va solo, sobre el atril 2 del piso de dibujo (MapTutorial.BookLectern, mismas medidas):
            // acostado sobre la tabla inclinada, con la tapa hacia quien lee. El tomo de la tierra se saco de la torre (repetia este libro).
            float bookAngle = TutorialLecternRules.BookAngle;
            Quaternion lectern = Quaternion.LookRotation(TowerBuilder.Polar(1f, bookAngle, 0f)) * Quaternion.Euler(TutorialLecternRules.Tilt, 0f, 0f);
            Vector3 basicsAt = TowerBuilder.Polar(TutorialLecternRules.BookR, bookAngle, floor + TutorialLecternRules.PaperCenterY)
                + lectern * new Vector3(0f, 0.02f, -0.005f);
            // Solo los libros del tutorial (viento en el atril de la planta baja; el basico en el atril del piso 1): los demas
            // (elementos, variantes, movimiento, forma, raro) y su pedestal se quitaron.
            var spots = new (string id, Vector3 at, Quaternion rot)[]
            {
                ("wind-primer", lecternAt, Quaternion.Euler(0f, 90f - LecternAngle, 0f) * CanvasDesigns.BookOnLectern),
                (MapTutorial.BasicsBookId, basicsAt, lectern * Quaternion.Euler(-90f, 0f, 0f)),
            };

            foreach (var (id, at, rot) in spots)
            {
                var info = lore.Book(id);
                if (info == null) continue;
                // modelos31: el mismo tomo que los demás libros del mapa (MapStructures.Book), con la tapa del color del libro; antes, tres cajas.
                Color cover = info.Color;
                var mesh = WhaProps.PiecesMesh(WhaProps.Writing + "SM_Book", $"Book_{id}",
                    (part, own) => part.StartsWith("WHA_BookCover") ? own * cover : own);
                var go = MapBuilder.Place($"Book_{id}", root, mesh, material, o + at, rot);
                var col = go.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.03f, 0f);
                col.size = new Vector3(0.3f, 0.12f, 0.38f);
                go.AddComponent<Learning.LibraryBook>().SetBook(id);
            }
        }

        // ---------------------------------------------------------------- estampas

        /// <summary>Sellos de plantilla S..XXL (el puesto de sellos del Archivo los clona y borra).
        /// torre24 (Tamara, 2026-12-10): se sacó el sello M que había en la mesa de la planta baja de la torre.</summary>
        public static void Stamps(Transform map, Material material, Vector3 templateSpot)
        {
            var caster = Object.FindFirstObjectByType<Casting.SpellCaster>();
            var dictionary = AssetDatabase.LoadAssetAtPath<Glyphs.GlyphDictionaryAsset>("Assets/_Project/Data/GlyphDictionary.asset");
            var sizes = new (string name, float diameter, Vector3 at)[]
            {
                ("S", 0.08f, templateSpot + new Vector3(0f, 0f, 0f)),
                ("M", 0.2f, templateSpot + new Vector3(2f, 0f, 0f)),
                ("L", 0.34f, templateSpot + new Vector3(4f, 0f, 0f)),
                ("XL", 0.7f, templateSpot + new Vector3(6f, 0f, 0f)),
                ("XXL", 1.4f, templateSpot + new Vector3(8f, 0f, 0f)),
            };
            var retiredStamp = GameObject.Find("Stamp_M_5");   // torre24: el de la mesa de la planta baja, de Builds anteriores
            if (retiredStamp != null) Object.DestroyImmediate(retiredStamp);
            int i = 0;
            foreach (var (name, diameter, at) in sizes)
            {
                string id = $"Stamp_{name}_{i++}";
                var old = GameObject.Find(id);
                if (old != null) Object.DestroyImmediate(old);
                var root = new GameObject(id);
                root.layer = 0;
                root.transform.position = at;

                // Base ancha (la cara que estampa) y mango.
                float r = Mathf.Max(diameter * 0.5f, 0.04f);
                var b = new LowPolyMesh();
                // La base del FBX tiene radio 1 en X/Z; el mango es de tamaño fijo. Mismo origen.
                // modelos31: SM_Sello tiene colores de vértice (los de antes llegaban lavados) y un tercio de los triángulos; mismas alturas.
                bool seal = TowerBuilder.HasFurniture("SM_Sello");
                string baseModel = seal ? WhaProps.Furniture + "SM_Sello" : WhaProps.Writing + "SM_StampBase";
                string handleModel = seal ? WhaProps.Furniture + "SM_Sello" : WhaProps.Writing + "SM_StampHandle";
                WhaProps.BakePieces(b, baseModel, Matrix4x4.Scale(new Vector3(r, 1f, r)), null, part => !seal || part == "P_SelloBase");
                WhaProps.BakePieces(b, handleModel, Matrix4x4.identity, null, part => !seal || part == "P_SelloMango");
                var mesh = MapBuilder.SaveMesh(b.Build($"Stamp_{name}"));
                var visual = new GameObject("Visual");
                visual.transform.SetParent(root.transform, false);
                visual.AddComponent<MeshFilter>().sharedMesh = mesh;
                visual.AddComponent<MeshRenderer>().sharedMaterial = material;

                var col = root.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.07f, 0f);
                col.size = new Vector3(r * 2f, 0.16f, r * 2f);
                var rb = root.AddComponent<Rigidbody>();
                rb.mass = 0.3f + diameter;
                root.AddComponent<World.Respawnable>();

                var labelGo = new GameObject("Label");
                labelGo.transform.SetParent(root.transform, false);
                labelGo.transform.localPosition = new Vector3(0f, 0.22f, 0f);
                var label = labelGo.AddComponent<TMPro.TextMeshPro>();
                label.fontSize = 0.35f;
                label.alignment = TMPro.TextAlignmentOptions.Center;
                label.rectTransform.sizeDelta = new Vector2(0.4f, 0.2f);
                label.color = new Color(0.98f, 0.92f, 0.75f);
                labelGo.AddComponent<World.FaceCamera>();

                var stamp = root.AddComponent<World.Stamp>();
                stamp.Configure(name, diameter, caster, dictionary, label);
                var so = new SerializedObject(stamp);
                so.FindProperty("canvasLayer").intValue = LayerMask.GetMask("Canvas");
                so.ApplyModifiedProperties();
                Undo.RegisterCreatedObjectUndo(root, id);
            }
        }

        // ---------------------------------------------------------------- papeles

        /// <summary>
        /// Papeles del mapa (copias del papel del laboratorio): el del escritorio queda fijo y hay agarrables chico y mediano en la
        /// mesa de lectura. Borra el tablero viejo de la pared exterior de la torre (KI-180).
        /// </summary>
        public static void Papers(Vector3 towerOrigin, Material material, Transform map)
        {
            var template = GameObject.Find("PaperCanvas");
            if (template == null) return;

            // El tablero con papel de la pared exterior (de los testeos viejos) se saco: no aportaba al recorrido (KI-180).
            foreach (string retired in new[] { "WallPaper", "PaperBoard" })
            {
                var stale = GameObject.Find(retired);
                if (stale != null) Object.DestroyImmediate(stale);
            }
            var desk = GameObject.Find("DeskPaper");
            if (desk != null) MakeFixed(desk);

            // Agarrables en la mesa de lectura de la biblioteca (al este del escritorio).
            Paper(template, "Paper_S", towerOrigin + new Vector3(1.8f, 0.87f, 0.15f), Quaternion.Euler(90f, 20f, 0f), 0.35f, kinematic: false);
            Paper(template, "Paper_M", towerOrigin + new Vector3(1.85f, 0.87f, 0.75f), Quaternion.Euler(90f, -10f, 0f), 0.55f, kinematic: false);
        }

        private static GameObject Paper(GameObject template, string name, Vector3 position, Quaternion rotation, float size, bool kinematic)
        {
            var paper = GameObject.Find(name);
            if (paper == null)
            {
                paper = Object.Instantiate(template);
                paper.name = name;
            }
            paper.transform.SetPositionAndRotation(position, rotation);
            paper.transform.localScale = new Vector3(size, size, template.transform.localScale.z);
            var rb = paper.GetComponent<Rigidbody>();
            if (rb != null) { rb.isKinematic = kinematic; rb.useGravity = !kinematic; }
            return paper;
        }

        /// <summary>Papel fijo (pared, escritorio): se dibuja pero no se agarra.</summary>
        private static void MakeFixed(GameObject paper)
        {
            var grab = paper.GetComponent<World.PhysicalCanvas>();
            if (grab != null) Object.DestroyImmediate(grab);
            var rb = paper.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;
        }

        // ---------------------------------------------------------------- post-proceso

        public static void PostProcess()
        {
            const string path = "Assets/_Project/Data/PostProcess.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            void AddDefault<T>(System.Action<T> apply) where T : VolumeComponent
            {
                if (profile.Has<T>()) return;
                var component = profile.Add<T>(true);
                apply(component);
                AssetDatabase.AddObjectToAsset(component, profile);
                EditorUtility.SetDirty(profile);
            }

            AddDefault<Bloom>(bloom =>
            {
                bloom.threshold.Override(0.95f);
                bloom.intensity.Override(0.75f);
                bloom.scatter.Override(0.7f);
            });
            AddDefault<Tonemapping>(tone => tone.mode.Override(TonemappingMode.Neutral));
            AddDefault<ColorAdjustments>(color =>
            {
                color.saturation.Override(18f);
                color.contrast.Override(8f);
                color.postExposure.Override(0.12f);
            });
            AddDefault<ShadowsMidtonesHighlights>(grades =>
            {
                grades.shadows.Override(new Vector4(0.96f, 0.94f, 1.1f, 0f));
                grades.highlights.Override(new Vector4(1.05f, 1f, 0.92f, 0f));
            });
            AddDefault<Vignette>(vignette =>
            {
                vignette.intensity.Override(0.18f);
                vignette.smoothness.Override(0.5f);
            });

            var go = GameObject.Find("PostProcess") ?? new GameObject("PostProcess");
            var volume = go.GetComponent<Volume>() ?? go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;

            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var data = cam.GetComponent<UniversalAdditionalCameraData>();
                if (data == null) continue;
                data.renderPostProcessing = true;
                EditorUtility.SetDirty(data);
            }
        }

        private static Material Material(string name, string shader)
        {
            string path = $"Assets/_Project/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(m, path);
            }
            return m;
        }
    }
}
