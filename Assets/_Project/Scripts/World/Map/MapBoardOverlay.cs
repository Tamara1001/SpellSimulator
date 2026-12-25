using UnityEngine;
using UnityEngine.Rendering;

namespace SpellSimulator.World.Map
{
    /// <summary>
    /// Capa que se mueve sobre el tablero del mapa (mapa31): el marcador apuntado, los que laten y la fila encendida de la leyenda, en
    /// una sola malla con el mismo material del tablero. Con nada que mostrar, el renderer queda apagado. La maneja
    /// <see cref="TowerMap"/>: Begin, lo que haya que mostrar y End.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class MapBoardOverlay : MonoBehaviour
    {
        /// <summary>Discos a la vez: el apuntado con su aro y hasta 14 que laten (la etapa que más marca hoy usa 4).</summary>
        private const int MaxDiscs = 16;

        private MapOverlayShapes shapes;
        private Mesh mesh;
        private MeshRenderer meshRenderer;
        private Vector3[] normals;

        /// <summary>¿Alguna cámara la está dibujando? Sirve para no rearmar el latido de un tablero que nadie mira.</summary>
        public bool Visible => meshRenderer != null && meshRenderer.isVisible;

        /// <summary>Triángulos que muestra ahora (0 = apagada).</summary>
        public int TriangleCount => shapes != null ? shapes.IndexCount / 3 : 0;

        private void Awake() => Prepare();

        private void Prepare()
        {
            if (mesh != null) return;
            shapes = new MapOverlayShapes(MaxDiscs);
            normals = new Vector3[shapes.Vertices.Length];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.back;
            mesh = new Mesh { name = "TowerMap_Overlay (runtime)", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            meshRenderer = GetComponent<MeshRenderer>();
            meshRenderer.enabled = false;
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        public MapOverlayShapes Begin()
        {
            Prepare();
            shapes.Clear();
            return shapes;
        }

        /// <summary>Sube a la malla lo agregado desde <see cref="Begin"/> (sin allocations).</summary>
        public void End()
        {
            int vertices = shapes.VertexCount;
            meshRenderer.enabled = vertices > 0;
            if (vertices == 0) return;
            const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds;
            mesh.Clear(true);
            mesh.SetVertices(shapes.Vertices, 0, vertices, quiet);
            mesh.SetNormals(normals, 0, vertices, quiet);
            mesh.SetUVs(0, shapes.Uvs, 0, vertices, quiet);
            mesh.SetTriangles(shapes.Triangles, 0, shapes.IndexCount, 0, false);
            mesh.bounds = new Bounds(new Vector3(0f, 0f, MapProjection.FaceZ), new Vector3(MapProjection.BoardWidth, MapProjection.BoardHeight, 0.04f));
        }

        /// <summary>Crea la capa como hija de <paramref name="board"/> (la llama el generador del Editor).</summary>
        public static MapBoardOverlay Create(Transform board, Material material)
        {
            var go = new GameObject("Overlay");
            go.transform.SetParent(board, false);
            go.AddComponent<MeshFilter>();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.enabled = false;
            return go.AddComponent<MapBoardOverlay>();
        }
    }
}
