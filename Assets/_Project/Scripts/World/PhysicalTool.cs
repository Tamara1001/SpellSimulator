using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Core;
using SpellSimulator.DebugTools;
using SpellSimulator.Input.Tools;
using SpellSimulator.Interfaces;
using SpellSimulator.Player;

namespace SpellSimulator.World
{
    /// <summary>
    /// Herramienta fisica (lapiz, goma, trapo) que el jugador agarra y usa. Proyecta un rayo sobre un DrawingCanvas:
    /// en PC desde la camara (mira), en VR desde la punta (laser o contacto).
    /// Uso primario = dibujar/borrar/limpiar. Secundario = deshacer. El hechizo se lanza solo al cerrar el anillo.
    /// El lapiz gasta tinta de conjuro y se recarga en tinteros (R en PC, mojando la punta en VR).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public class PhysicalTool : MonoBehaviour, IInteractable, IUsable, IInkUser, IHudInfo, IWidthSelectable
    {
        public enum ToolKind { Pen, Eraser, Rag }

        [Header("Definicion")]
        [SerializeField, Tooltip("Datos de la herramienta. Si esta asignado, pisa los campos de abajo.")]
        private ToolDefinition definition;

        [Header("Drawing Settings")]
        [SerializeField] private string toolName = "Lapiz";
        [SerializeField] private ToolKind kind = ToolKind.Pen;
        [SerializeField] private LayerMask canvasLayer;
        [SerializeField] private float pcMaxDrawDistance = 5f;
        [SerializeField] private float vrMaxDrawDistance = 10f;
        [SerializeField, Tooltip("Transform desde donde sale el rayo en VR (la punta de la herramienta).")]
        private Transform raycastOrigin;
        [SerializeField, Tooltip("Velocidad del estabilizador del lapiz en PC. Alto = sin retraso (el mouse no tiembla).")]
        private float pcStabilizerSpeed = 40f;
        [SerializeField, Tooltip("Velocidad del estabilizador en VR. Bajo = mas suave contra el temblor, mas retraso.")]
        private float vrStabilizerSpeed = 14f;
        [SerializeField, Tooltip("Ancho del trazo en metros (0 = el del lienzo).")]
        private float strokeWidth;

        [Header("Grosor (teclas 5 a 0)")]
        [SerializeField, Tooltip("Multiplicadores del ancho base de la pluma o el pincel para las teclas 5, 6, 7, 8, 9 y 0.")]
        private float[] widthPresets = { 0.04f, 0.09f, 0.2f, 0.45f, 1f, 2.2f };
        [SerializeField] private string[] widthNames = { "finisimo", "muy fino", "fino", "medio", "normal", "grueso" };

        [Header("VR")]
        [SerializeField, Tooltip("[VR] Dibujar solo cuando la punta toca el papel (en vez del laser). Experimental.")]
        private bool vrContactDrawing;
        [SerializeField, Tooltip("[VR] Distancia (m) desde la punta que cuenta como contacto.")]
        private float vrContactReach = 0.04f;
        [SerializeField, Tooltip("[VR] Radio (m) alrededor de la punta para mojarla en un tintero.")]
        private float vrDipRadius = 0.04f;

        [SerializeField, Tooltip("Parte del modelo que se tiñe segun la tinta que queda (cristal de la pluma). Si falta, todo el cuerpo.")]
        private Renderer inkIndicator;
        [SerializeField, Tooltip("Columna del tubito de tinta (plumas19): se escala en Y con la tinta que queda (pivote abajo). La arma ToolModels; sin ella, solo se tiñe.")]
        private Transform inkLevel;

        [Header("Tinta (solo lapiz)")]
        [SerializeField] private InkReservoir ink = new InkReservoir(100f, 100f);
        [SerializeField, Tooltip("Tinta gastada por metro de trazo sobre el papel.")]
        private float inkPerMeter = 8f;
        [SerializeField, Tooltip("Color del lapiz lleno / vacio (indicador diegetico de tinta).")]
        private Color fullInkColor = new Color(0.12f, 0.08f, 0.06f);
        [SerializeField] private Color emptyInkColor = new Color(0.75f, 0.72f, 0.68f);

        [Header("Casting")]
        [SerializeField, Tooltip("Servicio que evalua el sello al terminar cada trazo y lanza el hechizo.")]
        private SpellCaster spellCaster;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly Collider[] dipHits = new Collider[8];

        private Rigidbody rb;
        private Collider col;
        private Renderer bodyRenderer;
        private MaterialPropertyBlock block;
        private IDrawingTool tool;
        private DrawingCanvas currentCanvas;
        private Vector2 lastUv;
        private Vector3 lastRayOrigin;
        private Camera cachedCamera;
        private bool held;
        private PlayerInputReader input;
        private float baseStrokeWidth;
        private int widthIndex = 2;
        // Pincel (BrushSpec): el ancho de la pluma ya no se elige con la rueda; es el del pincel que se agarra.
        private float penWidthMeters;

        /// <summary>(herramienta, usando) al empezar y terminar de dibujar/borrar/limpiar sobre un lienzo.</summary>
        public static event System.Action<PhysicalTool, bool> UseChanged;
        /// <summary>(herramienta) al recargar tinta.</summary>
        public static event System.Action<PhysicalTool> Refilled;
        /// <summary>(herramienta) al agarrarla.</summary>
        public static event System.Action<PhysicalTool> PickedUp;
        /// <summary>(herramienta) al intentar dibujar sin tinta (audio20; puede llegar seguido: el audio pone tope).</summary>
        public static event System.Action<PhysicalTool> InkRanOut;

        public HandType PreferredHand => HandType.Right;

        /// <summary>
        /// Inclinacion en PC para que parezca sostenida: pluma y pincel (punta en -Y) con la punta hacia adelante y un poco
        /// abajo; goma y trapo (punta en +Y) con la punta hacia adelante.
        /// </summary>
        private float PcHoldPitch => kind == ToolKind.Pen ? -72f : 72f;
        public ToolKind Kind => kind;
        /// <summary>manos-pc: cómo se toma (del ToolDefinition); null = pose genérica.</summary>
        public ToolGripPose GripPose => definition != null ? definition.grip : null;
        public bool UsesInk => kind == ToolKind.Pen;

        // ---- Interfaz (HUD de abajo)
        public string HudName => toolName;
        public Color HudColor => kind == ToolKind.Pen ? fullInkColor : kind == ToolKind.Eraser ? new Color(0.93f, 0.62f, 0.66f) : new Color(0.92f, 0.87f, 0.74f);
        // controles21: el clic derecho queda solo para rotar lo sostenido; deshacer es Ctrl+Z o G.
        private const string PenHints = "Clic: dibujar | Ctrl+Z: deshacer | R: tinta | Q: arrojar";
        // VR (controles21/22/23): el gatillo de abajo toma la herramienta y queda en la mano sin mantenerlo; otro toque la
        // suelta (junto a la cintura, a su funda; lejos, cae). El gatillo de arriba (índice) dibuja o borra a distancia. B mantenido: flotar.
        private const string VrPenHints = "Apoyar la punta o Gatillo de arriba: dibujar | Gatillo de abajo: un toque suelta · en la cintura, guarda | X: deshacer | A: recargar · mantener: cambiar tinta"
            + " | B mantenido: dejar flotando | Stick der. clic: vista de frente";
        private const string VrEraserHints = "Apoyá la goma o Gatillo de arriba: borrar | Gatillo de abajo: un toque suelta · en la cintura, guarda | X: deshacer el último trazo | B mantenido: dejar flotando"
            + " | Stick der. clic: vista de frente";
        private const string VrCleanerHints = "Gatillo de arriba: limpiar el lienzo | Gatillo de abajo: un toque suelta · en la cintura, guarda";
        // ui25-textos (B2): con las manos, gestos (pellizco, abrir la mano, reloj derecho, marco) en vez de gatillos y botones.
        private const string HandPenHints = "Pellizco o apoyar la punta: dibujar | Abrir la mano: soltar · en la cintura, guarda | Reloj der.: deshacer · recargar"
            + " | Tinta: mojá la punta en un tintero | Marco con los dedos: vista de frente";
        private const string HandEraserHints = "Pellizco o apoyar la goma: borrar | Abrir la mano: soltar · en la cintura, guarda | Reloj der.: deshacer"
            + " | Marco con los dedos: vista de frente";
        private const string HandCleanerHints = "Pellizco: limpiar el lienzo | Abrir la mano: soltar · en la cintura, guarda";
        private const string PenHintsCycle = "Clic: dibujar | Ctrl+Z: deshacer | R: tinta | V: cambiar tinta | Q: arrojar";
        /// <summary>True si V puede cambiar la tinta (cinturon y cartuchos de 2+ clases). Lo mantiene PlayerInteractor al cambiar el stock.</summary>
        public static bool InkCycleAvailable { get; set; }
        public string HudHints => PlatformDetector.IsVR && PlatformDetector.HandsActive ? (kind == ToolKind.Pen ? HandPenHints : kind == ToolKind.Eraser ? HandEraserHints : HandCleanerHints)
            : PlatformDetector.IsVR ? (kind == ToolKind.Pen ? VrPenHints : kind == ToolKind.Eraser ? VrEraserHints : VrCleanerHints)
            : kind == ToolKind.Pen ? (InkCycleAvailable ? PenHintsCycle : PenHints)
            : kind == ToolKind.Eraser ? "Clic: borrar | Ctrl+Z: deshacer | Rueda: tamaño | Q: arrojar" : "Clic: limpiar el lienzo | Q: arrojar";
        public float HudGauge => kind == ToolKind.Pen ? ink.Fraction : -1f;
        public int WidthIndex => widthIndex;
        // Solo la goma tiene tamaños elegibles: los pinceles son pinceles de distinto grosor (BrushSpec), sin deslizador.
        public int WidthCount => kind == ToolKind.Eraser ? widthPresets.Length : 0;
        /// <summary>Ancho del trazo del pincel en metros (0 = el del lienzo).</summary>
        public float PenWidthMeters => penWidthMeters;
        public float WidthSample(int index) => widthPresets[Mathf.Clamp(index, 0, widthPresets.Length - 1)] / widthPresets[widthPresets.Length - 1];
        public string WidthLabel(int index) => index >= 0 && index < widthNames.Length ? widthNames[index] : (index + 1).ToString();
        public InkReservoir Ink => ink;
        /// <summary>Clase de tinta cargada en la pluma (la fijan el cartucho o el tintero de donde se recargo).</summary>
        public InkKind LoadedInk { get; private set; }

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            col = GetComponent<Collider>();
            bodyRenderer = inkIndicator != null ? inkIndicator : GetComponentInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            if (raycastOrigin == null) raycastOrigin = transform;
            ApplyDefinition();
            baseStrokeWidth = strokeWidth;
            penWidthMeters = baseStrokeWidth > 0f ? BrushRules.FromLegacyDefinition(baseStrokeWidth) : 0f;

            float stabilizer = PlatformDetector.IsVR ? vrStabilizerSpeed : pcStabilizerSpeed;
            switch (kind)
            {
                case ToolKind.Pen: tool = NewPen(stabilizer); break;
                case ToolKind.Eraser: tool = new EraserTool((definition != null ? definition.eraseRadius : 0.025f) * StartPreset()); break;
                default: tool = new RagTool(definition != null ? definition.wipeLengthToClear : 1.2f); break;
            }
            RefreshInkVisual();
            dropDetection = CcdPolicy.For(CollisionDetectionMode.Discrete, CcdPolicy.SizeOf(gameObject), PlatformDetector.IsVR);
            // auditoria-quickwins (#5): Update y LateUpdate solo trabajan en la mano; suelta, la herramienta no corre nada (antes ~87 x 2
            // llamadas por cuadro que salían en la primera línea). OnInteract la prende y OnDrop la apaga.
            enabled = held;
        }

