using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Player;
using SpellSimulator.Rendering;

namespace SpellSimulator.World
{
    /// <summary>
    /// Pestañas de colores con el numero de hoja que sobresalen del borde de arriba de un cuaderno (hojear18, pedido de Tamara: como
    /// una carpeta acordeón). Una por hoja, escalonadas; la de la hoja actual sobresale mas y va con su color pleno. Tocar o apuntar
    /// una pestaña y apretar el gatillo (VR: <see cref="VrPageFlip"/>) o hacerle clic (PC: PlayerInteractor) salta a esa hoja.
    /// Baratas: una malla compartida (doble cara), un material compartido con una textura de numeros hecha una sola vez, y el color y
    /// el numero de cada una por <see cref="MaterialPropertyBlock"/>. Sin colliders (no tocan la fisica del cuaderno): se eligen con
    /// <see cref="Pick"/> / <see cref="PickTouch"/>, a mano. La agrega <see cref="NotebookPages"/> al despertar.
    /// </summary>
    [DisallowMultipleComponent]
    public class NotebookTabs : MonoBehaviour
    {
        /// <summary>Detras de la hoja (m): la parte que se mete queda tapada por el papel y la que sobresale, delante de la tapa.</summary>
        public const float TabZ = 0.0015f;
        /// <summary>Distancia al plano de las pestañas que cuenta como tocarlas con el dedo.</summary>
        public const float TouchDepth = 0.02f;
        private const int DigitCell = 24, DigitRows = 32;

        private static readonly List<NotebookTabs> active = new List<NotebookTabs>();
        private static Mesh sharedMesh;
        private static Material sharedMaterial;
        private static Texture2D digits;
        private static MaterialPropertyBlock block;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");

        // Separadores de carpeta: coral, mostaza, menta, cielo, lila, rosa, naranja, verde agua.
        private static readonly Color[] Palette =
        {
            new Color(0.91f, 0.45f, 0.40f), new Color(0.93f, 0.76f, 0.30f), new Color(0.50f, 0.80f, 0.60f), new Color(0.45f, 0.68f, 0.90f),
            new Color(0.70f, 0.56f, 0.86f), new Color(0.94f, 0.58f, 0.74f), new Color(0.96f, 0.62f, 0.32f), new Color(0.36f, 0.74f, 0.74f),
        };
        private static readonly Color Paper = new Color(0.93f, 0.90f, 0.82f);

        private NotebookPages pages;
        private Transform root;
        private readonly MeshRenderer[] tabs = new MeshRenderer[CanvasRules.MaxPages];
        private int shownPage = -1, shownCount = -1, shownHot = -2, hot = -1;
        private Vector3 shownScale;
        private bool round;

        /// <summary>Hoja (0..) cuya pestaña esta resaltada por el dedo o el rayo; -1 = ninguna.</summary>
        public int Hot => hot;
        public int Count => pages != null ? pages.PageCount : 0;
        public int Page => pages != null ? pages.Page : 0;
        /// <summary>Cuaderno redondo (libreta S): las pestañas siguen el canto.</summary>
        public bool Round => round;

        private void Awake() => pages = GetComponent<NotebookPages>();

        private void OnEnable() { if (!active.Contains(this)) active.Add(this); }

        private void OnDisable() => active.Remove(this);

        private void LateUpdate()
        {
            if (pages == null) return;
            if (pages.Page != shownPage || pages.PageCount != shownCount || hot != shownHot || transform.localScale != shownScale) Refresh();
        }

        /// <summary>Resalta (o no, con -1) la pestaña de esa hoja. Lo llama la entrada de VR cuando el dedo o el rayo estan encima.</summary>
        public void SetHot(int index) => hot = index;

        /// <summary>
        /// Salta a esa hoja (como si se pasaran las del medio) y cuenta la pista de hojear como aprendida (salvo
        /// <paramref name="countHint"/> = false: el harness no gasta la pista).
        /// </summary>
        public void Jump(int index, bool countHint = true)
        {
            if (pages == null || index < 0 || index >= pages.PageCount || index == pages.Page) return;
            pages.Turn(index - pages.Page);
            if (countHint) PageHints.Done();
        }

