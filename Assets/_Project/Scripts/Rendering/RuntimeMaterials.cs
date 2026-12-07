using UnityEngine;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// Materiales creados en runtime que se ven igual en el Editor y en la build (KI-178).
    /// <para>Trampa: en el Editor <see cref="GameObject.CreatePrimitive"/> pone el material por defecto de URP (<c>Lit.mat</c>, que
    /// solo existe en el Editor), pero en la build pone el <c>Default-Material</c> con shader <c>Standard</c>, que URP no dibuja: sale
    /// MAGENTA. Lo mismo pasa con <see cref="Shader.Find"/> de un shader que ningún asset de la build usa (devuelve null).</para>
    /// <para>Arreglo de raíz: las plantillas viven en <c>Resources/Rendering</c> (todo lo que está en Resources entra en la build con
    /// su shader y sus variantes) y se clonan. Toda primitiva creada en runtime que no reciba su propio material debe pasar por
    /// <see cref="Primitive"/> o <see cref="Lit(Color, string)"/>. <c>HarnessPlaySmoke.CheckRuntimeMaterials</c> lo vigila.</para>
    /// </summary>
    public static class RuntimeMaterials
    {
        /// <summary>Rutas (Resources) de las plantillas: URP/Lit y URP/Unlit sin texturas ni keywords.</summary>
        public const string LitPath = "Rendering/RuntimeLit", UnlitPath = "Rendering/RuntimeUnlit";
        /// <summary>Shader que dibuja los materiales sin soporte en lugar de dejarlos invisibles (el magenta).</summary>
        public const string ErrorShaderName = "Hidden/InternalErrorShader";

        private static Material litTemplate, unlitTemplate, sharedLit;

        // Con Enter Play Mode sin recarga de dominio el estado estático sobreviviría entre sesiones de Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            litTemplate = null;
            unlitTemplate = null;
            sharedLit = null;
        }

        /// <summary>
        /// Un único URP/Lit blanco compartido (no destruirlo): plan B para primitivas cuyo dueño no les pasó material y que se
        /// tiñen con <see cref="MaterialPropertyBlock"/> (<c>_BaseColor</c>). Así no quedan con el material por defecto (magenta).
        /// </summary>
        public static Material SharedLit => sharedLit != null ? sharedLit : (sharedLit = Lit(Color.white, "RuntimeLitShared"));

        /// <summary>Material nuevo URP/Lit del color pedido (instancia propia: destruirla con su dueño).</summary>
        public static Material Lit(Color color, string name = "RuntimeLit") => Make(ref litTemplate, LitPath, "Universal Render Pipeline/Lit", color, name);

        /// <summary>Material nuevo URP/Unlit del color pedido (no le afecta la luz).</summary>
        public static Material Unlit(Color color, string name = "RuntimeUnlit") => Make(ref unlitTemplate, UnlitPath, "Universal Render Pipeline/Unlit", color, name);

        /// <summary>
        /// <see cref="GameObject.CreatePrimitive"/> con un material URP/Lit propio (nunca el material por defecto) y sin collider si
        /// <paramref name="keepCollider"/> es false. El material queda en el renderer: quien lo crea lo destruye.
        /// </summary>
        public static GameObject Primitive(PrimitiveType type, Color color, bool keepCollider = false, string materialName = "RuntimeLit")
        {
            GameObject go = GameObject.CreatePrimitive(type);
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null)
                {
                    col.enabled = false;
                    Object.Destroy(col);
                }
            }
            go.GetComponent<Renderer>().sharedMaterial = Lit(color, materialName);
            return go;
        }

        /// <summary>True si las plantillas están en Resources (si no, se cae a <see cref="Shader.Find"/>, que puede fallar en la build).</summary>
        public static bool TemplatesPresent => Resources.Load<Material>(LitPath) != null && Resources.Load<Material>(UnlitPath) != null;

        /// <summary>
        /// True si el shader se dibuja con URP en la build: existe, es soportado, no es el de error y no es uno del pipeline
        /// integrado (Standard, Legacy, Mobile, Nature...) que URP pinta de magenta. Ver <see cref="RuntimeMaterialRules"/>.
        /// </summary>
        public static bool IsUrpSafe(Shader shader) => shader != null && shader.isSupported && RuntimeMaterialRules.IsUrpSafeName(shader.name);

        private static Material Make(ref Material template, string path, string shaderName, Color color, string name)
        {
            if (template == null) template = Resources.Load<Material>(path);
            Material material;
            if (template != null) material = new Material(template);
            else
            {
                // Plan B: si falta la plantilla, el shader buscado por nombre; si tampoco está, Sprites/Default (Always Included).
                Debug.LogWarning($"[RuntimeMaterials] Falta Resources/{path}.mat: uso Shader.Find (puede salir magenta en la build).");
                Shader shader = Shader.Find(shaderName);
                if (shader == null) shader = Shader.Find("Sprites/Default");
                material = new Material(shader);
            }
            material.name = name;
            material.color = color;
            return material;
        }
    }
}