        /// <summary>Modo de choque al soltarla (#4: continuo solo si es chica; especulativo en el visor).</summary>
        private CollisionDetectionMode dropDetection = CollisionDetectionMode.ContinuousDynamic;

        /// <summary>Multiplicador del grosor inicial (por defecto «fino»).</summary>
        private float StartPreset() =>
            widthPresets != null && widthPresets.Length > 0 ? widthPresets[Mathf.Clamp(widthIndex, 0, widthPresets.Length - 1)] : 1f;

        private void Update()
        {
            // VR: mojar la punta dentro de un tintero recarga.
            if (!held || !UsesInk || !PlatformDetector.IsVR || ink.Missing <= 0f) return;
            int count = Physics.OverlapSphereNonAlloc(raycastOrigin.position, vrDipRadius, dipHits, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var well = dipHits[i].GetComponentInParent<Inkwell>();
                if (well == null) continue;
                if (well.Refill(ink) > 0f)
                {
                    LoadedInk = well.Kind;
                    RefreshInkVisual();
                    Refilled?.Invoke(this);
                    Haptics.Pulse(HandType.Right, 0.3f, 0.08f);
                }
                break;
            }
        }

        /// <summary>Convierte esta herramienta en el pincel <paramref name="spec"/> (restocker): ancho, nombre y gasto de tinta. Solo plumas y pinceles.</summary>
        public void ApplyBrush(BrushSpec spec)
        {
            if (kind != ToolKind.Pen) return;
            spec = BrushRules.Sanitize(spec);
            toolName = spec.name;
            prompt = null;
            penWidthMeters = spec.widthMeters;
            inkPerMeter = BrushRules.InkPerMeter(spec.widthMeters);
            Brush = spec;
            float stabilizer = PlatformDetector.IsVR ? vrStabilizerSpeed : pcStabilizerSpeed;
            tool = NewPen(stabilizer);
        }

