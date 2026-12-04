using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Hornea la altura del terreno debajo del agua (lago y arroyo) en una textura chica (RHalf, metros). El shader del
    /// agua la compara con su propia altura y sabe cuan honda es en cada punto: color segun profundidad, linea blanca en
    /// la orilla y espuma que se junta cerca de la costa. No usa la textura de profundidad de la camara (Quest no la
    /// tiene). Se rehace en MapBuilder.Build y desde el menu si se toca el terreno.
    /// </summary>
    public static class WaterShore
    {
        public const string TexturePath = MapBuilder.GeneratedFolder + "/WaterShore.asset";
        public const string WaterMaterialPath = "Assets/_Project/Materials/Water.mat";
        /// <summary>Texeles por metro (0,15 m por texel: la orilla queda suave sin pesar nada).</summary>
        private const float TexelsPerMeter = 6.5f;
        private const int MaxSize = 1024;
        private const float Pad = 2f;

        [MenuItem("SpellSimulator/Map/Bake Water Shore")]
        public static void BakeFromMenu() => Debug.Log(Bake());

        public static string Bake()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(WaterMaterialPath);
            var terrain = GameObject.Find("Map/Terrain");
            if (material == null || terrain == null) return "WaterShore: falta Water.mat o Map/Terrain";
            var collider = terrain.GetComponent<MeshCollider>();

            // Rectangulo XZ que cubre todas las superficies con el material del agua.
            bool any = false;
            var bounds = new Bounds();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (r.sharedMaterial != material) continue;
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
            if (!any) return "WaterShore: no hay superficies de agua en la escena";
            float minX = bounds.min.x - Pad, minZ = bounds.min.z - Pad;
            float sizeX = bounds.size.x + Pad * 2f, sizeZ = bounds.size.z + Pad * 2f;
            int w = Mathf.Clamp(Mathf.CeilToInt(sizeX * TexelsPerMeter), 16, MaxSize);
            int h = Mathf.Clamp(Mathf.CeilToInt(sizeZ * TexelsPerMeter), 16, MaxSize);

            var heights = new List<Color>(w * h);
            float top = bounds.max.y + 50f;
            for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            {
                float x = minX + (i + 0.5f) / w * sizeX, z = minZ + (j + 0.5f) / h * sizeZ;
                float y = World.Map.ValleyShape.Height(x, z);
                if (collider != null && collider.Raycast(new Ray(new Vector3(x, top, z), Vector3.down), out RaycastHit hit, top + 200f))
                    y = hit.point.y;
                heights.Add(new Color(y, 0f, 0f, 1f));
            }

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
            if (tex == null || tex.width != w || tex.height != h || tex.format != TextureFormat.RHalf)
            {
                if (tex != null) AssetDatabase.DeleteAsset(TexturePath);
                tex = new Texture2D(w, h, TextureFormat.RHalf, false, true) { name = "WaterShore" };
                AssetDatabase.CreateAsset(tex, TexturePath);
            }
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.SetPixels(heights.ToArray());
            tex.Apply(false, false);
            EditorUtility.SetDirty(tex);

            material.SetTexture("_ShoreTex", tex);
            material.SetVector("_ShoreRect", new Vector4(minX, minZ, 1f / sizeX, 1f / sizeZ));
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(tex);
            AssetDatabase.SaveAssetIfDirty(material);
            return $"WaterShore: {w}x{h} sobre {sizeX:0.0}x{sizeZ:0.0} m";
        }
    }
}
