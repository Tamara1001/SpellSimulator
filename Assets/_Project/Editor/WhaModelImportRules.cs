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
        public const string TreesFolder = "/_Project/Art/Models/Trees/";   // arboles CC0 de Quaternius (opcion B), tambien horneados

        private void OnPreprocessModel()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.Contains(Folder) && !path.Contains(TreesFolder)) return;
            var importer = (ModelImporter)assetImporter;
            importer.isReadable = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.addCollider = false;
        }
    }
}