        // ---------------------------------------------------------------- elegir

        /// <summary>
        /// Pestaña de algun cuaderno que el rayo toca primero, hasta <paramref name="maxDistance"/> m. No mira si hay algo en el medio:
        /// eso lo decide quien llama con su propio raycast.
        /// </summary>
        public static bool Pick(Ray ray, float maxDistance, out NotebookTabs tabs, out int index, out float distance)
        {
            tabs = null;
            index = -1;
            distance = maxDistance;
            for (int i = 0; i < active.Count; i++)
            {
                NotebookTabs t = active[i];
                if (t.root == null || t.shownCount < 2) continue;
                Vector3 o = t.root.InverseTransformPoint(ray.origin);
                Vector3 d = t.root.InverseTransformDirection(ray.direction);
                if (Mathf.Abs(d.z) < 1e-5f) continue;
                float along = (TabZ - o.z) / d.z;
                if (along <= 0f || along >= distance) continue;
                Vector3 p = o + d * along;
                int hit = t.PickLocal(p);
                if (hit < 0) continue;
                tabs = t;
                index = hit;
                distance = along;
            }
            return tabs != null;
        }

        /// <summary>Pestaña de este cuaderno que toca el punto (la yema), o -1.</summary>
        public int PickTouch(Vector3 world)
        {
            if (root == null || shownCount < 2) return -1;
            Vector3 p = root.InverseTransformPoint(world);
            if (Mathf.Abs(p.z - TabZ) > TouchDepth) return -1;
            return PickLocal(p);
        }

        private int PickLocal(Vector3 p)
        {
            Vector3 s = transform.localScale;
            return NotebookTabsMath.Pick(new Vector2(p.x, p.y), shownCount, shownPage, s.x, s.y * 0.5f, round);
        }

        // ---------------------------------------------------------------- dibujar

        private void Refresh()
        {
            shownPage = pages.Page;
            shownCount = pages.PageCount;
            shownHot = hot;
            shownScale = transform.localScale;
            if (shownCount < 2)
            {
                if (root != null) root.gameObject.SetActive(false);
                return;
            }
            EnsureShared();
            if (root == null)
            {
                root = new GameObject("Pestanas").transform;
                root.SetParent(transform, false);
                var filter = GetComponent<MeshFilter>();
                round = filter != null && filter.sharedMesh != null && filter.sharedMesh.name == "NotebookDisc";
            }
            root.gameObject.SetActive(true);
            // Sin la escala del cuaderno: todo en metros.
            Vector3 ls = shownScale;
            root.localScale = new Vector3(1f / Mathf.Max(1e-4f, ls.x), 1f / Mathf.Max(1e-4f, ls.y), 1f / Mathf.Max(1e-4f, ls.z));
            root.localPosition = Vector3.zero;
            root.localRotation = Quaternion.identity;

            for (int i = 0; i < tabs.Length; i++)
            {
                bool on = i < shownCount;
                if (!on) { if (tabs[i] != null) tabs[i].gameObject.SetActive(false); continue; }
                if (tabs[i] == null) tabs[i] = MakeTab(i);
                MeshRenderer r = tabs[i];
                r.gameObject.SetActive(true);
                bool current = i == shownPage;
                NotebookTabsMath.Layout(i, shownCount, ls.x, ls.y * 0.5f, round, out float x, out float baseY, out float w);
                float h = NotebookTabsMath.TabHeight(current) + NotebookTabsMath.Overlap;
                Transform t = r.transform;
                t.localPosition = new Vector3(x, baseY - NotebookTabsMath.Overlap, TabZ);
                t.localScale = new Vector3(w, h, 1f);

                Color c = Palette[i % Palette.Length];
                if (!current) c = Color.Lerp(c, Paper, 0.35f);
                if (i == hot) c = Color.Lerp(c, Color.white, 0.3f);
                block.Clear();
                block.SetColor(BaseColorId, c);
                // Celda del numero en la textura (1 a 8); el numero queda en la parte que sobresale.
                block.SetVector(BaseMapStId, new Vector4(1f / tabs.Length, 1f, i / (float)tabs.Length, 0f));
                r.SetPropertyBlock(block);
            }
        }

