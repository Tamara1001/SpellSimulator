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
        /// <summary>Largo (m) de la manga (manos9b).</summary>
        public const float CuffLength = 0.085f;
        /// <summary>
        /// Largo (m) de la manga en PC (manos31): más larga que en VR, así al mirar para abajo se ve ropa hasta el borde de la vista y no el
        /// brazo cortado por la cámara.
        /// </summary>
        public const float PcSleeveLength = 0.2f;
        /// <summary>Cuánto pasa (m) la boca de la manga del punto del corte más cercano a los dedos: el hueco del corte nunca queda a la vista.</summary>
        public const float CuffOverlap = 0.004f;
        /// <summary>Cuánto más ancha es la manga del lado del codo que en la boca (se abre hacia el codo).</summary>
        public const float SleeveFlare = 1.45f;
        private const int CuffSegments = 18;

        /// <summary>Puño de la túnica por defecto (<c>Masculine_Cuff.mat</c>) y tono del puño respecto de la túnica elegida (como el avatar).</summary>
        private static readonly Color DefaultCuffColor = new Color(0.843f, 0.765f, 0.62f, 1f);
        public const float CuffTone = 0.88f;

        /// <summary>
        /// Perfil de la manga (radio, alto) en unidades del puño: alto -0,5 = boca (muñeca), +0,5 = codo. Empieza adentro de la boca
        /// (se ve tela al mirar adentro), dobladillo enrollado, se abre hacia el codo y cierra en cúpula.
        /// </summary>
        private static readonly Vector2[] SleeveProfile =
        {
            new Vector2(SleeveFitMath.InnerRadius, -0.22f), new Vector2(0.88f, -0.44f), new Vector2(0.92f, -0.5f), new Vector2(1.04f, -0.52f),
            new Vector2(1.12f, -0.47f), new Vector2(1.1f, -0.4f), new Vector2(1.02f, -0.36f), new Vector2(1.15f, -0.15f),
            new Vector2(1.3f, 0.15f), new Vector2(SleeveFlare, 0.4f), new Vector2(1.3f, 0.48f), new Vector2(0.8f, 0.53f),
            new Vector2(0f, 0.55f),
        };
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
        /// Borde del corte en una mano, en el espacio local del hueso de la muñeca: su centro, a la altura del punto más cercano a los dedos, la
        /// dirección hacia el codo y la piel que queda de esa mano. <paramref name="trimmed"/> es la malla de <see cref="TrimArms"/>;
        /// <paramref name="source"/> la original. False si no hay borde.
        /// </summary>
        public static bool CutRing(Mesh source, Mesh trimmed, Transform[] bones, Transform wrist, Transform forearm,
            out Vector3 center, out Vector3 towardElbow, List<Vector3> skin)
        {
            center = Vector3.zero;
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
            float nearest = float.MaxValue;
            for (int i = 0; i < points.Count; i++) nearest = Mathf.Min(nearest, Vector3.Dot(points[i] - center, towardElbow));
            center += towardElbow * nearest;

            for (int v = 0; v < kept.Length; v++)
            {
                if (!kept[v]) continue;
                Transform main = bones[MainBone(original[v])];
                if (main != null && main.name.EndsWith(side)) skin.Add(toWrist.MultiplyPoint3x4(vertices[v]));
            }
            return true;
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
        public static Transform[] Apply(SkinnedMeshRenderer skin, Dictionary<string, Transform> bones, int layer, float sleeveLength = CuffLength)
        {
            Mesh source = skin.sharedMesh;
            // En la build hace falta Read/Write en el FBX (VrArmsRig.ModelResource: isReadable); si no, quedan los brazos.
            if (source == null || !source.isReadable) return null;
            if (!bones.TryGetValue("hand.L", out Transform wristL) || !bones.TryGetValue("forearm.L", out Transform foreL) ||
                !bones.TryGetValue("hand.R", out Transform wristR) || !bones.TryGetValue("forearm.R", out Transform foreR)) return null;
            Transform[] skinBones = skin.bones;
            // La malla recortada se comparte (manos locales y de cada jugador remoto): mismo modelo, mismos huesos por índice.
            if (trimmedCache == null || trimmedSource != source) { trimmedCache = TrimArms(source, skinBones); trimmedSource = source; }
            Mesh trimmed = trimmedCache;
            var cuffs = new Transform[2];
            cuffs[0] = Cuff(source, trimmed, skinBones, wristL, foreL, layer, sleeveLength);
            cuffs[1] = Cuff(source, trimmed, skinBones, wristR, foreR, layer, sleeveLength);
            skin.sharedMesh = trimmed;
            return cuffs;
        }

        private static Transform Cuff(Mesh source, Mesh trimmed, Transform[] bones, Transform wrist, Transform forearm, int layer, float length)
        {
            var skin = new List<Vector3>();
            if (!CutRing(source, trimmed, bones, wrist, forearm, out Vector3 center, out Vector3 towardElbow, skin)) return null;
            // La manga se mide con la piel que tiene que tapar (SleeveFitMath): la muñeca es ovalada y con un círculo asomaba por los costados.
            Vector3 across = Vector3.Cross(towardElbow, Mathf.Abs(towardElbow.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 along = Vector3.Cross(towardElbow, across);
            var covered = new List<Vector2>();
            foreach (Vector3 p in skin)
            {
                Vector3 d = p - center;
                if (Vector3.Dot(d, towardElbow) > -CuffOverlap - 0.002f) covered.Add(new Vector2(Vector3.Dot(d, across), Vector3.Dot(d, along)));
            }
            if (!SleeveFitMath.Fit(covered, out Vector2 middle, out float angle, out Vector2 radii)) return null;
            center += across * middle.x + along * middle.y;
            Vector3 wide = across * Mathf.Cos(angle) + along * Mathf.Sin(angle);
            var go = new GameObject("Puño_" + wrist.name);
            if (layer >= 0) go.layer = layer;
            Transform cuff = go.transform;
            cuff.SetParent(wrist, false);
            cuff.localPosition = center + towardElbow * (length * 0.5f - CuffOverlap);
            cuff.localRotation = Quaternion.LookRotation(Vector3.Cross(wide, towardElbow), towardElbow);   // X de la manga = lado ancho
            cuff.localScale = new Vector3(radii.x, length, radii.y);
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
            sleeveMaterial.SetColor("_BaseColor", SleeveTint(AvatarAppearance.Current(AvatarOption.Tunic)));
            sleeveMaterial.SetFloat("_Smoothness", 0.1f);
            sleeveMaterial.SetFloat("_Metallic", 0f);
            // El color de cada jugador va por renderer (TintLook): el material es compartido entre manos locales y remotas.
            return sleeveMaterial;
        }

        private static MaterialPropertyBlock tintBlock;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        /// <summary>Piel de las manos con ese tono del vestidor (manos13; el mismo que el cuerpo del avatar).</summary>
        public static Color SkinTint(int skinIndex)
        {
            int count = AvatarAppearance.Count(AvatarOption.Skin);
            if (skinIndex < 0 || skinIndex >= count) skinIndex = AvatarAppearance.DefaultSkin;
            Color tint = AvatarAppearance.Swatch(AvatarOption.Skin, skinIndex);
            tint.a = 1f;
            return tint;
        }

        /// <summary>
        /// Tiñe las manos (piel) y las mangas (puño de la túnica) de UN jugador por renderer (MaterialPropertyBlock), sin tocar el
        /// material compartido: el local usa su vestidor; cada remoto, el aspecto que llegó por red. cuffs puede ser null (brazos de PC).
        /// </summary>
        public static void TintLook(Renderer skin, Transform[] cuffs, int skinIndex, int tunicIndex)
        {
            if (tintBlock == null) tintBlock = new MaterialPropertyBlock();
            if (skin != null)
            {
                skin.GetPropertyBlock(tintBlock);
                tintBlock.SetColor(BaseColorId, SkinTint(skinIndex));
                skin.SetPropertyBlock(tintBlock);
            }
            if (cuffs == null) return;
            Color sleeve = SleeveTint(tunicIndex);
            foreach (Transform cuff in cuffs)
            {
                if (cuff == null || !cuff.TryGetComponent(out Renderer renderer)) continue;
                renderer.GetPropertyBlock(tintBlock);
                tintBlock.SetColor(BaseColorId, sleeve);
                renderer.SetPropertyBlock(tintBlock);
            }
        }

        /// <summary>
        /// Color de la manga para esa túnica: el del puño de la túnica del avatar (por defecto <c>Masculine_Cuff</c>; con otra túnica,
        /// su color por <see cref="CuffTone"/>, igual que <see cref="AvatarAppearance"/> tiñe el puño).
        /// </summary>
        public static Color SleeveTint(int tunicIndex)
        {
            if (tunicIndex <= 0 || tunicIndex >= AvatarAppearance.Count(AvatarOption.Tunic)) return DefaultCuffColor;
            Color tint = AvatarAppearance.Swatch(AvatarOption.Tunic, tunicIndex) * CuffTone;
            tint.a = 1f;
            return tint;
        }

        /// <summary>
        /// Manga (manos9b, Tamara eligió la opción A): torno de <see cref="SleeveProfile"/> alrededor del eje Y. Boca con dobladillo en
        /// -Y (la muñeca; adentro se ve tela) y se abre hacia +Y (el codo), donde cierra en cúpula. Radio 1 en la boca. Antes era un
        /// cilindro liso, que en el visor se veía como un tubo raro.
        /// </summary>
        public static Mesh CuffMesh()
        {
            if (cuffMesh != null) return cuffMesh;
            int n = CuffSegments, rings = SleeveProfile.Length, columns = n + 1; // columna repetida en la costura (sin corte de luz)
            var vertices = new Vector3[rings * columns];
            var normals = new Vector3[vertices.Length];
            var triangles = new int[(rings - 1) * n * 6];
            for (int r = 0; r < rings; r++)
            {
                // Normal del perfil: perpendicular a la tangente; como el perfil se recorre de adentro de la boca al codo, queda afuera.
                Vector2 tangent = SleeveProfile[Mathf.Min(r + 1, rings - 1)] - SleeveProfile[Mathf.Max(r - 1, 0)];
                Vector2 normal = new Vector2(tangent.y, -tangent.x).normalized;
                for (int c = 0; c < columns; c++)
                {
                    float a = c * Mathf.PI * 2f / n;
                    var radial = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    int v = r * columns + c;
                    vertices[v] = radial * SleeveProfile[r].x + Vector3.up * SleeveProfile[r].y;
                    normals[v] = (radial * normal.x + Vector3.up * normal.y).normalized;
                }
            }
            int k = 0;
            for (int r = 0; r < rings - 1; r++)
                for (int c = 0; c < n; c++)
                {
                    int a0 = r * columns + c, a1 = a0 + 1, b0 = a0 + columns, b1 = b0 + 1;
                    // Caras del lado de la normal (Unity: horario visto desde ese lado), como el tubo de antes.
                    triangles[k++] = a0; triangles[k++] = b0; triangles[k++] = a1;
                    triangles[k++] = a1; triangles[k++] = b0; triangles[k++] = b1;
                }
            cuffMesh = new Mesh { name = "ManosManga", hideFlags = HideFlags.HideAndDontSave, vertices = vertices, normals = normals, triangles = triangles };
            cuffMesh.RecalculateBounds();
            return cuffMesh;
        }
    }
}
