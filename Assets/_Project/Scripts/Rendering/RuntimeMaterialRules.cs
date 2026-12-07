namespace SpellSimulator.Rendering
{
    /// <summary>
    /// Reglas puras (sin Unity) de qué shaders sirven en la build con URP (KI-178). Las usa <see cref="RuntimeMaterials"/> y el
    /// chequeo del smoke; se testean en EditMode.
    /// </summary>
    public static class RuntimeMaterialRules
    {
        /// <summary>Prefijos de shaders del pipeline integrado: con URP se ven magenta.</summary>
        private static readonly string[] BuiltInPrefixes = { "Legacy Shaders/", "Mobile/", "Nature/", "Particles/", "Standard", "Autodesk Interactive" };

        /// <summary>
        /// Material por defecto que <c>GameObject.CreatePrimitive</c> pone en el Editor con URP. En la build no existe y la primitiva
        /// sale con el Default-Material (Standard): un renderer con este material (o una instancia, «Lit (Instance)») es un magenta
        /// seguro en el visor.
        /// </summary>
        public const string EditorDefaultMaterialName = "Lit";

        /// <summary>True si un shader con este nombre lo dibuja URP (no es de error ni del pipeline integrado).</summary>
        public static bool IsUrpSafeName(string shaderName)
        {
            if (string.IsNullOrEmpty(shaderName)) return false;
            if (shaderName == RuntimeMaterials.ErrorShaderName) return false;
            for (int i = 0; i < BuiltInPrefixes.Length; i++)
                if (shaderName.StartsWith(BuiltInPrefixes[i], System.StringComparison.Ordinal)) return false;
            return true;
        }

        /// <summary>True si el nombre de material es el por defecto del Editor o una instancia suya («Lit», «Lit (Instance)»...).</summary>
        public static bool IsEditorDefaultName(string materialName)
        {
            if (string.IsNullOrEmpty(materialName)) return false;
            string n = materialName;
            const string suffix = " (Instance)";
            while (n.EndsWith(suffix, System.StringComparison.Ordinal)) n = n.Substring(0, n.Length - suffix.Length);
            return n == EditorDefaultMaterialName;
        }
    }
}
