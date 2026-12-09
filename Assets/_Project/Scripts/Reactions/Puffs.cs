using UnityEngine;
using SpellSimulator.Output;
using SpellSimulator.Rendering;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Bocanadas de vapor, polvo y ceniza de los combos (FISICAS_PLAN F1). Un solo ParticleSystem en espacio mundo, con tope
    /// chico y Emit con EmitParams: sin crear objetos en caliente y poco relleno (lo mas caro en Quest son las particulas
    /// transparentes). El material sale del humo del fuego (SmokePuff); si no hay, no emite.
    /// </summary>
    public static class Puffs
    {
        public enum Kind { Steam, Dust, Ash }

        private const int MaxParticles = 48;
        private static ParticleSystem system;

        /// <summary>Crea el sistema la primera vez con el material de humo; las veces siguientes no hace nada.</summary>
        public static void Ensure(Material smoke)
        {
            if (system != null || smoke == null) return;
            var go = new GameObject("Puffs");
            Object.DontDestroyOnLoad(go);
            system = FrameBudget.Tracked(go.AddComponent<ParticleSystem>());
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = MaxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = system.emission;
            emission.rateOverTime = 0f;
            var shape = system.shape;
            shape.enabled = false;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.4f)));
            var color = system.colorOverLifetime;
            color.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.15f), new GradientAlphaKey(0f, 1f) });
            color.color = new ParticleSystem.MinMaxGradient(g);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = smoke;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ElementVfx.ConfigureFlipbook(system, smoke);
            system.Play();
        }

        /// <summary>Emite una bocanada de ese tipo en el punto. <paramref name="size"/> en metros; la cantidad escala con el presupuesto.</summary>
        public static void Emit(Kind kind, Vector3 at, float size, int count)
        {
            if (system == null) return;
            count = FrameBudget.Take(BudgetKind.Puffs, Mathf.Max(1, Mathf.RoundToInt(count * ParticleBudget.Scale)));
            if (count <= 0) return;
            Color color; Vector3 drift; float life;
            switch (kind)
            {
                case Kind.Steam: color = new Color(0.92f, 0.95f, 1f, 0.8f); drift = Vector3.up * 1.6f; life = 1.1f; break;
                case Kind.Dust: color = new Color(0.62f, 0.55f, 0.46f, 0.7f); drift = Vector3.up * 0.5f; life = 1.4f; break;
                default: color = new Color(0.28f, 0.27f, 0.27f, 0.7f); drift = Vector3.up * 0.9f; life = 2f; break;
            }
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false, startColor = color };
            for (int i = 0; i < count; i++)
            {
                p.position = at + Random.insideUnitSphere * (size * 0.35f);
                p.velocity = drift + Random.insideUnitSphere * 0.6f;
                p.startSize = size * Random.Range(0.7f, 1.2f);
                p.startLifetime = life * Random.Range(0.8f, 1.2f);
                p.rotation = Random.Range(0f, 360f);
                system.Emit(p, 1);
            }
        }

        /// <summary>Particulas vivas (para el harness).</summary>
        public static int AliveCount => system != null ? system.particleCount : 0;

        /// <summary>Reinicio del mundo: no queda nada flotando.</summary>
        public static void Clear() { if (system != null) system.Clear(); }
    }
}
