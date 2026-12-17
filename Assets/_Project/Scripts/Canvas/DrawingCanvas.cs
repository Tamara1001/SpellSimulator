using UnityEngine;
using SpellSimulator.Core;

namespace SpellSimulator.Canvas
{
    /// <summary>
    /// Modulo 1: lienzo dinamico. Duenio de su DrawingSession (vectores) y de una RenderTexture donde la tinta
    /// se estampa por GPU (GL + Graphics.DrawTexture), sin acceso a pixeles por CPU.
    /// </summary>
    /// <summary>Por que cara del papel sale la magia.</summary>
    public enum EmissionSide
    {
        /// <summary>Canon: por la cara con tinta (paredes, mesas, sellos fijos).</summary>
        InkSide,
        /// <summary>Hacia el lado opuesto a quien mira (papeles de mano: la magia sale hacia el objetivo, no al lanzador).</summary>
        AwayFromViewer
    }

    [RequireComponent(typeof(Renderer))]
    public class DrawingCanvas : MonoBehaviour
    {
        [Header("Canvas Settings")]
        [SerializeField, Tooltip("Resolucion de la textura para un lienzo de escala 1.")]
        private int resolution = 512;
        [SerializeField, Tooltip("Color de fondo del lienzo al limpiarlo.")]
        private Color clearColor = Color.black;

        [Header("Emission")]
        [SerializeField, Tooltip("Por que cara sale el hechizo. Papeles: AwayFromViewer. Paredes/mesas: InkSide.")]
        private EmissionSide emissionSide = EmissionSide.AwayFromViewer;

        [Header("Brush Settings")]
        [SerializeField, Tooltip("Material para estampar el pincel (Unlit/Transparent).")]
        private Material brushMaterial;
        [SerializeField, Range(0.01f, 0.2f), Tooltip("Tamanio del pincel relativo al lienzo.")]
        private float brushSize = 0.05f;
        [SerializeField, Range(10f, 500f), Tooltip("Sellos por unidad UV entre puntos, para no dejar huecos.")]
        private float lerpStepsPerUnit = 250f;

        private RenderTexture renderTexture;
        private Material canvasMaterialInstance;
        private Vector2 lastDrawPosition;
        private float currentWidth;
        private Bounds meshBounds = new Bounds(Vector3.zero, new Vector3(1f, 1f, 0f));
        private Vector3 surfaceNormalLocal = Vector3.back;

