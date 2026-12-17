using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Rendering;

namespace SpellSimulator.Output
{
    /// <summary>
    /// Construye sistemas Shuriken con el look de un elemento: pistas del hechizo, capas que las acompanian (espuma,
    /// polvo, hojas, estelas), impactos como sub-emisores al chocar y rafagas sueltas (polvo de las rocas que brotan).
    /// Todo se arma una vez al lanzar; nada aloca por frame. Presupuesto Quest: maxParticles del look.
    /// </summary>
    public static class ElementVfx
    {
        /// <summary>Capas que no chocan: los triggers y la UI. El jugador (capa «Player» desde opt-faseB-fisica2) sí choca, como cuando estaba en Default.</summary>
        private static int CollisionMask => ~LayerMask.GetMask("Ignore Raycast", "UI", "TransparentFX");

        public static readonly List<ParticleSystemVertexStream> MeshStreams = new List<ParticleSystemVertexStream>
        {
            ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Normal,
            ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV,
        };

        /// <summary>Estiramiento por m/s de velocidad (por unidad de look.stretch).</summary>
        private const float StretchPerSpeed = 0.07f;

        private static readonly int UseTexId = Shader.PropertyToID("_UseTex");
        private static readonly int FlipbookTilesId = Shader.PropertyToID("_FlipbookTiles");

        /// <summary>True si el material es SpellParticle con arte pintado (_UseTex = 1) en vez de forma procedural.</summary>
        public static bool UsesTexture(Material material)
            => material != null && material.HasProperty(UseTexId) && material.GetFloat(UseTexId) > 0.5f;

        /// <summary>
        /// Si el material usa arte pintado con varios cuadros (SpellParticle: _UseTex = 1 y _FlipbookTiles = columnas, filas),
        /// enciende el Texture Sheet Animation para que cada particula recorra la grilla una vez en su vida; si no, lo apaga
        /// (sin esto la particula mostraria la hoja entera). Llamar despues de asignar el material. Solo al crear: no aloca por frame.
        /// </summary>
        public static void ConfigureFlipbook(ParticleSystem ps, Material material)
        {
            var sheet = ps.textureSheetAnimation;
            bool textured = material != null && material.HasProperty(UseTexId) && material.GetFloat(UseTexId) > 0.5f;
            Vector4 tiles = textured && material.HasProperty(FlipbookTilesId) ? material.GetVector(FlipbookTilesId) : Vector4.one;
            int cols = Mathf.Max(1, Mathf.RoundToInt(tiles.x));
            int rows = Mathf.Max(1, Mathf.RoundToInt(tiles.y));
            sheet.enabled = textured && cols * rows > 1;
            if (!sheet.enabled) { ApplyStreams(ps, material); return; }
            sheet.mode = ParticleSystemAnimationMode.Grid;
            sheet.numTilesX = cols;
            sheet.numTilesY = rows;
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            sheet.timeMode = ParticleSystemAnimationTimeMode.Lifetime;
            if (tiles.z > 0.5f)
            {
                // Atlas de variantes (_FlipbookTiles.z = 1): cada particula elige una celda al azar y la mantiene.
                sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
                sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, cols * rows - 0.01f);
            }
            else
            {
                sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
                sheet.startFrame = 0f;
            }
            sheet.cycleCount = 1;
            ApplyStreams(ps, material);
        }

        /// <summary>Vertex streams que pide el material (tambien sin flipbook: el circulo magico se disuelve por edad).</summary>
        private static void ApplyStreams(ParticleSystem ps, Material material)
        {
            if (material == null) return;
            // Mezcla suave entre cuadros (SpellParticle._FrameBlend): el shader recibe el cuadro siguiente y cuanto mezclar.
            if (material.HasProperty(FrameBlendId) && material.GetFloat(FrameBlendId) > 0.5f)
                ps.GetComponent<ParticleSystemRenderer>().SetActiveVertexStreams(FrameBlendStreams);
            // Shaders que disuelven por edad (SmokePuff, SpellParticle._AgeStreams): UV + azar estable + edad en TEXCOORD0.
            else if (material.HasProperty(AgeStreamsId) && material.GetFloat(AgeStreamsId) > 0.5f)
                ps.GetComponent<ParticleSystemRenderer>().SetActiveVertexStreams(AgeStreams);
        }

