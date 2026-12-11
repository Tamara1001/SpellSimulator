using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpellSimulator.World
{
    /// <summary>
    /// Materiales del espejo falso (espejo18, <see cref="PlanarMirror"/>), compartidos por todos los espejos y creados una sola
    /// vez: los tres pasos de la luna (marca, borrado y sello), una copia MirrorAvatar por cada material de avatar (no por
    /// renderer) y la configuracion de las copias del cuarto (assets <c>*_Reflejo</c> que hornea <c>WhaMirror.BakeReflection</c>).
    /// </summary>
    public static class MirrorMaterials
    {
        public const string PaneShader = "SpellSimulator/MirrorPane", ClearShader = "SpellSimulator/MirrorClear", AvatarShader = "SpellSimulator/MirrorAvatar";

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly int Cutoff = Shader.PropertyToID("_Cutoff");
        private static readonly int AlphaClip = Shader.PropertyToID("_AlphaClip");
        private static readonly Dictionary<Material, Material> avatar = new Dictionary<Material, Material>();
        private static Material[] pane;
        private static bool paneMissing;

        /// <summary>
        /// Los tres materiales de la luna con el reflejo prendido (marca, borrado, sello), con el color pintado de
        /// <paramref name="painted"/>. Null si faltan los shaders (la luna queda pintada).
        /// </summary>
        public static Material[] Pane(Material painted)
        {
            if (pane != null || paneMissing) return pane;
            Shader paneShader = Shader.Find(PaneShader), clearShader = Shader.Find(ClearShader);
            if (paneShader == null || clearShader == null)
            {
                paneMissing = true;
                Debug.LogWarning("[Espejo] Faltan los shaders MirrorPane/MirrorClear (Resources): la luna queda pintada.");
                return null;
            }
            var mark = new Material(paneShader) { name = "EspejoMarca", hideFlags = HideFlags.DontSave, renderQueue = FakeMirrorMath.MarkQueue };
            SetStates(mark, CompareFunction.Always, StencilOp.Replace, CompareFunction.LessEqual, false, 0, BlendMode.One, BlendMode.Zero);
            var clear = new Material(clearShader) { name = "EspejoBorrado", hideFlags = HideFlags.DontSave, renderQueue = FakeMirrorMath.ClearQueue };
            var seal = new Material(paneShader) { name = "EspejoSello", hideFlags = HideFlags.DontSave, renderQueue = FakeMirrorMath.SealQueue };
            // RGB (14): el sello no toca el alfa del destino.
            SetStates(seal, CompareFunction.Equal, StencilOp.Keep, CompareFunction.Always, true, 14, BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha);
            if (painted != null && painted.HasProperty(BaseColor)) seal.SetColor(BaseColor, painted.GetColor(BaseColor));
            pane = new[] { mark, clear, seal };
            return pane;
        }

        private static void SetStates(Material m, CompareFunction stencil, StencilOp pass, CompareFunction zTest, bool zWrite, int colorMask,
            BlendMode src, BlendMode dst)
        {
            m.SetFloat("_StencilComp", (float)stencil);
            m.SetFloat("_StencilPass", (float)pass);
            m.SetFloat("_ZTest", (float)zTest);
            m.SetFloat("_ZWrite", zWrite ? 1f : 0f);
            m.SetFloat("_ColorMask", colorMask);
            m.SetFloat("_SrcBlend", (float)src);
            m.SetFloat("_DstBlend", (float)dst);
        }

        /// <summary>Copia MirrorAvatar de un material de avatar (URP Lit): mismo albedo, color y recorte. Una por material, cacheada.</summary>
        public static Material Avatar(Material source)
        {
            if (source == null) return null;
            if (avatar.TryGetValue(source, out Material cached)) return cached;
            // espejo30: objetos sueltos y herramientas: solo se copian los materiales con albedo (sin él: texto TMP, partículas, brillos).
            if (!source.HasProperty(BaseMap) && !source.HasProperty(BaseColor)) { avatar[source] = null; return null; }
            Shader shader = Shader.Find(AvatarShader);
            Material m = null;
            if (shader != null)
            {
                m = new Material(shader) { name = source.name + "_Reflejo", hideFlags = HideFlags.DontSave, renderQueue = FakeMirrorMath.CopyQueue };
                if (source.HasProperty(BaseMap))
                {
                    m.SetTexture(BaseMap, source.GetTexture(BaseMap));
                    m.SetTextureScale(BaseMap, source.GetTextureScale(BaseMap));
                    m.SetTextureOffset(BaseMap, source.GetTextureOffset(BaseMap));
                }
                if (source.HasProperty(BaseColor)) m.SetColor(BaseColor, source.GetColor(BaseColor));
                if (source.HasProperty(Cutoff)) m.SetFloat(Cutoff, source.GetFloat(Cutoff));
                bool clip = source.HasProperty(AlphaClip) ? source.GetFloat(AlphaClip) > 0.5f : source.IsKeywordEnabled("_ALPHATEST_ON");
                m.SetFloat(AlphaClip, clip ? 1f : 0f);
            }
            else Debug.LogWarning("[Espejo] Falta el shader MirrorAvatar (Resources): los avatares no se reflejan.");
            avatar[source] = m;
            return m;
        }

        /// <summary>Las copias MirrorAvatar de <paramref name="sources"/> (arma un arreglo nuevo: llamarlo solo al armar un clon).</summary>
        public static Material[] Avatar(Material[] sources)
        {
            var result = new Material[sources.Length];
            for (int i = 0; i < sources.Length; i++) result[i] = Avatar(sources[i]);
            return result;
        }

        /// <summary>
        /// Deja una copia de un material StylizedLit lista para el cuarto reflejado: se ilumina en el punto original, solo dentro
        /// de la luna (stencil Equal), en la cola de las copias, sin sombra propia ni pases de profundidad.
        /// </summary>
        public static void ConfigureRoomCopy(Material m)
        {
            m.SetFloat("_MirrorCopy", 1f);
            m.SetFloat("_MirrorStencilComp", (float)CompareFunction.Equal);
            m.renderQueue = FakeMirrorMath.CopyQueue;
            m.SetShaderPassEnabled("ShadowCaster", false);
            m.SetShaderPassEnabled("DepthOnly", false);
            m.SetShaderPassEnabled("DepthNormals", false);
            m.SetShaderPassEnabled("DepthNormalsOnly", false);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            avatar.Clear();
            pane = null;
            paneMissing = false;
        }
    }
}
