using UnityEngine;
using SpellSimulator.Output;
using SpellSimulator.Rendering;

namespace SpellSimulator.World
{
    /// <summary>
    /// Destello de esquirlas de cristal al descristalizar. opt-romper (auditoria de fisica, punto 3): antes cada cuerpo creaba un GameObject con
    /// un ParticleSystem nuevo (40 cuerpos que vencian juntos = 40 AddComponent y basura en un frame). Ahora hay UN sistema en espacio mundo por
    /// aspecto (normalmente uno solo, el del cristal) y cada rafaga es un Emit con EmitParams, como Puffs y LeafBurst. Se ve igual: 10 a 14
    /// esquirlas que salen de una esfera de 0,2 m a 1-3 m/s, caen y duran 0,7 s.
    /// </summary>
    public static class CrystalShards
    {
        private const int MaxLooks = 4;
        private const int PerBurstMax = 14;
        private const int MaxParticlesPC = 16 * 12, MaxParticlesVR = 16 * 6;
        private static readonly ElementLook[] looks = new ElementLook[MaxLooks];
        private static readonly ParticleSystem[] systems = new ParticleSystem[MaxLooks];

        public static void Burst(Vector3 position, ElementLook look)
        {
            if (look == null || look.material == null || !Application.isPlaying) return;
            ParticleSystem ps = SystemFor(look);
            if (ps == null) return;
            int count = Mathf.RoundToInt(Random.Range(10, PerBurstMax + 1) * ParticleBudget.Scale);
            if (count <= 0) return;
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            float minSize = look.size * 0.5f, maxSize = look.size;
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                p.position = position + dir * (0.2f * Random.value);
                p.velocity = dir * Random.Range(1f, 3f);
                p.startSize = Random.Range(minSize, maxSize);
                p.startLifetime = 0.7f;
                ps.Emit(p, 1);
            }
        }

        /// <summary>Sistema compartido de un aspecto (lo crea la primera vez).</summary>
        private static ParticleSystem SystemFor(ElementLook look)
        {
            int free = -1;
            for (int i = 0; i < MaxLooks; i++)
            {
                if (looks[i] == look && systems[i] != null) return systems[i];
                if (free < 0 && (looks[i] == null || systems[i] == null)) free = i;
            }
            if (free < 0) free = 0;   // mas de 4 aspectos distintos (no pasa): se reusa el primero
            if (systems[free] != null) Object.Destroy(systems[free].gameObject);
            looks[free] = look;
            systems[free] = Create(look);
            return systems[free];
        }

        private static ParticleSystem Create(ElementLook look)
        {
            var go = new GameObject("CristalEsquirlas");
            Object.DontDestroyOnLoad(go);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 0.7f;
            main.startColor = new Color(0.75f, 0.95f, 1f, 1f);
            main.gravityModifier = 0.8f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Player.PlatformDetector.IsVR ? MaxParticlesVR : MaxParticlesPC;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;
            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = look.material;
            if (look.mesh != null) { rend.renderMode = ParticleSystemRenderMode.Mesh; rend.mesh = look.mesh; }
            ps.Play();
            return ps;
        }
    }
}
