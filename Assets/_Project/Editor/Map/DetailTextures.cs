using UnityEditor;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Configura el importer de las texturas de detalle triplanar y las asigna al material estilizado.
    /// </summary>
    public static class DetailTextures
    {
        private const string Folder = "Assets/_Project/Art/Textures/Detail";

        private static readonly (string property, string file)[] Entries =
        {
            ("_DetailWood", "tex_detail_wood.png"),
            ("_DetailPlaster", "tex_detail_plaster.png"),
            ("_DetailStone", "tex_detail_stone.png"),
            ("_DetailCloth", "tex_detail_cloth.png"),
            ("_DetailMetal", "tex_detail_metal.png"),
            ("_DetailPaper", "tex_detail_paper.png"),
            ("_DetailPlanks", "tex_detail_planks.png"),
            ("_DetailCobble", "tex_detail_cobble.png"),
        };

        /// <summary>
        /// Asegura el importer de las ocho texturas de detalle, las carga y activa _DETAIL_TRIPLANAR en el material.
        /// Si falta alguna textura, avisa por log y deja la keyword desactivada.
        /// </summary>
        public static void Apply(Material m)
        {
            if (m == null) return;

            var loaded = new Texture2D[Entries.Length];
            for (int i = 0; i < Entries.Length; i++)
            {
                string path = $"{Folder}/{Entries[i].file}";
                EnsureImporter(path);
                loaded[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (loaded[i] == null)
                {
                    Debug.LogWarning($"[DetailTextures] Falta la textura de detalle '{path}'; no se activa _DETAIL_TRIPLANAR.");
                    return;
                }
            }

            for (int i = 0; i < Entries.Length; i++)
                m.SetTexture(Entries[i].property, loaded[i]);

            // Se actualizan los vectores explicitamente porque el material ya existe y los defaults del shader no lo pisan.
            m.SetVector("_DetailScaleA", new Vector4(1.6f, 4f, 3f, 1.2f));
            m.SetVector("_DetailScaleB", new Vector4(1f, 0.8f, 2.4f, 2.5f));
            m.SetVector("_DetailFade", new Vector4(8f, 35f, 0.35f, 0f));
            m.EnableKeyword("_DETAIL_TRIPLANAR");
            m.SetFloat("_DetailOn", 1f);
        }

        private static void EnsureImporter(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            bool changed = false;
            if (importer.sRGBTexture) { importer.sRGBTexture = false; changed = true; }
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; changed = true; }
            if (importer.wrapMode != TextureWrapMode.Repeat) { importer.wrapMode = TextureWrapMode.Repeat; changed = true; }
            if (importer.textureCompression != TextureImporterCompression.Compressed) { importer.textureCompression = TextureImporterCompression.Compressed; changed = true; }
            if (importer.maxTextureSize != 512) { importer.maxTextureSize = 512; changed = true; }

            if (changed) importer.SaveAndReimport();
        }
    }
}