        private static readonly int FrameBlendId = Shader.PropertyToID("_FrameBlend");
        private static readonly int AgeStreamsId = Shader.PropertyToID("_AgeStreams");
        private static readonly List<ParticleSystemVertexStream> AgeStreams = new List<ParticleSystemVertexStream>
        {
            ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV,
            ParticleSystemVertexStream.StableRandomX, ParticleSystemVertexStream.AgePercent,
        };
        private static readonly List<ParticleSystemVertexStream> FrameBlendStreams = new List<ParticleSystemVertexStream>
        {
            ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color,
            ParticleSystemVertexStream.UV, ParticleSystemVertexStream.UV2, ParticleSystemVertexStream.AnimBlend,
        };

        private static Mesh cubeMesh;
        public static Mesh GetCubeMesh()
        {
            if (cubeMesh == null)
            {
                var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cubeMesh = temp.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(temp);
            }
            return cubeMesh;
        }

        public static ParticleSystem Create(string name, Transform parent, ElementLook look, Vector3 position, Quaternion rotation,
            float scale, bool local = false, float? gravityOverride = null)
        {
            // Objeto recien creado de la reserva (igual que new GameObject + AddComponent, sin pagarlo en el cuadro del lanzamiento).
            var ps = VfxPool.TakeParticleSystem(name, parent, position, rotation);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 1f;
            main.simulationSpace = local ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            Apply(ps, look, scale, gravityOverride);
            return ps;
        }

