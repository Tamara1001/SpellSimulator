using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Arma el TMP_SpriteAsset de los íconos de información (Docs/INFORMACION_PLAN.md §5) desde el atlas que genera
    /// <c>Tools/Icons/build.mjs</c>: <c>Art/Icons/InfoIcons.png</c> + <c>InfoIcons.json</c> (celdas de 128 px, origen arriba a la
    /// izquierda). Los textos TMP lo usan con <c>&lt;sprite name="key_e"&gt;</c>. Rehacerlo no cambia el GUID del asset.
    /// </summary>
    public static class InfoIconsBuilder
    {
        public const string AtlasPath = "Assets/_Project/Art/Icons/InfoIcons.png";
        public const string ManifestPath = "Assets/_Project/Art/Icons/InfoIcons.json";
        public const string SpriteAssetPath = "Assets/_Project/Resources/UI/InfoIcons.asset";

        [Serializable] private class Manifest { public int cell; public int cols; public int width; public int height; public Entry[] sprites; }
        [Serializable] private class Entry { public string name; public int x; public int y; public string label; }

        [MenuItem("SpellSimulator/Iconos/Generar sprite asset de información")]
        public static void Build()
        {
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
            ConfigureTexture();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
            if (texture == null) throw new FileNotFoundException("Falta el atlas de íconos", AtlasPath);

            var asset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(SpriteAssetPath);
            if (asset == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SpriteAssetPath));
                asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
                AssetDatabase.CreateAsset(asset, SpriteAssetPath);
            }
            var so = new SerializedObject(asset);
            var version = so.FindProperty("m_Version");
            if (version != null) { version.stringValue = "1.1.0"; so.ApplyModifiedPropertiesWithoutUndo(); }
            asset.hashCode = TMP_TextUtilities.GetSimpleHashCode(asset.name);
            asset.spriteSheet = texture;

            var glyphs = new List<TMP_SpriteGlyph>(manifest.sprites.Length);
            var characters = new List<TMP_SpriteCharacter>(manifest.sprites.Length);
            float cell = manifest.cell;
            for (int i = 0; i < manifest.sprites.Length; i++)
            {
                var e = manifest.sprites[i];
                // El manifiesto mide desde arriba; la textura, desde abajo.
                var rect = new GlyphRect(e.x, manifest.height - e.y - manifest.cell, manifest.cell, manifest.cell);
                // Apoyado en la línea de base como una letra mayúscula, con un poco de bajada.
                var glyph = new TMP_SpriteGlyph((uint)i, new GlyphMetrics(cell, cell, 0f, cell * 0.82f, cell), rect, 1f, 0);
                glyphs.Add(glyph);
                characters.Add(new TMP_SpriteCharacter(0xFFFE, glyph) { name = e.name });
            }
            // Las tablas son de solo lectura: se vacían y se llenan.
            asset.spriteGlyphTable.Clear();
            asset.spriteGlyphTable.AddRange(glyphs);
            asset.spriteCharacterTable.Clear();
            asset.spriteCharacterTable.AddRange(characters);

            if (asset.material == null)
            {
                var material = new Material(Shader.Find("TextMeshPro/Sprite")) { name = asset.name + " Material" };
                AssetDatabase.AddObjectToAsset(material, asset);
                asset.material = material;
            }
            asset.material.SetTexture(ShaderUtilities.ID_MainTex, texture);

            asset.UpdateLookupTables();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log($"[InfoIcons] Sprite asset con {characters.Count} íconos en {SpriteAssetPath}");
        }

        private static void ConfigureTexture()
        {
            var importer = AssetImporter.GetAtPath(AtlasPath) as TextureImporter;
            if (importer == null) return;
            bool changed = importer.textureType != TextureImporterType.Default || !importer.alphaIsTransparency
                || importer.npotScale != TextureImporterNPOTScale.None || importer.maxTextureSize != 2048 || !importer.mipmapEnabled;
            if (!changed) return;
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.mipmapEnabled = true; // carteles 3D vistos de lejos
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }
    }
}
