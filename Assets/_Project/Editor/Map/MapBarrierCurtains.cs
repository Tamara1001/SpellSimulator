using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using SpellSimulator.Rendering;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Cortinas de las barreras magicas del tutorial (barreras14, Tamara 2026-12-08: «parecen cilindros violetas»). Cada reja de luz
    /// de <see cref="MapTutorial"/> (las de la terraza sobre las almenas, la de la puerta, la de la rampa de la terraza y la del paso al
    /// centro de cristal) lleva entre sus barrotes un velo con el shader <c>SpellSimulator/MagicBarrier</c>: runas que suben, ondas,
    /// chispas suaves, brillo al pie y borde por fresnel. Las cortinas son hijas de la reja: se prenden, se apagan y (la del centro) se
    /// hunden con ella. Las arma <see cref="MapTutorial.Build"/>, junto con las rejas (en cada Build).
    /// </summary>
    public static class MapBarrierCurtains
    {
        public const string MaterialPath = "Assets/_Project/Materials/MagicBarrier.mat";
        public const string ShaderName = "SpellSimulator/MagicBarrier";
        public const string CurtainName = "MagicCurtain";

        /// <summary>El material de las cortinas (lo crea la primera vez). Null si el shader no esta importado.</summary>
        public static Material EnsureMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat != null) return mat;
            var shader = Shader.Find(ShaderName);
            if (shader == null) { Debug.LogError($"[Mapa] falta el shader {ShaderName}: no armo las cortinas de la barrera"); return null; }
            mat = new Material(shader) { name = "MagicBarrier" };
            AssetDatabase.CreateAsset(mat, MaterialPath);
            return mat;
        }

        /// <summary>
        /// Pone (o rehace) las cuatro cortinas bajo <paramref name="tutorialRoot"/> (el <c>TowerTutorial</c>, al pie de la torre).
        /// Devuelve cuantas puso; las rejas que no encuentra se saltean con un aviso.
        /// </summary>
        public static int AddAll(Transform tutorialRoot)
        {
            var mat = EnsureMaterial();
            if (mat == null || tutorialRoot == null) return 0;
            Transform active = tutorialRoot.Find("TutorialActive");
            if (active == null) { Debug.LogWarning("[Mapa] cortinas: no hay TutorialActive"); return 0; }
            int n = 0;

            // Rejas de la terraza: anillo cerrado sobre las almenas, en el radio de los barrotes (MapTutorial.Barrier).
            Transform cage = active.Find("BarrierCage");
            if (cage != null)
            {
                float y0 = TowerBuilder.TerraceY + TowerBuilder.ParapetHeight, y1 = TowerBuilder.TerraceY + 3.3f;
                var ring = MagicCurtainMesh.Arc(TowerBuilder.TerraceRadius + 0.25f, 0f, 360f, y0, 60);
                var loop = new Vector3[60];
                System.Array.Copy(ring, loop, 60);   // el anillo se cierra solo: sin repetir el primer punto
                n += Put(cage, "Terrace", MagicCurtainMesh.Strip("Tutorial_BarrierCurtain_Terrace", loop, y1 - y0, true), mat);

                // Reja de la puerta (los mismos 6 barrotes, del piso al dintel), en otra malla para que no la estire el anillo.
                float z = -(TowerBuilder.BaseRadius + 0.1f), hw = TowerBuilder.DoorWidth * 0.5f;
                var door = new[] { new Vector3(-hw, 0f, z), new Vector3(0f, 0f, z), new Vector3(hw, 0f, z) };
                n += Put(cage, "Door", MagicCurtainMesh.Strip("Tutorial_BarrierCurtain_Door", door, TowerBuilder.DoorHeight, false), mat);
            }
            else Debug.LogWarning("[Mapa] cortinas: no hay BarrierCage");

            // Reja de la rampa de la terraza (MapTutorial.TerraceGate): radial, del borde del hueco al parapeto, del piso a 3 m.
            Transform gate = active.Find("TerraceGate");
            if (gate != null)
            {
                float y = TowerBuilder.TerraceY, a = TerraceRules.GateAngle;
                float r0 = TowerBuilder.RampInner - 0.1f, r1 = TowerBuilder.TerraceRadius + 0.05f;
                var line = new[] { TowerBuilder.Polar(r0, a, y), TowerBuilder.Polar((r0 + r1) * 0.5f, a, y), TowerBuilder.Polar(r1, a, y) };
                n += Put(gate, "Gate", MagicCurtainMesh.Strip("Tutorial_BarrierCurtain_TerraceGate", line, 3f, false), mat);
            }
            else Debug.LogWarning("[Mapa] cortinas: no hay TerraceGate");

            // Paso al centro de cristal (MapTutorial.CenterGate): en el espacio de los barrotes (+X a lo largo, base en y = 0), con el
            // mismo arco suave arriba; es hija de Bars, asi que se hunde con ellos al abrirse.
            Transform bars = active.Find("TerraceCenterGate/Bars");
            if (bars != null)
            {
                float width = 2f * TowerBuilder.RampInner * Mathf.Sin(TerraceRules.CenterGateHalfArc * Mathf.Deg2Rad);
                const float height = 2.1f;
                const int count = 9;
                var pts = new Vector3[count];
                var hs = new float[count];
                for (int i = 0; i < count; i++)
                {
                    float k = i / (float)(count - 1);
                    pts[i] = new Vector3(Mathf.Lerp(-width * 0.5f + 0.06f, width * 0.5f - 0.06f, k), 0f, 0f);
                    hs[i] = height * (0.86f + 0.14f * Mathf.Sin(k * Mathf.PI));
                }
                n += Put(bars, "Center", MagicCurtainMesh.Strip("Tutorial_BarrierCurtain_Center", pts, hs, false), mat);
            }
            else Debug.LogWarning("[Mapa] cortinas: no hay TerraceCenterGate/Bars");
            return n;
        }

        /// <summary>Cuelga la cortina de <paramref name="parent"/> en su mismo espacio (rehace la que hubiera con ese nombre).</summary>
        private static int Put(Transform parent, string suffix, Mesh mesh, Material mat)
        {
            string name = CurtainName + "_" + suffix;
            Transform old = parent.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var go = MapBuilder.Place(name, parent, MapBuilder.SaveMesh(mesh), mat, parent.position, parent.rotation);
            go.transform.localScale = Vector3.one;
            go.isStatic = false;
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            Undo.RegisterCreatedObjectUndo(go, name);
            return 1;
        }
    }
}