        /// <summary>Pluma o pincel. En PC (mouse) el trazo pasa por MouseStrokeSmoother; en VR, por el estabilizador de siempre.</summary>
        private PenTool NewPen(float stabilizer) =>
            new PenTool(stabilizer, penWidthMeters, PlatformDetector.IsVR ? (MouseSmoothing?)null : MouseSmoothing.Default);

        /// <summary>Ultimo pincel aplicado con <see cref="ApplyBrush"/> (nombre vacio = el del ToolDefinition).</summary>
        public BrushSpec Brush { get; private set; }

        /// <summary>Rueda del mouse: radio de la goma (no cambia mientras se dibuja). Los pinceles no tienen grosor elegible.</summary>
        public void CycleWidth(int delta)
        {
            if (kind != ToolKind.Eraser || currentCanvas != null) return;
            int count = widthPresets.Length;
            int next = Mathf.Clamp(widthIndex + delta, 0, count - 1);
            if (next == widthIndex) return;
            widthIndex = next;
            float stabilizer = PlatformDetector.IsVR ? vrStabilizerSpeed : pcStabilizerSpeed;
            tool = new EraserTool((definition != null ? definition.eraseRadius : 0.025f) * widthPresets[widthIndex]);
            Hud.Notify("width", "Tamaño de la goma: " + WidthLabel(widthIndex), 2f);
        }

        private void ApplyDefinition()
        {
            if (definition == null) return;
            toolName = definition.displayName;
            kind = definition.kind;
            strokeWidth = definition.strokeWidth;
            pcStabilizerSpeed = definition.pcStabilizerSpeed;
            vrStabilizerSpeed = definition.vrStabilizerSpeed;
            ink = new InkReservoir(definition.inkCapacity, definition.inkCapacity);
            inkPerMeter = definition.inkPerMeter;
            fullInkColor = definition.fullInkColor;
            emptyInkColor = definition.emptyInkColor;
        }

        // --- IInteractable ---

        private string prompt;

        // Se arma una vez: el interactor lo pide en cada frame (sin GC).
        public string GetInteractionPrompt() => prompt ??= $"Agarrar {toolName}";

        public void OnInteract(Transform holdPoint)
        {
            held = true;
            enabled = true;
            PickedUp?.Invoke(this);
            rb.isKinematic = true;
            col.enabled = false;
            transform.SetParent(holdPoint);
            PlaceInHand(holdPoint);
        }

        /// <summary>[VR] Direccion de la punta de la pluma (para que el rayo de esa mano siga a la pluma). False si no es pluma.</summary>
        /// <summary>
        /// [VR] El rayo con que se dibuja a distancia: sale de la punta con el mismo suavizado (<see cref="Stabilize"/>) que usa el trazo,
        /// así el rayo que se ve, el punterito y la tinta coinciden (manos21). False si no es una herramienta con punta.
        /// </summary>
        public bool TryGetDrawAim(out Ray ray)
        {
            bool ok = kind == ToolKind.Pen && raycastOrigin != null && raycastOrigin != transform;
            if (!ok) { ray = default; return false; }
            Vector3 origin = raycastOrigin.position, direction = raycastOrigin.forward;
            Stabilize(ref origin, ref direction);
            ray = new Ray(origin, direction);
            return true;
        }

        public bool TryGetPenTip(out Vector3 position, out Vector3 direction)
        {
            bool ok = kind == ToolKind.Pen && raycastOrigin != null && raycastOrigin != transform;
            position = ok ? raycastOrigin.position : Vector3.zero;
            direction = ok ? raycastOrigin.forward : Vector3.zero;
            return ok;
        }

        /// <summary>
        /// Acomoda la herramienta en el punto de agarre (al agarrarla y al cambiar de mano). Pluma, lapiz y pincel van en pose de
        /// escritura (VR: KI-163, <see cref="Player.PenGripMath"/>; PC: su <see cref="ToolGripPose"/>); goma y trapo, como antes.
        /// </summary>
        public void PlaceInHand(Transform holdPoint)
        {
            if (holdPoint == null) return;
            if (transform.parent != holdPoint) transform.SetParent(holdPoint, false);
            transform.localPosition = Vector3.zero;
            Rendering.MotionVectorReset.Reset(gameObject); // spacewarp: del cinturón o del piso a la mano de un salto, sin estela
            bool tip = raycastOrigin != null && raycastOrigin != transform;
            if (PlatformDetector.IsVR && tip)
            {
                // VR: la punta sale del rayo del controlador (vrRayPitch grados del eje del controlador, el mismo con el que se agarra
                // y se aprietan botones) y la pluma baja como una lapicera tomada en el puño (antes iba justo a lo largo del rayo).
                Vector3 tipLocal = transform.InverseTransformDirection(raycastOrigin.forward);
                Vector3 aimInHand = Quaternion.AngleAxis(Player.PlayerInteractor.VrRayPitch, Vector3.right) * Vector3.forward;
                if (kind == ToolKind.Pen)
                {
                    Vector3 downInHand = holdPoint.InverseTransformDirection(Vector3.down);
                    aimInHand = Player.PenGripMath.TiltToward(aimInHand, downInHand, Player.PenGripMath.VrDownDegrees);
                }
                transform.localRotation = Quaternion.FromToRotation(tipLocal, aimInHand);
            }
            else if (GripPose != null)
            {
                // manos-pc: la pose es data (ToolGripPose). Con brazos de PC, VrArmsRig pone la herramienta en la mano cada cuadro;
                // esto es solo la primera ubicación (y la de siempre si no hay brazos): el punto de agarre hace de muñeca.
                Vector3 pos = GripPose.toolPosition;
                Quaternion rot = GripPose.ToolRotation;
                Quaternion wrist = GripPose.PcWristRotation;
                if (holdPoint.localPosition.x < -0.01f) Player.HandToolPoseMath.MirrorBoth(ref pos, ref rot, ref wrist);
                transform.localPosition = wrist * pos;
                transform.localRotation = wrist * rot;
            }
            else transform.localRotation = Quaternion.Euler(PcHoldPitch, 0f, 0f);
            // Pinza (VR): el punto de agarre queda a GripFromTip de la punta (antes, la mano tomaba la herramienta por el medio).
            if (kind == ToolKind.Pen && tip && PlatformDetector.IsVR)
                transform.position += holdPoint.position - Player.PenGripMath.GripPoint(raycastOrigin.position, raycastOrigin.forward);
        }

