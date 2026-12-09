using UnityEngine;
using SpellSimulator.Rendering;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Gotas que caen de las copas y arbustos mojados (follaje-reacciona, 2026-12-08). Un solo ParticleSystem en espacio mundo para
    /// todo el follaje, con tope chico y Emit con EmitParams (como <see cref="LeafBurst"/>): rayitas celestes estiradas por la
    /// velocidad que caen con la gravedad y se apagan antes de llegar al suelo. El material sale del de las hojitas (mismo
    /// shader de particulas sin luz, recorte de alfa) sin textura: no agrega assets ni variantes de shader.
    /// </summary>
    public static class FoliageDrips
    {
        private const int MaxParticles = 64;
        private static ParticleSystem system;

        /// <summary>Crea el sistema la primera vez a partir del material de las hojitas; las veces siguientes no hace nada.</summary>
        public static void Ensure(Material leafMaterial)
        {
            if (system != null || leafMaterial == null || !Application.isPlaying) return;
            var go = new GameObject("FoliageDrips");
            Object.DontDestroyOnLoad(go);
            system = FrameBudget.Tracked(go.AddComponent<ParticleSystem>());
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = MaxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 1f;
            var emission = system.emission;
            emission.rateOverTime = 0f;
            var shape = system.shape;
            shape.enabled = false;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(leafMaterial) { name = "FoliageDrips" };
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null); // sin atlas: blanco (rayita llena)
            renderer.sharedMaterial = mat;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.06f;
            renderer.lengthScale = 1.5f;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            system.Play();
        }

        /// <summary><paramref name="count"/> gotas desde la mitad de abajo de una copa.</summary>
        public static void Emit(Bounds crown, int count)
        {
            if (system == null) return;
            count = FrameBudget.Take(BudgetKind.Drips, Mathf.RoundToInt(count * ParticleBudget.Scale));
            if (count <= 0) return;
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            Vector3 e = crown.extents;
            for (int i = 0; i < count; i++)
            {
                p.position = crown.center + new Vector3(Random.Range(-0.8f, 0.8f) * e.x, Random.Range(-0.9f, -0.2f) * e.y, Random.Range(-0.8f, 0.8f) * e.z);
                p.velocity = new Vector3(0f, Random.Range(-1.2f, -0.4f), 0f);
                p.startSize = Random.Range(0.025f, 0.04f);
                p.startLifetime = Random.Range(0.55f, 0.8f);
                p.startColor = new Color(0.62f, 0.8f, 0.95f, 1f);
                system.Emit(p, 1);
            }
        }

        public static int AliveCount => system != null ? system.particleCount : 0;

        public static void Clear() { if (system != null) system.Clear(); }
    }
}