        /// <summary>Aplica el look (material, malla, color, tamanio, gravedad, giro, estelas) a un sistema ya armado.</summary>
        public static void Apply(ParticleSystem ps, ElementLook look, float scale, float? gravityOverride = null)
        {
            var main = ps.main;
            main.maxParticles = Mathf.Max(8, Mathf.RoundToInt(look.maxParticles * SpellSimulator.Rendering.GraphicsQuality.ParticleScale));
            main.startSize = new ParticleSystem.MinMaxCurve(look.size * scale * 1.2f, look.size * scale * 2.4f);
            main.startColor = look.variation > 0f
                ? new ParticleSystem.MinMaxGradient(Color.white, new Color(1f, 1f, 1f, 1f - Mathf.Clamp01(look.variation)))
                : new ParticleSystem.MinMaxGradient(Color.white);
            main.gravityModifier = gravityOverride ?? look.gravity;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(look.color);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = look.sizeOverLife != null && look.sizeOverLife.length >= 2
                ? new ParticleSystem.MinMaxCurve(1f, look.sizeOverLife)
                : new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.4f));

            var noise = ps.noise;
            noise.enabled = look.turbulence > 0f;
            if (look.turbulence > 0f)
            {
                noise.strength = look.turbulence * scale;
                noise.frequency = 1.2f;
                noise.quality = ParticleSystemNoiseQuality.Low;
            }

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = look.material;
            ConfigureFlipbook(ps, look.material);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.maxParticleSize = ParticleScreenCap.For(Player.PlatformDetector.IsVR && !ParticleScreenCap.Disabled);   // auditoría #17: en el visor, a lo sumo un cuarto de la vista
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.View;

            float spin = look.spin * Mathf.Deg2Rad;
            var rotation = ps.rotationOverLifetime;
            rotation.enabled = false;
            main.startRotation3D = false;
            main.startRotation = 0f;
            if (look.mesh != null)
            {
                renderer.renderMode = ParticleSystemRenderMode.Mesh;
                renderer.mesh = look.mesh;
                renderer.alignment = ParticleSystemRenderSpace.World;
                renderer.SetActiveVertexStreams(MeshStreams);
                main.startRotation3D = true;
                var full = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationX = full;
                main.startRotationY = full;
                main.startRotationZ = full;
                // Variacion de tono entre esquirlas (el material multiplica el color por vertice).
                main.startColor = new ParticleSystem.MinMaxGradient(Color.white, new Color(0.72f, 0.7f, 0.68f, 1f));
                rotation.enabled = spin > 0f;
                rotation.separateAxes = true;
                rotation.x = new ParticleSystem.MinMaxCurve(-spin, spin);
                rotation.y = new ParticleSystem.MinMaxCurve(-spin, spin);
                rotation.z = new ParticleSystem.MinMaxCurve(-spin, spin);
            }
            else if (spin > 0f)
            {
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                rotation.enabled = true;
                rotation.separateAxes = false;
                rotation.z = new ParticleSystem.MinMaxCurve(-spin, spin);
            }
            else if (look.stretch > 0f)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                // La cola sale solo de la velocidad: una gota quieta se ve redonda, una que cae se estira.
                renderer.velocityScale = look.stretch * StretchPerSpeed;
                renderer.lengthScale = 1f;
            }

            var trails = ps.trails;
            trails.enabled = look.trails;
            if (look.trails)
            {
                // Solo la estela: la cabeza no se dibuja (las curvas las dan el ruido y la orbita de la pista).
                renderer.renderMode = ParticleSystemRenderMode.None;
                renderer.trailMaterial = look.material;
                trails.mode = look.ribbonCount > 0 ? ParticleSystemTrailMode.Ribbon : ParticleSystemTrailMode.PerParticle;
                if (look.ribbonCount > 0)
                {
                    // Cinta continua: une las particulas del chorro en orden (sigue su arco); cada cinta toma una de cada N.
                    trails.ribbonCount = look.ribbonCount;
                    trails.splitSubEmitterRibbons = false;
                }
                trails.ratio = 1f;
                trails.lifetime = look.trailLifetime;
                trails.minVertexDistance = Mathf.Max(0.02f, 0.06f * scale);
                trails.worldSpace = true;
                trails.dieWithParticles = true;
                trails.sizeAffectsWidth = false;
                trails.inheritParticleColor = true;
                trails.textureMode = ParticleSystemTrailTextureMode.Stretch;
                // Ruido lento: curvas largas y suaves en vez de zigzag.
                noise.frequency = 0.45f;
                noise.quality = ParticleSystemNoiseQuality.Medium;
                trails.widthOverTrail = new ParticleSystem.MinMaxCurve(look.size * scale, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.15f));
            }
        }

        /// <summary>Capa que acompania una pista: copia forma y movimiento, cambia el look. Hermana de la pista.</summary>
        public static ParticleSystem AddLayer(ParticleSystem track, ElementLook layer, float scale, float? gravityOverride = null)
        {
            var go = Object.Instantiate(track.gameObject, track.transform.parent);
            go.name = $"{track.name}_{layer.name}";
            go.transform.SetPositionAndRotation(track.transform.position, track.transform.rotation);
            var ps = go.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            Apply(ps, layer, scale, gravityOverride);
            var main = ps.main;
            // La copia hereda la vida de la pista; si la capa pide vivir mas (hojas, humo, brasas) se respeta, sin acortar nunca.
            if (layer.lifetime > 0f)
            {
                var life = main.startLifetime;
                main.startLifetime = new ParticleSystem.MinMaxCurve(Mathf.Max(life.constantMin, layer.lifetime * 0.8f),
                    Mathf.Max(life.constantMax, layer.lifetime * 1.2f));
            }
            if (layer.trails && layer.ribbonCount > 0) ShapeRibbon(ps, layer, scale);
            if (!Mathf.Approximately(layer.layerSpeed, 1f))
            {
                var speed = main.startSpeed;
                main.startSpeed = new ParticleSystem.MinMaxCurve(speed.constantMin * layer.layerSpeed, speed.constantMax * layer.layerSpeed);
            }
            return ps;
        }

        private const float RibbonWidth = 3.2f;

        /// <summary>
        /// Cinta continua (chorro de agua): las particulas que la arman salen por el centro del chorro, sin abanico ni ruido y
        /// a velocidad pareja, para que la cinta que las une en orden dibuje un arco suave y no una telarania en zigzag. Mas
        /// ancha que una estela: fina al nacer, gruesa en el medio y se afina en la punta.
        /// </summary>
        private static void ShapeRibbon(ParticleSystem ps, ElementLook layer, float scale)
        {
            var shape = ps.shape;
            shape.angle = 0f;
            shape.radius = 0.01f * scale;
            shape.randomDirectionAmount = 0f;
            shape.randomPositionAmount = 0f;
            var main = ps.main;
            var speed = main.startSpeed;
            float avg = (speed.constantMin + speed.constantMax) * 0.5f;
            if (avg <= 0f) avg = speed.constant;
            main.startSpeed = avg;
            var noise = ps.noise;
            noise.enabled = false;
            var trails = ps.trails;
            trails.widthOverTrail = new ParticleSystem.MinMaxCurve(layer.size * scale * RibbonWidth,
                new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(0.15f, 1f), new Keyframe(0.7f, 0.85f), new Keyframe(1f, 0.25f)));
        }

        /// <summary>
        /// Impactos del look como sub-emisores: colision con el mundo en calidad baja (la particula muere al chocar) y,
        /// si el look se desmorona, tambien al morir en el aire.
        /// </summary>
        public static void AddImpacts(ParticleSystem track, ElementLook look, float scale)
        {
            if (look.impacts == null || look.impacts.Length == 0) return;
            var collision = track.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.mode = ParticleSystemCollisionMode.Collision3D;
            collision.quality = ParticleSystemCollisionQuality.Low;
            collision.collidesWith = CollisionMask;
            collision.enableDynamicColliders = false;
            collision.maxCollisionShapes = 16;
            collision.radiusScale = 0.4f;
            collision.lifetimeLoss = 1f;
            collision.bounce = 0.1f;
            collision.dampen = 0.6f;

            var subs = track.subEmitters;
            subs.enabled = true;
            foreach (var impact in look.impacts)
            {
                if (impact == null || impact.material == null) continue;
                var sub = CreateImpact(track.transform, impact, scale);
                subs.AddSubEmitter(sub, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing,
                    Mathf.Clamp01(impact.impactChance));
                if (look.crumble)
                    subs.AddSubEmitter(sub, ParticleSystemSubEmitterType.Death, ParticleSystemSubEmitterProperties.InheritNothing,
                        Mathf.Clamp01(impact.impactChance * 0.5f));
            }
        }

        private static ParticleSystem CreateImpact(Transform track, ElementLook impact, float scale)
        {
            // Siempre hacia arriba: salpica y levanta polvo aunque el chorro venga de costado.
            var ps = Create($"Impact_{impact.name}", track, impact, track.position, Quaternion.LookRotation(Vector3.up), Mathf.Max(scale, 0.3f));
            var main = ps.main;
            main.loop = false;
            main.startSpeed = new ParticleSystem.MinMaxCurve(impact.speed * 0.6f, impact.speed * 1.2f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(impact.lifetime * 0.7f, impact.lifetime * 1.2f);
            var emission = ps.emission;
            int burstCount = Mathf.Max(1, Mathf.RoundToInt(impact.impactCount * ParticleBudget.Scale));
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burstCount) });
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 55f;
            shape.radius = 0.05f * scale;
            if (impact.impactFlat)
            {
                // Una lamina quieta acostada en el piso (salpicadura en corona vista desde arriba): sin velocidad ni gravedad.
                main.startSpeed = 0f;
                main.gravityModifier = 0f;
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                shape.enabled = false;
                var noise = ps.noise;
                noise.enabled = false;
                var renderer = ps.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                renderer.sortingFudge = -1f;
            }
            return ps;
        }

        /// <summary>Rafaga suelta que se borra sola (polvo y cascotes de las rocas que brotan).</summary>
        public static ParticleSystem OneShot(string name, ElementLook look, Vector3 position, Vector3 up, float radius, int count,
            float sizeScale)
        {
            if (look == null || look.material == null || count <= 0) return null;
            var ps = Create(name, null, look, position, Quaternion.LookRotation(up), sizeScale);
            var main = ps.main;
            main.loop = false;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.startSpeed = new ParticleSystem.MinMaxCurve(look.speed * 0.5f, look.speed * 1.1f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(look.lifetime * 0.7f, look.lifetime * 1.3f);
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 70f;
            shape.radius = Mathf.Max(0.02f, radius);
            shape.radiusThickness = 0.2f;
            ps.Play();
            ps.Emit(Mathf.Max(1, Mathf.RoundToInt(count * ParticleBudget.Scale)));
            return ps;
        }
    }
}
