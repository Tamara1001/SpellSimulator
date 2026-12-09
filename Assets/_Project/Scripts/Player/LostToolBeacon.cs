using UnityEngine;
using SpellSimulator.Rendering;

namespace SpellSimulator.Player
{
    /// <summary>
    /// controles22 (Tamara, build 8: «las herramientas desaparecen»): una herramienta soltada que queda quieta en el mundo late unos
    /// segundos con su contorno (el de <see cref="OutlineHighlight"/>, mas ancho y claro) y un brillo suave que se ve A TRAVES de lo
    /// que la tape (shader <c>SpellSimulator/LostGlow</c>, ZTest Always). Mientras cae, <see cref="SlowFall"/> deja motas con
    /// <see cref="EmitMote"/> (luz24: motas de luz con halo, destello y parpadeo, y chispitas, de <see cref="LightMotes"/>). Se apaga solo al pasar <see cref="LostBeaconMath.Seconds"/> o si se la vuelve a agarrar.
    /// Sin allocations por cuadro: el quad, el material y el sistema de motas se crean una vez.
    /// </summary>
    public sealed class LostToolBeacon : MonoBehaviour
    {
        public const string ShaderName = "SpellSimulator/LostGlow";
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int ZTestId = Shader.PropertyToID("_ZTest");
        private static readonly Color GlowColor = new Color(1f, 0.86f, 0.5f, 1f);
        private static readonly Color PulseColor = new Color(1f, 0.95f, 0.75f, 1f);

        private static Material glowMaterial, moteMaterial, sparkMaterial;
        private static Mesh quad;
        private static ParticleSystem motes, sparks;
        private static MaterialPropertyBlock block;

        private OutlineHighlight outline;
        private float baseWidth;
        private Color baseColor;
        private bool createdOutline;
        private Transform glow;
        private MeshRenderer glowRenderer;
        private Rigidbody body;
        private float shownAt;

        /// <summary>Esta latiendo ahora (para el harness).</summary>
        public bool Showing => enabled && glow != null && glow.gameObject.activeSelf;

        /// <summary>Empieza a latir (o vuelve a empezar).</summary>
        public void Show()
        {
            if (!EnsureShared()) return;
            TryGetComponent(out body);
            if (outline == null)
            {
                outline = GetComponent<OutlineHighlight>();
                if (outline == null)
                {
                    outline = OutlineHighlight.Mark(gameObject, OutlineHighlight.ToolWidth, new Color(0.85f, 0.72f, 0.55f, 1f));
                    createdOutline = true;
                }
                if (outline != null) { baseWidth = outline.width; baseColor = outline.color; }
            }
            if (outline != null) outline.SetVisible(true);
            if (glow == null)
            {
                // Suelto (sin padre): asi el contorno de apuntado, el cinturon y la mano no lo ven como una pieza de la herramienta.
                var go = new GameObject("BrilloHerramientaPerdida");
                go.AddComponent<MeshFilter>().sharedMesh = quad;
                glowRenderer = go.AddComponent<MeshRenderer>();
                glowRenderer.sharedMaterial = glowMaterial;
                glowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                glowRenderer.receiveShadows = false;
                glow = go.transform;
            }
            glow.gameObject.SetActive(true);
            shownAt = Time.time;
            enabled = true;
        }

        /// <summary>Deja de latir y devuelve el contorno a como estaba.</summary>
        public void Stop()
        {
            if (glow != null) glow.gameObject.SetActive(false);
            if (outline != null)
            {
                outline.SetStyle(baseWidth, baseColor);
                if (createdOutline) outline.SetVisible(false);
            }
            enabled = false;
        }

        private void LateUpdate()
        {
            float t = Time.time - shownAt;
            bool caught = body != null && body.isKinematic || transform.parent != null;
            if (caught || !LostBeaconMath.Active(t)) { Stop(); return; }
            float pulse = LostBeaconMath.Pulse(t);
            float fade = LostBeaconMath.Fade(t);
            if (outline != null)
                outline.SetStyle(Mathf.Lerp(baseWidth, LostBeaconMath.MaxWidth, pulse * fade), Color.Lerp(baseColor, PulseColor, fade));

            Camera cam = Camera.main;
            if (glow == null || cam == null) return;
            Vector3 center = body != null ? body.worldCenterOfMass : transform.position;
            glow.SetPositionAndRotation(center, Quaternion.LookRotation(center - cam.transform.position, Vector3.up));
            float size = Mathf.Lerp(LostBeaconMath.MinGlow, LostBeaconMath.MaxGlow, pulse);
            glow.localScale = new Vector3(size, size, size);
            Color c = GlowColor;
            c.a = LostBeaconMath.GlowAlpha * fade * (0.6f + 0.4f * pulse);
            block.SetColor(ColorId, c);
            glowRenderer.SetPropertyBlock(block);
        }

