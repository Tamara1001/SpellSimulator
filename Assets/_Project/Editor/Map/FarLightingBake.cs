using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// luz26b: la luz de StylizedLit calculada una vez, por vértice (lógica pura, con test). Reproduce el frag de StylizedLit sin lo que
    /// depende de la cámara (rim) ni de luces adicionales: <c>lit = pow(N·L, curva) · sombra</c>; sombra de color con el ambiente en tres tonos
    /// (cielo / ecuador / suelo, como el SH Trilight), el tinte frío y la saturación de la sombra; <c>col = lerp(sombra, albedo · sol, lit)</c>.
    /// Todos los colores en espacio lineal (el proyecto es Linear: los colores de vértice ya lo son, el sol y el ambiente se pasan con
    /// <see cref="SrgbToLinear"/>).
    /// </summary>
    public static class FarLightingMath
    {
        /// <summary>Tinte frío de la sombra y su saturación (MapBuilder.ApplyCelLook).</summary>
        public static readonly Color ShadowTint = new Color(0.86f, 0.86f, 0.97f);
        public const float ShadowSaturation = 1.2f;

        /// <summary>sRGB → lineal (la curva exacta, sin depender del motor: corre en los tests).</summary>
        public static float SrgbToLinear(float c) => c <= 0.04045f ? c / 12.92f : Mathf.Pow((c + 0.055f) / 1.055f, 2.4f);

        public static Color SrgbToLinear(Color c) => new Color(SrgbToLinear(c.r), SrgbToLinear(c.g), SrgbToLinear(c.b), c.a);

        /// <summary>Ambiente Trilight aproximado: hacia arriba del ecuador al cielo, hacia abajo del ecuador al suelo.</summary>
        public static Color Ambient(Vector3 n, Color sky, Color equator, Color ground)
        {
            float y = Mathf.Clamp(n.y, -1f, 1f);
            return y >= 0f ? Color.Lerp(equator, sky, y) : Color.Lerp(equator, ground, -y);
        }

        /// <summary>
        /// Color final de un vértice: <paramref name="albedo"/> lineal, normal y dirección HACIA el sol normalizadas, sol lineal con su
        /// intensidad, <paramref name="shadow"/> 0 (tapado) a 1 (al sol) y el ambiente lineal. Alfa = el del albedo.
        /// </summary>
        public static Color Shade(Color albedo, Vector3 n, Vector3 toSun, Color sun, float shadow, float lightCurve, Color sky, Color equator, Color ground)
        {
            float ndl = Mathf.Clamp01(Vector3.Dot(n, toSun));
            float lit = Mathf.Clamp01(Mathf.Pow(ndl, lightCurve) * Mathf.Clamp01(shadow));
            Color amb = Ambient(n, sky, equator, ground);
            Color shade = new Color(albedo.r * amb.r * ShadowTint.r, albedo.g * amb.g * ShadowTint.g, albedo.b * amb.b * ShadowTint.b);
            float lum = shade.r * 0.299f + shade.g * 0.587f + shade.b * 0.114f;
            shade = new Color(Mathf.Max(0f, lum + (shade.r - lum) * ShadowSaturation), Mathf.Max(0f, lum + (shade.g - lum) * ShadowSaturation),
                Mathf.Max(0f, lum + (shade.b - lum) * ShadowSaturation));
            Color direct = new Color(albedo.r * sun.r, albedo.g * sun.g, albedo.b * sun.b);
            Color col = Color.Lerp(shade, direct, lit);
            col.a = albedo.a;
            return col;
        }
    }

    /// <summary>
    /// luz26b: hornea la luz en el color de vértice de la lejanía (cordón <c>FarRange</c>, <c>MountainPines_*</c> y, desde luz26d, los
    /// pinos lejanos combinados) y le pone <c>StylizedFar.mat</c>: sin luces realtime ni sombras. La sombra sale de un raycast al sol
    /// contra los colliders de la escena (montañas y terreno). Se corre en <see cref="MapBuilder.Build"/> antes de sacar Read/Write a las
    /// mallas; una malla ya horneada (con el material lejano) no se vuelve a hornear.
    /// </summary>
    public static class FarLightingBake
    {
        public const string MaterialPath = "Assets/_Project/Materials/StylizedFar.mat";
        public const string ShaderName = "SpellSimulator/StylizedFar";
        /// <summary>Distancia máxima del raycast de sombra y separación del vértice para no chocar consigo mismo, en metros.</summary>
        public const float ShadowRay = 400f, RayLift = 0.6f;
        /// <summary>Prefijo de los pinos lejanos combinados por sector (luz26d).</summary>
        public const string FarTreesPrefix = "FarTrees_";

        public static Material EnsureMaterial()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            var shader = Shader.Find(ShaderName);
            if (m == null)
            {
                m = new Material(shader) { name = "StylizedFar" };
                AssetDatabase.CreateAsset(m, MaterialPath);
            }
            else if (shader != null) m.shader = shader;
            return m;
        }

        [MenuItem("SpellSimulator/Map/Hornear luz de la lejanía (luz26b)")]
        private static void Menu() => Debug.Log("[Lejanía] " + Apply());

        /// <summary>Hornea los renderers lejanos de la escena activa. Devuelve el resumen para el log.</summary>
        public static string Apply()
        {
            var list = new List<MeshRenderer>();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (IsFar(r.gameObject.name)) list.Add(r);
            return Apply(list);
        }

        /// <summary>¿El objeto es parte de la lejanía que se hornea? (por nombre: lo arman MapBuilder y luz26d).</summary>
        public static bool IsFar(string name) =>
            name == "FarRange" || name.StartsWith("MountainPines_") || name.StartsWith(FarTreesPrefix);

        public static string Apply(List<MeshRenderer> renderers)
        {
            var material = EnsureMaterial();
            if (material.shader == null || material.shader.name != ShaderName) return "falta el shader StylizedFar: no se horneó nada";

            var sunGo = GameObject.Find("Directional Light");
            var sun = sunGo != null ? sunGo.GetComponent<Light>() : null;
            Vector3 toSun = sun != null ? -sun.transform.forward : Vector3.up;
            Color sunColor = (sun != null ? FarLightingMath.SrgbToLinear(sun.color) : Color.white) * (sun != null ? sun.intensity : 1f);
            Color sky = FarLightingMath.SrgbToLinear(RenderSettings.ambientSkyColor);
            Color equator = FarLightingMath.SrgbToLinear(RenderSettings.ambientEquatorColor);
            Color ground = FarLightingMath.SrgbToLinear(RenderSettings.ambientGroundColor);
            Physics.SyncTransforms();

            int meshes = 0, vertices = 0, shadowed = 0;
            foreach (var r in renderers)
            {
                if (r == null || r.sharedMaterial == material) continue;
                var filter = r.GetComponent<MeshFilter>();
                var mesh = filter != null ? filter.sharedMesh : null;
                if (mesh == null || !mesh.isReadable) continue;
                var positions = mesh.vertices;
                var normals = mesh.normals;
                var colors = mesh.colors;
                if (normals.Length != positions.Length) continue;
                if (colors.Length != positions.Length)
                {
                    colors = new Color[positions.Length];
                    for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
                }
                var toWorld = r.transform.localToWorldMatrix;
                for (int i = 0; i < positions.Length; i++)
                {
                    Vector3 p = toWorld.MultiplyPoint3x4(positions[i]);
                    Vector3 n = toWorld.MultiplyVector(normals[i]).normalized;
                    float shadow = 1f;
                    if (Vector3.Dot(n, toSun) > 0f && Physics.Raycast(p + n * RayLift, toSun, ShadowRay, ~0, QueryTriggerInteraction.Ignore))
                    {
                        shadow = 0f;
                        shadowed++;
                    }
                    colors[i] = FarLightingMath.Shade(colors[i], n, toSun, sunColor, shadow, MapBuilder.SoftLightCurve, sky, equator, ground);
                }
                mesh.colors = colors;
                EditorUtility.SetDirty(mesh);
                r.sharedMaterial = material;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                EditorUtility.SetDirty(r);
                meshes++;
                vertices += positions.Length;
            }
            AssetDatabase.SaveAssets();
            return $"{meshes} mallas lejanas horneadas ({vertices} vértices, {shadowed} a la sombra) con StylizedFar (luz26b)";
        }
    }
}
