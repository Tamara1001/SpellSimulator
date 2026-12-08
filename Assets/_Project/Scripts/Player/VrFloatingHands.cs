using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] «Manitos flotantes» (KI-186, elegido por Tamara): del modelo de brazos queda solo la mano, cortada en la muñeca y tapada
    /// con un puño de manga. El rig no tiene hueso de giro del antebrazo, así que con brazo la piel de la muñeca se retorcía al girar
    /// la palma, y el brazo del modelo (0,51 m) se estiraba para llegar a la mano real. Sin brazo no hay ni torsión ni estiramiento.
    /// Se arma una sola vez al montar (sin allocations por frame). Lo usa también el avatar remoto.
    /// </summary>
    public static class VrFloatingHands
    {
        /// <summary>Un vértice con este peso (o más) en huesos del brazo se descarta.</summary>
        public const float ArmWeightCut = 0.5f;
        public const float CuffLength = 0.055f;
        public const float CuffOverlap = 0.018f;
        public const float CuffInflate = 1.15f;
        private const int CuffSegments = 14;

        private static readonly Color SleeveColor = new Color(0.17f, 0.21f, 0.36f, 1f);
        private static Material sleeveMaterial;
        private static Mesh cuffMesh;
        private static Mesh trimmedSource;
        private static Mesh trimmedCache;

        /// <summary>True si el hueso es del brazo (todo lo que no es la mano ni los dedos).</summary>
        public static bool IsArmBone(string name) =>
            name.StartsWith("forearm") || name.StartsWith("upper_arm") || name.StartsWith("deltoid") ||
            name.StartsWith("clavicle") || name.StartsWith("VR_Root") || name.StartsWith("VR_Arms");

        /// <summary>Parte de un vértice que mueven huesos del brazo (0..1).</summary>
        public static float ArmWeight(BoneWeight w, bool[] arm) =>
            (arm[w.boneIndex0] ? w.weight0 : 0f) + (arm[w.boneIndex1] ? w.weight1 : 0f) +
            (arm[w.boneIndex2] ? w.weight2 : 0f) + (arm[w.boneIndex3] ? w.weight3 : 0f);

        /// <summary>Qué huesos del renderer son del brazo, por índice.</summary>
        public static bool[] ArmMask(Transform[] bones)
        {
            var arm = new bool[bones.Length];
            for (int i = 0; i < bones.Length; i++) arm[i] = bones[i] == null || IsArmBone(bones[i].name);
            return arm;
        }

        /// <summary>
        /// Copia de la malla sin los triángulos del brazo. A los vértices que quedan se les pasa el peso del brazo a la mano
        /// (se renormaliza lo que no es brazo), así el borde del corte se mueve rígido con la mano y no se estira.
        /// </summary>
        public static Mesh TrimArms(Mesh source, Transform[] bones)
        {
            bool[] arm = ArmMask(bones);
            BoneWeight[] weights = source.boneWeights;
            var keep = new bool[weights.Length];
            for (int i = 0; i < weights.Length; i++) keep[i] = ArmWeight(weights[i], arm) < ArmWeightCut;

            Mesh mesh = Object.Instantiate(source);
            mesh.name = source.name + "_Manitos";
            mesh.hideFlags = HideFlags.HideAndDontSave;
            var triangles = new List<int>();
            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                int[] t = source.GetTriangles(sub);
                triangles.Clear();
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    if (!keep[t[i]] || !keep[t[i + 1]] || !keep[t[i + 2]]) continue;
                    triangles.Add(t[i]); triangles.Add(t[i + 1]); triangles.Add(t[i + 2]);
                }
                mesh.SetTriangles(triangles, sub);
            }
            for (int i = 0; i < weights.Length; i++)
                if (keep[i]) weights[i] = WithoutArm(weights[i], arm);
            mesh.boneWeights = weights;
            return mesh;
        }

        private static BoneWeight WithoutArm(BoneWeight w, bool[] arm)
        {
            if (arm[w.boneIndex0]) w.weight0 = 0f;
            if (arm[w.boneIndex1]) w.weight1 = 0f;
            if (arm[w.boneIndex2]) w.weight2 = 0f;
            if (arm[w.boneIndex3]) w.weight3 = 0f;
            float sum = w.weight0 + w.weight1 + w.weight2 + w.weight3;
            if (sum <= 1e-5f) return w;
            w.weight0 /= sum; w.weight1 /= sum; w.weight2 /= sum; w.weight3 /= sum;
            return w;
        }

        /// <summary>
        /// Borde del corte en una mano: centro y radio en el espacio local del hueso de la muñeca, y la dirección (local) hacia el
        /// codo. <paramref name="trimmed"/> es la malla de <see cref="TrimArms"/>; <paramref name="source"/> la original. False si no hay borde.
        /// </summary>
        public static bool CutRing(Mesh source, Mesh trimmed, Transform[] bones, Transform wrist, Transform forearm,
            out Vector3 center, out float radius, out Vector3 towardElbow)
        {
            center = Vector3.zero; radius = 0f;
            towardElbow = wrist.InverseTransformDirection(forearm.position - wrist.position).normalized;
            int wristIndex = System.Array.IndexOf(bones, wrist);
            if (wristIndex < 0) return false;
            Matrix4x4 toWrist = trimmed.bindposes[wristIndex];
            bool[] arm = ArmMask(bones);
            BoneWeight[] original = source.boneWeights;
            Vector3[] vertices = source.vertices;
            var kept = new bool[vertices.Length];
            for (int i = 0; i < kept.Length; i++) kept[i] = ArmWeight(original[i], arm) < ArmWeightCut;

            // Borde = vértice que queda y comparte un triángulo con uno que se fue, y que es de esta mano.
            string side = wrist.name.Substring(wrist.name.Length - 2);
            var edge = new HashSet<int>();
            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                int[] t = source.GetTriangles(sub);
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    int a = t[i], b = t[i + 1], c = t[i + 2];
                    if (kept[a] && kept[b] && kept[c]) continue;
                    if (!kept[a] && !kept[b] && !kept[c]) continue;
                    if (kept[a]) edge.Add(a);
                    if (kept[b]) edge.Add(b);
                    if (kept[c]) edge.Add(c);
                }
            }
            var points = new List<Vector3>();
            foreach (int v in edge)
            {
                Transform main = bones[MainBone(original[v])];
                if (main == null || !main.name.EndsWith(side)) continue;
                points.Add(toWrist.MultiplyPoint3x4(vertices[v]));
            }
            if (points.Count < 3) return false;
            for (int i = 0; i < points.Count; i++) center += points[i];
            center /= points.Count;
            for (int i = 0; i < points.Count; i++) radius += Vector3.ProjectOnPlane(points[i] - center, towardElbow).magnitude;
            radius /= points.Count;
            return radius > 1e-4f;
        }

        private static int MainBone(BoneWeight w)
        {
            int best = w.boneIndex0; float max = w.weight0;
            if (w.weight1 > max) { best = w.boneIndex1; max = w.weight1; }
            if (w.weight2 > max) { best = w.boneIndex2; max = w.weight2; }
            if (w.weight3 > max) best = w.boneIndex3;
            return best;
        }

        /// <summary>
        /// Deja solo las manos en <paramref name="skin"/> y agrega un puño de manga en cada muñeca. Devuelve los dos puños
        /// (izquierdo, derecho); null si el esqueleto no tiene las muñecas esperadas.
        /// </summary>
        public static Transform[] Apply(SkinnedMeshRenderer skin, Dictionary<string, Transform> bones, int layer)
        {
            Mesh source = skin.sharedMesh;
            // En la build hace falta Read/Write en el FBX (FPS_Arms_VR.fbx: isReadable); si no, quedan los brazos.
            if (source == null || !source.isReadable) return null;
            if (!bones.TryGetValue("hand.L", out Transform wristL) || !bones.TryGetValue("forearm.L", out Transform foreL) ||
                !bones.TryGetValue("hand.R", out Transform wristR) || !bones.TryGetValue("forearm.R", out Transform foreR)) return null;
            Transform[] skinBones = skin.bones;
            // La malla recortada se comparte (manos locales y de cada jugador remoto): mismo modelo, mismos huesos por índice.
            if (trimmedCache == null || trimmedSource != source) { trimmedCache = TrimArms(source, skinBones); trimmedSource = source; }
            Mesh trimmed = trimmedCache;
            var cuffs = new Transform[2];
            cuffs[0] = Cuff(source, trimmed, skinBones, wristL, foreL, layer);
            cuffs[1] = Cuff(source, trimmed, skinBones, wristR, foreR, layer);
            skin.sharedMesh = trimmed;
            return cuffs;
        }

        private static Transform Cuff(Mesh source, Mesh trimmed, Transform[] bones, Transform wrist, Transform forearm, int layer)
        {
            if (!CutRing(source, trimmed, bones, wrist, forearm, out Vector3 center, out float radius, out Vector3 towardElbow)) return null;
            var go = new GameObject("Puño_" + wrist.name);
            if (layer >= 0) go.layer = layer;
            Transform cuff = go.transform;
            cuff.SetParent(wrist, false);
            cuff.localPosition = center + towardElbow * (CuffLength * 0.5f - CuffOverlap);
            cuff.localRotation = Quaternion.FromToRotation(Vector3.up, towardElbow);
            float width = radius * CuffInflate;
            cuff.localScale = new Vector3(width, CuffLength, width);
            go.AddComponent<MeshFilter>().sharedMesh = CuffMesh();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Material material = SleeveMaterial();
            if (material != null) renderer.sharedMaterial = material;
            return cuff;
        }

        private static Material SleeveMaterial()
        {
            if (sleeveMaterial != null) return sleeveMaterial;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return null;
            sleeveMaterial = new Material(shader) { name = "ManosManga", hideFlags = HideFlags.HideAndDontSave };
            sleeveMaterial.SetColor("_BaseColor", SleeveColor);
            sleeveMaterial.SetFloat("_Smoothness", 0.15f);
            sleeveMaterial.SetFloat("_Metallic", 0f);
            return sleeveMaterial;
        }

        /// <summary>Tubo de radio 1 y alto 1 centrado en el origen (eje Y), con tapa en el extremo +Y (el del codo).</summary>
        public static Mesh CuffMesh()
        {
            if (cuffMesh != null) return cuffMesh;
            int n = CuffSegments;
            var vertices = new Vector3[n * 2 + n + 1];
            var normals = new Vector3[vertices.Length];
            var triangles = new int[n * 6 + n * 3];
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                var radial = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                vertices[i] = radial + Vector3.down * 0.5f;
                vertices[n + i] = radial + Vector3.up * 0.5f;
                normals[i] = normals[n + i] = radial;
                vertices[2 * n + i] = radial + Vector3.up * 0.5f;
                normals[2 * n + i] = Vector3.up;
            }
            int capCenter = 3 * n;
            vertices[capCenter] = Vector3.up * 0.5f;
            normals[capCenter] = Vector3.up;
            int k = 0;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                // Caras hacia afuera (Unity: horario visto desde afuera).
                triangles[k++] = i; triangles[k++] = n + i; triangles[k++] = j;
                triangles[k++] = j; triangles[k++] = n + i; triangles[k++] = n + j;
                triangles[k++] = capCenter; triangles[k++] = 2 * n + j; triangles[k++] = 2 * n + i;
            }
            cuffMesh = new Mesh { name = "ManosPuño", hideFlags = HideFlags.HideAndDontSave, vertices = vertices, normals = normals, triangles = triangles };
            cuffMesh.RecalculateBounds();
            return cuffMesh;
        }
    }
}
