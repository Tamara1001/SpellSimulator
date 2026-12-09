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

        /// <summary>Centro del montante delantero del FBX a <paramref name="y"/> m del piso (marco del FBX, frente a +Z): el de CanvasDesigns.Easel.</summary>
        public static Vector3 FrontLeg(float side, float y)
        {
            float t = Mathf.Clamp01(y / LegTop);
            return new Vector3(side * Mathf.Lerp(LegHalf, LegHalf - 0.07f, t), y, Mathf.Lerp(FrontBottomZ, FrontTopZ, t));
        }

        // Montantes delanteros del FBX (CanvasDesigns.Easel con width 0,9): separación abajo, alto total y grosor.
        private const float LegHalf = 0.9f * 0.5f + 0.12f, LegTop = LegHeight + 0.05f, LegThick = 0.07f;

        /// <summary>
        /// Respaldo, brazos y repisa del papel de la torre (modelos17, Tamara: «el lienzo parece flotando»): el FBX está hecho para un lienzo de
        /// 0,9 × 1,2 y el papel es mucho más chico y va parado, así que quedaba suelto entre los montantes y 45 cm sobre el tablero.
        /// El respaldo es el de los atriles de práctica (listones detrás de los bordes, centro abierto); dos brazos por lado lo atan a los
        /// montantes y la repisa, bajo el borde de abajo del papel, va de montante a montante. Todo en el marco del FBX, transformado por <paramref name="m"/>.
        /// </summary>
        private static void Backing(LowPolyMesh b, Matrix4x4 m, Vector3 paper, float size)
        {
            Quaternion rot = m.rotation;
            // En el marco del FBX el papel mira a +Z (a quien dibuja): su «detrás» es −Z, que es el +Z del marco del papel girado 180°.
            Quaternion paperRot = rot * Quaternion.Euler(0f, 180f, 0f);
            Vector3 center = m.MultiplyPoint3x4(paper);
            MapTutorialStations.PaperBacking(b, center, paperRot, size);

            float half = size * 0.5f;
            float slatOut = half - MapTutorialStations.BackingOverlap + MapTutorialStations.BackingSlat;   // borde de afuera del respaldo
            float slatZ = paper.z - 0.002f - MapTutorialStations.BackingThick * 0.5f;
            foreach (float s in new[] { -1f, 1f })
                foreach (float dy in new[] { half - 0.06f, -(half - 0.06f) })
                {
                    float y = paper.y + dy;
                    Vector3 leg = FrontLeg(s, y);
                    Vector3 from = new Vector3(s * (slatOut - 0.02f), y, slatZ);
                    Vector3 to = new Vector3(leg.x, y, leg.z);
                    Beam(b, m.MultiplyPoint3x4(from), m.MultiplyPoint3x4(to), 0.035f, Wood);
                }

            // Repisa: su cara de arriba en el borde de abajo del papel; de montante a montante y de los montantes a 7 cm delante del papel.
            float yb = paper.y - half - MapTutorialStations.LedgeThick * 0.5f;
            Vector3 legL = FrontLeg(-1f, yb), legR = FrontLeg(1f, yb);
            float zBack = Mathf.Min(legL.z, paper.z) - LegThick * 0.5f, zFront = paper.z + 0.07f;
            float width = legR.x - legL.x + LegThick;
            Vector3 ledge = new Vector3(0f, yb, (zBack + zFront) * 0.5f);
            b.Box(Matrix4x4.TRS(m.MultiplyPoint3x4(ledge), rot, Vector3.one), new Vector3(width, MapTutorialStations.LedgeThick, zFront - zBack), Wood, Trim);
            Vector3 lip = new Vector3(0f, yb + 0.012f, zFront - 0.007f);
            b.Box(Matrix4x4.TRS(m.MultiplyPoint3x4(lip), rot, Vector3.one), new Vector3(width, 0.03f, 0.014f), DarkWood);
        }

        private static readonly Color Wood = new Color(0.55f, 0.38f, 0.22f), DarkWood = new Color(0.36f, 0.24f, 0.15f), Trim = new Color(0.68f, 0.5f, 0.3f);

        private static void Beam(LowPolyMesh b, Vector3 a, Vector3 c, float thick, Color color)
        {
            Vector3 axis = c - a;
            if (axis.sqrMagnitude < 1e-8f) return;
            b.Box(Matrix4x4.TRS((a + c) * 0.5f, Quaternion.FromToRotation(Vector3.right, axis), Vector3.one), new Vector3(axis.magnitude + thick, thick, thick), color);
        }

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
        public static void Bake(LowPolyMesh b, Transform root, Vector3 paperLocal, float paperSize = 0f)
        {
            // El frente del FBX (+Z) mira a quien dibuja (−Z de root): girado 180°.
            Quaternion turn = Quaternion.Euler(0f, 180f, 0f);
            Vector3 onModel = PaperPointOnModel(paperLocal.y);
            Vector3 t = new Vector3(paperLocal.x, 0f, paperLocal.z) - turn * new Vector3(onModel.x, 0f, onModel.z);
            Matrix4x4 m = Matrix4x4.TRS(t, turn, Vector3.one);
            WhaProps.BakePieces(b, Model, m);
            if (paperSize > 0f) Backing(b, m, onModel, paperSize);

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
