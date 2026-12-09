using UnityEditor;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Cinturon de cuero (bloque 5 de la octava tanda): tira enrollada en espiral sobre una mesa, con hebilla, bolsitas y
    /// cartuchos de tinta (FBX Escritura/SM_Belt, origen en el centro de la espiral). Mide ~0.35 m de lado. Se apoya en la
    /// mesa de alquimia del segundo piso de la torre: a la vista, pero hay que subir a buscarlo. Idempotente: borra el
    /// anterior por nombre. Sin luz ni brillo propio (es un objeto comun, no magico).
    /// </summary>
    public static class MapBelt
    {
        public const string ObjectName = "Belt";

        /// <summary>
        /// Lugar libre en la cubierta de la mesa de alquimia (local a la mesa, pivote en el piso): extremo +X, lado +Z,
        /// lejos de los frascos (x &lt;= 0.35) y del portatubos (x 0.4-0.8, z -0.3). Ver TowerProps.Alchemy.
        /// </summary>
        // piso-dibujo20: la mesa larga del piso de dibujo (X local hacia el muro, +Z hacia la llegada): en la fila de atras, al medio, entre las
        // herramientas de la punta de adentro (x <= -0.3) y los libros y el cartel (x >= 0.2).
        private static readonly Vector3 AlchemyTableLocalSpot = new Vector3(-0.05f, 0.822f, -0.18f);
        private const string AlchemyTableName = "StudyTable";
        private const float AlchemyTableYaw = 0f;
        private const float YawOnTable = -35f;

        // Caja del collider (la de la tira que antes se armaba por codigo).
        private static readonly Vector3 ColliderCenter = new Vector3(-0.0078f, 0.04f, -0.0069f);
        private static readonly Vector3 ColliderSize = new Vector3(0.3139f, 0.08f, 0.3178f);

        /// <summary>Punto de apoyo del cinturon (cubierta de la mesa de alquimia; si no existe, la misma cuenta desde la torre).</summary>
        public static Vector3 AlchemyTableSpot()
        {
            var table = GameObject.Find(AlchemyTableName);
            if (table != null) return table.transform.TransformPoint(AlchemyTableLocalSpot);
            return MapBuilder.TowerOrigin() + TowerProps.StudyTableCenter + Quaternion.Euler(0f, TowerProps.StudyTableYaw, 0f) * AlchemyTableLocalSpot;
        }

        public static void Build(Transform map, Material material, Vector3 origin)
        {
            var old = GameObject.Find(ObjectName);
            if (old != null) Object.DestroyImmediate(old);

            Mesh mesh = WhaProps.PiecesMesh(WhaProps.Writing + "SM_Belt", "Belt");
            float yaw = YawOnTable;
            var table = GameObject.Find(AlchemyTableName);
            if (table != null) yaw += table.transform.eulerAngles.y;
            var go = MapBuilder.Place(ObjectName, map, mesh, material, origin, Quaternion.Euler(0f, yaw, 0f));

            // Collider un poco mas alto que la tira para que sea facil de apuntar.
            var box = go.AddComponent<BoxCollider>();
            box.center = ColliderCenter;
            box.size = ColliderSize;

            go.AddComponent<SpellSimulator.World.Belt>();
            Undo.RegisterCreatedObjectUndo(go, ObjectName);
        }
    }
}
