using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Tamaño legible del texto en VR (tanda avisos25: «las notificaciones de arriba a la derecha no se leen bien en VR, el texto es
    /// muy fino»). Puro, con test EditMode. Regla: la altura de la x (minúscula) tiene que verse de al menos
    /// <see cref="MinXHeightDegrees"/> en el Quest 3. Sirve para los carteles 3D (TMP, en metros) y para la interfaz de PC que se ve en
    /// el panel flotante de VR (UI Toolkit, en píxeles de su textura de 1920×1080).
    /// </summary>
    public static class VrTextMath
    {
        /// <summary>Altura de la x mínima legible en Quest 3 (grados), como la pidió Tamara: 0,9 a 1,0°.</summary>
        public const float MinXHeightDegrees = 0.9f;
        /// <summary>Altura de la x de Nunito respecto del cuerpo (xHeight 484 de 1000 unidades por em).</summary>
        public const float NunitoXHeight = 0.484f;
        /// <summary>TMP 3D: metros de em por unidad de fontSize (fontSize 0,16 ≈ 1,6 cm de letra; lo confirma el harness).</summary>
        public const float TmpEmPerFontSize = 0.1f;

        // Carteles 3D de VR y la distancia típica a la que se leen (la peor de uso normal).
        /// <summary>Pista junto a lo apuntado: se escala para verse como a <see cref="VrWorldHudMath.DesignDistance"/>.</summary>
        public const float HintFont = 0.2f;
        /// <summary>Cartel de cada mano (al costado del mando, ~55 cm).</summary>
        public const float HandCardFont = 0.18f;
        /// <summary>Cartelito del botón apretado (arriba de la mano, ~50 cm).</summary>
        public const float ToastFont = 0.17f;
        /// <summary>Rótulo de los gestos de las manos (~55 cm).</summary>
        public const float GestureFont = 0.18f;
        public const float HandReadDistance = 0.55f, ToastReadDistance = 0.5f;

        // Avisos de arriba a la derecha del HUD (UI Toolkit) en el panel de VR: VrUiPanel los pone a 1,6 m en 1,7 m de ancho.
        public const float HudPanelWidth = 1.7f, HudPanelDistance = 1.6f, HudRefWidth = 1920f, HudRefHeight = 1080f;
        /// <summary>Cuerpo de letra de los avisos en VR (SpellUI.uss: <c>.hud--vr .notice-text</c>).</summary>
        public const float VrNoticeFontPx = 66f;
        /// <summary>Punto de la textura donde cae el primer renglón de los avisos en VR (el peor: arriba y a la derecha).</summary>
        public static readonly Vector2 VrNoticeTextPx = new Vector2(1920f - 240f - 40f, 96f + 40f);

        /// <summary>Grados que ocupa la altura de la x de un texto TMP de <paramref name="fontSize"/> a <paramref name="distance"/> m.</summary>
        public static float TmpXHeightDegrees(float fontSize, float distance, float xHeight = NunitoXHeight)
        {
            if (distance <= 0f) return 180f;
            float h = fontSize * TmpEmPerFontSize * xHeight;
            return 2f * Mathf.Atan(h * 0.5f / distance) * Mathf.Rad2Deg;
        }

        /// <summary>fontSize TMP mínimo para llegar a <see cref="MinXHeightDegrees"/> a <paramref name="distance"/> m.</summary>
        public static float MinTmpFontSize(float distance, float xHeight = NunitoXHeight) =>
            2f * distance * Mathf.Tan(MinXHeightDegrees * 0.5f * Mathf.Deg2Rad) / (TmpEmPerFontSize * xHeight);

        /// <summary>
        /// Grados que ocupa la altura de la x de un texto de <paramref name="fontPx"/> píxeles cuyo renglón cae en
        /// <paramref name="textPx"/> (píxeles de la textura, 0,0 arriba a la izquierda) de un panel plano de <paramref name="panelWidth"/>
        /// m a <paramref name="distance"/> m, de frente. Exacto (lejos del centro una letra se ve más chica).
        /// </summary>
        public static float PanelXHeightDegrees(float fontPx, Vector2 textPx, float panelWidth = HudPanelWidth, float distance = HudPanelDistance,
            float refWidth = HudRefWidth, float refHeight = HudRefHeight, float xHeight = NunitoXHeight)
        {
            float mPerPx = panelWidth / refWidth;
            float x = (textPx.x - refWidth * 0.5f) * mPerPx;
            float yTop = (refHeight * 0.5f - textPx.y) * mPerPx;      // hacia arriba, desde el centro
            float h = fontPx * xHeight * mPerPx;
            float perp = Mathf.Sqrt(distance * distance + x * x);     // distancia al renglón en el plano horizontal
            float a = Mathf.Atan(yTop / perp), b = Mathf.Atan((yTop - h) / perp);
            return Mathf.Abs(a - b) * Mathf.Rad2Deg;
        }
    }
}
