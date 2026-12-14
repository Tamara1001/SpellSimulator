using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Capturas 2560x1440 (16:9) para la ficha de la tienda de Meta. En Play Mode.
    /// Camara temporal con post-proceso y MSAA; guarda en la carpeta indicada. Ver Docs/HARNESS.md.
    /// </summary>
    public static class HarnessStoreShots
    {
        public const int W = 2560, H = 1440;

        public static float GroundY(float x, float z)
        {
            return Physics.Raycast(new Vector3(x, 300f, z), Vector3.down, out var hit, 600f) ? hit.point.y : 0f;
        }

        /// <summary>posicion = (x, altura sobre el suelo, z) del ojo; objetivo = (x, altura sobre el suelo, z).</summary>
        public static string Shot(string path, Vector3 eye, Vector3 target, float fov = 70f)
        {
            var pos = new Vector3(eye.x, GroundY(eye.x, eye.z) + eye.y, eye.z);
            var look = new Vector3(target.x, GroundY(target.x, target.z) + target.y, target.z);
            var go = new GameObject("StoreShotCam");
            var desc = new RenderTextureDescriptor(W, H, RenderTextureFormat.ARGB32, 24) { msaaSamples = 4, sRGB = true };
            var rt = new RenderTexture(desc);
            try
            {
                var cam = go.AddComponent<Camera>();
                var data = go.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                go.transform.position = pos;
                go.transform.LookAt(look);
                cam.fieldOfView = fov;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 600f;
                cam.targetTexture = rt;
                cam.Render();
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                return path;
            }
            finally
            {
                var c = go.GetComponent<Camera>();
                if (c != null) c.targetTexture = null;
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(go);
            }
        }
    }
}
