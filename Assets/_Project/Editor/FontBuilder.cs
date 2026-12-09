using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Genera los assets SDF de TextMeshPro de las tipografias del proyecto (Docs/UI_ESTETICA.md). «Caveat Brush» (carteles), «Nunito» (HUD y lecturas) y «Lora» (libros y textos narrativos).
    /// Ejecutar: menu SpellSimulator/Fuentes/Generar tipografias (o llamar a <see cref="Build"/>).
    /// </summary>
    public static class FontBuilder
    {
        public const string SignFontPath = "Assets/_Project/Resources/Fonts/CaveatBrush SDF.asset";
        public const string BodyFontPath = "Assets/_Project/Resources/Fonts/Nunito SDF.asset";
        public const string BookFontPath = "Assets/_Project/Resources/Fonts/Lora SDF.asset";

        // ASCII imprimible + espanol (acentos, ñ, ¿ ¡) + signos usados en los carteles (·, ×, −, «, »).
        public const string Characters =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "áéíóúüñÁÉÍÓÚÜÑ¿¡·×−«»–—…°" + ExtraCharacters;

        /// <summary>Signos que usan el HUD, el laboratorio y los paneles VR y que las tres tipografias si tienen (≥ ≤ ‹ › •). Opt-assets H4.</summary>
        public const string ExtraCharacters = "≥≤‹›•";

        /// <summary>
        /// Flechas y menu (→ ← ↑ ↓ ≡): ninguna de las tres tipografias las trae. Van a un SDF estatico propio sacado de Liberation Sans, primer
        /// fallback de las tres, para que no caigan al «LiberationSans SDF - Fallback» dinamico (que rasteriza en ejecucion y da tirones).
        /// ◀ ▶ no estan en ninguna fuente del proyecto: hoy solo aparecen en comentarios.
        /// </summary>
        public const string SymbolCharacters = "→←↑↓≡";
        public const string SymbolsFontPath = "Assets/_Project/Resources/Fonts/Symbols SDF.asset";
        public const string LiberationTtfPath = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";

        [MenuItem("SpellSimulator/Fuentes/Generar tipografias")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Resources/Fonts")) AssetDatabase.CreateFolder("Assets/_Project/Resources", "Fonts");
            EnsureSymbolsFont();
            BuildOne("Assets/_Project/Art/Fonts/CaveatBrush-Regular.ttf", SignFontPath, "CaveatBrush");
            BuildOne("Assets/_Project/Art/Fonts/Nunito-Regular.ttf", BodyFontPath, "Nunito");
            BuildOne("Assets/_Project/Art/Fonts/Lora-Regular.ttf", BookFontPath, "Lora");
            SetTmpDefault();
        }

        private static void BuildOne(string sourcePath, string assetPath, string name)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            if (font == null) { Debug.LogError("[FontBuilder] falta " + sourcePath); return; }
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath) != null) AssetDatabase.DeleteAsset(assetPath);

            var asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            asset.name = name + " SDF";
            AssetDatabase.CreateAsset(asset, assetPath);
            asset.atlasTexture.name = name + " Atlas";
            asset.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            // Lo que no tenga glifo (flechas, simbolos raros) cae a Liberation Sans en vez de mostrar un cuadrado.
            var liberation = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            var fallbacks = new System.Collections.Generic.List<TMP_FontAsset>();
            var symbols = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SymbolsFontPath);
            if (symbols != null) fallbacks.Add(symbols);
            if (liberation != null) fallbacks.Add(liberation);
            asset.fallbackFontAssetTable = fallbacks;
            asset.TryAddCharacters(Characters, out string missing);
            if (!string.IsNullOrEmpty(missing)) Debug.LogWarning($"[FontBuilder] {name}: caracteres sin glifo: {missing}");
            // Estatico: el texto de juego no pide glifos nuevos en ejecucion (si hace falta otro caracter, agregarlo a Characters y regenerar).
            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log("[FontBuilder] generado " + assetPath);
        }


        /// <summary>
        /// Opt-assets H4: agrega a los tres SDF existentes los caracteres de <see cref="Characters"/> que les falten, SIN regenerarlos (Build borra
        /// y recrea el asset, y eso cambia el GUID que usan escenas y prefabs). Crea el SDF de simbolos y lo pone primero entre los fallbacks.
        /// Idempotente: si no falta nada, no toca los assets. Resultado en consola con el prefijo [opt-assets].
        /// </summary>
        [MenuItem("SpellSimulator/Fuentes/Completar glifos (sin regenerar)")]
        public static void CompleteGlyphs()
        {
            TMP_FontAsset symbols = EnsureSymbolsFont();
            foreach (string path in new[] { SignFontPath, BodyFontPath, BookFontPath })
            {
                var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (asset == null) { Debug.LogWarning("[opt-assets] falta " + path); continue; }
                AddMissing(asset, Characters);
                if (symbols != null && (asset.fallbackFontAssetTable == null || !asset.fallbackFontAssetTable.Contains(symbols)))
                {
                    var list = asset.fallbackFontAssetTable ?? new System.Collections.Generic.List<TMP_FontAsset>();
                    list.Insert(0, symbols);
                    asset.fallbackFontAssetTable = list;
                    EditorUtility.SetDirty(asset);
                    Debug.Log($"[opt-assets] {asset.name}: fallback de simbolos agregado");
                }
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Agrega a un SDF estatico los caracteres que le faltan: lo pasa un momento a dinamico (recupera la fuente por GUID), agrega y vuelve a estatico.</summary>
        private static void AddMissing(TMP_FontAsset asset, string characters)
        {
            var missing = new System.Text.StringBuilder();
            foreach (char c in characters)
                if (!asset.HasCharacter(c, false, false) && missing.ToString().IndexOf(c) < 0) missing.Append(c);
            if (missing.Length == 0) { Debug.Log($"[opt-assets] {asset.name}: ya tiene todos los glifos"); return; }

            AtlasPopulationMode previous = asset.atlasPopulationMode;
            asset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            // Los atlas estaticos no guardan la referencia a la fuente (m_SourceFontFile vacio), solo su GUID: se la presta
            // mientras se agregan glifos y se saca despues, para que el .ttf no entre al build por Resources.
            bool borrowed = asset.sourceFontFile == null && BorrowSourceFont(asset, true);
            if (asset.sourceFontFile == null)
            {
                asset.atlasPopulationMode = previous;
                Debug.LogError($"[opt-assets] {asset.name}: no se encontro la fuente original (GUID), no se agregaron glifos: {missing}");
                return;
            }
            asset.TryAddCharacters(missing.ToString(), out string stillMissing);
            asset.atlasPopulationMode = previous;
            if (borrowed) BorrowSourceFont(asset, false);
            PersistAtlases(asset);
            EditorUtility.SetDirty(asset);
            Debug.Log($"[opt-assets] {asset.name}: agregados {missing.Length - (stillMissing?.Length ?? 0)} glifos ({missing}); sin glifo en la fuente: «{stillMissing}»; atlas: {asset.atlasTextures.Length}");
        }

        /// <summary>Pone (o saca) en el asset la fuente original que indica m_SourceFontFileGUID. True si la pudo poner.</summary>
        private static bool BorrowSourceFont(TMP_FontAsset asset, bool on)
        {
            var so = new SerializedObject(asset);
            SerializedProperty file = so.FindProperty("m_SourceFontFile");
            if (file == null) return false;
            Font font = null;
            if (on)
            {
                string guid = so.FindProperty("m_SourceFontFileGUID")?.stringValue;
                if (string.IsNullOrEmpty(guid)) return false;
                font = AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(guid));
                if (font == null) return false;
            }
            file.objectReferenceValue = font;
            so.ApplyModifiedPropertiesWithoutUndo();
            return on;
        }

        /// <summary>Si el atlas multiple creo texturas nuevas al agregar glifos, las guarda como sub-assets (si no, se pierden al cerrar).</summary>
        private static void PersistAtlases(TMP_FontAsset asset)
        {
            foreach (Texture2D tex in asset.atlasTextures)
            {
                if (tex == null || AssetDatabase.Contains(tex)) continue;
                tex.name = asset.name + " Atlas " + System.Array.IndexOf(asset.atlasTextures, tex);
                AssetDatabase.AddObjectToAsset(tex, asset);
            }
        }

        /// <summary>SDF estatico con las flechas y el ≡ de Liberation Sans (<see cref="SymbolCharacters"/>). Lo crea si falta; si existe, lo completa.</summary>
        public static TMP_FontAsset EnsureSymbolsFont()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SymbolsFontPath);
            if (existing != null) { AddMissing(existing, SymbolCharacters); return existing; }
            var font = AssetDatabase.LoadAssetAtPath<Font>(LiberationTtfPath);
            if (font == null) { Debug.LogWarning("[opt-assets] falta " + LiberationTtfPath + ": sin SDF de simbolos"); return null; }
            // Pocos glifos: atlas de 256 alcanza (90 pt, padding 9, como las otras tres para que el grosor del SDF coincida).
            var asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 512, 256, AtlasPopulationMode.Dynamic, true);
            asset.name = "Symbols SDF";
            AssetDatabase.CreateAsset(asset, SymbolsFontPath);
            asset.atlasTexture.name = "Symbols Atlas";
            asset.material.name = "Symbols Material";
            AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            asset.TryAddCharacters(SymbolCharacters, out string missing);
            if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("[opt-assets] Symbols SDF: sin glifo: " + missing);
            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            PersistAtlases(asset);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log("[opt-assets] creado " + SymbolsFontPath);
            return asset;
        }

        /// <summary>Nunito pasa a ser la fuente por defecto de TextMeshPro: todo texto sin fuente explicita (HUD 3D, laboratorio, rotulos) la usa.</summary>
        private static void SetTmpDefault()
        {
            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset");
            var body = LoadBodyFont();
            if (settings == null || body == null) { Debug.LogWarning("[FontBuilder] no se pudo fijar la fuente por defecto de TMP"); return; }
            var so = new SerializedObject(settings);
            so.FindProperty("m_defaultFontAsset").objectReferenceValue = body;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
        }

        public static TMP_FontAsset LoadBodyFont() => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFontPath);
        public static TMP_FontAsset LoadBookFont() => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BookFontPath);
        public static TMP_FontAsset LoadSignFont() => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SignFontPath);
    }
}