        private void OnDisable()
        {
            if (glow != null) glow.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (glow != null) Destroy(glow.gameObject);
        }

        /// <summary>
        /// Una mota del rastro de la herramienta que cae (sube un poco, respira y se apaga amarillando) y, a veces, una chispita que
        /// sale rapida hacia un costado. Tamaños y vidas variados para que el rastro no se vea como una fila de puntos iguales.
        /// </summary>
        public static void EmitMote(Vector3 at, Vector3 velocity)
        {
            if (!EnsureShared() || motes == null) return;
            var p = new ParticleSystem.EmitParams
            {
                applyShapeToPosition = false,
                position = at + Random.insideUnitSphere * 0.03f,
                velocity = velocity * 0.1f + Vector3.up * 0.1f + Random.insideUnitSphere * 0.05f,
                startSize = Random.value < 0.25f ? Random.Range(0.045f, 0.06f) : Random.Range(0.018f, 0.032f),
                startLifetime = Random.Range(0.9f, 1.6f),
                startColor = Color.white,
            };
            motes.Emit(p, 1);
            if (sparks == null || Random.value > LightMoteRules.SparkChance) return;
            var s = new ParticleSystem.EmitParams
            {
                applyShapeToPosition = false,
                position = at + Random.insideUnitSphere * 0.02f,
                velocity = velocity * 0.15f + Random.onUnitSphere * Random.Range(0.25f, 0.5f) + Vector3.up * 0.1f,
                startSize = Random.Range(0.008f, 0.014f),
                startLifetime = Random.Range(0.35f, 0.6f),
                startColor = Color.white,
            };
            sparks.Emit(s, 1);
        }

        private static bool EnsureShared()
        {
            if (glowMaterial != null) return true;
            Shader shader = Shader.Find(ShaderName);
            if (shader == null) return false;
            glowMaterial = new Material(shader) { name = "LostGlow (runtime)", hideFlags = HideFlags.DontSave };
            glowMaterial.SetFloat(ZTestId, (float)UnityEngine.Rendering.CompareFunction.Always);
            glowMaterial.SetColor(ColorId, GlowColor);
            block = new MaterialPropertyBlock();
            quad = BuildQuad();
            // luz24: motas con la forma de luz de SpellParticle (nucleo, halo y destello que parpadea). Si ese shader no estuviera en
            // la build, quedan las motas de disco de LostGlow de antes.
            moteMaterial = LightMotes.CreateMaterial("LostMotes (runtime)", 1.6f);
            sparkMaterial = LightMotes.CreateMaterial("LostSparks (runtime)", 2.2f);
            if (moteMaterial == null)
            {
                moteMaterial = new Material(shader) { name = "LostMotes (runtime)", hideFlags = HideFlags.DontSave };
                moteMaterial.SetFloat(ZTestId, (float)UnityEngine.Rendering.CompareFunction.LessEqual);
                moteMaterial.SetColor(ColorId, GlowColor);
            }
            motes = LightMotes.Build("MotasHerramientaPerdida", moteMaterial, LightMoteRules.TrailMotes, false);
            if (sparkMaterial != null) sparks = LightMotes.Build("ChispasHerramientaPerdida", sparkMaterial, LightMoteRules.TrailSparks, true);
            return true;
        }

        private static Mesh BuildQuad()
        {
            var m = new Mesh { name = "LostGlowQuad", hideFlags = HideFlags.DontSave };
            m.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
            m.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            m.RecalculateBounds();
            m.bounds = new Bounds(Vector3.zero, Vector3.one);
            return m;
        }
    }

    /// <summary>Tiempos y pulso de la marca de herramienta perdida (puro, con test EditMode).</summary>
    public static class LostBeaconMath
    {
        /// <summary>Cuanto late (s) y en cuantos (s) del final se apaga.</summary>
        public const float Seconds = 6f, FadeOut = 1.5f;
        /// <summary>Latidos por segundo.</summary>
        public const float Rate = 1.2f;
        /// <summary>Ancho maximo del contorno (m) y tamaño del brillo (m).</summary>
        public const float MaxWidth = 0.006f, MinGlow = 0.12f, MaxGlow = 0.2f, GlowAlpha = 0.55f;

        public static bool Active(float t) => t >= 0f && t < Seconds;

        /// <summary>0..1, suave (seno).</summary>
        public static float Pulse(float t) => 0.5f + 0.5f * Mathf.Sin(t * Rate * 2f * Mathf.PI);

        /// <summary>1 hasta los ultimos <see cref="FadeOut"/> s, despues baja a 0.</summary>
        public static float Fade(float t) => Mathf.Clamp01((Seconds - t) / FadeOut);
    }
}
