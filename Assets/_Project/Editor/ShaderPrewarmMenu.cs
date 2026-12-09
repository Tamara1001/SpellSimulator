using System.IO;
using SpellSimulator.Rendering;
using UnityEditor;
using UnityEngine;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Menú del precalentado de shaders (opt-faseB-cpu). Los estados gráficos se graban en la PC1 con un build lanzado con
    /// <c>-shaders-grabar</c> (se guardan al salir en la carpeta de datos del jugador) y se traen al proyecto con este menú, a
    /// <c>Assets/_Project/Resources/Warmup/</c>, donde <see cref="ShaderPrewarm"/> los busca por API gráfica.
    /// </summary>
    public static class ShaderPrewarmMenu
    {
        private const string TargetFolder = "Assets/_Project/Resources/" + ShaderPrewarmPlan.ResourcesFolder;

        [MenuItem("SpellSimulator/Shaders/Importar estados grabados (.graphicsstate)…")]
        private static void ImportRecorded()
        {
            string start = Application.persistentDataPath;
            string source = EditorUtility.OpenFilePanel("Estados gráficos grabados con -shaders-grabar", start, "graphicsstate");
            if (string.IsNullOrEmpty(source)) return;
            string name = Path.GetFileName(source);
            if (!name.StartsWith(ShaderPrewarmPlan.GraphicsStatePrefix))
            {
                EditorUtility.DisplayDialog("Precalentado", $"El archivo debería llamarse {ShaderPrewarmPlan.GraphicsStatePrefix}<API>.graphicsstate.", "OK");
                return;
            }
            Directory.CreateDirectory(TargetFolder);
            string target = TargetFolder + "/" + name;
            File.Copy(source, target, true);
            AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceUpdate);
            Debug.Log($"[Shaders] Importado {target}. Se usa en el próximo build con esa API gráfica.");
        }

        [MenuItem("SpellSimulator/Shaders/Abrir carpeta de grabaciones")]
        private static void OpenRecordings() => EditorUtility.RevealInFinder(Application.persistentDataPath);
    }
}
