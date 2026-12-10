using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using SpellSimulator.Learning;
using SpellSimulator.World;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// Marca un objeto como "resaltado": le agrega un contorno fino de color calido (casco invertido, shader
    /// SpellSimulator/OutlineHighlight en Resources/) ademas del contorno cartoon de pantalla, que no se toca.
    /// Crea un hijo "ContornoResaltado" por cada MeshFilter (sin colliders, sin sombras). Se aplica solo a libros y a
    /// herramientas sueltas del mundo (pluma/pincel, goma, tintero, estampas) al cargar la escena (<see cref="AutoApply"/>).
    /// </summary>
    public sealed class OutlineHighlight : MonoBehaviour
    {
        public const string ShaderName = "SpellSimulator/OutlineHighlight";
        public const string HullName = "ContornoResaltado";

        public Color color = new Color(1f, 0.8f, 0.5f, 1f);
        [Tooltip("Ancho del contorno en metros de mundo.")]
        public float width = 0.0035f;

        private Material material;
        private readonly List<GameObject> hulls = new List<GameObject>();

        // Valores para el proximo componente (Awake corre dentro de AddComponent).
        private static float nextWidth = -1f;
        private static Color nextColor;

        /// <summary>Contorno leve de las herramientas sueltas.</summary>
        public const float ToolWidth = 0.0018f;
        /// <summary>Contorno marcado de los libros.</summary>
        public const float BookWidth = 0.012f;
        /// <summary>Contorno de un libro que nunca se leyo (pulsa entre este ancho y +20%).</summary>
        public const float BookUnreadWidth = 0.018f;
        public static readonly Color BookColor = new Color(1f, 0.9f, 0.55f, 1f);
        public static readonly Color BookUnreadColor = new Color(1f, 0.78f, 0.15f, 1f);

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int WidthId = Shader.PropertyToID("_Width");

        /// <summary>Cambia ancho y color de las cascaras sin recrearlas (sin allocations).</summary>
        public void SetStyle(float newWidth, Color newColor)
        {
            width = newWidth;
            color = newColor;
            if (material == null) return;
            material.SetColor(ColorId, newColor);
            material.SetFloat(WidthId, newWidth);
            if (flatMaterial == null) return;
            flatMaterial.SetColor(ColorId, newColor);
            flatMaterial.SetFloat(WidthId, newWidth);
        }

        // contorno23: los cascos de mallas planas de una cara (el Quad de los lienzos) van con este material, que se dibuja de los dos lados.
        private Material flatMaterial;
        private static readonly int CullId = Shader.PropertyToID("_Cull");
        private static readonly int ClipFaceId = Shader.PropertyToID("_ClipFace");

        /// <summary>
        /// Tamaño (m) de la pieza mas grande de <paramref name="go"/> en sus propios ejes (caja local de la malla por la escala), no la caja
        /// alineada al mundo: una hoja inclinada a 45° tiene una caja de mundo gruesa pero sigue siendo fina (contorno23). Sin mallas, cero.
        /// Solo al armar un contorno, no por cuadro.
        /// </summary>
        public static Vector3 PieceSize(GameObject go)
        {
            Vector3 best = Vector3.zero;
            float bestMax = 0f;
            foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || mf.gameObject.name == HullName) continue;
                if (!mf.TryGetComponent(out MeshRenderer r) || !CanOutline(r)) continue; // espejo25: el cuarto reflejado no cuenta
                Vector3 s = mf.transform.lossyScale;
                Vector3 size = Vector3.Scale(mf.sharedMesh.bounds.size, new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)));
                float max = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                if (max > bestMax) { bestMax = max; best = size; }
            }
            return best;
        }

        /// <summary>
        /// Material del casco para esa malla: el comun (Cull Front) o, si la malla es plana de una cara, su gemelo sin culling
        /// (<paramref name="flat"/>, se crea una vez). Lo usan este componente y <see cref="AimOutline"/>.
        /// </summary>
        public static Material HullMaterial(Material normal, ref Material flat, Mesh mesh)
        {
            if (normal == null || mesh == null || !AimOutlineMath.IsFlat(mesh.bounds.extents)) return normal;
            if (flat == null)
            {
                flat = new Material(normal) { name = normal.name + " (plano)", hideFlags = HideFlags.DontSave };
                flat.SetFloat(CullId, (float)UnityEngine.Rendering.CullMode.Off);
                // contorno26: el casco plano no pinta adentro de la hoja (tapaba la tinta en PC); solo queda el borde.
                flat.SetFloat(ClipFaceId, 1f);
            }
            return flat;
        }

        private static readonly List<Material> materialScan = new List<Material>(8);

        /// <summary>
        /// espejo25: ¿esta pieza puede llevar casco? No la luna de un espejo (<see cref="PlanarMirror"/>: cambia sus materiales por los
        /// pases de stencil al prenderse, aunque al armar el casco este pintada) ni nada con un material de los pases del reflejo
        /// (<see cref="AimOutlineMath.SkipsHull"/>: el cuarto y los cuerpos reflejados). El resto del objeto (marco, pie) si.
        /// Solo al armar un contorno, no por cuadro.
        /// </summary>
        public static bool CanOutline(MeshRenderer renderer)
        {
            if (renderer == null || renderer.TryGetComponent(out PlanarMirror _)) return false;
            renderer.GetSharedMaterials(materialScan);
            bool ok = true;
            for (int i = 0; i < materialScan.Count && ok; i++)
                if (materialScan[i] != null && AimOutlineMath.SkipsHull(materialScan[i].renderQueue)) ok = false;
            materialScan.Clear();
            return ok;
        }

        /// <summary>Interpola entre el estilo "ya leido" (0) y el "sin leer" (1).</summary>
        public void SetStrength(float t)
        {
            t = Mathf.Clamp01(t);
            SetStyle(Mathf.Lerp(BookWidth, BookUnreadWidth, t), Color.Lerp(BookColor, BookUnreadColor, t));
        }

        private void Awake()
        {
            if (nextWidth > 0f) { width = nextWidth; color = nextColor; nextWidth = -1f; }
            var shader = Shader.Find(ShaderName);
            if (shader == null) return;
            material = new Material(shader) { name = "OutlineHighlight (runtime)", hideFlags = HideFlags.DontSave };
            material.SetColor("_Color", color);
            material.SetFloat("_Width", width);

            var filters = GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                var mf = filters[i];
                if (mf.sharedMesh == null || mf.gameObject.name == HullName) continue;
                var src = mf.GetComponent<MeshRenderer>();
                // Con static batching (Quest) sharedMesh es la malla combinada de toda la escena: la cascara pintaria pasto,
                // faroles y lo que caiga en el lote (KI-227). Esas piezas quedan sin contorno.
                if (src == null || src.isPartOfStaticBatch || !CanOutline(src)) continue;
                var go = new GameObject(HullName) { layer = mf.gameObject.layer };
                go.transform.SetParent(mf.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var mr = go.AddComponent<MeshRenderer>();
                int subs = Mathf.Max(1, mf.sharedMesh.subMeshCount);
                var mats = new Material[subs];
                Material hullMaterial = HullMaterial(material, ref flatMaterial, mf.sharedMesh);
                for (int s = 0; s < subs; s++) mats[s] = hullMaterial;
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                SetHullBounds(mr, mf.sharedMesh);
                hulls.Add(go);
            }
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
            if (flatMaterial != null) Destroy(flatMaterial);
        }

        // Se ve si su dueño lo quiere visible (SetVisible) y el contorno de apuntado no lo está tapando (SetSuppressed).
        private bool wanted = true, suppressed;

        /// <summary>Muestra u oculta el contorno (p. ej. mientras se sostiene el objeto).</summary>
        public void SetVisible(bool visible)
        {
            wanted = visible;
            RefreshHulls();
        }

        /// <summary>
        /// <see cref="AimOutline"/> lo oculta mientras marca este mismo objeto (dos cascos del mismo ancho se pisan) y lo devuelve al
        /// dejar de apuntarlo. No cambia lo pedido con <see cref="SetVisible"/>.
        /// </summary>
        public void SetSuppressed(bool on)
        {
            suppressed = on;
            RefreshHulls();
        }

        private void RefreshHulls()
        {
            bool visible = wanted && !suppressed;
            for (int i = 0; i < hulls.Count; i++) if (hulls[i] != null) hulls[i].SetActive(visible);
        }

        private static readonly int HullCenterId = Shader.PropertyToID("_HullCenter");
        private static readonly int HullExtentId = Shader.PropertyToID("_HullExtent");
        private static MaterialPropertyBlock hullBlock;

        /// <summary>
        /// Le pasa al casco la caja local de su malla: el shader empuja desde ahí y el casco queda cerrado y parejo, también girado o
        /// escalado (apuntado17). Solo al crear o reasignar un casco, no por frame. Lo usan este componente y <see cref="AimOutline"/>.
        /// </summary>
        public static void SetHullBounds(MeshRenderer hull, Mesh mesh)
        {
            if (hull == null || mesh == null) return;
            hullBlock ??= new MaterialPropertyBlock();
            hullBlock.Clear();
            Bounds b = mesh.bounds;
            hullBlock.SetVector(HullCenterId, b.center);
            hullBlock.SetVector(HullExtentId, b.extents);
            hull.SetPropertyBlock(hullBlock);
        }

        /// <summary>Agrega el resaltado a un objeto (idempotente).</summary>
        public static OutlineHighlight Mark(GameObject go) => Mark(go, 0.0035f, new Color(1f, 0.8f, 0.5f, 1f));

        public static OutlineHighlight Mark(GameObject go, float width, Color color)
        {
            var h = go.GetComponent<OutlineHighlight>();
            if (h != null) return h;
            nextWidth = width;
            nextColor = color;
            return go.AddComponent<OutlineHighlight>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoApply()
        {
            // Una sola pasada al cargar: libros, herramientas, tinteros y estampas.
            foreach (var b in Object.FindObjectsByType<LibraryBook>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) Mark(b.gameObject, BookWidth, BookColor);
            foreach (var t in Object.FindObjectsByType<PhysicalTool>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) Mark(t.gameObject, ToolWidth, new Color(0.85f, 0.72f, 0.55f, 1f));
            foreach (var i in Object.FindObjectsByType<Inkwell>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) Mark(i.gameObject, ToolWidth, new Color(0.85f, 0.72f, 0.55f, 1f));
            foreach (var s in Object.FindObjectsByType<Stamp>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) Mark(s.gameObject, ToolWidth, new Color(0.85f, 0.72f, 0.55f, 1f));
        }
    }
}