        // Plantilla de calco pintada DEBAJO de la tinta (KI-169): se estampa en la textura justo despues de limpiarla, asi la tinta
        // del jugador (que se estampa despues, con BlendOp Min) queda siempre encima. No es parte de la sesion: no cuenta como trazo.
        private readonly System.Collections.Generic.List<Vector2[]> underlay = new System.Collections.Generic.List<Vector2[]>();
        private Material underlayMaterial;
        private float underlayWidth;
        private Material stampOverride;
        private static readonly int InkColorId = Shader.PropertyToID("_InkColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        /// <summary>Trazos de este lienzo, en UV [0,1].</summary>
        public DrawingSession Session { get; } = new DrawingSession();

        private float inkSign = 1f;
        private bool reversedByEasel;

        /// <summary>+1 si la cara con tinta es la visible, -1 si es la de atras (ver NoteInkViewer).</summary>
        /// <summary>Signo de tinta efectivo (+1 = sale por la cara visible): el de la cara donde se escribe, dado vuelta si un atril invertido la tiene puesta.</summary>
        public float InkSign => CanvasRules.EffectiveInkSign(inkSign, reversedByEasel);

        /// <summary>El atril donde esta puesto invierte el sentido de disparo (se apaga al sacarlo).</summary>
        public void SetReversedByEasel(bool reversed) => reversedByEasel = reversed;
        public bool ReversedByEasel => reversedByEasel;
        public void SetInkSign(float sign) => inkSign = sign >= 0f ? 1f : -1f;
        /// <summary>Por que cara sale el hechizo (lienzos creados en juego: restocker).</summary>
        public void SetEmissionSide(EmissionSide side) => emissionSide = side;
        public Material BrushMaterial => brushMaterial;

        /// <summary>Normal de la cara visible del lienzo, en mundo.</summary>
        public Vector3 FaceNormal => transform.TransformDirection(surfaceNormalLocal).normalized;

        /// <summary>
        /// Anota desde que lado se empieza a dibujar: si el lienzo esta vacio, esa cara pasa a ser la cara con tinta
        /// (la magia sale por ahi, como en el canon). Dar vuelta la hoja cambia hacia donde apunta el hechizo.
        /// </summary>
        public void NoteInkViewer(Vector3 viewerPosition)
        {
            if (!Session.IsEmpty) return;
            inkSign = Vector3.Dot(FaceNormal, viewerPosition - transform.position) >= 0f ? 1f : -1f;
        }

        /// <summary>Normal "hacia afuera del papel" en espacio local (la cara visible del mesh).</summary>
        public Vector3 SurfaceNormalLocal => surfaceNormalLocal;

        /// <summary>
        /// Escala UV -> espacio isotropico (el lado mayor mide 1). En un lienzo no cuadrado, un circulo dibujado
        /// en UV es una elipse; el pipeline de reconocimiento trabaja en este espacio.
        /// </summary>
        public Vector2 UvToIsotropic
        {
            get
            {
                Vector2 size = WorldSize;
                float largest = Mathf.Max(size.x, size.y, 1e-6f);
                return new Vector2(size.x / largest, size.y / largest);
            }
        }

        /// <summary>Tamanio del lienzo en metros (mesh x escala).</summary>
        public Vector2 WorldSize
        {
            get
            {
                Vector3 scale = transform.lossyScale;
                return new Vector2(Mathf.Abs(meshBounds.size.x * scale.x), Mathf.Abs(meshBounds.size.y * scale.y));
            }
        }

        /// <summary>Centro de la superficie en mundo (el centro del mesh, que no siempre coincide con el pivote del objeto).</summary>
        public Vector3 WorldCenter => transform.TransformPoint(meshBounds.center);

        /// <summary>Desplazamiento (m, en espacio local escalado) del pivote al centro de la superficie.</summary>
        public Vector3 CenterOffsetLocalScaled => Vector3.Scale(meshBounds.center, transform.lossyScale);

        public RenderTexture GetRenderTexture() => renderTexture;

        /// <summary>
        /// Normal de emision en mundo. Con AwayFromViewer apunta al lado contrario de viewerPosition.
        /// </summary>
        public Vector3 EmissionNormal(Vector3 viewerPosition)
        {
            Vector3 ink = transform.TransformDirection(surfaceNormalLocal).normalized;
            if (emissionSide == EmissionSide.InkSide) return ink * InkSign;
            return Vector3.Dot(ink, viewerPosition - transform.position) > 0f ? -ink : ink;
        }

        /// <summary>UV [0,1] -> punto del mundo sobre la superficie.</summary>
        public Vector3 UVToWorld(Vector2 uv)
        {
            var local = new Vector3(
                Mathf.Lerp(meshBounds.min.x, meshBounds.max.x, uv.x),
                Mathf.Lerp(meshBounds.min.y, meshBounds.max.y, uv.y),
                meshBounds.center.z);
            return transform.TransformPoint(local);
        }

        private void Awake()
        {
            var meshFilter = GetComponent<MeshFilter>();
            if (meshFilter != null && meshFilter.sharedMesh != null)
            {
                Mesh mesh = meshFilter.sharedMesh;
                meshBounds = mesh.bounds;
                if (mesh.normals.Length > 0) surfaceNormalLocal = mesh.normals[0];
            }
            InitializeTexture();
            if (!Session.IsEmpty) staleTexture = true; // multiplayer22: le llegaron trazos (por red) antes de despertarse
        }

        // multiplayer22: la sesión tiene trazos que la textura no muestra (llegaron por red con el lienzo apagado o antes de su Awake).
        private bool staleTexture;

        /// <summary>
        /// multiplayer22: la sesión cambió y no se pudo pintar (lienzo apagado o sin textura todavía): se redibuja entero al prenderse.
        /// La usa <c>Net.NetCanvasSync</c> con los trazos que llegan de otros jugadores.
        /// </summary>
        public void MarkStale() => staleTexture = true;

        private static readonly System.Collections.Generic.List<DrawingCanvas> active = new System.Collections.Generic.List<DrawingCanvas>(32);

        /// <summary>
        /// lentes26: lienzos prendidos ahora (se anotan en OnEnable y se borran en OnDisable). Las lentes de tinta los recorren para leer
        /// los que tienen dibujo sin lanzar, sin buscar objetos por escena.
        /// </summary>
        public static System.Collections.Generic.IReadOnlyList<DrawingCanvas> Active => active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetActive() => active.Clear();

        private void OnDisable() => active.Remove(this);

        private void OnEnable()
        {
            if (!active.Contains(this)) active.Add(this);
            if (!staleTexture || renderTexture == null) return;
            staleTexture = false;
            Redraw();
        }

        private void OnDestroy()
        {
            if (renderTexture != null)
            {
                renderTexture.Release();
                Destroy(renderTexture);
            }
            if (canvasMaterialInstance != null) Destroy(canvasMaterialInstance);
            if (underlayMaterial != null) Destroy(underlayMaterial);
            batch.Dispose();
        }

        private void InitializeTexture()
        {
            // Resolucion proporcional a la escala fisica para no pixelar lienzos estirados.
            float scaleX = Mathf.Max(0.01f, transform.localScale.x);
            float scaleY = Mathf.Max(0.01f, transform.localScale.y);
            // Tope de 2048 para que un lienzo gigante no pida una textura enorme.
            // rendimiento26: «Resolución de lienzos» (Avanzado) baja la de los lienzos nuevos a la mitad; la lectura del sello usa los trazos,
            // no la textura, así que solo cambia cuán nítida se ve la tinta. Los de resolución fija (papeles con plantilla) no cambian.
            float perUnit = resolution * Rendering.GraphicsQuality.Profile.CanvasResolutionScale;
            int width = resolutionIsAbsolute ? resolution : Mathf.Clamp(Mathf.RoundToInt(perUnit * scaleX), 16, 2048);
            int height = resolutionIsAbsolute ? resolution : Mathf.Clamp(Mathf.RoundToInt(perUnit * scaleY), 16, 2048);

            renderTexture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Bilinear };
            renderTexture.Create();

            // Renderer.material instancia el material: guardamos la instancia para destruirla.
            canvasMaterialInstance = GetComponent<Renderer>().material;
            if (canvasMaterialInstance != null) canvasMaterialInstance.mainTexture = renderTexture;

            ClearTexture();
        }

