using UnityEditor;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Caballete de la torre con el FBX <c>Muebles/SM_Caballete_Torre_90x120</c> (decisión de Tamara, 2026-12-07) para un papel que ya
    /// está ubicado: el papel NO se mueve (KI-198: a 1,30 m del piso, de cara a quien dibuja), el caballete se acomoda detrás. El FBX es el
    /// mismo armado que <c>CanvasDesigns.Easel</c> para un lienzo de 0,9 × 1,2: el plano del lienzo está 3,5 cm delante de los montantes
    /// delanteros, que se inclinan hacia atrás. Se busca la altura del papel sobre ese plano y se corre el caballete para que el papel
    /// quede justo ahí. Las colisiones salen de las cajas <c>COL_</c> del FBX (patas y tablero, por fuera del papel) y se llaman
    /// «Col_Post», como las de KI-198 (HarnessTutorials las saltea al apuntar).
    /// </summary>
    internal static class TowerEaselModel
    {
        public const string Model = WhaProps.Furniture + "SM_Caballete_Torre_90x120";

        // Geometría del FBX (la de CanvasDesigns.Easel con width 0,9 y height 1,2; ver medidas_atriles.txt: SLOT_Lienzo (0; 1,156; 0,099)).
        private const float LegHeight = 1.2f + 0.55f;
        private const float Depth = LegHeight / 1.9f;
        private const float FrontBottomZ = 0.3f * Depth, FrontTopZ = -0.05f * Depth;
        private const float FaceOffset = 0.035f;

        public static bool Available => AssetDatabase.LoadAssetAtPath<GameObject>($"{WhaProps.Folder}/{Model}.fbx") != null;

        /// <summary>
        /// Punto del FBX (su marco, frente a +Z) donde queda el centro de un papel a <paramref name="height"/> m del piso, sobre el plano
        /// del lienzo del caballete.
        /// </summary>
        public static Vector3 PaperPointOnModel(float height)
        {
            float lean = Mathf.Atan2(FrontBottomZ - FrontTopZ, LegHeight);
            Vector3 face = new Vector3(0f, Mathf.Sin(lean), Mathf.Cos(lean));
            float y = height - face.y * FaceOffset;                                    // altura sobre los montantes
            float z = FrontBottomZ + (FrontTopZ - FrontBottomZ) * y / LegHeight;
            return new Vector3(0f, y, z) + face * FaceOffset;
        }

        /// <summary>
        /// Hornea el caballete en <paramref name="b"/>, en el marco de <paramref name="root"/> (Y = 0 en el suelo, +Z de quien dibuja hacia el
        /// objetivo), detrás del papel con centro <paramref name="paperLocal"/>, y agrega sus colisiones como hijos «Col_Post» de root.
        /// </summary>
        public static void Bake(LowPolyMesh b, Transform root, Vector3 paperLocal)
        {
            // El frente del FBX (+Z) mira a quien dibuja (−Z de root): girado 180°.
            Quaternion turn = Quaternion.Euler(0f, 180f, 0f);
            Vector3 onModel = PaperPointOnModel(paperLocal.y);
            Vector3 t = new Vector3(paperLocal.x, 0f, paperLocal.z) - turn * new Vector3(onModel.x, 0f, onModel.z);
            Matrix4x4 m = Matrix4x4.TRS(t, turn, Vector3.one);
            WhaProps.BakePieces(b, Model, m);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{WhaProps.Folder}/{Model}.fbx");
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.name.StartsWith("COL_", System.StringComparison.Ordinal) || mf.sharedMesh == null) continue;
                Matrix4x4 toRoot = prefab.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                Matrix4x4 full = m * toRoot;
                Bounds bb = mf.sharedMesh.bounds;
                var col = new GameObject("Col_Post");
                col.transform.SetParent(root, false);
                col.transform.localPosition = full.MultiplyPoint3x4(bb.center);
                col.transform.localRotation = full.rotation;
                col.AddComponent<BoxCollider>().size = Vector3.Scale(bb.size, full.lossyScale);
            }
        }
    }
}
