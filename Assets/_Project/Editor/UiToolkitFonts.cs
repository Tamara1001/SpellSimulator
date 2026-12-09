using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Opt-assets H4: la UI Toolkit (menu, HUD, ajustes) apuntaba sus <c>-unity-font-definition</c> a los .ttf, y con un .ttf arma un FontAsset
    /// dinamico vacio en ejecucion que rasteriza cada glifo la primera vez que aparece (tirones chicos al abrir menus y paneles). Este menu crea
    /// FontAssets de TextCore ya poblados con el juego de caracteres del proyecto (<see cref="FontBuilder.Characters"/>) y un fallback de
    /// simbolos (flechas y ≡ de Liberation Sans), y cambia los url() de los USS al .asset.
    /// <para>Quedan dinamicos (un caracter imprevisto, p. ej. un nombre de sala, se agrega en vez de salir como cuadrado), pero con
    /// <c>m_ClearDynamicDataOnBuild = 0</c> para que el build conserve lo pre-poblado. Idempotente: si ya existen, solo completa glifos.</para>
    /// Menu: SpellSimulator/Fuentes/UI Toolkit: fuentes pre-pobladas.
    /// </summary>
    public static class UiToolkitFonts
    {
        public const string Folder = "Assets/_Project/UI/Fonts";
        public const string NunitoTtf = "Assets/_Project/Art/Fonts/Nunito-Regular.ttf";
        public const string LoraTtf = "Assets/_Project/Art/Fonts/Lora-Regular.ttf";
        public const string NunitoAsset = Folder + "/Nunito UITK.asset";
        public const string LoraAsset = Folder + "/Lora UITK.asset";
        public const string SymbolsAsset = Folder + "/Symbols UITK.asset";

        /// <summary>Hojas de estilo que nombran los .ttf (las que tiene el proyecto hoy).</summary>
        public static readonly string[] StyleSheets =
        {
            "Assets/_Project/UI/MainMenu.uss",
            "Assets/_Project/UI/SpellUI.uss",
            "Assets/_Project/Resources/UI/MainMenuSettings.uss",
        };

        [MenuItem("SpellSimulator/Fuentes/UI Toolkit: fuentes pre-pobladas")]
        public static void Apply()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Project/UI", "Fonts");
            FontAsset symbols = Ensure(FontBuilder.LiberationTtfPath, SymbolsAsset, "Symbols UITK", FontBuilder.SymbolCharacters, 512, 256, null);
            FontAsset nunito = Ensure(NunitoTtf, NunitoAsset, "Nunito UITK", FontBuilder.Characters, 1024, 1024, symbols);
            FontAsset lora = Ensure(LoraTtf, LoraAsset, "Lora UITK", FontBuilder.Characters, 1024, 1024, symbols);
            AssetDatabase.SaveAssets();
            if (nunito == null || lora == null) { Debug.LogError("[opt-assets] UI Toolkit: falto crear un FontAsset; los USS quedan como estaban."); return; }

            var swaps = new Dictionary<string, string>
            {
                { "project:///" + NunitoTtf, "project:///" + NunitoAsset },
                { "project:///" + LoraTtf, "project:///" + LoraAsset },
            };
            int changed = 0;
            foreach (string uss in StyleSheets)
            {
                string full = Path.GetFullPath(uss);
                if (!File.Exists(full)) { Debug.LogWarning("[opt-assets] falta " + uss); continue; }
                string text = File.ReadAllText(full);
                string updated = RewriteFontUrls(text, swaps);
                if (updated == text) continue;
                File.WriteAllText(full, updated);
                AssetDatabase.ImportAsset(uss, ImportAssetOptions.ForceUpdate);
                changed++;
            }
            Debug.Log($"[opt-assets] UI Toolkit: FontAssets listos en {Folder}; {changed} hojas USS apuntan ahora al .asset.");
        }

        /// <summary>Reemplaza las rutas de fuente en un texto USS (logica pura: testeable sin Unity).</summary>
        public static string RewriteFontUrls(string uss, IReadOnlyDictionary<string, string> swaps)
        {
            string result = uss;
            foreach (var pair in swaps) result = result.Replace("url(\"" + pair.Key + "\")", "url(\"" + pair.Value + "\")");
            return result;
        }

        private static FontAsset Ensure(string ttfPath, string assetPath, string name, string characters, int w, int h, FontAsset fallback)
        {
            var asset = AssetDatabase.LoadAssetAtPath<FontAsset>(assetPath);
            if (asset == null)
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
                if (font == null) { Debug.LogError("[opt-assets] falta " + ttfPath); return null; }
                // Mismos parametros que los SDF de TMP (90 pt, padding 9, SDFAA): el texto se ve igual que antes a cualquier tamano.
                asset = FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, w, h, AtlasPopulationMode.Dynamic, true);
                if (asset == null) { Debug.LogError("[opt-assets] no se pudo crear " + assetPath); return null; }
                asset.name = name;
                AssetDatabase.CreateAsset(asset, assetPath);
                asset.atlasTexture.name = name + " Atlas";
                asset.material.name = name + " Material";
                AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
                AssetDatabase.AddObjectToAsset(asset.material, asset);
            }

            asset.TryAddCharacters(characters, out string missing);
            foreach (Texture2D tex in asset.atlasTextures)
            {
                if (tex == null || AssetDatabase.Contains(tex)) continue;
                tex.name = name + " Atlas " + System.Array.IndexOf(asset.atlasTextures, tex);
                AssetDatabase.AddObjectToAsset(tex, asset);
            }
            if (fallback != null && (asset.fallbackFontAssetTable == null || !asset.fallbackFontAssetTable.Contains(fallback)))
            {
                var list = asset.fallbackFontAssetTable ?? new List<FontAsset>();
                list.Insert(0, fallback);
                asset.fallbackFontAssetTable = list;
            }

            // Conservar en el build los glifos pre-poblados (el campo no es publico: se fija por SerializedObject).
            var so = new SerializedObject(asset);
            SerializedProperty clear = so.FindProperty("m_ClearDynamicDataOnBuild");
            if (clear != null) { clear.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
            else Debug.LogWarning($"[opt-assets] {name}: no se encontro m_ClearDynamicDataOnBuild; revisar a mano que no se vacie en el build.");

            EditorUtility.SetDirty(asset);
            int lostChars = string.IsNullOrEmpty(missing) ? 0 : missing.Length;
            Debug.Log($"[opt-assets] {name}: {asset.characterTable.Count} caracteres, atlas {asset.atlasTextures.Length}{(lostChars > 0 ? ", sin glifo en la fuente: «" + missing + "»" : "")}");
            return asset;
        }
    }
}