        private MeshRenderer MakeTab(int index)
        {
            var go = new GameObject("Pestana" + (index + 1));
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = sharedMesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = sharedMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        // ---------------------------------------------------------------- compartido (una vez)

        private static void EnsureShared()
        {
            if (block == null) block = new MaterialPropertyBlock();
            if (sharedMesh == null) sharedMesh = BuildMesh();
            if (digits == null) digits = BuildDigits();
            if (sharedMaterial == null)
            {
                sharedMaterial = RuntimeMaterials.Unlit(Color.white, "PestanasDeCuaderno");
                sharedMaterial.SetTexture("_BaseMap", digits);
                sharedMaterial.mainTexture = digits;
            }
        }

        /// <summary>Quad de 1 x 1 con el pivote abajo al centro, doble cara: adelante mira a -Z; el dorso tiene la U espejada (se lee igual).</summary>
        private static Mesh BuildMesh()
        {
            var v = new[]
            {
                new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(-0.5f, 1f, 0f), new Vector3(0.5f, 1f, 0f),
                new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(-0.5f, 1f, 0f), new Vector3(0.5f, 1f, 0f),
            };
            var uv = new[]
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
            };
            var n = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back, Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
            var tris = new[] { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6 };
            var mesh = new Mesh { name = "PestanaDeCuaderno", vertices = v, uv = uv, normals = n, triangles = tris };
            mesh.RecalculateBounds();
            return mesh;
        }

        // Numeros 1 a 8 en 3 x 5 (filas de arriba a abajo, bit 2 = columna izquierda).
        private static readonly byte[][] Glyphs =
        {
            new byte[] { 2, 6, 2, 2, 7 }, new byte[] { 7, 1, 7, 4, 7 }, new byte[] { 7, 1, 7, 1, 7 }, new byte[] { 5, 5, 7, 1, 1 },
            new byte[] { 7, 4, 7, 1, 7 }, new byte[] { 7, 4, 7, 5, 7 }, new byte[] { 7, 1, 1, 2, 2 }, new byte[] { 7, 5, 7, 5, 7 },
        };

        /// <summary>
        /// Textura de 8 celdas con los numeros 1 a 8 oscuros sobre blanco (el color de la pestaña la tiñe). Se hace una sola vez, en la
        /// CPU (son 6144 pixeles; no es el lienzo). El numero va en la mitad de arriba de la celda: la parte que sobresale.
        /// </summary>
        private static Texture2D BuildDigits()
        {
            const int cells = CanvasRules.MaxPages, scale = 4;
            int width = DigitCell * cells;
            var pixels = new Color32[width * DigitRows];
            var white = new Color32(255, 255, 255, 255);
            var ink = new Color32(52, 38, 28, 255);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = white;
            for (int d = 0; d < cells && d < Glyphs.Length; d++)
            {
                int left = d * DigitCell + (DigitCell - 3 * scale) / 2;
                int top = DigitRows - 3; // fila de pixeles de arriba del numero (la textura crece hacia arriba)
                for (int row = 0; row < 5; row++)
                    for (int col = 0; col < 3; col++)
                    {
                        if ((Glyphs[d][row] & (4 >> col)) == 0) continue;
                        for (int py = 0; py < scale; py++)
                            for (int px = 0; px < scale; px++)
                            {
                                int x = left + col * scale + px;
                                int y = top - row * scale - py;
                                if (y >= 0 && y < DigitRows) pixels[y * width + x] = ink;
                            }
                    }
            }
            var tex = new Texture2D(width, DigitRows, TextureFormat.RGBA32, false) { name = "NumerosDePestanas", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }
    }
}