        public void OnDrop()
        {
            OnUseEnd();
            held = false;
            TipPressing = false;
            SetTipMarker(false, default, default, 0f);
            SetAimDot(false, default, default, 0f);
            transform.SetParent(null);
            rb.isKinematic = false;
            rb.collisionDetectionMode = dropDetection;
            col.enabled = true;
            enabled = false;
        }

        // --- IUsable ---

        public void OnUseStart()
        {
            if (!TryShootLaser(out Vector2 uv, out DrawingCanvas canvas, allowInscribe: kind == ToolKind.Pen))
            {
                // VR: avisa por que no pasa nada (antes el gatillo fallaba en silencio y no se sabia si era la punta o el lienzo).
                if (PlatformDetector.IsVR && Time.unscaledTime - lastMissHint > 3f)
                {
                    lastMissHint = Time.unscaledTime;
                    Hud.Notify("vrmiss", "Sin lienzo: apoya la punta en el papel o apunta con la pluma", 2.5f);
                    Debug.Log($"[PhysicalTool] VR: el gatillo no alcanzo ningun lienzo (punta {raycastOrigin.position:F2}, dir {raycastOrigin.forward:F2}, mascara {canvasLayer.value}).", this);
                }
                return;
            }
            if (UsesInk && ink.IsEmpty)
            {
                ReportNoInk();
                return;
            }

            currentCanvas = canvas;
            lastUv = uv;
            if (kind == ToolKind.Pen && lastRayOrigin != Vector3.zero) canvas.NoteInkViewer(lastRayOrigin);
            tool.OnPointerDown(uv, canvas);
            // El trazo nuevo lleva la clase de tinta cargada (la pluma crea el Stroke y queda de ultimo en la sesion).
            if (kind == ToolKind.Pen && canvas.Session.Strokes.Count > 0) canvas.Session.Strokes[canvas.Session.Strokes.Count - 1].Ink = LoadedInk;
            UseChanged?.Invoke(this, true);
        }

        public void OnUseHold()
        {
            if (currentCanvas == null)
            {
                // Permite empezar a dibujar si el gatillo ya estaba apretado al llegar al lienzo.
                OnUseStart();
                return;
            }

            if (!TryShootLaser(out Vector2 uv, out DrawingCanvas canvas)) return;
            if (canvas != currentCanvas)
            {
                OnUseEnd();
                return;
            }

            if (UsesInk && !SpendInk(uv, canvas))
            {
                OnUseEnd();
                ReportNoInk();
                return;
            }

            if (tool is PenTool pen) pen.MinSpeed = TipPressing ? ContactPenSpeed : 0f;
            tool.OnPointerDrag(uv, currentCanvas);
            lastUv = uv;
            if (PlatformDetector.IsVR && UsesInk) Haptics.Pulse(Haptics.MainHand, Haptics.StrokeAmplitude, 0.02f);
        }

        public void OnUseEnd()
        {
            if (currentCanvas == null) return;
            tool.OnPointerUp();
            DrawingCanvas finished = currentCanvas;
            currentCanvas = null;
            UseChanged?.Invoke(this, false);

            // Canon: el hechizo se lanza al cerrar el anillo. Solo la tinta puede cerrarlo; borrar solo actualiza la fase.
            if (spellCaster == null)
            {
                Debug.LogWarning($"[PhysicalTool] {name} no tiene SpellCaster asignado.", this);
                return;
            }
            if (kind == ToolKind.Pen) spellCaster.OnStrokeFinished(finished);
            else spellCaster.OnSealEdited(finished);
        }

        /// <summary>Secundario: deshacer el ultimo trazo del lienzo apuntado.</summary>
        public void OnSecondaryUseStart()
        {
            if (!TryShootLaser(out _, out DrawingCanvas canvas)) { ActionFeedback.Denied(PlayerAction.Undo, "Apuntá a un lienzo"); return; }
            if (!canvas.Session.UndoLastStroke()) { ActionFeedback.Denied(PlayerAction.Undo, "Nada que deshacer"); return; }

            ActionFeedback.Done(PlayerAction.Undo);
            canvas.Redraw();
            if (spellCaster != null) spellCaster.OnSealEdited(canvas);
        }

        /// <summary>Lo llama el jugador al recargar (R) con una fuente de tinta.</summary>
        public float RefillFrom(IInkSource source)
        {
            if (!UsesInk) return 0f;
            float amount = source.Refill(ink);
            if (amount > 0f && source is Inkwell well) LoadedInk = well.Kind; // la recarga desde un tintero fija su clase
            RefreshInkVisual();
            if (amount > 0f) { Refilled?.Invoke(this); if (ink.Fraction > 0.05f) Hud.Clear("ink"); }
            return amount;
        }

        /// <summary>Vacia el deposito (el tutorial empieza con las plumas sin tinta para ensenar a recargar).</summary>
        public void DrainInk()
        {
            if (!UsesInk) return;
            ink = new InkReservoir(ink.Capacity, 0f);
            RefreshInkVisual();
        }

        /// <summary>Cartucho: llena la pluma por completo y la deja cargada con esa clase de tinta.</summary>
        public void LoadInk(InkKind inkKind)
        {
            if (!UsesInk) return;
            float missing = ink.Missing;
            ink.FillFrom(new InkReservoir(missing, missing));
            LoadedInk = inkKind;
            RefreshInkVisual();
            Refilled?.Invoke(this);
            Hud.Clear("ink");
        }

