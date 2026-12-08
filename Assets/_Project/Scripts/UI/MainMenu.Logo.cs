using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using SpellSimulator.Player;

namespace SpellSimulator.UI
{
    /// <summary>
    /// Logo y selector del menu principal (arte del equipo):
    /// - Logo "Glyph Atelier": el circulo magico gira lento detras del titulo. UI Toolkit no tiene mascaras de imagen, asi
    ///   que el circulo se dibuja girado en una RenderTexture (shader LogoCircle) y se borra donde la mascara del titulo es
    ///   opaca: las lineas no pasan por detras de las letras. 30 Hz, sin GC.
    /// - Selector: la flechita dorada (selector.png) a la derecha del boton con foco (mouse o teclado); rebota suave de
    ///   izquierda a derecha y se desliza al cambiar de boton. Al presionar brilla y se aprieta contra el boton, y la gema
    ///   del boton se enciende (gem1_active).
    /// - Plan estetico 5: el logo es mas chico (.mm--fx en MainMenu.uss), late suave (MenuFxMath.LogoPulse) y en PC sigue al
    ///   mouse con parallax (el logo mas que las motas de la interfaz); en VR no hay parallax y se actualiza a 30 Hz.
    /// </summary>
    public partial class MainMenu
    {
        private const string LogoCirclePath = "UI/logo_circle";
        private const string LogoMaskPath = "UI/logo_circle_mask2";
        private const string LogoShaderName = "Hidden/SpellSimulator/LogoCircle";
        /// <summary>Grados por segundo: una vuelta por minuto, lento para no distraer.</summary>
        private const float LogoSpinSpeed = 6f;
        private const float LogoUpdateInterval = 1f / 30f;

        private const float SelectorGap = 14f;
        private const float SelectorBounce = 5f;
        private const float SelectorBounceSpeed = 4.2f;
        /// <summary>Que tan rapido la flechita alcanza el boton nuevo (mas alto = mas rapido).</summary>
        private const float SelectorFollow = 16f;
        private const float PressSeconds = 0.28f;
        private const float PressPush = 7f;

        private VisualElement logoCircle, selector, selectorTrack, logoArt;
        private Vector2 logoParallax;
        private float lastLogoFx = -1f;
        private RenderTexture logoTarget;
        private Material logoMaterial;
        private Texture2D logoCircleTex;
        private float logoAngle, lastLogoUpdate = -1f;

        private float selectorY = -1f, lastSelectorUpdate = -1f, pressedUntil = -1f;
        private Button pressedButton;

        private static readonly int AngleId = Shader.PropertyToID("_Angle");
        private static readonly int AspectId = Shader.PropertyToID("_Aspect");
        private static readonly int MaskId = Shader.PropertyToID("_MaskTex");
        private static readonly int MaskScaleId = Shader.PropertyToID("_MaskScale");

        private void BindLogo(Button[] buttons)
        {
            logoCircle = menu.Q("logo-circle");
            logoArt = menu.Q(className: "mm-logo-art");
            selector = menu.Q("selector");
            selectorTrack = menu.Q("buttons");
            for (int i = 0; i < buttons.Length; i++)
            {
                Button b = buttons[i];
                b.RegisterCallback<PointerDownEvent>(_ => Press(b), TrickleDown.TrickleDown);
            }

            logoCircleTex = Resources.Load<Texture2D>(LogoCirclePath);
            var mask = Resources.Load<Texture2D>(LogoMaskPath);
            var shader = Shader.Find(LogoShaderName);
            if (logoCircle == null || logoCircleTex == null || mask == null || shader == null) return;
            logoMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            logoMaterial.SetTexture(MaskId, mask);
            // La mascara puede venir recortada: se centra sobre el circulo escalandola a su tamaño real en pixeles.
            logoMaterial.SetVector(MaskScaleId, new Vector4(logoCircleTex.width / (float)mask.width, logoCircleTex.height / (float)mask.height, 0f, 0f));
            logoMaterial.SetFloat(AspectId, logoCircleTex.width / (float)logoCircleTex.height);
            logoTarget = new RenderTexture(logoCircleTex.width, logoCircleTex.height, 0, RenderTextureFormat.ARGB32)
            {
                name = "MenuLogoCircle",
                useMipMap = false,
            };
            logoTarget.Create();
            logoCircle.style.backgroundImage = Background.FromRenderTexture(logoTarget);
            DrawLogo();
        }

        private void ReleaseLogo()
        {
            if (logoTarget != null) { logoTarget.Release(); Destroy(logoTarget); logoTarget = null; }
            if (logoMaterial != null) { Destroy(logoMaterial); logoMaterial = null; }
        }

        /// <summary>Gira el circulo y mueve la flechita (solo con el menu en pantalla).</summary>
        private void TickLogo(float now)
        {
            bool logoTick = false;
            if (logoTarget != null && now - lastLogoUpdate >= LogoUpdateInterval)
            {
                float dt = lastLogoUpdate < 0f ? 0f : now - lastLogoUpdate;
                lastLogoUpdate = now;
                logoAngle = Mathf.Repeat(logoAngle + LogoSpinSpeed * dt, 360f);
                DrawLogo();
                logoTick = true;
            }
            // En VR el panel es una RenderTexture: el pulso va al ritmo del circulo (30 Hz) para no repintarla de mas.
            if (logoTick || !PlatformDetector.IsVR) TickLogoFx(now);
            TickSelector(now);
        }

