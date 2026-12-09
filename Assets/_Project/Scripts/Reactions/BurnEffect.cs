using UnityEngine;
using SpellSimulator.Output;
using SpellSimulator.Rendering;

namespace SpellSimulator.Reactions
{
    /// <summary>Llamas sobre un objeto que arde (Shuriken construido en codigo, con el look del fuego).</summary>
    public static class BurnEffect
    {
        public const int MaxParticles = 160;

        public static ParticleSystem Create(Transform target, Bounds bounds, ElementLook look)
        {
            var go = new GameObject("Flames");
            go.transform.SetParent(target, false);
            go.transform.SetPositionAndRotation(bounds.center, Quaternion.identity);
            var ps = FrameBudget.Tracked(go.AddComponent<ParticleSystem>());
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            // Lenguas chicas pegadas a la superficie (no una bola encima): tamanio por el lado mas chico del objeto
            // y cantidad por su area, con tope para Quest.
            Vector3 e = bounds.extents;
            float minExtent = Mathf.Max(Mathf.Min(e.x, Mathf.Min(e.y, e.z)), 0.03f);
            float flame = Mathf.Clamp(minExtent * 1.1f, FlameMinSize, FlameMaxSize);
            float area = 4f * (e.x * e.y + e.y * e.z + e.x * e.z);
            float scale = ParticleBudget.Scale;
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = Mathf.Max(4, Mathf.RoundToInt(MaxParticles * scale));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(flame * 0.6f, flame * 1.1f);
            main.gravityModifier = look.gravity * 0.8f;

            var emission = ps.emission;
            emission.rateOverTime = Mathf.Clamp(area * FlamesPerSquareMeter, 20f, 110f) * scale;

            // Emitir desde la malla misma si se puede leer; si no, desde la caja del objeto.
            var shape = ps.shape;
            shape.enabled = true;
            var meshRenderer = target.GetComponentInChildren<MeshRenderer>();
            var filter = meshRenderer != null ? meshRenderer.GetComponent<MeshFilter>() : null;
            if (filter != null && filter.sharedMesh != null && filter.sharedMesh.isReadable)
            {
                shape.shapeType = ParticleSystemShapeType.MeshRenderer;
                shape.meshRenderer = meshRenderer;
                shape.meshShapeType = ParticleSystemMeshShapeType.Triangle;
                shape.useMeshColors = false;
                shape.normalOffset = flame * 0.15f;
            }
            else
            {
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.boxThickness = new Vector3(0.15f, 0.15f, 0.15f);
                shape.scale = bounds.size * 0.9f;
            }
            shape.randomDirectionAmount = 1f;

            // Suben aunque el objeto este girado: la flotacion la da la gravedad negativa del look mas un empujon.
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f); // los tres ejes deben usar el mismo modo (TwoConstants)
            velocity.y = new ParticleSystem.MinMaxCurve(flame * 1.5f, flame * 3f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(look.color);

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            var lick = new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.1f));
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, lick);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = flame * 0.8f;
            noise.frequency = 2f;
            noise.quality = ParticleSystemNoiseQuality.Low;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = look.SurfaceOrMain;
            ElementVfx.ConfigureFlipbook(ps, look.SurfaceOrMain);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            // Lenguas: estiradas a lo largo de su velocidad (hacia arriba), no discos redondos; un poco hacia adelante
            // en el orden de dibujo para no hundirse en la malla.
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1.9f;
            renderer.velocityScale = 0.12f;
            renderer.sortingFudge = -2f;
            if (ElementVfx.UsesTexture(renderer.sharedMaterial))
            {
                PlantPaintedFlames(ps, renderer, flame * 1.6f, flame * 2.6f);
                emission.rateOverTime = Mathf.Clamp(area * FlamesPerSquareMeter, 20f, 110f) * scale * PaintedRateFactor;
            }
            // Capas extra (chispas, cuerpo, brillo, humo): 3-4 objetos mas por llama. Con tope por cuadro (opt-faseB-cpu): si en este
            // cuadro ya se armaron las que entran, se arman en los proximos (un incendio que se contagia a muchos objetos a la vez
            // no se paga todo en un cuadro). Si la cola esta llena, se arman ya, como antes.
            if (FrameBudget.TryTake(BudgetKind.FlameLayers) || !EnqueueLayers(ps, bounds, look, flame))
                AddLayers(go.transform, bounds, look, flame);
            return ps;
        }

        /// <summary>Chispas, cuerpo continuo, brillo y humo de las llamas de un objeto (hijos de <paramref name="flames"/>).</summary>
        private static void AddLayers(Transform flames, Bounds bounds, ElementLook look, float flame)
        {
            Vector3 e = bounds.extents;
            CreateSparks(flames, Mathf.Max(e.x, e.z) * 2f, look);
            flames.GetChild(flames.childCount - 1).rotation = Quaternion.LookRotation(Vector3.up); // las chispas miran arriba
            if (look.surfaceBodyMaterial != null)
            {
                // Cuerpo continuo sobre la cara de arriba del objeto: laminas anchas que se encadenan.
                float top = Mathf.Max(e.x, e.z);
                var body = AddFireBody(flames, look.surfaceBodyMaterial, top * 0.9f, top * 1.5f, flame * 2.2f, flame * 3.4f,
                    Mathf.Clamp(top * 6f, 2f, 8f));
                var bodyShape = body.shape;
                bodyShape.shapeType = ParticleSystemShapeType.Box;
                bodyShape.position = new Vector3(0f, e.y, 0f);
                bodyShape.scale = new Vector3(bounds.size.x * 0.8f, 0.01f, bounds.size.z * 0.8f);
            }
            if (look.surfaceGlowMaterial != null && RichLayers)
                AddGlow(flames, look.surfaceGlowMaterial, Mathf.Max(e.x, e.z) * 4f, new Vector3(0f, -e.y + 0.04f, 0f));
            if (look.surfaceSmokeMaterial != null)
                AddSmoke(flames, look.surfaceSmokeMaterial, Mathf.Max(e.x, e.z) * 2f, e.y + flame * 2f);
        }

        // ---------------------------------------------------------------- capas diferidas (tope por cuadro)

        private struct PendingLayers
        {
            public ParticleSystem Root;
            public Bounds Bounds;
            public ElementLook Look;
            public float Flame;
        }

        public const int PendingCapacity = 64;
        private static readonly PendingLayers[] pending = new PendingLayers[PendingCapacity];
        private static int pendingHead, pendingCount;
        private static bool drainHooked;

        /// <summary>Llamas esperando sus capas extra (para medir y para el harness).</summary>
        public static int PendingLayerCount => pendingCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            System.Array.Clear(pending, 0, pending.Length);
            pendingHead = pendingCount = 0;
            drainHooked = false;
        }

        private static bool EnqueueLayers(ParticleSystem root, Bounds bounds, ElementLook look, float flame)
        {
            if (pendingCount >= PendingCapacity) return false;
            if (!drainHooked)
            {
                FrameBudget.Ensure();
                FrameBudget.FrameStarted += DrainLayers;
                drainHooked = true;
            }
            pending[(pendingHead + pendingCount) % PendingCapacity] = new PendingLayers { Root = root, Bounds = bounds, Look = look, Flame = flame };
            pendingCount++;
            return true;
        }

        /// <summary>Arma las capas pendientes que entran en la cuota de este cuadro (sin alocar: cola circular fija).</summary>
        private static void DrainLayers()
        {
            while (pendingCount > 0)
            {
                var job = pending[pendingHead];
                // Si el objeto ya se destruyo (se rompio o se reinicio el mundo), se descarta sin gastar cuota.
                if (job.Root != null && job.Look != null)
                {
                    if (!FrameBudget.TryTake(BudgetKind.FlameLayers)) return;
                    AddLayers(job.Root.transform, job.Bounds, job.Look, job.Flame);
                    // Si la llama ya esta prendida, las capas nuevas arrancan con ella (Play con hijos no reinicia la raiz).
                    if (job.Root.isPlaying) job.Root.Play(true);
                }
                pending[pendingHead] = default;
                pendingHead = (pendingHead + 1) % PendingCapacity;
                pendingCount--;
            }
        }

        private const float FlameMinSize = 0.08f;
        private const float FlameMaxSize = 0.38f;
        private const float FlamesPerSquareMeter = 45f;

        // ---------------------------------------------------------------- llamas de pasto

        public const int GroundMaxParticles = 60;
        public const int SparkMaxParticles = 12;

        /// <summary>
        /// Llama baja de pasto para una celda de cellSize m: lenguas chicas que nacen amarillo-naranja y terminan rojo
        /// oscuro (color por debajo de 1 para que el bloom no las queme a blanco) y unas pocas chispas que suben. Las
        /// chispas son un ParticleSystem hijo: Play/Stop/Clear(true) de la llama las incluyen. Usa material y gravedad
        /// del look del fuego (no su gradiente, que es el de las llamas de objetos y queda intacto).
        /// </summary>
        public static ParticleSystem CreateGround(Transform parent, float cellSize, ElementLook look)
        {
            var go = new GameObject("GrassFlames");
            go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.LookRotation(Vector3.up);
            var ps = FrameBudget.Tracked(go.AddComponent<ParticleSystem>());
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            float scale = ParticleBudget.Scale;
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = Mathf.Max(4, Mathf.RoundToInt(GroundMaxParticles * scale));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.6f);
            main.gravityModifier = look.gravity * 0.35f;

            var emission = ps.emission;
            emission.rateOverTime = 38f * scale;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = cellSize * 0.42f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(GroundFlameGradient());

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.15f));

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.25f;
            noise.frequency = 2f;
            noise.quality = ParticleSystemNoiseQuality.Low;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = look.SurfaceOrMain;
            ElementVfx.ConfigureFlipbook(ps, look.SurfaceOrMain);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (ElementVfx.UsesTexture(renderer.sharedMaterial))
            {
                bool layered = look.surfaceBodyMaterial != null;
                // Con cuerpo continuo debajo, las lenguas son el detalle: mas chicas y menos.
                PlantPaintedFlames(ps, renderer, cellSize * (layered ? 0.3f : 0.45f), cellSize * (layered ? 0.55f : 0.8f));
                emission.rateOverTime = 38f * scale * PaintedRateFactor * (layered ? 0.6f : 1f);
            }
            if (look.surfaceBodyMaterial != null)
            {
                // Alfombra de fuego: laminas mas anchas que la mitad de la celda, encimadas con las vecinas.
                var body = AddFireBody(go.transform, look.surfaceBodyMaterial, cellSize * 0.5f, cellSize * 0.85f,
                    cellSize * 0.4f, cellSize * 0.7f, GroundBodyRate * scale);
                var bodyShape = body.shape;
                bodyShape.shapeType = ParticleSystemShapeType.Circle;
                bodyShape.radius = cellSize * 0.45f;
            }
            if (look.surfaceBaseMaterial != null && RichLayers)
            {
                // Base: franja baja y ancha (mascara tipo pared) pegada al piso, que une las lenguas altas del cuerpo.
                var baseLayer = AddFireBody(go.transform, look.surfaceBaseMaterial, cellSize * 0.6f, cellSize, cellSize * 0.22f,
                    cellSize * 0.36f, GroundBaseRate * scale, "FireBase", 4f);
                var baseShape = baseLayer.shape;
                baseShape.shapeType = ParticleSystemShapeType.Circle;
                baseShape.radius = cellSize * 0.45f;
            }
            if (look.surfaceGlowMaterial != null && RichLayers)
                AddGlow(go.transform, look.surfaceGlowMaterial, cellSize * 1.6f, Vector3.zero);
            if (look.surfaceSmokeMaterial != null)
                AddSmoke(go.transform, look.surfaceSmokeMaterial, cellSize, cellSize * 0.45f);

            CreateSparks(go.transform, cellSize, look);
            return ps;
        }

        // ---------------------------------------------------------------- fuego continuo (shader FireSheet)

        private const float GroundBodyRate = 3.2f;
        private const float GroundBaseRate = 2.4f;
        private const float BodyMinLifetime = 1.8f, BodyMaxLifetime = 2.6f;
        private const int BodyMaxParticles = 12;
        private const float BodyPivotUp = 0.42f;

        private static readonly System.Collections.Generic.List<ParticleSystemVertexStream> BodyStreams =
            new System.Collections.Generic.List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV,
                ParticleSystemVertexStream.StableRandomX, ParticleSystemVertexStream.AgePercent,
            };

        /// <summary>
        /// Capa de fuego continuo (hija de la llama, se prende y apaga con ella): laminas verticales anchas, plantadas con
        /// la base en el punto de nacimiento, que viven ~2 s y aparecen/desaparecen suave. La animacion la hace el shader
        /// (mascara + ruido que sube, desfasado por particula via StableRandom), asi que no hay cuadros ni saltos.
        /// </summary>
        private static ParticleSystem AddFireBody(Transform flames, Material material, float minWidth, float maxWidth,
            float minHeight, float maxHeight, float rate, string name = "FireBody", float sortingFudge = 2f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(flames, false);
            var ps = FrameBudget.Tracked(go.AddComponent<ParticleSystem>());
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = Mathf.Max(3, Mathf.RoundToInt(BodyMaxParticles * ParticleBudget.Scale));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(BodyMinLifetime, BodyMaxLifetime);
            main.startSpeed = 0f;
            main.gravityModifier = 0f;
            // Las laminas respetan la proporcion de la mascara pintada (alta = lenguas; ancha = pared de fuego), un poco
            // mas anchas para que se encimen; mascaras anchas cubren mas, asi que salen menos.
            var mask = material.HasProperty(MaskTexId) ? material.GetTexture(MaskTexId) : null;
            if (mask != null && mask.height > 0)
            {
                float aspect = (float)mask.width / mask.height * BodyWiden;
                minWidth = minHeight * aspect;
                maxWidth = maxHeight * aspect;
                rate *= Mathf.Clamp(0.75f / aspect, 0.6f, 1.6f);
            }
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(minWidth, maxWidth);
            main.startSizeY = new ParticleSystem.MinMaxCurve(minHeight, maxHeight);
            main.startSizeZ = 1f;

            var emission = ps.emission;
            emission.rateOverTime = rate;

            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.18f), new GradientAlphaKey(1f, 0.72f), new GradientAlphaKey(0f, 1f) });
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(fade);

            // Crece al encenderse y baja un poco al apagarse (el ruido ya la hace bailar).
            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f,
                new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(0.25f, 1f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0.7f)));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.VerticalBillboard;
            renderer.pivot = new Vector3(0f, BodyPivotUp, 0f); // base apenas enterrada: plantada aunque el suelo sea irregular
            renderer.flip = new Vector3(0.5f, 0f, 0f);
            renderer.SetActiveVertexStreams(BodyStreams);
            renderer.sortingFudge = sortingFudge; // detras de las lenguas (la base, mas atras todavia)
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        private const float SmokeRate = 0.9f;

        /// <summary>
        /// Humo del fuego quieto: pocas bocanadas pintadas que nacen sobre las llamas, suben despacio, crecen, giran apenas y
        /// se disuelven en jirones (lo hace el shader con la edad). Espacio mundo: el humo no sigue al objeto. El hijo se
        /// endereza (rotacion mundial identidad) para que "arriba" sea arriba aunque la llama del pasto este girada.
        /// </summary>
        private static void AddSmoke(Transform flames, Material material, float size, float height)
        {
            var go = new GameObject("FireSmoke");
            go.transform.SetParent(flames, false);
            go.transform.rotation = Quaternion.identity;
            var ps = FrameBudget.Tracked(go.AddComponent<ParticleSystem>());
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = 8;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.6f, 3.6f);
            main.startSpeed = 0f;
            main.gravityModifier = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.45f, size * 0.75f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.5f, 0.5f, 1f), new Color(0.75f, 0.72f, 0.7f, 1f));

            var emission = ps.emission;
            emission.rateOverTime = SmokeRate * ParticleBudget.Scale;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = size * 0.3f;
            shape.position = new Vector3(0f, height, 0f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);

            var rotation = ps.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);

            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(new Color(0.8f, 0.75f, 0.72f), 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.75f, 0.15f), new GradientAlphaKey(0.55f, 0.6f), new GradientAlphaKey(0f, 1f) });
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(fade);

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.7f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortingFudge = 6f; // detras del fuego
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ElementVfx.ConfigureFlipbook(ps, material);
        }

        /// <summary>Resplandor en el piso: una o dos manchas horizontales grandes y suaves que laten despacio.</summary>
        private static void AddGlow(Transform flames, Material material, float size, Vector3 localOffset)
        {
            var go = new GameObject("FireGlow");
            go.transform.SetParent(flames, false);
            var ps = FrameBudget.Tracked(go.AddComponent<ParticleSystem>());
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = 3;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = 2.2f;
            main.startSpeed = 0f;
            main.gravityModifier = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.85f, size);
            main.startColor = new Color(1f, 0.55f, 0.15f, 0.45f);

            var emission = ps.emission;
            emission.rateOverTime = 1.2f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.01f;
            shape.position = localOffset;

            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0.8f, 0.7f), new GradientAlphaKey(0f, 1f) });
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(fade);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            renderer.sortingFudge = 10f;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        /// <summary>Arte pintado: menos llamas a la vez porque cada una es mas grande y vive mas (recorre su flipbook).</summary>
        private const float PaintedRateFactor = 0.4f;
        private const float PaintedMinLifetime = 0.9f, PaintedMaxLifetime = 1.3f;
        /// <summary>Altura (en tamanios de particula) a la que se sube el dibujo para que la base de la llama toque la superficie.</summary>
        private const float PaintedPivotUp = 0.35f;
        private const float PaintedTiltDegrees = 8f;

        /// <summary>
        /// Llamas con arte pintado (flipbook): quedan plantadas donde nacen. Sin velocidad, gravedad, ruido ni deriva (el
        /// dibujo ya trae el movimiento), siguen al objeto si se mueve (espacio local), siempre de pie aunque la camara mire
        /// hacia abajo (VerticalBillboard) y con la base apoyada (pivote). La vida se nota con un leve "respirar" de tamanio,
        /// espejado al azar y una inclinacion chica, para que no se vean clonadas.
        /// </summary>
        private static void PlantPaintedFlames(ParticleSystem ps, ParticleSystemRenderer renderer, float minSize, float maxSize)
        {
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startSpeed = 0f;
            main.gravityModifier = 0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(PaintedMinLifetime, PaintedMaxLifetime);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            float tilt = PaintedTiltDegrees * Mathf.Deg2Rad;
            main.startRotation = new ParticleSystem.MinMaxCurve(-tilt, tilt);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = false;
            var noise = ps.noise;
            noise.enabled = false;
            var shape = ps.shape;
            shape.randomDirectionAmount = 0f;

            // Aparece y se apaga suave; el color lo pone el material (amarillo con puntas rojas), del look solo el alfa.
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(fade);

            // Respira: crece un poco al encenderse, late y se asienta.
            var breath = new AnimationCurve(new Keyframe(0f, 0.8f), new Keyframe(0.25f, 1.05f), new Keyframe(0.55f, 0.97f), new Keyframe(1f, 1.02f));
            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, breath);

            renderer.renderMode = ParticleSystemRenderMode.VerticalBillboard;
            renderer.pivot = new Vector3(0f, PaintedPivotUp, 0f);
            renderer.flip = new Vector3(0.5f, 0f, 0f);
        }

        private static void CreateSparks(Transform flames, float cellSize, ElementLook look)
        {
            var go = new GameObject("Sparks");
            go.transform.SetParent(flames, false);
            var ps = FrameBudget.Tracked(go.AddComponent<ParticleSystem>());
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = SparkMaxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.07f);
            main.gravityModifier = 0.15f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.15f, 1f), new Color(1f, 0.8f, 0.35f, 1f));

            var emission = ps.emission;
            emission.rateOverTime = 5f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 20f;
            shape.radius = cellSize * 0.35f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.4f, 0.1f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(fade);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.6f;
            noise.frequency = 1.2f;
            noise.quality = ParticleSystemNoiseQuality.Low;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = look.material;
            ElementVfx.ConfigureFlipbook(ps, look.material);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (look.surfaceEmberMaterial != null)
                ConfigureEmberClouds(ps, renderer, look.surfaceEmberMaterial, cellSize);
        }

        private static readonly int MaskTexId = Shader.PropertyToID("_MaskTex");
        private const float BodyWiden = 1.35f;
        private const float EmberRate = 1.6f;

        /// <summary>
        /// Capas de lujo del fuego quieto (base ancha y resplandor del piso): laminas grandes y transparentes, lo que mas
        /// sobregiro cuesta en Quest (VFX-02). Solo con presupuesto alto (PC media/alta); en VR y calidad baja quedan cuerpo,
        /// lenguas, cenizas y humo.
        /// </summary>
        private static bool RichLayers => ParticleBudget.Scale >= RichLayersMinScale;
        private const float RichLayersMinScale = 0.75f;

        /// <summary>
        /// Cenizas pintadas: en vez de chispitas sueltas, pocas particulas grandes que son "nubecitas" de brasas (una celda
        /// al azar del atlas), suben despacio meciendose, giran apenas y se apagan. Aditivas: brillan sobre todo.
        /// </summary>
        private static void ConfigureEmberClouds(ParticleSystem ps, ParticleSystemRenderer renderer, Material material, float cellSize)
        {
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(cellSize * 0.3f, cellSize * 0.55f);
            main.gravityModifier = -0.04f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.18f, 1f), new Color(1f, 0.85f, 0.4f, 1f));

            var emission = ps.emission;
            emission.rateOverTime = EmberRate * ParticleBudget.Scale;

            var rotation = ps.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);

            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.6f, 0.35f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.7f, 0.65f), new GradientAlphaKey(0f, 1f) });
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(fade);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.8f, 1f, 1.25f));

            var noise = ps.noise;
            noise.strength = 0.3f;
            noise.frequency = 0.6f;

            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            ElementVfx.ConfigureFlipbook(ps, material);
        }

        /// <summary>Nace amarillo-naranja tenue, pasa a naranja y muere rojo oscuro; alfa bajo (aditivo sin quemar a blanco).</summary>
        private static Gradient GroundFlameGradient()
        {
            var g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.85f, 0.5f, 0.16f), 0f),
                    new GradientColorKey(new Color(0.8f, 0.3f, 0.07f), 0.45f),
                    new GradientColorKey(new Color(0.45f, 0.08f, 0.03f), 1f),
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.55f, 0.12f),
                    new GradientAlphaKey(0.35f, 0.6f),
                    new GradientAlphaKey(0f, 1f),
                });
            return g;
        }
    }
}