        private bool SpendInk(Vector2 uv, DrawingCanvas canvas)
        {
            float meters = Vector2.Scale(uv - lastUv, canvas.WorldSize).magnitude;
            bool ok = ink.TryConsume(InkMath.FreeStrokeCost(meters, canvas.WorldSize, inkPerMeter, LoadedInk));
            RefreshInkVisual();
            return ok;
        }

        private void ReportNoInk()
        {
            // ui25-textos (A2): el control de recargar del dispositivo en uso.
            Hud.Notify("ink", $"Sin tinta ({toolName}): " + ControlHintProgress.Text("recargá con R junto a un tintero", "recargá con A o mojá la punta en un tintero",
                "mojá la punta en un tintero o tocá «Recargar» en el reloj derecho"), 0f); // permanente hasta recargar
            Haptics.Pulse(HandType.Right, 0.5f, 0.15f);
            InkRanOut?.Invoke(this);
        }

        private void RefreshInkVisual()
        {
            if (!UsesInk || bodyRenderer == null) return;
            Color full = LoadedInk == InkKind.Normal ? fullInkColor : Color.Lerp(fullInkColor, InkKindInfo.Color(LoadedInk), 0.7f);
            // auditoria-quickwins (#9): con tubito el color solo depende de la clase de tinta: material compartido por color (entra en el
            // SRP Batcher) en vez de un bloque puesto para siempre. Se llama al gastar tinta (cada cuadro de trazo): sin allocations.
            if (inkLevel != null && inkIndicator != null && UseSharedInk(full))
            {
                Vector3 level = inkLevel.localScale;
                level.y = InkGaugeMath.Level(ink.Fraction);
                inkLevel.localScale = level;
                return;
            }
            bodyRenderer.GetPropertyBlock(block);
            // Con tubito la cantidad la dice el alto (la tinta conserva su color); sin tubito, el color se apaga al vaciarse.
            block.SetColor(BaseColorId, inkLevel != null ? full : Color.Lerp(emptyInkColor, full, ink.Fraction));
            bodyRenderer.SetPropertyBlock(block);
            if (inkLevel != null)
            {
                Vector3 scale = inkLevel.localScale;
                scale.y = InkGaugeMath.Level(ink.Fraction);
                inkLevel.localScale = scale;
            }
        }

        // Material de la ventana de tinta del asset (sin teñir) y caché de copias teñidas, compartidas entre todas las plumas.
        private Material inkBaseMaterial;
        private static readonly System.Collections.Generic.Dictionary<(int, Color), Material> inkMaterials =
            new System.Collections.Generic.Dictionary<(int, Color), Material>(16);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInkMaterials() => inkMaterials.Clear();

        /// <summary>Pone en la ventana el material compartido de ese color. False si el material no tiene _BaseColor (sigue con bloque).</summary>
        private bool UseSharedInk(Color color)
        {
            if (inkBaseMaterial == null) inkBaseMaterial = inkIndicator.sharedMaterial;
            if (inkBaseMaterial == null || !inkBaseMaterial.HasProperty(BaseColorId)) return false;
            var key = (inkBaseMaterial.GetInstanceID(), color);
            if (!inkMaterials.TryGetValue(key, out Material m) || m == null)
            {
                m = new Material(inkBaseMaterial) { name = inkBaseMaterial.name + "_Tinta", hideFlags = HideFlags.DontSave };
                m.SetColor(BaseColorId, color);
                inkMaterials[key] = m;
            }
            if (inkIndicator.sharedMaterial != m) inkIndicator.sharedMaterial = m;
            if (inkIndicator.HasPropertyBlock()) inkIndicator.SetPropertyBlock(null);
            return true;
        }

        private const float TipRadius = 0.004f, TipProbeBack = 0.05f, TipMaxPush = 0.25f;
        private const float SideProbeBack = 0.15f, CanvasProbeRadius = 0.18f, SheetEdge = 0.02f, ContactPenSpeed = 45f;
        private static readonly RaycastHit[] tipHits = new RaycastHit[8];
        private static readonly Collider[] nearCanvases = new Collider[8];

        // Contacto actual de la punta con un papel (lo calcula LateUpdate y lo usa el trazo del cuadro siguiente).
        private DrawingCanvas tipCanvas;
        private Vector2 tipUv;
        private Vector3 tipViewer;
        private float tipLostAt;

        private void OnDisable()
        {
            if (!held) return;
            TipPressing = false;
            tipCanvas = null;
            SetTipMarker(false, default, default, 0f);
            SetAimDot(false, default, default, 0f);
        }

        /// <summary>
        /// [VR] La punta choca contra el papel y se desliza: mientras la mano siga de largo (hasta ~15 cm) la herramienta se
        /// queda apoyada en la superficie y el trazo sigue bajo la punta. El mundo (mesas, paredes) tambien la frena. Se rehace
        /// cada cuadro desde la pose de la mano, sin fisica, asi no tiembla ni rebota.
        /// </summary>
        private void LateUpdate()
        {
            if (!held || !PlatformDetector.IsVR || raycastOrigin == null || transform.parent == null) return;
            transform.localPosition = Vector3.zero;
            if (TouchCanvas())
            {
                SetAimDot(false, default, default, 0f);
                return;
            }
            // Un cuadro suelto sin papel (salto de la mano, borde) no corta el trazo; levantar la pluma si (dibujo-vr18).
            if (TipPressing && !strokeCut && strokeExit.KeepLost(Time.unscaledTime)) return;
            if (TipPressing) Haptics.Pulse(Haptics.MainHand, TipContactMath.LiftAmplitude, TipContactMath.LiftSeconds);
            TipPressing = false;
            tipCanvas = null;
            PushOutOfWorld();
            UpdateAimDot();
        }

        // dibujo-vr18: cuando cortar el trazo por contacto (ver TipContactMath.StrokeExit).
        private readonly TipContactMath.StrokeExit strokeExit = new TipContactMath.StrokeExit();
        private bool strokeCut;

