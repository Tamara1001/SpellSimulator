using UnityEngine;

namespace SpellSimulator.Output
{
    /// <summary>
    /// El "momento del lanzamiento" comun a todos los elementos (arte pintado): un circulo magico que se enciende apoyado
    /// en el sello durante la carga, gira y se deshace con ruido; y en el golpe una onda expansiva en el plano del sello y
    /// un destello de impacto (flipbook). Todo tenido con el color del elemento. Solo visual: no toca fisica ni gameplay.
    /// Los materiales son data en Resources/VFX (CastCircle, CastShockwave, CastFlash); si falta alguno, esa capa no sale.
    /// Se arma una vez al crear la manifestacion (sin allocations por frame); los tiempos salen de las constantes de
    /// SpellManifestation (startDelay = carga), asi que FastForward y el harness los respetan.
    /// </summary>
    public static class CastFlourish
    {
        private const string CircleMaterialPath = "VFX/CastCircle";
        private const string ShockwaveMaterialPath = "VFX/CastShockwave";
        private const string FlashMaterialPath = "VFX/CastFlash";

        /// <summary>Diametro del circulo en escalas de sello (la carga emite en un circulo de 1,4 escalas de radio).</summary>
        private const float CircleSize = 3.2f;
        private const float CircleSpinDegrees = 70f;
        private const float CircleLinger = 0.55f;
        private const float ShockwaveStart = 1.2f, ShockwaveEnd = 6.5f, ShockwaveLife = 0.55f;
        private const float FlashSize = 3.4f, FlashLife = 0.5f;
        /// <summary>Despegue del plano del sello para no pelear con el papel.</summary>
        private const float Lift = 0.015f;

        private static readonly Color CoolTint = new Color(0.5f, 0.8f, 1f, 1f);
        private static Material circleMat, shockMat, flashMat;
        private static bool loaded;

