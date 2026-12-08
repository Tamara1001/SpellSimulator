using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using SpellSimulator.Audio;
using SpellSimulator.Player;

namespace SpellSimulator.UI
{
    /// <summary>
    /// Efectos del menu principal (plan estetico, puntos 6 a 8; el 5, logo, esta en MainMenu.Logo):
    /// - Motas en el mundo: un ParticleSystem de chispas doradas y violetas delante de la camara, solo con el menu en pantalla
    ///   (arte Resources/VFX/LightOrb). En Quest son menos y mas chicas, alrededor de la cabeza.
    /// - Volumen URP solo para el menu (PC): vinieta violeta, color calido y desenfoque del fondo lejano, con fundido. En Quest no
    ///   se crea: el post-proceso esta apagado ahi (GraphicsQualityApplier) y una pasada a pantalla completa por ojo cuesta.
    /// - Tinta al pasar a jugar: la mancha (InkWipe) tapa la pantalla, recien ahi se entra al juego y despues se retira.
    /// - Sonidos de la interfaz (Kenney, por AudioDirector): pasar por un boton, apretar, confirmar y volver.
    /// <see cref="FxEnabled"/> los apaga todos juntos (y devuelve el logo grande): sirve para las capturas de antes y despues.
    /// </summary>
    public partial class MainMenu
    {
        private const string FxClass = "mm--fx";
        private const string MoteMaterialPath = "VFX/LightOrb";
        private const int MotesPc = 70;
        private const int MotesVr = 36;
        private const float VolumeFadeSeconds = 0.6f;

        private const string SoundHover = "ui_hover";
        private const string SoundSelect = "ui_select";
        private const string SoundConfirm = "ui_confirm";
        private const string SoundBack = "ui_back";
        /// <summary>Sin el cue ui_hover (biblioteca sin regenerar) se usa ui_select, mas bajo.</summary>
        private const float HoverFallbackVolume = 0.45f;

        private bool fxEnabled = true;
        private ParticleSystem worldMotes;
        private Camera fxCamera;
        private Volume menuVolume;
        private VolumeProfile menuProfile;
        private float volumeWeight;
        private InkWipe ink;
        private Action inkEnter;
        private float inkCoverStart = -1f, inkRecedeStart = -1f;
        private float soundQuietUntil;

        /// <summary>Efectos del plan estetico prendidos (por defecto). Apagados: el menu como antes, para comparar.</summary>
        public bool FxEnabled
        {
            get => fxEnabled;
            set
            {
                if (fxEnabled == value) return;
                fxEnabled = value;
                if (menu != null)
                {
                    if (value) menu.AddToClassList(FxClass); else menu.RemoveFromClassList(FxClass);
                }
                if (value) return;
                if (worldMotes != null) worldMotes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                volumeWeight = 0f;
                if (menuVolume != null) { menuVolume.weight = 0f; menuVolume.enabled = false; }
                ResetLogoFx();
            }
        }

        /// <summary>El logo sigue al mouse (no en VR).</summary>
        public bool LogoParallax => fxEnabled && !PlatformDetector.IsVR;

        /// <summary>Las motas del mundo estan saliendo (para el harness).</summary>
        public bool WorldMotesPlaying => worldMotes != null && worldMotes.isPlaying;

        /// <summary>Peso actual del volumen del menu (0 sin volumen: VR o efectos apagados).</summary>
        public float MenuVolumeWeight => menuVolume != null && menuVolume.enabled ? menuVolume.weight : 0f;

        /// <summary>Hay volumen del menu (solo PC).</summary>
        public bool HasMenuVolume => menuVolume != null;

        /// <summary>La tinta esta tapando la pantalla (todavia no se entro al juego).</summary>
        public bool InkCovering => inkEnter != null;

        /// <summary>La mancha de tinta (para el harness).</summary>
        public VisualElement Ink => ink;

        /// <summary>Ultimo sonido de la interfaz que sono (para el harness).</summary>
        public string LastUiSound { get; private set; }

        private void BindFx()
        {
            ink = new InkWipe();
            menu.Add(ink);
            if (fxEnabled) menu.AddToClassList(FxClass);
            for (int i = 0; i < order.Count; i++) RegisterHoverSound(order[i]);
            RegisterHoverSound(creditsBack);
        }

