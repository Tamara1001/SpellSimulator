using UnityEngine;
using SpellSimulator.Output;
using SpellSimulator.Rendering;

namespace SpellSimulator.World
{
    /// <summary>
    /// Destello de esquirlas de cristal al descristalizar. opt-romper (auditoria de fisica, punto 3): antes cada cuerpo creaba un GameObject con
    /// un ParticleSystem nuevo (40 cuerpos que vencian juntos = 40 AddComponent y basura en un frame). Ahora hay UN sistema en espacio mundo por
    /// aspecto (normalmente uno solo, el del cristal) y cada rafaga es un Emit con EmitParams, como Puffs y LeafBurst: 10 a 14 esquirlas que salen
    /// de una esfera de 0,2 m a 1-3 m/s, caen y duran 0,7 s.
    /// cristales18b: las esquirlas son celestes (cada una entre dos tonos, <see cref="CrystalShardsMath"/>), giran (las caras atrapan la luz) y
    /// llevan el brillo helado de StylizedLit (_CrystalGlow por MaterialPropertyBlock en el renderer compartido: borde por fresnel y algo de luz
    /// propia, comprimido sin tonemapping). Cada rafaga suma unos pocos destellos aditivos en un SEGUNDO sistema global, con el material
    /// aditivo de una capa del mismo aspecto (sin materiales nuevos). Todo con tope y con el presupuesto de particulas.
    /// </summary>
    public static class CrystalShards
    {
        private const int MaxLooks = 4;
        private const int PerBurstMax = 14;
        private const int MaxParticlesPC = 16 * 12, MaxParticlesVR = 16 * 6;
        private const float SpinDegrees = 540f;
        private static readonly int CrystalGlowId = Shader.PropertyToID("_CrystalGlow");
        private static readonly ElementLook[] looks = new ElementLook[MaxLooks];
        private static readonly ParticleSystem[] systems = new ParticleSystem[MaxLooks];
        private static readonly ParticleSystem[] glints = new ParticleSystem[MaxLooks];
        private static MaterialPropertyBlock block;

        public static void Burst(Vector3 position, ElementLook look)
        {
            if (look == null || look.material == null || !Application.isPlaying) return;
            int slot = SlotFor(look);
            ParticleSystem ps = systems[slot];
            if (ps == null) return;
            float scale = ParticleBudget.Scale;
            int count = Mathf.RoundToInt(Random.Range(10, PerBurstMax + 1) * scale);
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
                p.startColor = CrystalShardsMath.ShardColor(Random.value);
                p.rotation3D = new Vector3(Random.value * 360f, Random.value * 360f, Random.value * 360f);
                p.angularVelocity3D = Random.insideUnitSphere * SpinDegrees;
                ps.Emit(p, 1);
            }

            ParticleSystem g = glints[slot];
            if (g == null) return;
            int n = CrystalShardsMath.Glints(scale);
            var gp = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < n; i++)
            {
                gp.position = position + Random.insideUnitSphere * 0.25f;
                gp.velocity = Random.onUnitSphere * 0.4f;
                gp.startSize = Random.Range(0.08f, 0.16f);
                gp.startLifetime = CrystalShardsMath.GlintSeconds * Random.Range(0.8f, 1.2f);
                gp.startColor = CrystalShardsMath.PaleIce;
                g.Emit(gp, 1);
            }
        }

        /// <summary>Lugar del aspecto: crea sus sistemas compartidos la primera vez.</summary>
        private static int SlotFor(ElementLook look)
        {
            int free = -1;
            for (int i = 0; i < MaxLooks; i++)
            {
                if (looks[i] == look && systems[i] != null) return i;
                if (free < 0 && (looks[i] == null || systems[i] == null)) free = i;
            }
            if (free < 0) free = 0;   // mas de 4 aspectos distintos (no pasa): se reusa el primero
            if (systems[free] != null) Object.Destroy(systems[free].gameObject);
            if (glints[free] != null) Object.Destroy(glints[free].gameObject);
            looks[free] = look;
            systems[free] = Create(look);
            Material glintMat = GlintMaterial(look);
            glints[free] = glintMat != null ? CreateGlints(glintMat) : null;
            return free;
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
            main.startColor = CrystalShardsMath.PaleIce;
            main.startRotation3D = true;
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
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // Brillo helado de StylizedLit (si el material no lo tiene, la propiedad se ignora).
            block ??= new MaterialPropertyBlock();
            rend.GetPropertyBlock(block);
            block.SetColor(CrystalGlowId, CrystalShardsMath.FrostGlow);
            rend.SetPropertyBlock(block);
            ps.Play();
            return ps;
        }

        /// <summary>Material aditivo de los destellos: el de la primera capa o impacto del aspecto que sea de puntos (sin malla).</summary>
        private static Material GlintMaterial(ElementLook look)
        {
            Material m = FirstPointMaterial(look.layers);
            return m != null ? m : FirstPointMaterial(look.impacts);
        }

        private static Material FirstPointMaterial(ElementLook[] list)
        {
            if (list == null) return null;
            for (int i = 0; i < list.Length; i++)
                if (list[i] != null && list[i].material != null && list[i].mesh == null) return list[i].material;
            return null;
        }

        private static ParticleSystem CreateGlints(Material mat)
        {
            var go = new GameObject("CristalDestellos");
            Object.DontDestroyOnLoad(go);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = CrystalShardsMath.GlintSeconds;
            main.startColor = CrystalShardsMath.PaleIce;
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Player.PlatformDetector.IsVR ? CrystalShardsMath.MaxGlintsVR : CrystalShardsMath.MaxGlintsPC;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;
            // Destello: aparece de golpe, crece un poco y se apaga (blanco celeste a celeste).
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.5f, 0.88f, 1f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.3f, 1.2f), new Keyframe(1f, 0.6f)));
            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mat;
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            ps.Play();
            return ps;
        }
    }
}
