using UnityEditor;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Importacion de los modelos de Tools/Blender/WHA (Assets/_Project/Art/Models/WHA): legibles por script, porque el mapa no
    /// los usa tal cual sino que los hornea a mallas LowPolyMesh (WhaProps: color de vertice, detalle, veta y contorno de tinta).
    /// Sin camaras, luces ni colliders importados.
    /// </summary>
    public class WhaModelImportRules : AssetPostprocessor
    {
        public const string Folder = "/_Project/Art/Models/WHA/";

        private void OnPreprocessModel()
        {
            if (!assetPath.Replace('\\', '/').Contains(Folder)) return;
            var importer = (ModelImporter)assetImporter;
            importer.isReadable = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.addCollider = false;
        }
    }
}