        private bool TouchCanvas()
        {
            strokeCut = false;
            Vector3 tip = raycastOrigin.position;
            Vector3 back = tip - raycastOrigin.forward * SideProbeBack;
            int n = Physics.OverlapSphereNonAlloc(tip - raycastOrigin.forward * (SideProbeBack * 0.5f), CanvasProbeRadius,
                nearCanvases, canvasLayer, QueryTriggerInteraction.Collide);
            DrawingCanvas best = null;
            float bestScore = float.MaxValue, bestHeight = 0f, bestSide = 1f;
            Vector3 bestPoint = tip;
            // Marca de la punta: el papel mas cercano dentro de NearHeight, aunque todavia no toque.
            float nearHeight = float.MaxValue;
            Vector3 nearPoint = tip, nearNormal = Vector3.up;
            for (int i = 0; i < n; i++)
            {
                if (!nearCanvases[i].TryGetComponent(out DrawingCanvas c)) continue;
                // El lado de escritura lo da el cuerpo de la pluma, no la punta (que puede haber atravesado).
                float side = c.SignedPlaneDistance(back) >= 0f ? 1f : -1f;
                float signed = c.SignedPlaneDistance(tip);
                float height = TipContactMath.Height(signed, side);
                bool same = c == tipCanvas;
                if (height > TipContactMath.NearHeight || height < -TipContactMath.MaxDepth) continue;
                Vector3 onPlane = tip - c.FaceNormal * signed;
                if ((nearCanvases[i].ClosestPoint(onPlane) - onPlane).sqrMagnitude > SheetEdge * SheetEdge) continue;
                if (height < nearHeight)
                {
                    nearHeight = height;
                    nearPoint = onPlane;
                    nearNormal = c.FaceNormal * side;
                }
                if (!TipContactMath.Touches(height, same && TipPressing)) continue;
                float score = same ? -1f : Mathf.Abs(height);
                if (score >= bestScore) continue;
                bestScore = score;
                best = c;
                bestHeight = height;
                bestSide = side;
                bestPoint = onPlane;
            }
            if (best == null)
            {
                SetTipMarker(nearHeight < float.MaxValue, nearPoint, nearNormal, TipContactMath.Proximity(nearHeight));
                return false;
            }
            Vector3 normal = best.FaceNormal * bestSide;
            if (TipPressing && best == tipCanvas)
            {
                // Mismo trazo: se corta si la punta se aleja rapido del papel (levantar la pluma) o pasa el margen de 3,5 cm.
                if (!strokeExit.Keep(bestHeight, Time.unscaledDeltaTime, Time.unscaledTime))
                {
                    strokeCut = true;
                    SetTipMarker(true, bestPoint, normal, TipContactMath.Proximity(bestHeight));
                    return false;
                }
            }
            else strokeExit.Begin(bestHeight);
            transform.position += normal * TipContactMath.PushOut(bestHeight);
            tipCanvas = best;
            tipUv = best.GetUVFromWorldPosition(bestPoint);
            tipViewer = bestPoint + normal * 0.2f;
            tipLostAt = Time.unscaledTime;
            // Feedback de contacto: pulso al apoyar y vibracion suave mientras sigue tocando (la punta "se siente").
            if (TipContactMath.JustLanded(TipPressing, true))
            {
                Haptics.Pulse(Haptics.MainHand, TipContactMath.LandAmplitude, TipContactMath.LandSeconds);
                lastRestPulse = tipLostAt;
            }
            else if (TipContactMath.RestDue(tipLostAt, lastRestPulse))
            {
                Haptics.Pulse(Haptics.MainHand, TipContactMath.RestAmplitude, TipContactMath.RestInterval * 1.5f);
                lastRestPulse = tipLostAt;
            }
            TipPressing = true;
            SetTipMarker(true, bestPoint, normal, 1f);
            return true;
        }

        private float lastRestPulse;
        private Transform tipMarker;
        private Renderer tipMarkerRenderer;
        private MaterialPropertyBlock markerBlock;
        private static readonly Color MarkerFar = new Color(1f, 1f, 1f, 1f), MarkerTouch = new Color(0.35f, 1f, 0.45f, 1f);
        private const float MarkerMinSize = 0.012f, MarkerMaxSize = 0.03f, MarkerThickness = 0.0006f;

        /// <summary>
        /// [VR] Marca sobre el papel bajo la punta: un disco que se achica y se pone verde al acercarse y apoyar.
        /// Se crea una sola vez (la primera que hace falta) reusando el material del cuerpo, sin Shader.Find.
        /// </summary>
        private void SetTipMarker(bool visible, Vector3 point, Vector3 normal, float proximity)
        {
            if (tipMarker == null)
            {
                if (!visible || bodyRenderer == null) return;
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "TipMarker";
                Collider markerCollider = go.GetComponent<Collider>();
                if (markerCollider != null) Destroy(markerCollider);
                tipMarkerRenderer = go.GetComponent<Renderer>();
                tipMarkerRenderer.sharedMaterial = bodyRenderer.sharedMaterial;
                tipMarkerRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                tipMarkerRenderer.receiveShadows = false;
                markerBlock = new MaterialPropertyBlock();
                tipMarker = go.transform;
            }
            if (tipMarker.gameObject.activeSelf != visible) tipMarker.gameObject.SetActive(visible);
            if (!visible) return;
            float size = Mathf.Lerp(MarkerMaxSize, MarkerMinSize, proximity);
            tipMarker.SetPositionAndRotation(point + normal * 0.0008f, Quaternion.LookRotation(normal));
            tipMarker.localScale = new Vector3(size, size, MarkerThickness);
            tipMarkerRenderer.GetPropertyBlock(markerBlock);
            markerBlock.SetColor(BaseColorId, Color.Lerp(MarkerFar, MarkerTouch, proximity));
            tipMarkerRenderer.SetPropertyBlock(markerBlock);
        }

        private void OnDestroy()
        {
            if (tipMarker != null) Destroy(tipMarker.gameObject);
            if (aimDot != null) Destroy(aimDot.gameObject);
        }

        // ---------------------------------------------------------------- punterito del rayo (dibujo-vr18)

        private Transform aimDot;
        private Renderer aimDotRenderer;
        /// <summary>Tamaño del punterito: un angulo fijo visto desde la punta (m por m de distancia), entre un minimo y un maximo.</summary>
        private const float AimDotPerMeter = 0.0035f, AimDotMin = 0.0025f, AimDotMax = 0.015f, AimDotThickness = 0.0004f;

