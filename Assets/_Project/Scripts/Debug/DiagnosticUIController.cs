using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using SpellSimulator.Player;

namespace SpellSimulator.DebugTools
{
    /// <summary>
    /// Panel de depuracion (F3 / Retroceso): tensor de entrada del modelo, predicciones y resultado de compilacion.
    /// Se arma solo por codigo: si la escena no trae uno (el Canvas viejo ya no esta en Pradera), se crea al cargar la escena,
    /// asi sobrevive a cualquier Build. Si una escena todavia trae las referencias puestas (Escena.unity), usa esas.
    /// </summary>
    public class DiagnosticUIController : MonoBehaviour
    {
        [Header("UI References (opcionales: si faltan, se arman por codigo)")]
        [SerializeField, Tooltip("Referencia al RawImage que mostrara el tensor (96x96)")]
        private RawImage tensorViewer;

        [SerializeField, Tooltip("Referencia al texto que mostrara las predicciones")]
        private TextMeshProUGUI predictionsText;

        [SerializeField, Tooltip("Referencia al texto que mostrara los resultados de compilacion")]
        private TextMeshProUGUI spellCompilerText;

        // Medidas del Canvas viejo (Prefabs/System/Canvas.prefab, CanvasScaler 800x600).
        private static readonly Vector2 ReferenceResolution = new Vector2(800f, 600f);
        private const float FontSize = 18f;

        private PlayerInputReader input;
        private bool visible;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            // auditoria-quickwins (#22): en una build final no se arma el panel de depuración (Canvas + 3 elementos y un LateUpdate vivos).
            // Si una escena ya lo trae, sigue ahí: esto solo evita crearlo.
            if (!DevOutputs.Enabled) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureExists();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => EnsureExists();

        /// <summary>Crea el panel si la escena no tiene uno. Devuelve el que queda activo.</summary>
        public static DiagnosticUIController EnsureExists()
        {
            var existing = FindFirstObjectByType<DiagnosticUIController>(FindObjectsInactive.Include);
            if (existing != null) return existing;
            var go = new GameObject("DebugPanel");
            return go.AddComponent<DiagnosticUIController>();
        }

        /// <summary>Para el smoke: el panel esta armado (tiene sus tres elementos).</summary>
        public bool IsBuilt => tensorViewer != null && predictionsText != null && spellCompilerText != null;
        public bool IsVisible => visible;

        private void Awake()
        {
            if (!IsBuilt) BuildUi();
            // Arranca oculto. Los textos siguen llegando y quedan guardados en sus componentes para mostrarlos al activar.
            SetVisible(false);
        }

        private void Start()
        {
            input = FindFirstObjectByType<PlayerInputReader>();
        }

        private void LateUpdate()
        {
            // LateUpdate: asi se lee IsTogglingDebug ya actualizado por PlayerInputReader, sin depender del orden de scripts.
            if (input == null) return;
            if (input.IsTogglingDebug)
                SetVisible(!visible);
        }

        /// <summary>Muestra u oculta el panel (publico para el smoke).</summary>
        public void SetVisible(bool value)
        {
            visible = value;
            // Se apaga el render de cada elemento y no el GameObject: el controlador sigue recibiendo eventos.
            if (tensorViewer != null) tensorViewer.enabled = value;
            if (predictionsText != null) predictionsText.enabled = value;
            if (spellCompilerText != null) spellCompilerText.enabled = value;
        }

        private void BuildUi()
        {
            var canvasGo = new GameObject("DebugCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<UnityEngine.Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = 0f;

            var leftMiddle = new Vector2(0f, 0.5f);
            var rightMiddle = new Vector2(1f, 0.5f);

            if (spellCompilerText == null)
                spellCompilerText = MakeText(canvasGo.transform, "Text-Compiler", leftMiddle, new Vector2(25f, 150f), new Vector2(200f, 50f));
            if (tensorViewer == null)
            {
                var rect = MakeRect(canvasGo.transform, "RawImage", rightMiddle, new Vector2(-50f, 0f), new Vector2(100f, 100f));
                tensorViewer = rect.gameObject.AddComponent<RawImage>();
                tensorViewer.raycastTarget = false;
            }
            if (predictionsText == null)
                predictionsText = MakeText(canvasGo.transform, "Text-Predictions", rightMiddle, new Vector2(-25f, -100f), new Vector2(150f, 50f));
        }

        private static RectTransform MakeRect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            return rect;
        }

        private static TextMeshProUGUI MakeText(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rect = MakeRect(parent, name, anchor, pos, size);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = FontSize;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            return text;
        }

        private void OnEnable()
        {
            DiagnosticBus.OnTensorImageUpdated += HandleTensorImage;
            DiagnosticBus.OnPredictionUpdated  += HandlePrediction;
            DiagnosticBus.OnDiagnosticsUpdated += HandleDiagnostics;
        }

        private void OnDisable()
        {
            DiagnosticBus.OnTensorImageUpdated -= HandleTensorImage;
            DiagnosticBus.OnPredictionUpdated  -= HandlePrediction;
            DiagnosticBus.OnDiagnosticsUpdated -= HandleDiagnostics;
        }

        private void HandleTensorImage(Texture2D tex)
        {
            if (tensorViewer != null)
            {
                // Si habia una textura anterior (y no es un asset), destruirla para evitar leaks
                if (tensorViewer.texture != null && tensorViewer.texture is Texture2D t2d)
                {
                    Destroy(t2d);
                }
                tensorViewer.texture = tex;
            }
            else
            {
                // Si no hay UI, destruimos la textura para que no quede huerfana
                Destroy(tex);
            }
        }

        private void HandlePrediction(string predictionLog)
        {
            if (predictionsText != null)
                predictionsText.text = predictionLog;
        }

        private void HandleDiagnostics(string diagnosticsLog)
        {
            if (spellCompilerText != null)
                spellCompilerText.text = diagnosticsLog;
        }
    }
}
