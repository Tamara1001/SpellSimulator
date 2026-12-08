using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Glyphs;
using SpellSimulator.Interfaces;
using SpellSimulator.Player;
using SpellSimulator.Rendering;

namespace SpellSimulator.Learning
{
    /// <summary>
    /// Pantallas del grimorio. La portada (Menu) es un indice: desde ahi se llega a cada seccion en cualquier orden.
    /// </summary>
    public enum GrimoireScreen { Menu, Magic, GlyphIndex, GlyphDetail, Seals, Controls, Options, Spells, SpellDetail, Pause, Portals, Character }

    /// <summary>
    /// Libro-menu diegetico (SYSTEMS_DESIGN 9). Tab / Y / menu izquierdo lo abre flotando frente al jugador, un poco
    /// por encima de la barra de objetos. Portada = indice (Magia, Glifos, Sellos, Controles, Opciones); cada seccion
    /// tiene boton "Menu" y paginacion. Los botones se aprietan apuntando + clic; flechas / rueda pasan paginas.
    /// No se cierra al alejarse. E sobre cualquier parte que no sea un boton lo agarra y el movedor lo arrastra
    /// (Rigidbody cinematico + <see cref="IRemoteGrabbable"/>); al soltarlo queda flotando. Con B se fija delante de la
    /// camara a pantalla casi completa.
    /// </summary>
    public partial class Grimoire : MonoBehaviour, IRemoteGrabbable
    {
        public static event Action Opened;
        public static event Action Closed;
        public static event Action PageTurned;
        /// <summary>El jugador pidio reiniciar el mundo desde el libro.</summary>
        public static event Action ResetWorldRequested;
        /// <summary>"Menú principal" en Opciones (lo escucha UI.MainMenu; sin oyente el boton no aparece).</summary>
        public static event Action MainMenuRequested;

        [SerializeField] private PlayerInputReader input;
        [SerializeField] private GlyphDictionaryAsset dictionary;
        [SerializeField, Tooltip("Hechizos (Data/Spells/*.json). Los asigna SpellSimulator > Learning > Setup Grimoire; en el Editor, si queda vacio, se leen de la carpeta.")]
        private TextAsset[] spellFiles;
        [SerializeField, Tooltip("Portales (Data/Portals/portals.json), para la seccion Portales. Lo asigna Setup Grimoire.")]
        private TextAsset portalsFile;
        [Header("Materiales (SpellSimulator > Learning > Setup Grimoire)")]
        [SerializeField, Tooltip("Pagina izquierda (lienzo del glifo animado).")] private Material pageMaterial;
        [SerializeField, Tooltip("Pagina derecha (pergamino espejado).")] private Material pageRightMaterial;
        [SerializeField] private Material brushMaterial;
        [SerializeField, Tooltip("Cuero de tapas y lomo.")] private Material coverMaterial;
        [SerializeField] private Material goldMaterial;
        [SerializeField, Tooltip("Canto de las hojas (pila de paginas).")] private Material edgeMaterial;
        [SerializeField, Tooltip("Cinta marcapaginas y correa.")] private Material ribbonMaterial;
        [SerializeField] private Material waxMaterial;
        [SerializeField] private Material buttonMaterial;
        [SerializeField] private Material buttonHoverMaterial;
        [SerializeField, Tooltip("Filigrana bajo los titulos.")] private Material ornamentMaterial;
        [SerializeField, Tooltip("Emblema dorado de la contratapa.")] private Material emblemMaterial;
        [SerializeField, Tooltip("Fondo del lienzo si la pagina no usa el shader de pergamino.")]
        private Color parchment = new Color(0.934f, 0.875f, 0.639f);
        [SerializeField, Tooltip("Puntos de trazo dibujados por segundo en la animacion.")]
        private float strokeSpeed = 160f;
        [SerializeField, Tooltip("Distancia horizontal a la que aparece al abrirlo (m).")]
        private float openDistance = 0.72f;
        [SerializeField, Tooltip("Cuanto mas abajo que los ojos queda el centro del libro al abrirlo (m).")]
        private float openDrop = 0.07f;
        [SerializeField, Tooltip("Inclinacion hacia atras al abrirlo (grados, como sobre un atril).")]
        private float openTilt = 22f;

        // Medidas de una pagina (m) y del libro.
        private const float PageWidth = 0.27f, PageHeight = 0.36f;
        private const float HalfW = PageWidth / 2f, HalfH = PageHeight / 2f;
        /// <summary>Angulo de cada mitad respecto del plano (el libro abierto hace una V suave).</summary>
        private const float SpreadAngle = 7f;
        private const float BookMass = 0.6f, BookLinearDamping = 2.5f, BookAngularDamping = 4f;
        private const float CoverMargin = 0.016f, CoverThickness = 0.008f, StackDepth = 0.018f;
        /// <summary>Fraccion de la pantalla que ocupa el libro en modo fijo.</summary>
        private const float FocusFill = 0.9f;