        /// <summary>
        /// [VR mandos] Con la herramienta en la mano y la punta lejos del papel, un punterito blanco chico donde caeria el trazo
        /// (el mismo rayo suavizado con que se dibuja a distancia). El rayo visible a veces se desvanece antes de llegar (Tamara).
        /// Cerca del papel lo reemplaza la marca de la punta.
        /// </summary>
        private void UpdateAimDot()
        {
            bool tipMarkerOn = tipMarker != null && tipMarker.gameObject.activeSelf;
            // manos21: también con manos rastreadas (el rayo sale de la punta igual que con mandos).
            if (tipMarkerOn || kind == ToolKind.Rag)
            {
                SetAimDot(false, default, default, 0f);
                return;
            }
            Vector3 origin = raycastOrigin.position, direction = raycastOrigin.forward;
            Stabilize(ref origin, ref direction);
            float reach = vrContactDrawing ? vrContactReach : vrMaxDrawDistance;
            if (Physics.Raycast(origin, direction, out RaycastHit hit, reach, canvasLayer, QueryTriggerInteraction.Collide)
                && hit.collider.TryGetComponent(out DrawingCanvas _))
            {
                Vector3 normal = Vector3.Dot(hit.normal, direction) > 0f ? -hit.normal : hit.normal;
                SetAimDot(true, hit.point, normal, hit.distance);
            }
            else SetAimDot(false, default, default, 0f);
        }

        private void SetAimDot(bool visible, Vector3 point, Vector3 normal, float distance)
        {
            if (aimDot == null)
            {
                if (!visible || bodyRenderer == null) return;
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "AimDot";
                Collider dotCollider = go.GetComponent<Collider>();
                if (dotCollider != null) Destroy(dotCollider);
                aimDotRenderer = go.GetComponent<Renderer>();
                aimDotRenderer.sharedMaterial = bodyRenderer.sharedMaterial;
                aimDotRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                aimDotRenderer.receiveShadows = false;
                if (markerBlock == null) markerBlock = new MaterialPropertyBlock();
                aimDot = go.transform;
            }
            if (aimDot.gameObject.activeSelf != visible) aimDot.gameObject.SetActive(visible);
            if (!visible) return;
            float size = Mathf.Clamp(distance * AimDotPerMeter, AimDotMin, AimDotMax);
            aimDot.SetPositionAndRotation(point + normal * 0.001f, Quaternion.LookRotation(normal));
            aimDot.localScale = new Vector3(size, size, AimDotThickness);
            aimDotRenderer.GetPropertyBlock(markerBlock);
            markerBlock.SetColor(BaseColorId, Color.white);
            aimDotRenderer.SetPropertyBlock(markerBlock);
        }

