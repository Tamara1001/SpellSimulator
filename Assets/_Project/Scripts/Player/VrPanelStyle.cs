using TMPro;
using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Estilo de los carteles 3D de texto (TMP) con la misma estética que la interfaz: el pergamino de los avisos del HUD
    /// (<c>parchment.png</c> / <c>parchment_warn.png</c> de SpellUI.uss, con su borde de 18 px estirado en 9 partes), tinta oscura y
    /// Nunito. Los sprites del HUD no se cargan por código, así que van copiados en <c>Resources/UI/</c> (si faltan, una placa crema
    /// lisa). Lo usan el cartelito de los botones (<see cref="VrActionToast"/>) y la pista junto a lo apuntado y los carteles de las
    /// manos (<see cref="VrWorldLabel"/>). Todo se crea una sola vez; cambiar el tamaño o la opacidad no aloca.
    /// </summary>
    public static class VrPanelStyle
    {
        /// <summary>Tinta del texto sobre el pergamino (--ink de SpellUI.uss).</summary>
        public static readonly Color Ink = new Color32(52, 34, 22, 255);
        /// <summary>Texto de «no se pudo» sobre el pergamino de aviso (como .notice--warn .notice-text).</summary>
        public static readonly Color WarnInk = new Color32(110, 40, 20, 255);
        /// <summary>Respaldo si no están las imágenes: crema del HUD (--cream).</summary>
        private static readonly Color FallbackCream = new Color32(246, 234, 206, 240);

        /// <summary>Borde del pergamino en píxeles (el de su importación en UI/Sprites: 18 px por lado).</summary>
        private const float BorderPixels = 18f;
        /// <summary>Metros que ocupa ese borde en el mundo (las esquinas doradas y el filete).</summary>
        public const float BorderMeters = 0.008f;
        /// <summary>Lado mínimo de la placa: dos bordes más un poco de papel.</summary>
        public const float MinSide = BorderMeters * 2f + 0.004f;

        private static bool loaded;
        private static Sprite parchment, parchmentWarn;
        private static bool fallback;
        private static Material material;
        private static TMP_FontAsset font;
        private static Material readable;

        /// <summary>Engrosado de la cara del SDF (avisos25: Nunito regular se veía muy fina en el Quest).</summary>
        public const float FaceDilate = 0.22f;
        /// <summary>Contorno suave del color de la tinta: engrosa el trazo y lo separa del pergamino sin verse «recortado».</summary>
        public const float OutlineWidth = 0.14f, OutlineAlpha = 0.55f;

        /// <summary>Nunito (la fuente de cuerpo de la interfaz). Null si no está: TMP usa la suya por defecto.</summary>
        public static TMP_FontAsset Font => font != null ? font : (font = Resources.Load<TMP_FontAsset>("Fonts/Nunito SDF"));

        /// <summary>Nombre de la fuente cargada (para el test: el asmdef de tests no referencia TMP). Null si no está.</summary>
        public static string FontName => Font != null ? Font.name : null;

        /// <summary>Aplica fuente y color de tinta a un texto 3D (se llama al crearlo).</summary>
        public static void StyleText(TextMeshPro label)
        {
            if (Font != null) label.font = Font;
            Material m = Readable;
            if (m != null) { label.fontSharedMaterial = m; label.extraPadding = true; }
            label.color = Ink;
            label.sortingOrder = 1; // por delante de la placa (sortingOrder 0)
        }

        /// <summary>
        /// Material compartido de los carteles 3D de VR (avisos25): copia del de Nunito con la cara engrosada y un contorno suave de la
        /// tinta. Uno solo para todos (cambiarle algo a un cartel no crea otro). Null si no está la fuente.
        /// </summary>
        public static Material Readable
        {
            get
            {
                if (readable != null || Font == null || Font.material == null) return readable;
                readable = new Material(Font.material) { name = "Nunito SDF VR legible" };
                readable.SetFloat(ShaderUtilities.ID_FaceDilate, FaceDilate);
                readable.SetFloat(ShaderUtilities.ID_OutlineWidth, OutlineWidth);
                readable.SetColor(ShaderUtilities.ID_OutlineColor, new Color(Ink.r, Ink.g, Ink.b, OutlineAlpha));
                readable.EnableKeyword(ShaderUtilities.Keyword_Outline);
                return readable;
            }
        }

        /// <summary>Crea la placa de pergamino como hijo de <paramref name="parent"/> (su tamaño lo pone <see cref="SetSize"/>).</summary>
        public static SpriteRenderer CreatePlate(Transform parent, string name)
        {
            Load();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var plate = go.AddComponent<SpriteRenderer>();
            if (material != null) plate.sharedMaterial = material;
            plate.drawMode = SpriteDrawMode.Sliced;
            plate.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            plate.receiveShadows = false;
            plate.sortingOrder = 0;
            SetWarn(plate, false);
            SetAlpha(plate, 1f);
            return plate;
        }

        /// <summary>Pergamino normal o el de aviso (borde ámbar, como los avisos de «no se puede» del HUD).</summary>
        public static void SetWarn(SpriteRenderer plate, bool warn)
        {
            if (plate == null) return;
            Sprite sprite = warn && parchmentWarn != null ? parchmentWarn : parchment;
            if (plate.sprite != sprite) plate.sprite = sprite;
        }

        /// <summary>Tamaño de la placa en metros (locales): nunca menos que sus dos bordes.</summary>
        public static void SetSize(SpriteRenderer plate, Vector2 size)
        {
            if (plate == null) return;
            plate.size = new Vector2(Mathf.Max(size.x, MinSide), Mathf.Max(size.y, MinSide));
        }

        /// <summary>Opacidad de la placa (color de vértice: el material es compartido).</summary>
        public static void SetAlpha(SpriteRenderer plate, float a)
        {
            if (plate == null) return;
            Color c = fallback ? FallbackCream : Color.white;
            c.a *= a;
            plate.color = c;
        }

        private static void Load()
        {
            if (loaded && parchment != null) return; // un sprite destruido (otra escena o un test) se vuelve a crear
            loaded = true;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null) material = new Material(shader) { name = "VrPanelStyle" };
            parchment = MakeSprite(Resources.Load<Texture2D>("UI/parchment"));
            parchmentWarn = MakeSprite(Resources.Load<Texture2D>("UI/parchment_warn"));
            if (parchment == null)
            {
                // Sin las imágenes: placa crema lisa (la textura blanca de 4 px de Unity, sin borde).
                fallback = true;
                Texture2D white = Texture2D.whiteTexture;
                parchment = Sprite.Create(white, new Rect(0f, 0f, white.width, white.height), new Vector2(0.5f, 0.5f),
                    white.width / MinSide, 0, SpriteMeshType.FullRect, Vector4.zero);
            }
        }

        private static Sprite MakeSprite(Texture2D texture)
        {
            if (texture == null) return null;
            texture.wrapMode = TextureWrapMode.Clamp;
            float ppu = BorderPixels / BorderMeters;
            return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), ppu, 0,
                SpriteMeshType.FullRect, new Vector4(BorderPixels, BorderPixels, BorderPixels, BorderPixels));
        }
    }
}