        // Diagramacion de una pagina (coordenadas locales de la pagina, origen en su centro).
        private const float ContentWidth = PageWidth - 0.05f;
        private const float TitleY = 0.146f, OrnamentY = 0.121f, BodyTop = 0.111f, BodyBottom = -0.138f;
        private const float BarY = -0.155f, BarHeight = 0.03f;
        private const float TitleSize = 0.24f, BodySize = 0.135f, ButtonSize = 0.118f, SmallSize = 0.098f;

        /// <summary>Glifos por pagina del indice (2 columnas x 6 filas).</summary>
        private const int IndexColumns = 2, IndexRows = 6, IndexPageSize = IndexColumns * IndexRows;
        private const int ButtonPool = 20, LabelPool = 20, OrnamentPool = 4;
        private const int Left = 0, Right = 1;

        /// <summary>Distancia (m) a la que un grimorio suelto vuelve al inventario (tras GrimoireMath.ReturnSeconds).</summary>
        public const float ReturnDistance = 3.5f;
        private const float ReturnCheckInterval = 0.5f;
        private float nextReturnCheck, awaySeconds;

        private Transform root;
        private Rigidbody body;
        private readonly Transform[] pages = new Transform[2];
        private readonly TextMeshPro[] titles = new TextMeshPro[2];
        private readonly TextMeshPro[] bodies = new TextMeshPro[2];
        private DrawingCanvas leftCanvas;
        private readonly List<Collider> grabColliders = new List<Collider>();
        private Camera viewer;
        private PlayerInteractor interactor;
        private ObjectMover mover;

        // Pantalla actual y datos de navegacion.
        private GrimoireScreen screen;
        private string glyph;                               // glifo de la pantalla GlyphDetail
        private readonly List<string> glyphs = new List<string>(); // glifos descubiertos, en el orden del indice
        private int indexPage;                              // pagina del indice de glifos
        private int spread;                                 // hoja de Magia / Sellos / Controles

        // Hechizos (ADR-034): catalogo del proyecto y los desbloqueados (inicial o de un libro leido).
        private SpellCatalog catalog;
        private readonly List<SpellDef> spells = new List<SpellDef>();
        private SpellDef spell;                             // hechizo de la pantalla SpellDetail
        private int spellPage;                              // pagina de la lista de hechizos
        private Func<string, bool> bookRead;
        private const int SpellsPerPage = 7;

        // Hechizos propios (ADR-034, H5): biblioteca guardada, ultimo lanzamiento, renombrar con el teclado y borrar con doble clic.
        private SpellLibrary library;
        private SpellCaster spellCaster;
        private bool renaming;
        private string renameText = "";
        private InputGate gateBeforeRename;
        private bool deleteArmed;
        private float deleteArmedAt;
        private const float DeleteConfirmSeconds = 3f;

        // Pools fijos (creados en Build): cada pantalla reutiliza los primeros y oculta el resto.
        private GrimoireButton[] buttons;
        private TextMeshPro[] labels;
        private Transform[] ornaments;
        private int buttonsUsed, labelsUsed, ornamentsUsed;
        private GrimoireButton hoveredButton;
        // Confirmacion del reinicio del mundo (PauseMenuMath): segundo clic dentro de ConfirmSeconds.
        private float resetArmedAt = PauseMenuMath.Disarmed;
        private bool resetArmed;

        // Modo fijo (B): el libro se parenta a la camara y se guarda la pose para volver.
        private bool focused;
        private Transform savedParent;
        private Vector3 savedPosition;
        private Quaternion savedRotation;
        private bool wasUsingTool;

        // Arrastrado por el movedor (E).
        private bool remoteHeld;

        // Animacion del trazo.
        private readonly List<(Vector2 uv, bool start, float width)> strokeQueue = new List<(Vector2, bool, float)>();
        private int strokeIndex;
        private float strokeBudget;
        // Puntos por segundo de la animacion actual: se fija al primer frame para que cada glifo dure lo mismo (A3).
        private float strokeRate;
        private readonly List<Vector2> tmpSmooth = new List<Vector2>(512);
        private readonly List<Vector2> tmpPath = new List<Vector2>(512);
        private readonly List<Vector2> tmpResampled = new List<Vector2>(2048);

        public static Grimoire Instance { get; private set; }

        public bool IsOpen => root != null && root.gameObject.activeSelf;

        /// <summary>True si esta abierto en modo pantalla completa (fijo a la camara, B): ahi la HUD se oculta.</summary>
        public bool IsFullscreen => IsOpen && focused;

        /// <summary>Glifo de la pantalla de detalle abierta (null en cualquier otra). Lo usan las estampas para cargarse.</summary>
        public string CurrentGlyph => IsOpen && screen == GrimoireScreen.GlyphDetail ? glyph : null;