        private void RegisterHoverSound(Button b)
        {
            if (b == null) return;
            // Al pasar el mouse o el puntero de VR (el foco programatico al abrir o cerrar hojas no suena; las flechas llaman a HoverSound).
            b.RegisterCallback<PointerEnterEvent>(_ => HoverSound());
        }

        private void HoverSound()
        {
            // Recien abierto el menu, el mouse que ya estaba encima de un boton no suena.
            if (state == State.Playing || Time.unscaledTime < soundQuietUntil || InkCovering) return;
            PlayUi(SoundHover, SoundSelect, HoverFallbackVolume);
        }

        private void ReleaseFx()
        {
            if (menuProfile != null) { Destroy(menuProfile); menuProfile = null; }
        }

        /// <summary>Al mostrar el menu: sin tinta de una entrada anterior, foco inicial callado y efectos listos.</summary>
        private void ShowFx()
        {
            HideInk();
            soundQuietUntil = Time.unscaledTime + 0.4f;
            if (!fxEnabled) return;
            if (worldMotes == null) CreateWorldMotes();
            if (menuVolume == null && !PlatformDetector.IsVR) CreateMenuVolume();
        }

        /// <summary>Por cuadro, en cualquier estado: la tinta, el fundido del volumen y prender o apagar las motas.</summary>
        private void TickFx(float now)
        {
            TickInk(now);
            bool wanted = fxEnabled && state != State.Playing && state != State.Info;
            if (menuVolume != null)
            {
                volumeWeight = Mathf.MoveTowards(volumeWeight, wanted ? 1f : 0f, Time.unscaledDeltaTime / VolumeFadeSeconds);
                menuVolume.weight = volumeWeight;
                bool on = volumeWeight > 0.001f;
                if (menuVolume.enabled != on) menuVolume.enabled = on;
            }
            if (worldMotes != null)
            {
                if (wanted && !worldMotes.isPlaying) worldMotes.Play(true);
                else if (!wanted && worldMotes.isPlaying) worldMotes.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        // ---------------------------------------------------------------- motas del mundo

        private void CreateWorldMotes()
        {
            var material = Resources.Load<Material>(MoteMaterialPath);
            if (material == null) return;
            bool vr = PlatformDetector.IsVR;
            var go = new GameObject("MenuMotes");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.prewarm = true;
            main.duration = 8f;
            main.maxParticles = vr ? MotesVr : MotesPc;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, vr ? 0.06f : 0.15f);
            main.startSize = vr ? new ParticleSystem.MinMaxCurve(0.012f, 0.03f) : new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.84f, 0.55f, 0.75f), new Color(0.82f, 0.7f, 1f, 0.6f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = vr ? -0.002f : -0.01f; // suben despacio, como polvo con luz
            main.useUnscaledTime = true;

            var emission = ps.emission;
            emission.rateOverTime = main.maxParticles / 7f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = vr ? 1.4f : 4.5f;
            shape.radiusThickness = 1f;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = vr ? 0.03f : 0.25f;
            noise.frequency = 0.3f;
            noise.scrollSpeed = 0.15f;
            noise.quality = ParticleSystemNoiseQuality.Low;

            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(fade);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Output.ElementVfx.ConfigureFlipbook(ps, material);
            worldMotes = ps;
            PlaceWorldMotes();
        }

        /// <summary>El emisor va delante de la camara (la de la orbita en PC, la cabeza en VR); las motas quedan en el mundo.</summary>
        private void PlaceWorldMotes()
        {
            if (worldMotes == null || !worldMotes.isEmitting) return;
            if (fxCamera == null) fxCamera = cam != null ? cam : Camera.main;
            if (fxCamera == null) return;
            Transform t = fxCamera.transform;
            worldMotes.transform.position = t.position + t.forward * (PlatformDetector.IsVR ? 1.6f : 4.5f);
        }

        // ---------------------------------------------------------------- volumen del menu (PC)

        private void CreateMenuVolume()
        {
            var go = new GameObject("MenuVolume");
            go.transform.SetParent(transform, false);
            menuProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            menuProfile.name = "MenuVolume";
            menuProfile.hideFlags = HideFlags.HideAndDontSave;

            Vignette vignette = menuProfile.Add<Vignette>(true);
            vignette.intensity.Override(0.34f);
            vignette.smoothness.Override(0.5f);
            vignette.color.Override(new Color(0.09f, 0.04f, 0.13f));

            ColorAdjustments color = menuProfile.Add<ColorAdjustments>(true);
            color.saturation.Override(8f);
            color.contrast.Override(6f);
            color.colorFilter.Override(new Color(1f, 0.96f, 0.9f));

            // La torre (orbita a 34 m) queda nitida; las montanas y el lago lejos se desenfocan.
            DepthOfField dof = menuProfile.Add<DepthOfField>(true);
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(40f);
            dof.gaussianEnd.Override(140f);
            dof.gaussianMaxRadius.Override(0.8f);
            dof.highQualitySampling.Override(false);
            // WebGL: sin desenfoque de pantalla completa detrás del menú (perfil liviano; quedan la viñeta y el color).
            dof.active = !PlatformDetector.IsWebGL;

            menuVolume = go.AddComponent<Volume>();
            menuVolume.isGlobal = true;
            menuVolume.priority = 50f;
            menuVolume.weight = 0f;
            menuVolume.sharedProfile = menuProfile;
            menuVolume.enabled = false;
        }

        // ---------------------------------------------------------------- tinta al pasar a jugar

        /// <summary>
        /// La tinta tapa la pantalla y recien entonces corre <paramref name="enter"/> (entrar al juego); despues se retira.
        /// Mientras tapa no se puede apuntar ni apretar otro boton. Sin efectos o sin interfaz, entra directo. El harness y las
        /// entradas sin boton (red, Esc en la pausa) siguen llamando a EnterSandbox sin tinta.
        /// </summary>
        public void StartInk(Action enter)
        {
            if (enter == null || InkCovering) return;
            if (ink == null || !fxEnabled || state == State.Playing) { enter(); return; }
            inkEnter = enter;
            inkCoverStart = Time.unscaledTime;
            inkRecedeStart = -1f;
            ink.style.display = DisplayStyle.Flex;
            ink.pickingMode = PickingMode.Position; // tapa los botones: ni mouse ni puntero de VR llegan
            ink.BringToFront();
            ink.Progress = 0.001f;
            if (menu.focusController?.focusedElement is VisualElement f) f.Blur();
            PlayUi(SoundConfirm);
        }

        /// <summary>Termina de tapar ya y entra (al llegar la tinta, o desde el harness).</summary>
        public void CompleteInkNow()
        {
            if (inkEnter == null) return;
            Action enter = inkEnter;
            inkEnter = null;
            inkRecedeStart = Time.unscaledTime;
            ink.Progress = 1f;
            ink.pickingMode = PickingMode.Ignore;
            enter();
        }

        private void TickInk(float now)
        {
            if (ink == null) return;
            if (inkEnter != null)
            {
                float p = MenuFxMath.InkProgress(now, inkCoverStart, -1f);
                ink.Progress = p;
                if (p >= 1f) CompleteInkNow();
                return;
            }
            if (inkRecedeStart < 0f) return;
            float back = MenuFxMath.InkProgress(now, inkCoverStart, inkRecedeStart);
            ink.Progress = back;
            if (back <= 0f) HideInk();
        }

        private void HideInk()
        {
            inkEnter = null;
            inkRecedeStart = -1f;
            if (ink == null) return;
            ink.Progress = 0f;
            ink.pickingMode = PickingMode.Ignore;
            ink.style.display = DisplayStyle.None;
        }

        // ---------------------------------------------------------------- sonidos

        /// <summary>Sonido 2D de la interfaz; si la biblioteca no tiene el cue, prueba el de respaldo.</summary>
        private void PlayUi(string id, string fallback = null, float fallbackVolume = 1f)
        {
            if (!fxEnabled) return;
            AudioDirector director = AudioDirector.Instance;
            AudioLibrary library = director != null ? director.Library : null;
            if (library == null) return;
            float volume = 1f;
            if (library.Get(id) == null)
            {
                if (fallback == null || library.Get(fallback) == null) return;
                id = fallback;
                volume = fallbackVolume;
            }
            Camera c = Camera.main;
            director.Play(id, c != null ? c.transform.position : Vector3.zero, volume);
            LastUiSound = id;
        }

        /// <summary>Volver (cerrar una hoja o la pregunta del tutorial).</summary>
        private void BackSound() => PlayUi(SoundBack, SoundSelect);
    }
}
