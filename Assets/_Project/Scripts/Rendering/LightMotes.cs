using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// Reglas puras de las motas de luz (luz24): forma del shader, topes de particulas (Quest) y la curva de tamaño y el color a lo
    /// largo de la vida. Las usan <see cref="LightMotes"/> (rastro de la herramienta que cae) y ElementVfxSetup (hechizos de luz).
    /// </summary>
    public static class LightMoteRules
    {
        /// <summary>_Shape de SpellParticle para la mota de luz (nucleo, halo y destello en cruz).</summary>
        public const float Shape = 8f;

        /// <summary>Topes por sistema (presupuesto Quest): motas y chispas de cada pista del hechizo, y del rastro de herramientas.</summary>
        public const int MotesPerTrack = 220, SparksPerTrack = 60, TrailMotes = 90, TrailSparks = 40;

        /// <summary>Probabilidad de que una mota del rastro venga con una chispita.</summary>
        public const float SparkChance = 0.45f;

        /// <summary>Tamaño a lo largo de la vida (0..1 -> multiplicador): nace chica, se abre, respira y se apaga.</summary>
        public static float SizeOverLife(float t)
        {
            t = Mathf.Clamp01(t);
            if (t < 0.15f) return Mathf.Lerp(0.35f, 1.1f, t / 0.15f);
            if (t < 0.45f) return Mathf.Lerp(1.1f, 0.85f, (t - 0.15f) / 0.3f);
            if (t < 0.7f) return Mathf.Lerp(0.85f, 1f, (t - 0.45f) / 0.25f);
            return Mathf.Lerp(1f, 0f, (t - 0.7f) / 0.3f);
        }

        /// <summary>Color calido de la mota: blanco tibio al nacer, dorado al medio y ambar al apagarse.</summary>
        public static Color ColorOverLife(float t)
        {
            t = Mathf.Clamp01(t);
            Color born = new Color(1f, 0.99f, 0.92f), mid = new Color(1f, 0.9f, 0.6f), late = new Color(1f, 0.72f, 0.32f);
            Color c = t < 0.4f ? Color.Lerp(born, mid, t / 0.4f) : Color.Lerp(mid, late, (t - 0.4f) / 0.6f);
            c.a = t < 0.12f ? t / 0.12f : t < 0.55f ? Mathf.Lerp(1f, 0.85f, (t - 0.12f) / 0.43f) : Mathf.Lerp(0.85f, 0f, (t - 0.55f) / 0.45f);
            return c;
        }
    }

    /// <summary>
    /// Sistema de motas de luz en runtime (sin assets): material SpellParticle con la forma de mota, streams de azar y edad para el
    /// parpadeo, color y tamaño sobre la vida y una variante de chispas estiradas. Se arma una vez; emitir no aloca.
    /// </summary>
    public static class LightMotes
    {
        private const string ShaderName = "SpellSimulator/SpellParticle";
        private static readonly List<ParticleSystemVertexStream> Streams = new List<ParticleSystemVertexStream>
        {
            ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV,
            ParticleSystemVertexStream.StableRandomX, ParticleSystemVertexStream.AgePercent,
        };

        /// <summary>Material aditivo de mota (null si el shader no esta en la build).</summary>
        public static Material CreateMaterial(string name, float intensity)
        {
            Shader shader = Shader.Find(ShaderName);
            if (shader == null) return null;
            var m = new Material(shader) { name = name, hideFlags = HideFlags.DontSave };
            m.SetFloat("_Additive", 1f);
            m.SetFloat("_SrcBlend", 1f);
            m.SetFloat("_DstBlend", 1f);
            m.SetFloat("_UseTex", 0f);
            m.SetFloat("_Shape", LightMoteRules.Shape);
            m.SetFloat("_AgeStreams", 1f);
            m.SetFloat("_Softness", 0.7f);
            m.SetFloat("_Intensity", intensity);
            m.SetColor("_RimColor", new Color(1f, 0.98f, 0.9f));
            return m;
        }

        /// <summary>Sistema de emision manual (Emit) en espacio de mundo. <paramref name="stretch"/>: chispas estiradas por la velocidad.</summary>
        public static ParticleSystem Build(string name, Material material, int maxParticles, bool stretch)
        {
            var go = new GameObject(name);
            Object.DontDestroyOnLoad(go);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = Mathf.Max(8, Mathf.RoundToInt(maxParticles * GraphicsQuality.ParticleScale));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0f;
            var emission = system.emission;
            emission.rateOverTime = 0f;
            var shape = system.shape;
            shape.enabled = false;

            var color = system.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(Gradient());
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, stretch
                ? new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.3f))
                : SizeCurve());
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = stretch ? 0.25f : 0.08f;
            noise.frequency = 1.1f;
            noise.quality = ParticleSystemNoiseQuality.Low;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.SetActiveVertexStreams(Streams);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.maxParticleSize = 0.05f;   // tope en pantalla: una mota pegada a la cara no llena la vista (overdraw)
            if (stretch)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = 0.12f;
                renderer.lengthScale = 1.5f;
            }
            system.Play();
            return system;
        }

        private static Gradient Gradient()
        {
            var g = new Gradient();
            var ck = new GradientColorKey[4];
            var ak = new GradientAlphaKey[4];
            float[] at = { 0f, 0.12f, 0.55f, 1f };
            for (int i = 0; i < 4; i++)
            {
                Color c = LightMoteRules.ColorOverLife(at[i]);
                ck[i] = new GradientColorKey(c, at[i]);
                ak[i] = new GradientAlphaKey(c.a, at[i]);
            }
            g.SetKeys(ck, ak);
            return g;
        }

        private static AnimationCurve SizeCurve()
        {
            float[] at = { 0f, 0.15f, 0.45f, 0.7f, 1f };
            var keys = new Keyframe[at.Length];
            for (int i = 0; i < at.Length; i++) keys[i] = new Keyframe(at[i], LightMoteRules.SizeOverLife(at[i]));
            return new AnimationCurve(keys);
        }
    }
}