        /// <summary>True si el collider es parte del libro (paginas, botones, agarre).</summary>
        public bool Owns(Collider c) => c != null && root != null && c.transform.IsChildOf(root);

        /// <summary>True mientras el movedor lo arrastra.</summary>
        public bool IsHeld => remoteHeld;

        public GrimoireScreen CurrentScreen => screen;

        private void Awake() => Instance = this;

        private void Start()
        {
            if (input != null)
            {
                interactor = input.GetComponent<PlayerInteractor>();
                mover = input.GetComponent<ObjectMover>();
            }
            GrimoireOptions.ApplyMaster();
            LoadSpells();
            Build();
            root.gameObject.SetActive(false);
            Discovery.Discovered += OnDiscovered;
        }

        private void OnDestroy()
        {
            DestroyAvatarPreview();
            Discovery.Discovered -= OnDiscovered;
            if (focused) FocusMode.Exit();
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (input == null) return;
            // TAB o ESC abren/cierran el grimorio. ESC no actua si el lector de libros esta abierto o acaba de cerrarse
            // con esa misma pulsacion (el lector se encarga de ESC primero).
            bool escape = input.IsPressingEscape && !SpellSimulator.UI.BookReaderUI.IsOpen
                && Time.frameCount != SpellSimulator.UI.BookReaderUI.ClosedFrame;
            if (input.IsTogglingBook)
            {
                if (IsOpen)
                {
                    if (viewer == null) viewer = Camera.main;
                    float dist = (viewer != null && root != null) ? Vector3.Distance(viewer.transform.position, root.position) : 0f;
                    if (dist > 2f && !focused) Open();
                    else Close();
                }
                else Open();
            }
            else if (input.IsTogglingBookFocus)
            {
                if (!IsOpen) OpenFullscreen();
                else if (!focused) EnterFocus();
                else ExitFocus();
            }
            else if (escape)
            {
                // Esc: cerrado -> se abre a pantalla completa; en la mano -> pasa a pantalla completa; a pantalla -> se cierra.
                if (!IsOpen) { Open(); Show(GrimoireScreen.Pause); EnterFocus(); }
                else if (!focused) EnterFocus();
                else Close();
            }
            if (!IsOpen) { awaySeconds = 0f; return; }
            CheckReturnToInventory();

            // Flanco de subida del clic: en modo fijo presiona el boton bajo el puntero.
            bool usingTool = input.IsUsingTool;
            bool pressed = usingTool && !wasUsingTool;
            wasUsingTool = usingTool;
            if (focused && !PlatformDetector.IsVR && pressed) PressUnderPointer();
            UpdateAvatarRotation(usingTool);

            // Teclado: Z / X, flechas o cruceta (la rueda ya no pasa paginas). En VR: stick derecho a los lados (VrFlickX).
            int delta = input.PageDelta;
            if (PlatformDetector.IsVR && delta == 0) delta = input.VrFlickX;
            if (delta != 0) Step(delta);

            // La confirmacion del reinicio vence sola: el boton vuelve a su rotulo normal.
            if (resetArmed && !PauseMenuMath.IsArmed(resetArmedAt, Time.unscaledTime))
            {
                resetArmed = false;
                resetArmedAt = PauseMenuMath.Disarmed;
                if (screen == GrimoireScreen.Pause || screen == GrimoireScreen.Options) Refresh();
            }

            if (renaming) UpdateRename();
            if (deleteArmed && Time.unscaledTime - deleteArmedAt > DeleteConfirmSeconds)
            {
                deleteArmed = false;
                if (screen == GrimoireScreen.SpellDetail) Refresh();
            }

            UpdateHover();
            AnimateStroke();
        }

        /// <summary>
        /// Libro suelto (flotando en el mundo: ni arrastrado, ni en la mano de VR, ni a pantalla completa) y lejos del
        /// jugador: tras unos segundos se oculta y vuelve al inventario (T lo abre de nuevo). Chequeo cada 0.5 s.
        /// </summary>
        private void CheckReturnToInventory()
        {
            if (Time.time < nextReturnCheck) return;
            float dt = nextReturnCheck <= 0f ? ReturnCheckInterval : Time.time - (nextReturnCheck - ReturnCheckInterval);
            nextReturnCheck = Time.time + ReturnCheckInterval;
            if (viewer == null) viewer = Camera.main;
            if (viewer == null || root == null) return;

            float distance = Vector3.Distance(viewer.transform.position, root.position);
            bool held = remoteHeld || root.parent != transform;
            bool inHand = focused;
            awaySeconds = distance > ReturnDistance && !held && !inHand ? awaySeconds + dt : 0f;
            if (!GrimoireMath.ShouldReturn(distance, held, inHand, awaySeconds)) return;

            awaySeconds = 0f;
            Close();
            Hud.Notify("book", "El grimorio volvio a tu inventario (T)", 3f);
        }
    }
}
