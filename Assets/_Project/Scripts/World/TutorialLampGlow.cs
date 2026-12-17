using UnityEngine;
using SpellSimulator.Audio;

namespace SpellSimulator.World
{
    /// <summary>audio21: el sonido de un farol que se prende (tutorial, lección de runas, lámpara de la luz), con el pitch al azar del cue.</summary>
    public static class LampSound
    {
        public static void Play(Vector3 at, float volume = 1f)
        {
            AudioDirector director = AudioDirector.Instance;
            if (director != null) director.Play(TutorialLampGlow.CueId, at, volume);
        }
    }

    /// <summary>
    /// Luz de un farol del tutorial (solo malla emisiva, sin luces reales: presupuesto de Quest). Al encenderse suena un campanilla corta
    /// y la llama hace un pulso (crece y se asienta). Sin allocations: solo escala el transform un par de decimas de segundo.
    /// luz24: si la luz es el vidrio de un farol (shader SpellSimulator/LanternGlass), en vez del pulso desde grande la luz LLENA la
    /// esfera: nace chica en el centro, crece un poco de mas y se asienta (<see cref="FillScale"/>).
    /// </summary>
    public class TutorialLampGlow : MonoBehaviour
    {
        public const string CueId = "lamp_lit";   // audio21: el sonido de farol del equipo (antes seal_prepared)
        private const float Duration = 0.75f, PeakScale = 2.0f, Volume = 0.9f;

        /// <summary>Pulso 0..1 -> multiplicador de escala: arranca en el pico y baja con curva suave hasta 1 (lo fija un test).</summary>
        public static float PulseScale(float t01)
        {
            float k = 1f - Mathf.Clamp01(t01);
            return 1f + (PeakScale - 1f) * k * k;
        }

        /// <summary>Llenado del farol 0..1 -> multiplicador de escala: de <see cref="FillStart"/> crece hasta pasarse un poco y vuelve a 1.</summary>
        public static float FillScale(float t01)
        {
            float t = Mathf.Clamp01(t01);
            if (t < FillPeakAt)
            {
                float k = 1f - t / FillPeakAt;
                return Mathf.Lerp(FillStart, FillPeak, 1f - k * k);
            }
            return Mathf.Lerp(FillPeak, 1f, (t - FillPeakAt) / (1f - FillPeakAt));
        }

        public const float FillStart = 0.35f, FillPeak = 1.08f, FillPeakAt = 0.7f;
        private const string GlassShader = "SpellSimulator/LanternGlass";

        private Vector3 baseScale = Vector3.one;
        private bool captured, playing, fills;
        private float t;
        // auditoria-quickwins (#5): el pulso corre colgado del cuadro de FrameBudget solo mientras dura (antes, un Update vivo en los
        // ~34 faroles encendidos para siempre). No se usa enabled: el pulso lo dispara OnEnable cuando el farol se prende.
        private System.Action tick;
        private bool ticking;

        private void OnEnable()
        {
            if (!captured)
            {
                baseScale = transform.localScale;
                captured = true;
                if (TryGetComponent(out Renderer r))
                    foreach (Material m in r.sharedMaterials)
                        if (m != null && m.shader != null && m.shader.name == GlassShader) fills = true;
            }
            t = 0f;
            playing = true;
            transform.localScale = baseScale * Scale(0f);
            LampSound.Play(transform.position, Volume);
            StartTick();
        }

        private void StartTick()
        {
            if (ticking || !Application.isPlaying) return;
            tick ??= Tick;
            Rendering.FrameBudget.Ensure();
            Rendering.FrameBudget.FrameStarted += tick;
            ticking = true;
        }

        private void StopTick()
        {
            if (!ticking) return;
            Rendering.FrameBudget.FrameStarted -= tick;
            ticking = false;
        }

        private void OnDisable()
        {
            playing = false;
            StopTick();
            if (captured) transform.localScale = baseScale;
        }

        private void Tick()
        {
            if (!playing || this == null) { StopTick(); return; }
            t += Time.deltaTime;
            bool end = t >= Duration;
            transform.localScale = baseScale * Scale(end ? 1f : t / Duration);
            if (end) { playing = false; StopTick(); }
        }

        private float Scale(float t01) => fills ? FillScale(t01) : PulseScale(t01);
    }
}