        /// <summary>
        /// Prepara un lienzo creado por codigo ANTES de que despierte (el objeto debe estar inactivo): resolucion de la
        /// textura, pincel, fondo y cara de emision. Lo usan las calcomanias sobre el entorno.
        /// </summary>
        public void Prepare(int textureResolution, Material brush, Color background, float relativeBrushSize, EmissionSide side)
        {
            resolution = Mathf.Max(32, textureResolution);
            // La textura se dimensiona con la escala: aqui la resolucion ya es por lado en pixeles.
            resolutionIsAbsolute = true;
            brushMaterial = brush;
            clearColor = background;
            brushSize = relativeBrushSize;
            emissionSide = side;
        }

        private bool resolutionIsAbsolute;

        /// <summary>Configura un lienzo creado por codigo (paginas del grimorio): pincel, fondo y tamanio.</summary>
        public void Configure(Material brush, Color background, float relativeBrushSize)
        {
            brushMaterial = brush;
            clearColor = background;
            brushSize = relativeBrushSize;
            ClearTexture();
        }

        /// <summary>
        /// Plantilla de calco (UV [0,1]) pintada en el papel DEBAJO de la tinta: la tinta del jugador queda siempre encima (KI-169).
        /// No entra a la sesion ni al reconocimiento; sobrevive a Clear y Redraw. Solo en eventos (repinta la textura).
        /// </summary>
        public void SetUnderlay(System.Collections.Generic.IReadOnlyList<System.Collections.Generic.IReadOnlyList<Vector2>> uvStrokes,
            Color color, float widthMeters)
        {
            underlay.Clear();
            if (uvStrokes != null)
                foreach (var s in uvStrokes)
                {
                    if (s == null || s.Count == 0) continue;
                    var points = new Vector2[s.Count];
                    for (int i = 0; i < points.Length; i++) points[i] = s[i];
                    underlay.Add(points);
                }
            underlayWidth = Mathf.Max(1e-4f, widthMeters);
            if (brushMaterial != null)
            {
                if (underlayMaterial == null) underlayMaterial = new Material(brushMaterial) { name = brushMaterial.name + " (plantilla)" };
                if (underlayMaterial.HasProperty(InkColorId)) underlayMaterial.SetColor(InkColorId, color);
                if (underlayMaterial.HasProperty(ColorId)) underlayMaterial.SetColor(ColorId, color);
            }
            if (renderTexture != null) Redraw();
        }