        public static void Create(Transform parent, SealFrame frame, ElementLook look, float scale, float chargeSeconds, float strikeSeconds,
            bool cool = false)
        {
            if (!loaded)
            {
                circleMat = Resources.Load<Material>(CircleMaterialPath);
                shockMat = Resources.Load<Material>(ShockwaveMaterialPath);
                flashMat = Resources.Load<Material>(FlashMaterialPath);
                loaded = true;
            }
            // "Enfriar" (fuego azul): el circulo, la onda y el destello tambien salen frios.
            Color tint = cool ? CoolTint : ElementTint(look);
            Quaternion flat = Quaternion.LookRotation(frame.Normal);
            Vector3 onSeal = frame.Origin + frame.Normal * Lift;

            if (circleMat != null)
            {
                var ps = MakeSystem("CastCircle", parent, onSeal, flat, circleMat);
                var main = ps.main;
                main.startLifetime = chargeSeconds + strikeSeconds + CircleLinger;
                main.startSize = scale * CircleSize;
                main.startColor = tint;
                main.startRotation = Random.Range(0f, Mathf.PI * 2f);
                var burst = ps.emission;
                burst.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
                var size = ps.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.55f), new Keyframe(0.35f, 1f), new Keyframe(1f, 1.08f)));
                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.z = CircleSpinDegrees * Mathf.Deg2Rad;
                Fade(ps, 0.12f, 0.6f);
                ps.Play();
            }

            if (shockMat != null)
            {
                var ps = MakeSystem("CastShockwave", parent, onSeal + frame.Normal * Lift, flat, shockMat);
                var main = ps.main;
                main.startDelay = chargeSeconds;
                main.startLifetime = ShockwaveLife;
                main.startSize = scale * ShockwaveStart;
                main.startColor = tint;
                var burst = ps.emission;
                burst.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
                var size = ps.sizeOverLifetime;
                size.enabled = true;
                float grow = ShockwaveEnd / ShockwaveStart;
                size.size = new ParticleSystem.MinMaxCurve(grow, new AnimationCurve(
                    new Keyframe(0f, 1f / grow, 0f, 4f), new Keyframe(1f, 1f)));
                Fade(ps, 0.02f, 0.25f);
                ps.Play();
            }

            if (flashMat != null)
            {
                var ps = MakeSystem("CastFlash", parent, frame.Origin + frame.Normal * (scale * 0.35f), Quaternion.identity, flashMat);
                var main = ps.main;
                main.startDelay = chargeSeconds;
                main.startLifetime = FlashLife;
                main.startSize = scale * FlashSize;
                main.startColor = Color.Lerp(tint, Color.white, 0.35f);
                main.startRotation = Random.Range(0f, Mathf.PI * 2f);
                var burst = ps.emission;
                burst.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
                ps.GetComponent<ParticleSystemRenderer>().alignment = ParticleSystemRenderSpace.View;
                ps.Play();
            }
        }

        private const string LightOrbMaterialPath = "VFX/LightOrb";
        private static Material lightOrbMat;
        private static readonly Color OrbColor = new Color(1f, 0.55f, 0.15f, 1f);

        /// <summary>
        /// Luz quieta (hechizo de luz sin chorro): un orbe brillante como un sol chico que flota sobre el sello mientras dura
        /// el hechizo. Nace con la carga, late despacio (tamanio), se mece apenas (ruido lento en espacio local, queda
        /// anclado) y se apaga con la liberacion. Arte: Resources/VFX/LightOrb (vfx_glow_soft, aditivo).
        /// </summary>
        public static void CreateLightOrb(Transform parent, SealFrame frame, ElementLook look, float scale, float lifetime, float delay)
        {
            if (lightOrbMat == null) lightOrbMat = Resources.Load<Material>(LightOrbMaterialPath);
            if (lightOrbMat == null) return;
            var ps = MakeSystem("LightOrb", parent, frame.Origin + frame.Normal * (scale * 1.1f), Quaternion.identity, lightOrbMat);
            var main = ps.main;
            main.startDelay = delay;
            main.startLifetime = lifetime;
            main.startSize = scale * 1.7f;
            // Sol chico: halo naranja; el nucleo amarillo brillante lo pone el material (_RimColor en lo mas claro del dibujo).
            main.startColor = OrbColor;
            var burst = ps.emission;
            burst.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            // Crece al encenderse y late suave (un "respiro" por segundo aprox.).
            var pulse = new AnimationCurve(new Keyframe(0f, 0.2f), new Keyframe(0.08f, 1.05f));
            int beats = Mathf.Max(2, Mathf.RoundToInt(lifetime));
            for (int i = 1; i <= beats; i++)
                pulse.AddKey(new Keyframe(0.08f + 0.9f * i / beats, i % 2 == 0 ? 1.05f : 0.9f));
            size.size = new ParticleSystem.MinMaxCurve(1f, pulse);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.04f * scale; // se mece apenas: casi quieto sobre el papel
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.1f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = 0.12f;
            Fade(ps, 0.06f, 0.88f);
            ps.GetComponent<ParticleSystemRenderer>().alignment = ParticleSystemRenderSpace.View;
            ps.Play();
        }

        /// <summary>Color del elemento: el principio del gradiente del look (lo mas brillante), opaco.</summary>
        private static Color ElementTint(ElementLook look)
        {
            Color c = look != null && look.color != null ? look.color.Evaluate(0.15f) : Color.white;
            c.a = 1f;
            return c;
        }

        /// <summary>
        /// Un sistema de una sola particula quieta (espacio local: queda pegada al sello). Billboard alineado al transform:
        /// la lamina queda acostada en el plano del sello (su frente mira por la normal).
        /// </summary>
        private static ParticleSystem MakeSystem(string name, Transform parent, Vector3 position, Quaternion rotation, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.maxParticles = 1;
            main.startSpeed = 0f;
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.Local;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ElementVfx.ConfigureFlipbook(ps, material);
            return ps;
        }

        private static void Fade(ParticleSystem ps, float inEnd, float outStart)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, inEnd), new GradientAlphaKey(1f, outStart), new GradientAlphaKey(0f, 1f) });
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(g);
        }
    }
}
