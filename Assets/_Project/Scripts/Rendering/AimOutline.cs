using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// Contorno crema que late suave sobre lo que el jugador apunta y se puede agarrar o usar (PC: la reticula; VR: el rayo o la mano).
    /// Usa el mismo shader que <see cref="OutlineHighlight"/> pero con sus PROPIAS cascaras: no toca el contorno de libros y
    /// herramientas ni el del tutorial (InteractHint), asi que se pueden superponer sin pisarse. Las cascaras se reciclan de un pool
    /// y se llaman como las de OutlineHighlight (<see cref="OutlineHighlight.HullName"/>) para que quien las saltea las saltee.
    /// Sin allocations por cuadro: solo al cambiar de objeto la primera vez que hace falta una cascara mas.
    /// </summary>
    public sealed class AimOutline : MonoBehaviour
    {
        /// <summary>Tope de cascaras por objeto (los objetos con muchas piezas se marcan en sus primeras piezas).</summary>
        public const int MaxHulls = 24;

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int WidthId = Shader.PropertyToID("_Width");

        private readonly List<MeshFilter> filters = new List<MeshFilter>(32);
        // Contornos fijos (libros, herramientas, tutorial) del objeto marcado: se ocultan mientras dure la marca (apuntado17).
        private readonly List<OutlineHighlight> suppressed = new List<OutlineHighlight>(4);
        private readonly List<GameObject> pool = new List<GameObject>(8);
        private readonly Material[][] materialArrays = new Material[8][];
        private readonly Material[][] flatArrays = new Material[8][];
        private Material flatMaterial; // contorno23: cascos de mallas planas de una cara (lienzos), sin culling
        private Material material;
        private int used;
        private float baseWidth;

        /// <summary>Lo marcado ahora (null si nada).</summary>
        public GameObject Target { get; private set; }

        /// <summary>[VR] Lo marcado se toma de cerca (la mano al lado, controles21): otro color que lo apuntado con el rayo.</summary>
        public bool Near { get; set; }
        /// <summary>
        /// Lo que el jugador apunta ahora, de cualquier contorno vivo (null si nada). InteractHint apaga su resplandor dorado mientras
        /// el objeto este apuntado, asi no se ven dos cascaras juntas (acordado con INFORMACION).
        /// </summary>
        public static GameObject Current { get; private set; }
        /// <summary>El contorno que marcó <see cref="Current"/>.</summary>
        private static AimOutline shown;
        /// <summary>Cantidad de cascaras activas (para el harness).</summary>
        public int HullCount => used;

        /// <summary>Crea el contorno (uno por jugador local). Null si el shader no esta (build sin Resources).</summary>
        public static AimOutline Create(string name = "AimOutline")
        {
            var shader = Shader.Find(OutlineHighlight.ShaderName);
            if (shader == null) return null;
            var go = new GameObject(name);
            var outline = go.AddComponent<AimOutline>();
            outline.material = new Material(shader) { name = "AimOutline (runtime)", hideFlags = HideFlags.DontSave };
            return outline;
        }

        /// <summary>Marca <paramref name="go"/> (null = nada). Si ya era ese, no hace nada.</summary>
        public void Show(GameObject go)
        {
            if (go == Target) return;
            Clear();
            if (go == null || material == null) return;
            Target = go;
            Current = go;
            shown = this;
            go.GetComponentsInChildren(false, suppressed);
            for (int i = 0; i < suppressed.Count; i++) suppressed[i].SetSuppressed(true);
            go.GetComponentsInChildren(false, filters);
            Bounds bounds = default;
            bool any = false;
            for (int i = 0; i < filters.Count && used < MaxHulls; i++)
            {
                MeshFilter mf = filters[i];
                if (mf == null || mf.sharedMesh == null || mf.gameObject.name == OutlineHighlight.HullName) continue;
                // Static batching (Quest): sharedMesh seria la malla combinada del lote entero (KI-227).
                if (!mf.TryGetComponent(out MeshRenderer source) || !source.enabled || source.isPartOfStaticBatch) continue;
                // espejo25: ni la luna del espejo ni el cuarto reflejado (van por stencil; el casco del cuarto tapaba todo).
                if (!OutlineHighlight.CanOutline(source)) continue;
                // Texto 3D (rótulos de botones): un casco por letra se ve como cajitas; el resto del objeto alcanza.
                if (mf.TryGetComponent(out TMPro.TMP_Text _)) continue;
                Attach(Take(), mf);
                if (any) bounds.Encapsulate(source.bounds);
                else { bounds = source.bounds; any = true; }
            }
            filters.Clear();
            Vector3 size = any ? bounds.size : Vector3.one * 0.2f;
            baseWidth = AimOutlineMath.ThinCap(AimOutlineMath.BaseWidth(Mathf.Max(size.x, Mathf.Max(size.y, size.z))), OutlineHighlight.PieceSize(go));
            Apply(Time.time);
        }

        /// <summary>Rearma el contorno de <paramref name="go"/> si es el marcado: lo llama el que le agregó una pieza al ser apuntado.</summary>
        public static void Refresh(GameObject go)
        {
            if (go == null || Current != go || shown == null || shown.Target != go) return;
            AimOutline outline = shown;
            outline.Clear();
            outline.Show(go);
        }

        /// <summary>Saca el contorno (las cascaras vuelven al pool).</summary>
        public void Clear()
        {
            for (int i = 0; i < used; i++)
            {
                GameObject hull = pool[i];
                if (hull == null) continue; // se destruyo con el objeto
                hull.SetActive(false);
                hull.transform.SetParent(transform, false);
            }
            used = 0;
            for (int i = 0; i < suppressed.Count; i++) if (suppressed[i] != null) suppressed[i].SetSuppressed(false);
            suppressed.Clear();
            if (Current == Target) Current = null;
            Target = null;
        }

        private void LateUpdate()
        {
            if (Target == null) { if (used > 0) Clear(); return; }
            if (!Target.activeInHierarchy) { Clear(); return; }
            Apply(Time.time);
        }

        private void Apply(float time)
        {
            if (material == null) return;
            float pulse = AimOutlineMath.Pulse(time);
            material.SetColor(ColorId, Near ? AimOutlineMath.NearTint(pulse) : AimOutlineMath.Tint(pulse));
            material.SetFloat(WidthId, AimOutlineMath.Width(baseWidth, pulse));
            if (flatMaterial != null)
            {
                flatMaterial.SetColor(ColorId, material.GetColor(ColorId));
                flatMaterial.SetFloat(WidthId, material.GetFloat(WidthId));
            }
        }

        /// <summary>La proxima cascara libre del pool (crea una si hace falta o si la vieja se destruyo con su objeto).</summary>
        private GameObject Take()
        {
            if (used < pool.Count && pool[used] != null) return pool[used++];
            var go = new GameObject(OutlineHighlight.HullName);
            go.SetActive(false);
            go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            if (used < pool.Count) pool[used] = go;
            else pool.Add(go);
            used++;
            return go;
        }

        private void Attach(GameObject hull, MeshFilter source)
        {
            hull.layer = source.gameObject.layer;
            hull.transform.SetParent(source.transform, false);
            hull.GetComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            var hullRenderer = hull.GetComponent<MeshRenderer>();
            Material hullMaterial = OutlineHighlight.HullMaterial(material, ref flatMaterial, source.sharedMesh);
            hullRenderer.sharedMaterials = Materials(source.sharedMesh.subMeshCount, hullMaterial);
            OutlineHighlight.SetHullBounds(hullRenderer, source.sharedMesh); // casco cerrado y parejo (apuntado17)
            hull.SetActive(true);
        }

        private Material[] Materials(int subMeshes, Material hullMaterial)
        {
            int n = Mathf.Clamp(subMeshes, 1, materialArrays.Length);
            Material[][] arrays = hullMaterial == material ? materialArrays : flatArrays;
            Material[] array = arrays[n - 1];
            if (array == null)
            {
                array = new Material[n];
                for (int i = 0; i < n; i++) array[i] = hullMaterial;
                arrays[n - 1] = array;
            }
            return array;
        }

        private void OnDestroy()
        {
            Clear();
            if (material != null) Destroy(material);
            if (flatMaterial != null) Destroy(flatMaterial);
        }
    }
}