        /// <summary>Saca la plantilla de calco (la tinta del jugador queda como estaba).</summary>
        public void ClearUnderlay()
        {
            if (underlay.Count == 0) return;
            underlay.Clear();
            if (renderTexture != null) Redraw();
        }

        /// <summary>True si el papel tiene una plantilla de calco debajo de la tinta.</summary>
        public bool HasUnderlay => underlay.Count > 0 && underlayMaterial != null;

        /// <summary>Borra trazos y tinta.</summary>
        public void Clear()
        {
            Session.Clear();
            ClearTexture();
        }

        /// <summary>Repinta la textura desde la sesion actual (tras borrar o deshacer).</summary>
        public void Redraw()
        {
            redrawPending = false;
            lastRedrawFrame = Time.frameCount;
            ClearTexture();
            if (Session.IsEmpty || brushMaterial == null) return;

            BeginDraw();
            // rendimiento26 (C1): todos los sellos del redibujo van en una sola malla (InkStampBatch), no un DrawTexture por sello.
            BeginBatch(brushMaterial);
            foreach (var stroke in Session.Strokes)
            {
                currentWidth = stroke.Width;
                for (int i = 0; i < stroke.Points.Count; i++)
                    StampTo(stroke.Points[i], i == 0);
            }
            EndBatch();
            EndDraw();
        }

        /// <summary>
        /// Pide un redibujo que puede esperar un cuadro (rendimiento26, C2: la goma). Como mucho uno cada <see cref="RedrawEveryFrames"/>
        /// cuadros por lienzo; si ya se redibujó en el cuadro anterior, queda pendiente y lo hace LateUpdate.
        /// </summary>
        public void RequestRedraw()
        {
            if (Time.frameCount - lastRedrawFrame >= RedrawEveryFrames) Redraw();
            else redrawPending = true;
        }

        /// <summary>Cuadros mínimos entre dos redibujos pedidos con <see cref="RequestRedraw"/>.</summary>
        public const int RedrawEveryFrames = 2;
        private bool redrawPending;
        private int lastRedrawFrame = int.MinValue / 2;

        private void LateUpdate()
        {
            if (redrawPending && Time.frameCount - lastRedrawFrame >= RedrawEveryFrames) Redraw();
        }

        /// <summary>
        /// Estampa tinta en uv, interpolando desde el punto anterior si no es el inicio de un trazo.
        /// widthMeters = ancho del trazo (0 = el pincel por defecto del lienzo).
        /// </summary>
        public void DrawAt(Vector2 uv, bool isNewStroke, float widthMeters = 0f)
        {
            if (brushMaterial == null) return;
            currentWidth = widthMeters;
            BeginDraw();
            // auditoria-quickwins (#16): los sellos del tramo van en una malla (como Redraw), no un DrawTexture por sello.
            BeginBatch(brushMaterial);
            StampTo(uv, isNewStroke);
            EndBatch();
            EndDraw();
        }