        /// <summary>Pulso y parallax del logo (sin GC: Scale y Translate son structs).</summary>
        private void TickLogoFx(float now)
        {
            if (logoArt == null || !fxEnabled) return;
            float dt = lastLogoFx < 0f ? 0f : Mathf.Min(now - lastLogoFx, 0.1f);
            lastLogoFx = now;
            float s = MenuFxMath.LogoPulse(now);
            logoArt.style.scale = new Scale(new Vector3(s, s, 1f));
            Vector2 target = Vector2.zero;
            Mouse mouse = Mouse.current;
            if (LogoParallax && mouse != null && Screen.width > 0 && Screen.height > 0)
            {
                Vector2 m = mouse.position.ReadValue();
                target = MenuFxMath.Parallax(new Vector2(m.x / Screen.width, 1f - m.y / Screen.height), true);
            }
            logoParallax = MenuFxMath.Follow(logoParallax, target, dt);
            logoArt.style.translate = new Translate(logoParallax.x * MenuFxMath.ParallaxLogoPx, logoParallax.y * MenuFxMath.ParallaxLogoPx);
            if (motesBox != null)
                motesBox.style.translate = new Translate(logoParallax.x * MenuFxMath.ParallaxMotesPx, logoParallax.y * MenuFxMath.ParallaxMotesPx);
        }

        /// <summary>Logo quieto y centrado (efectos apagados).</summary>
        private void ResetLogoFx()
        {
            logoParallax = Vector2.zero;
            lastLogoFx = -1f;
            if (logoArt != null)
            {
                logoArt.style.scale = StyleKeyword.Null;
                logoArt.style.translate = StyleKeyword.Null;
            }
            if (motesBox != null) motesBox.style.translate = StyleKeyword.Null;
        }

        private void DrawLogo()
        {
            if (logoTarget == null || !logoTarget.IsCreated()) return;
            logoMaterial.SetFloat(AngleId, logoAngle * Mathf.Deg2Rad);
            Graphics.Blit(logoCircleTex, logoTarget, logoMaterial);
            logoCircle.MarkDirtyRepaint();
        }

        private void TickSelector(float now)
        {
            if (selector == null) return;
            float dt = lastSelectorUpdate < 0f ? 0f : Mathf.Min(now - lastSelectorUpdate, 0.1f);
            lastSelectorUpdate = now;
            bool pressing = now < pressedUntil;
            Button target = pressing && pressedButton != null ? pressedButton : Focused();
            if (pressedButton != null && !pressing)
            {
                pressedButton.RemoveFromClassList("mm-button--pressed");
                selector.RemoveFromClassList("mm-selector--pressed");
                pressedButton = null;
            }
            if (target == null || !target.enabledSelf)
            {
                selector.style.opacity = 0f;
                return;
            }
            Rect r = target.layout;
            if (float.IsNaN(r.height) || r.height <= 0f) return;
            float h = selector.resolvedStyle.height;
            if (float.IsNaN(h)) h = 0f;
            float targetY = r.center.y - h * 0.5f;
            // Primera vez (o al volver a aparecer) se pone directo; despues se desliza.
            if (selectorY < 0f || selector.resolvedStyle.opacity < 0.01f) selectorY = targetY;
            else selectorY = Mathf.Lerp(selectorY, targetY, 1f - Mathf.Exp(-SelectorFollow * dt));
            // Rebote suave hacia la derecha y vuelta; al presionar se aprieta contra el boton.
            float bounce = pressing ? -PressPush : Mathf.Abs(Mathf.Sin(now * SelectorBounceSpeed)) * SelectorBounce;
            selector.style.translate = new Translate(r.xMax + SelectorGap + bounce, selectorY);
            selector.style.opacity = 1f;
        }

        /// <summary>Al volver al menu: sin boton apretado y la flechita aparece directo en su lugar.</summary>
        private void ResetSelector()
        {
            if (pressedButton != null) pressedButton.RemoveFromClassList("mm-button--pressed");
            pressedButton = null;
            pressedUntil = -1f;
            selectorY = -1f;
            lastSelectorUpdate = -1f;
            selector?.RemoveFromClassList("mm-selector--pressed");
        }

        /// <summary>Efecto de presionar: la gema del boton se enciende y la flechita brilla y se aprieta.</summary>
        private void Press(Button b)
        {
            if (b == null || !b.enabledSelf || state != State.Menu) return;
            if (pressedButton != null && pressedButton != b) pressedButton.RemoveFromClassList("mm-button--pressed");
            pressedButton = b;
            b.AddToClassList("mm-button--pressed");
            selector?.AddToClassList("mm-selector--pressed");
            pressedUntil = Time.unscaledTime + PressSeconds;
            // Apretar suena; Sandbox con el tutorial ya elegido suena al confirmar (tinta), no dos veces.
            if (b != sandbox || !tutorialAsked) PlayUi(SoundSelect);
        }
    }
}
