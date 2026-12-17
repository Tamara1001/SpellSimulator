using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Reglas puras de la conversión URP Lit → Simple Lit y → color de vértice (auditoría de diseño #7 y M3). Sin assets: las usan
    /// <see cref="SimpleLitMaterials"/> y <see cref="PaintedPrimitives"/>, y las prueba un test EditMode.
    /// </summary>
    public static class SimpleLitRules
    {
        /// <summary>Keywords de Simple Lit que maneja la conversión (todas las demás quedan apagadas).</summary>
        public static readonly string[] Managed =
        {
            "_EMISSION", "_SPECULAR_COLOR", "_RECEIVE_SHADOWS_OFF",
            "_SPECGLOSSMAP", "_GLOSSINESS_FROM_BASE_ALPHA", "_NORMALMAP", "_ALPHATEST_ON", "_SURFACE_TYPE_TRANSPARENT",
        };

        /// <summary>¿Va prendida la keyword <paramref name="keyword"/> de <see cref="Managed"/> en un material opaco liso así?</summary>
        public static bool KeywordOn(string keyword, bool emission, bool specular, bool receiveShadows) => keyword switch
        {
            "_EMISSION" => emission,
            "_SPECULAR_COLOR" => specular,
            "_RECEIVE_SHADOWS_OFF" => !receiveShadows,
            _ => false,
        };

        /// <summary>
        /// Color especular de Blinn-Phong que imita al Lit: un metal refleja con su propio color; un dieléctrico, gris oscuro (4-20 %).
        /// </summary>
        public static Color SpecularColor(Color baseColor, float metallic)
        {
            Color dielectric = new Color(0.2f, 0.2f, 0.2f, 1f);
            Color c = Color.Lerp(dielectric, baseColor, Mathf.Clamp01(metallic));
            c.a = 1f;
            return c;
        }

        /// <summary>
        /// ¿Un material de URP Lit es un color liso que puede pasar a color de vértice sobre Stylized.mat? Opaco, sin textura, sin
        /// recorte, sin emisión y sin brillo metálico marcado (el estilo no tiene especular).
        /// </summary>
        public static bool IsPlainColor(string shaderName, float surface, bool alphaClip, bool hasTexture, bool emission, float metallic) =>
            shaderName == "Universal Render Pipeline/Lit" && surface < 0.5f && !alphaClip && !hasTexture && !emission && metallic < 0.3f;
    }
}