        /// <summary>
        /// Estampa en un solo lote (un cambio de RenderTexture y una malla) los puntos de <paramref name="points"/> desde
        /// <paramref name="index"/> mientras quede <paramref name="budget"/> (uno por punto); avanza los dos. Es la animación de la pluma
        /// del grimorio, que antes hacía un DrawAt (cambio de textura activa) por punto (auditoria-quickwins #16).
        /// </summary>
        public void DrawQueued(System.Collections.Generic.List<(Vector2 uv, bool start, float width)> points, ref int index, ref float budget)
        {
            if (points == null || budget < 1f || index >= points.Count) return;
            if (brushMaterial == null)
            {
                // Como DrawAt sin pincel: no pinta, pero los puntos se consumen igual.
                while (budget >= 1f && index < points.Count) { index++; budget -= 1f; }
                return;
            }
            BeginDraw();
            BeginBatch(brushMaterial);
            while (budget >= 1f && index < points.Count)
            {
                var (uv, start, width) = points[index++];
                currentWidth = width;
                StampTo(uv, start);
                budget -= 1f;
            }
            EndBatch();
            EndDraw();
        }

        /// <summary>
        /// Estampa el tramo de <paramref name="from"/> a <paramref name="to"/> sin depender del último punto que pintó el lienzo. Con dos
        /// jugadores dibujando a la vez en el mismo lienzo, DrawAt(uv, false) unía el punto de uno con el último del otro con una línea de tinta.
        /// </summary>
        public void DrawSegment(Vector2 from, Vector2 to, float widthMeters = 0f)
        {
            if (brushMaterial == null) return;
            currentWidth = widthMeters;
            BeginDraw();
            BeginBatch(brushMaterial);
            lastDrawPosition = from;
            StampTo(to, false);
            EndBatch();
            EndDraw();
        }

        /// <summary>
        /// Estampa los puntos de un trazo desde <paramref name="from"/> hasta el final con un solo cambio de RenderTexture (lo que llega por red:
        /// cada cambio de destino cuesta en las GPU por tiles del Quest). Cada tramo sale del punto anterior del mismo trazo; si
        /// <paramref name="from"/> es 0, el primer punto empieza el trazo.
        /// </summary>
        public void DrawRange(System.Collections.Generic.List<Vector2> points, int from, float widthMeters = 0f)
        {
            if (brushMaterial == null || points == null || from >= points.Count) return;
            if (from < 0) from = 0;
            currentWidth = widthMeters;
            BeginDraw();
            BeginBatch(brushMaterial);
            for (int i = from; i < points.Count; i++)
            {
                if (i == 0) { StampTo(points[0], true); continue; }
                lastDrawPosition = points[i - 1];
                StampTo(points[i], false);
            }
            EndBatch();
            EndDraw();
        }

        /// <summary>Distancia con signo (m) de un punto al plano del papel: positiva del lado de la cara visible.</summary>
        public float SignedPlaneDistance(Vector3 worldPos) =>
            Vector3.Dot(FaceNormal, worldPos - transform.TransformPoint(meshBounds.center));

        /// <summary>Punto del mundo -> UV usando los bounds del mesh (RaycastHit.textureCoord falla con BoxCollider).</summary>
        public Vector2 GetUVFromWorldPosition(Vector3 worldPos)
        {
            Vector3 local = transform.InverseTransformPoint(worldPos);
            return new Vector2(
                Mathf.InverseLerp(meshBounds.min.x, meshBounds.max.x, local.x),
                Mathf.InverseLerp(meshBounds.min.y, meshBounds.max.y, local.y));
        }

        /// <summary>
        /// Rayo -> UV intersectando el plano real del mesh. Un collider mas grueso que el papel (lienzos chicos) hace que
        /// el punto de impacto quede adelantado y, por paralaje, la tinta salga corrida del cursor; el plano no tiene ese error.
        /// </summary>
        public Vector2 GetUVFromRay(Ray ray, Vector3 fallbackHit)
        {
            Vector3 planePoint = transform.TransformPoint(meshBounds.center);
            Vector3 normal = FaceNormal;
            float denom = Vector3.Dot(normal, ray.direction);
            if (Mathf.Abs(denom) > 1e-5f)
            {
                float t = Vector3.Dot(normal, planePoint - ray.origin) / denom;
                if (t > 0f) return GetUVFromWorldPosition(ray.origin + ray.direction * t);
            }
            return GetUVFromWorldPosition(fallbackHit);
        }