        private void PushOutOfWorld()
        {
            Vector3 tip = raycastOrigin.position;
            Vector3 forward = raycastOrigin.forward;
            Vector3 start = tip - forward * TipProbeBack;
            int n = Physics.SphereCastNonAlloc(start, TipRadius, forward, tipHits, TipProbeBack + TipRadius, ~0, QueryTriggerInteraction.Ignore);
            float bestDistance = float.MaxValue;
            Vector3 pushOffset = Vector3.zero;
            Transform owner = transform.root;
            for (int i = 0; i < n; i++)
            {
                RaycastHit hit = tipHits[i];
                Collider c = hit.collider;
                if (hit.distance <= 0f || hit.distance >= bestDistance) continue;
                if (c.transform.IsChildOf(owner) || c.GetComponentInParent<DrawingCanvas>() != null) continue;
                if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic) continue;
                float depth = TipRadius - Vector3.Dot(tip - hit.point, hit.normal);
                if (depth <= 0f) continue;
                bestDistance = hit.distance;
                pushOffset = hit.normal * Mathf.Min(depth, TipMaxPush);
            }
            if (pushOffset != Vector3.zero) transform.position += pushOffset;
        }

        private float lastMissHint = -10f;

        /// <summary>[VR] True mientras la punta de la herramienta en mano esta apoyada contra un lienzo (lo lee PlayerInputReader como gatillo).</summary>
        public static bool TipPressing { get; private set; }

        // Vista suavizada del rayo de la herramienta (VR): el temblor de la mano se amplifica con la distancia.
        private Vector3 filteredOrigin, filteredDirection;
        private int filterFrame = -100;

        private void Stabilize(ref Vector3 origin, ref Vector3 direction)
        {
            int frame = Time.frameCount;
            if (frame != filterFrame)
            {
                float dt = Mathf.Max(Time.unscaledDeltaTime, 1e-4f);
                if (frame - filterFrame > 3)
                {
                    filteredOrigin = origin;
                    filteredDirection = direction;
                }
                else
                {
                    // Quieto o con temblor = suavizado fuerte; movimiento decidido (rapido) = casi sin retraso.
                    float rate = Vector3.Angle(filteredDirection, direction) / dt;
                    float k = Mathf.Lerp(4f, 45f, Mathf.InverseLerp(15f, 150f, rate));
                    filteredDirection = Vector3.Slerp(filteredDirection, direction, 1f - Mathf.Exp(-k * dt));
                    filteredOrigin = Vector3.Lerp(filteredOrigin, origin, 1f - Mathf.Exp(-30f * dt));
                }
                filterFrame = frame;
            }
            origin = filteredOrigin;
            direction = filteredDirection;
        }

        private static readonly RaycastHit[] focusHits = new RaycastHit[16];
        private static readonly Collider[] contactHits = new Collider[8];
        /// <summary>Tolerancia (m) del gatillo cerca del papel (sin llegar a apoyar la punta).</summary>
        private const float ContactTolerance = 0.03f, ContactRadius = 0.06f;

        /// <summary>
        /// [VR] Dibujo por contacto: con la punta apoyada vale el punto que fijo LateUpdate; con el gatillo y la punta a pocos
        /// centimetros del papel, el trazo cae en la proyeccion de la punta sobre la hoja.
        /// </summary>
        private bool TryContact(Vector3 tip, out Vector2 uv, out DrawingCanvas canvas)
        {
            if (TipPressing && tipCanvas != null)
            {
                canvas = tipCanvas;
                uv = tipUv;
                lastRayOrigin = tipViewer;
                return true;
            }
            uv = Vector2.zero;
            canvas = null;
            int n = Physics.OverlapSphereNonAlloc(tip, ContactRadius, contactHits, canvasLayer, QueryTriggerInteraction.Collide);
            float best = ContactTolerance;
            for (int i = 0; i < n; i++)
            {
                if (!contactHits[i].TryGetComponent(out DrawingCanvas c)) continue;
                float signed = c.SignedPlaneDistance(tip);
                if (Mathf.Abs(signed) > best) continue;
                Vector3 onPlane = tip - c.FaceNormal * signed;
                if ((contactHits[i].ClosestPoint(onPlane) - onPlane).sqrMagnitude > SheetEdge * SheetEdge) continue;
                best = Mathf.Abs(signed);
                canvas = c;
                uv = c.GetUVFromWorldPosition(onPlane);
                lastRayOrigin = onPlane + c.FaceNormal * (signed >= 0f ? 0.2f : -0.2f);
            }
            return canvas != null;
        }

        private bool TryShootLaser(out Vector2 uv, out DrawingCanvas canvas, bool allowInscribe = false)
        {
            uv = Vector2.zero;
            canvas = null;

            Ray ray;
            float distance;
            if (PlatformDetector.IsVR)
            {
                // Punta cerca del papel: se dibuja justo bajo la punta (apoyar el lapiz); lejos: a distancia con el rayo.
                if (TryContact(raycastOrigin.position, out uv, out canvas)) return true;
                Vector3 aimOrigin = raycastOrigin.position, aimDirection = raycastOrigin.forward;
                Stabilize(ref aimOrigin, ref aimDirection);
                ray = new Ray(aimOrigin, aimDirection);
                distance = vrContactDrawing ? vrContactReach : vrMaxDrawDistance;
            }
            else
            {
                if (cachedCamera == null) cachedCamera = Camera.main; // presentacion: rayo de dibujo de la vista local
                if (cachedCamera == null) return false;
                ray = FocusMode.GetRay(cachedCamera);
                distance = pcMaxDrawDistance;
            }

            return TryShootRay(ray, distance, out uv, out canvas, allowInscribe, currentCanvas);
        }

        /// <summary>Lienzo (y UV) que ve un rayo dado, con las mismas reglas que al dibujar (vista completa incluida). Publico para las pruebas.</summary>
        public bool TryShootRay(Ray ray, float distance, out Vector2 uv, out DrawingCanvas canvas, bool allowInscribe = false, DrawingCanvas stroke = null)
        {
            uv = Vector2.zero;
            canvas = null;
            lastRayOrigin = ray.origin;
            // En vista completa de un lienzo el puntero solo ve ese lienzo: otro objeto delante (un papel, un mueble) no debe taparlo.
            DrawingCanvas focused = PlatformDetector.IsVR ? null : FocusMode.FocusedCanvas;
            if (focused != null && FocusMode.CanvasView)
            {
                int n = Physics.RaycastNonAlloc(ray, focusHits, distance, canvasLayer, QueryTriggerInteraction.Collide);
                float best = float.MaxValue;
                RaycastHit bestHit = default;
                for (int i = 0; i < n; i++)
                    if (focusHits[i].distance < best && focusHits[i].collider.TryGetComponent(out DrawingCanvas c) && c == focused)
                    {
                        best = focusHits[i].distance;
                        bestHit = focusHits[i];
                    }
                if (best < float.MaxValue)
                {
                    canvas = focused;
                    uv = canvas.GetUVFromRay(ray, bestHit.point);
                    return true;
                }
                return false;
            }

            // Los lienzos sostenidos son triggers: hay que pedir que el rayo los detecte.
            if (Physics.Raycast(ray, out RaycastHit hit, distance, canvasLayer, QueryTriggerInteraction.Collide) &&
                hit.collider.TryGetComponent(out canvas))
            {
                uv = canvas.GetUVFromRay(ray, hit.point);
                RefineDecalUv(ray, distance, canvas, ref uv);
                return true;
            }
            // Un trazo sobre una calcomania que se sale de su plano (cuesta, loma): el rayo ya no toca el cuadro de la calcomania pero
            // sigue sobre la misma superficie; se sigue por ahi en vez de cortar el trazo (KI-251).
            if (stroke != null && stroke.TryGetComponent(out InscribedDecal held) && held.Owner != null &&
                Physics.Raycast(ray, out RaycastHit onSurface, distance, ~0, QueryTriggerInteraction.Ignore) &&
                Inscribable.FindFor(onSurface.collider) == held.Owner)
            {
                canvas = stroke;
                uv = canvas.GetUVFromWorldPosition(onSurface.point);
                return true;
            }
            canvas = null;

            // Sin lienzo a la vista: si se mira una superficie del entorno (piso, caja, pared), al empezar un trazo la
            // lapicera deja ahi una calcomania de tinta.
            if (!allowInscribe) return false;
            // Un boton (del grimorio) delante no deja dibujar en lo que tiene detras.
            if (Physics.Raycast(ray, out RaycastHit front, distance, ~0, QueryTriggerInteraction.Collide) &&
                IsBlockingButton(front.collider)) return false;
            if (!Physics.Raycast(ray, out hit, distance, ~0, QueryTriggerInteraction.Ignore)) return false;
            var surface = Inscribable.FindFor(hit.collider);
            if (surface == null) return false;
            canvas = surface.CreateDecal(hit, ray.direction);
            if (canvas == null) return false;
            uv = canvas.GetUVFromWorldPosition(hit.point);
            return true;
        }

        /// <summary>Un boton delante tapa lo de atras, salvo el espejo: es un boton (el ropero) pero tambien se dibuja sobre el (espejo30).</summary>
        private static bool IsBlockingButton(Collider c)
        {
            IPressable p = c.GetComponentInParent<IPressable>();
            return p != null && !(p is Learning.MirrorWardrobe);
        }

        /// <summary>
        /// En una calcomania, el punto va donde esta la superficie bajo el puntero (proyectado al plano de la calcomania) y no donde el
        /// rayo cruza el plano: en una cuesta o una loma las dos cosas se separan y el trazo salia corrido o salta (KI-251).
        /// </summary>
        private static void RefineDecalUv(Ray ray, float distance, DrawingCanvas canvas, ref Vector2 uv)
        {
            if (!canvas.TryGetComponent(out InscribedDecal decal) || decal.Owner == null) return;
            if (!Physics.Raycast(ray, out RaycastHit surface, distance, ~0, QueryTriggerInteraction.Ignore)) return;
            if (Inscribable.FindFor(surface.collider) != decal.Owner) return;
            uv = canvas.GetUVFromWorldPosition(surface.point);
        }
    }
}
