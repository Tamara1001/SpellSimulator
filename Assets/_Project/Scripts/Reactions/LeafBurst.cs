using UnityEngine;
using SpellSimulator.Rendering;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Hojitas negras que salen volando cuando un arbusto se consume (FoliageBurn). Un solo ParticleSystem en espacio mundo,
    /// con tope chico y Emit con EmitParams (como Puffs): arrancan rapido, se frenan enseguida, giran, caen un poco y se
    /// achican hasta desaparecer. Recorte de alfa (no transparencia): barato en Quest.
    /// <para>follaje-reacciona (2026-12-08): tambien las hojas verdes que el viento le arranca a una copa (<see cref="EmitGust"/>)
    /// y las negras de una copa que se quema; el tope sube a 128 para las dos cosas.</para>
    /// </summary>
    public static class LeafBurst
    {
        private const int MaxParticles = 128;
        private static ParticleSystem system;

        /// <summary>Crea el sistema la primera vez con el material de hojas; las veces siguientes no hace nada.</summary>
        public static void Ensure(Material leaves)
        {
            if (system != null || leaves == null || !Application.isPlaying) return;
            var go = new GameObject("LeafBurst");
            Object.DontDestroyOnLoad(go);
            system = FrameBudget.Tracked(go.AddComponent<ParticleSystem>());
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = MaxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.35f;
            var emission = system.emission;
            emission.rateOverTime = 0f;
            var shape = system.shape;
            shape.enabled = false;
            // Se frenan rapido (explosion corta) y despues planean.
            var limit = system.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 0.6f;
            limit.dampen = 0.18f;
            var rotation = system.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.6f, 0.9f), new Keyframe(1f, 0f)));
            var sheet = system.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = 2;
            sheet.numTilesY = 2;
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 3.99f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = leaves;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            system.Play();
        }

        /// <summary>Explosion de <paramref name="count"/> hojitas desde una caja (centro y medio tamanio).</summary>
        public static void Emit(Vector3 center, Vector3 extents, int count)
        {
            if (system == null) return;
            count = FrameBudget.Take(BudgetKind.Leaves, Mathf.Max(1, Mathf.RoundToInt(count * ParticleBudget.Scale)));
            if (count <= 0) return;
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                if (dir.y < 0f) dir.y *= -0.4f;
                p.position = center + Vector3.Scale(dir, extents) * Random.Range(0.4f, 0.95f);
                p.velocity = dir * Random.Range(2.2f, 4f) + Vector3.up * 1.2f;
                p.startSize = Random.Range(0.32f, 0.55f);
                p.startLifetime = Random.Range(1.4f, 2.4f);
                p.rotation = Random.Range(0f, 360f);
                float v = Random.Range(0.03f, 0.1f);
                p.startColor = new Color(v, v * 0.95f, v * 0.9f, 1f);
                system.Emit(p, 1);
            }
        }

        /// <summary>
        /// Hojas verdes que el viento le arranca a una copa: salen de la caja de la copa viento abajo (y un poco hacia arriba), giran
        /// y planean. El color multiplica el atlas de hojas: casi blanco deja el verde de la textura, con un poco de variacion.
        /// </summary>
        public static void EmitGust(Vector3 center, Vector3 extents, int count, Vector3 wind)
        {
            if (system == null) return;
            count = FrameBudget.Take(BudgetKind.Leaves, Mathf.RoundToInt(count * ParticleBudget.Scale));
            if (count <= 0) return;
            Vector3 dir = wind.sqrMagnitude > 0.0001f ? wind.normalized : Vector3.forward;
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                Vector3 spot = Random.insideUnitSphere;
                p.position = center + Vector3.Scale(spot, extents) * 0.85f;
                p.velocity = dir * Random.Range(2.5f, 4.5f) + Random.insideUnitSphere * 0.8f + Vector3.up * Random.Range(0.3f, 1.1f);
                p.startSize = Random.Range(0.28f, 0.45f);
                p.startLifetime = Random.Range(2f, 3.2f);
                p.rotation = Random.Range(0f, 360f);
                float v = Random.Range(0.82f, 1f);
                p.startColor = new Color(v, v, v * Random.Range(0.85f, 1f), 1f);
                system.Emit(p, 1);
            }
        }

        public static int AliveCount => system != null ? system.particleCount : 0;

        public static void Clear() { if (system != null) system.Clear(); }
    }
}