        private RenderTexture previousActive;

        // Cambiar RenderTexture.active fuerza un resolve en GPUs tile-based (Quest): una vez por lote, no por sello.
        private void BeginDraw()
        {
            previousActive = RenderTexture.active;
            RenderTexture.active = renderTexture;
            brushMaterial.SetPass(0);
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, 1, 1, 0);
        }

        private void EndDraw()
        {
            GL.PopMatrix();
            RenderTexture.active = previousActive;
        }

        private void StampTo(Vector2 uv, bool isNewStroke)
        {
            // rendimiento25: el tamanio del sello se calcula una vez por tramo y no por sello (un sello completo son 1.000-3.000
            // sellos al redibujar; cada calculo leia la escala del transform).
            Vector2 stamp = StampSizeUV();
            if (isNewStroke)
            {
                Stamp(uv, stamp);
            }
            else
            {
                // Espaciado entre sellos: el menor entre el fijo y un cuarto del pincel (si no, un trazo rapido o un
                // pincel ancho queda punteado).
                float spacing = Mathf.Min(1f / lerpStepsPerUnit, Mathf.Max(1e-4f, Mathf.Min(stamp.x, stamp.y) * StampSpacingFraction));
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(lastDrawPosition, uv) / spacing));
                for (int i = 1; i <= steps; i++) Stamp(Vector2.Lerp(lastDrawPosition, uv, (float)i / steps), stamp);
            }
            lastDrawPosition = uv;
        }

        private const float StampSpacingFraction = 0.2f;

        /// <summary>Tamanio del sello en UV. Se compensa por la escala para que siga siendo redondo en lienzos estirados.</summary>
        private Vector2 StampSizeUV()
        {
            if (currentWidth > 0f)
            {
                Vector2 size = WorldSize;
                return new Vector2(currentWidth / Mathf.Max(1e-4f, size.x), currentWidth / Mathf.Max(1e-4f, size.y));
            }
            return new Vector2(brushSize / Mathf.Max(0.01f, transform.localScale.x), brushSize / Mathf.Max(0.01f, transform.localScale.y));
        }

        private void Stamp(Vector2 uv, Vector2 stamp)
        {
            float sizeX = stamp.x, sizeY = stamp.y;
            var rect = new Rect(uv.x - sizeX * 0.5f, 1f - uv.y - sizeY * 0.5f, sizeX, sizeY);
            Material material = stampOverride != null ? stampOverride : brushMaterial;
            if (batchMaterial != null && material == batchMaterial) batch.Add(rect, material);
            else Graphics.DrawTexture(rect, Texture2D.whiteTexture, material);
        }

        private readonly InkStampBatch batch = new InkStampBatch();
        private Material batchMaterial;

        /// <summary>Junta en una malla los sellos que siguen con <paramref name="material"/>, si su shader lo permite.</summary>
        private void BeginBatch(Material material) => batchMaterial = InkStampBatch.Batchable(material) ? material : null;

        private void EndBatch()
        {
            batch.Flush();
            batchMaterial = null;
        }

        private void ClearTexture()
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = renderTexture;
            GL.Clear(true, true, clearColor);
            if (HasUnderlay && renderTexture != null) DrawUnderlay();
            RenderTexture.active = previous;
        }

        /// <summary>Estampa la plantilla (ya con la textura activa); deja el pincel y el ancho como estaban.</summary>
        private void DrawUnderlay()
        {
            float savedWidth = currentWidth;
            Vector2 savedLast = lastDrawPosition;
            stampOverride = underlayMaterial;
            currentWidth = underlayWidth;
            underlayMaterial.SetPass(0);
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, 1, 1, 0);
            Material outerBatch = batchMaterial;
            BeginBatch(underlayMaterial);
            foreach (Vector2[] points in underlay)
                for (int i = 0; i < points.Length; i++) StampTo(points[i], i == 0);
            EndBatch();
            batchMaterial = outerBatch;
            GL.PopMatrix();
            stampOverride = null;
            currentWidth = savedWidth;
            lastDrawPosition = savedLast;
        }
    }
}
