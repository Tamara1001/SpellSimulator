using UnityEngine;
using UnityEngine.UIElements;

namespace SpellSimulator.UI
{
    /// <summary>
    /// [VR] Tarjeta flotante con la MISMA estetica que la HUD: UI Toolkit con las hojas de estilo del juego (pergamino, keycaps,
    /// Nunito) dibujada en una RenderTexture propia y puesta en un cuadro del mundo. La usan la ayuda de la mano y el cartel de
    /// controles. Se crea una vez; ocultarla no destruye nada.
    /// </summary>
    public sealed class VrCard
    {
        private readonly GameObject documentObject;
        private readonly GameObject quad;
        private readonly PanelSettings settings;
        private readonly RenderTexture texture;
        private readonly Material material;
        private readonly UIDocument document;
        private readonly UIDocument source;
        private VisualElement preparedRoot;

        /// <summary>
        /// Todas las tarjetas creadas (barra y botones de la muñeca, ayuda de la palma, cartel de controles, nota del cinturón). Los
        /// carteles chicos de VR las esquivan cuando están visibles: tienen más prioridad (paneles24).
        /// </summary>
        public static readonly System.Collections.Generic.List<VrCard> All = new System.Collections.Generic.List<VrCard>();

        /// <summary>El pergamino: agregarle titulo y filas.</summary>
        public VisualElement Card { get; }
        /// <summary>Cuadro del mundo (posicion y rotacion las pone quien la usa; su +Z se aleja del jugador).</summary>
        public Transform Transform => quad.transform;
        /// <summary>Alto del cuadro en metros.</summary>
        public float Height { get; }

        private VrCard(UIDocument source, string name, int width, int height, float meters)
        {
            // auditoria-quickwins (#2): la profundidad (la usa UI Toolkit para recortar) vive solo en el tile del GPU del visor, sin memoria
            // ni ida y vuelta a la RAM. Sin MSAA, como antes (el valor por defecto).
            texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { name = name + "Texture", antiAliasing = 1, memorylessMode = RenderTextureMemoryless.Depth };
            texture.Create();
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = source.panelSettings.themeStyleSheet;
            settings.textSettings = source.panelSettings.textSettings;
            settings.scaleMode = PanelScaleMode.ConstantPixelSize;
            settings.scale = 1f;
            settings.targetTexture = texture;
            settings.clearColor = true;
            settings.colorClearValue = Color.clear;

            documentObject = new GameObject(name + "Document");
            documentObject.SetActive(false);
            document = documentObject.AddComponent<UIDocument>();
            document.panelSettings = settings;
            this.source = source;
            documentObject.SetActive(true);
            Card = new VisualElement { pickingMode = PickingMode.Ignore };
            Card.AddToClassList("vrcard");
            PrepareRoot();

            quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            Object.Destroy(quad.GetComponent<Collider>());
            var rend = quad.GetComponent<MeshRenderer>();
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            material = new Material(Shader.Find("Sprites/Default")) { mainTexture = texture, renderQueue = 4001 };
            rend.sharedMaterial = material;
            Height = meters * height / width;
            quad.transform.localScale = new Vector3(meters, Height, 1f);
            Visible = false;
            All.Add(this);
        }

        /// <summary>Crea la tarjeta tomando tema y estilos de la interfaz del juego; null si no hay interfaz en la escena.</summary>
        public static VrCard Create(UIDocument source, string name, int width, int height, float meters)
        {
            if (source == null || source.panelSettings == null || source.rootVisualElement == null) return null;
            return new VrCard(source, name, width, height, meters);
        }

        public bool Visible
        {
            get => quad.activeSelf;
            set
            {
                quad.SetActive(value);
                Card.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
                // auditoria-quickwins (#2): oculta, sin UIDocument activo: su panel deja de dibujar (y limpiar) la textura cada cuadro.
                // Antes solo se apagaba el cuadro y el panel seguía trabajando.
                if (documentObject.activeSelf == value) return;
                documentObject.SetActive(value);
                if (value) PrepareRoot();
            }
        }

        /// <summary>Estilos, clase y tarjeta en la raíz del documento. Si UI Toolkit rehízo la raíz al reactivarlo, se vuelve a armar.</summary>
        private void PrepareRoot()
        {
            VisualElement root = document.rootVisualElement;
            if (root == null) return;
            if (root != preparedRoot)
            {
                if (source != null && source.rootVisualElement != null) CopyStyleSheets(source.rootVisualElement, root);
                root.AddToClassList("vrcard-root");
                preparedRoot = root;
            }
            if (Card.parent != root) root.Add(Card);
        }

        public void AddTitle(string text)
        {
            var title = new Label(text) { pickingMode = PickingMode.Ignore };
            title.AddToClassList("vrcard-title");
            Card.Add(title);
        }

        /// <summary>Fila «tecla + accion» con los mismos keycaps de la HUD.</summary>
        public void AddHint(HudText.Hint hint)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList("hint");
            if (hint.Key.Length > 0)
            {
                var key = new Label(hint.Key) { pickingMode = PickingMode.Ignore };
                key.AddToClassList("keycap");
                KeyShape shape = ControlScheme.ShapeOf(hint.Key);
                key.EnableInClassList("keycap--round", shape == KeyShape.Round);
                key.EnableInClassList("keycap--pill", shape == KeyShape.Pill);
                key.EnableInClassList("keycap--btn-a", hint.Key == "A");
                key.EnableInClassList("keycap--btn-b", hint.Key == "B");
                key.EnableInClassList("keycap--btn-x", hint.Key == "X");
                key.EnableInClassList("keycap--btn-y", hint.Key == "Y");
                row.Add(key);
            }
            var text = new Label(hint.Action) { pickingMode = PickingMode.Ignore };
            text.AddToClassList("hint-text");
            row.Add(text);
            Card.Add(row);
        }

        public void Destroy()
        {
            All.Remove(this);
            if (quad != null) Object.Destroy(quad);
            if (documentObject != null) Object.Destroy(documentObject);
            if (settings != null) Object.Destroy(settings);
            if (material != null) Object.Destroy(material);
            if (texture != null) { texture.Release(); Object.Destroy(texture); }
        }

        private static void CopyStyleSheets(VisualElement from, VisualElement to)
        {
            for (int i = 0; i < from.styleSheets.count; i++)
                if (!to.styleSheets.Contains(from.styleSheets[i])) to.styleSheets.Add(from.styleSheets[i]);
            for (int i = 0; i < from.childCount; i++) CopyStyleSheets(from[i], to);
        }
    }
}
