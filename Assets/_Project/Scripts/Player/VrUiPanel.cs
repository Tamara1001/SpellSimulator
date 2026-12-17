using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using SpellSimulator.Interfaces;
using SpellSimulator.UI;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Muestra la MISMA interfaz de PC (HUD, menu principal; UI Toolkit) en un panel flotante: el panel se dibuja en una
    /// RenderTexture de 1920x1080 (la resolucion de referencia, asi el diseño queda igual) y esa textura va en un cuadro delante de la
    /// cabeza. En juego el cuadro sigue la mirada con retraso (no queda pegado a la cara); con el menu abierto se queda quieto y se
    /// apunta con el rayo de cualquier mano (un punto de luz marca donde): el gatillo, o el pellizco con las manos, aprieta el boton
    /// apuntado (eventos de puntero reales, como el mouse: KI-167). El stick sigue navegando (MainMenu). El clic del stick derecho
    /// abre y cierra el menu.
    /// El PanelSettings es un asset compartido: se le pone la textura al empezar y se restaura al salir.
    /// </summary>
    public class VrUiPanel : MonoBehaviour
    {
        private const int Width = 1920, Height = 1080;
        private const float HudWidth = 1.7f, HudDistance = 1.6f, MenuWidth = 2.0f, MenuDistance = 1.3f;
        private const float FollowDeadZone = 22f, FollowSpeed = 2.5f;
        private const float MaxPointerDistance = 5f, CursorMeters = 0.022f;
        /// <summary>Con el menu quieto, cada cuanto se revisa si quedo detras de una pared (el jugador camina en la sala; paneles24).</summary>
        private const float MenuWallCheckSeconds = 0.25f;

        private static VrUiPanel active;

        private PlayerInteractor interactor;
        private PlayerInputReader input;
        private UIDocument document;
        private PanelSettings settings;
        private RenderTexture texture;
        private Transform quad;
        private RenderTexture prevTarget;
        private bool prevClear;
        private Color prevClearColor;
        private Camera head;
        private float yaw, pitch;
        private Vector3 position;
        private bool placed, wasMenu;
        private float menuDistance, nextWallCheck, shownScale = 1f;
        private VisualElement hovered;

        // Puntero (KI-167): uno solo, el de la mano que apreto por ultima vez sobre el panel.
        private readonly VrUiPress press = new VrUiPress();
        private VrUiPointerMath.PointerState pointer;
        private bool pointerInside;
        private Vector2 pointerPos = VrUiPointerMath.Outside;
        private Transform cursor;
        private Texture2D cursorTexture;
        private Material cursorMaterial;

        public void Init(PlayerInteractor owner, PlayerInputReader reader)
        {
            interactor = owner;
            input = reader;
            // El del menu (comparte PanelSettings con el HUD): el primero que aparece puede ser otro, por ejemplo el de una VrCard.
            document = MainMenu.Instance != null && MainMenu.Instance.Document != null ? MainMenu.Instance.Document : FindFirstObjectByType<UIDocument>();
            if (document == null || document.panelSettings == null) { Debug.LogWarning("[VrUiPanel] No hay UIDocument: sin interfaz en VR.", this); return; }
            settings = document.panelSettings;
            prevTarget = settings.targetTexture;
            prevClear = settings.clearColor;
            prevClearColor = settings.colorClearValue;
            // auditoria-quickwins (#2): profundidad memoryless (solo en el tile del GPU del visor; UI Toolkit no la lee después del pase).
            texture = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { name = "VrUiTexture", antiAliasing = 1, memorylessMode = RenderTextureMemoryless.Depth };
            texture.Create();
            settings.targetTexture = texture;
            settings.clearColor = true;
            settings.colorClearValue = Color.clear;

            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "VrUiQuad";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(null);
            quad = go.transform;
            var rend = go.GetComponent<MeshRenderer>();
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            rend.material = new Material(Shader.Find("Sprites/Default")) { mainTexture = texture, renderQueue = 4000 };
            cursor = CreateCursor();
            active = this;

            // Boton Menu (≡) del control izquierdo = menu del juego (PlayerInputReader.VrMenuButton). El clic del stick derecho pasa a
            // ser la vista de frente del lienzo (Tamara 2026-12-07).
            // ui25-textos (B3): unos segundos después, con el texto de manos o de mandos.
            menuHintAt = Time.unscaledTime + VrStartHints.Delay;
        }

        private float menuHintAt = -1f;

        private void OnDestroy() => Restore();
        private void OnApplicationQuit() => Restore();

        private void Restore()
        {
            if (settings != null)
            {
                settings.targetTexture = prevTarget;
                settings.clearColor = prevClear;
                settings.colorClearValue = prevClearColor;
                settings = null;
            }
            if (texture != null) { texture.Release(); Destroy(texture); texture = null; }
            if (quad != null) Destroy(quad.gameObject);
            if (cursor != null) Destroy(cursor.gameObject);
            if (cursorMaterial != null) Destroy(cursorMaterial);
            if (cursorTexture != null) Destroy(cursorTexture);
            if (active == this) active = null;
        }

        private void Update()
        {
            if (menuHintAt > 0f && Time.unscaledTime >= menuHintAt)
            {
                menuHintAt = -1f;
                Hud.Notify("vrmenu", VrStartHints.Menu(PlatformDetector.HandsActive), 6f);
            }
            if (settings == null) return;
            if ((input.VrMenuButton || input.VrMenuGesture) && MainMenu.Instance != null)
            {
                if (MainMenu.IsActive) MainMenu.Instance.EnterSandbox(); else MainMenu.Instance.ShowMenu();
            }
            if (head == null) head = Camera.main;
            if ((MainMenu.IsActive || BookReaderUI.IsOpen) && quad != null && head != null) HandlePointers();
            else if (pointer.Down || pointerInside || hovered != null || (cursor != null && cursor.gameObject.activeSelf)) ReleasePointer();
            else VrUiPointerMath.Track(ref pointer, input.VrTrigger(false), input.VrTrigger(true));
        }

        private void LateUpdate()
        {
            if (settings == null || quad == null) return;
            if (head == null) head = Camera.main;
            if (head == null) return;
            bool menu = MainMenu.IsActive || BookReaderUI.IsOpen;
            Transform h = head.transform;
            Vector3 flat = h.forward; flat.y = 0f;
            if (flat.sqrMagnitude < 0.01f) flat = Vector3.forward;
            float headYaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            float distance = menu ? MenuDistance : HudDistance;
            float dt = Time.unscaledDeltaTime;

            if (!placed || menu != wasMenu)
            {
                // Al abrir el menu (o la primera vez) aparece justo adelante; en un interior, delante de la pared o girado al lado
                // libre (paneles24).
                PanelSpot spot = PanelWallGuard.Place(h.position, headYaw, distance);
                yaw = spot.Yaw;
                pitch = 0f;
                menuDistance = spot.Distance;
                shownScale = spot.Scale;
                position = h.position + spot.Forward * spot.Distance + Vector3.down * 0.05f;
                nextWallCheck = Time.unscaledTime + MenuWallCheckSeconds;
                placed = true;
            }
            else if (!menu)
            {
                yaw = VrHudFollowMath.Follow(yaw, headYaw, FollowDeadZone, FollowSpeed, dt);
                // ui25-vr D6 (R1.2): también sigue la inclinación, con zona muerta: mirando el lienzo de la mesa el HUD baja con vos.
                pitch = VrHudFollowMath.Follow(pitch, VrHudFollowMath.PitchOf(h.forward), VrHudFollowMath.PitchDeadZone, FollowSpeed, dt);
                // El HUD sigue la mirada: si en el camino queda una pared, se acerca delante de ella (sin girar: va a donde se mira).
                PanelSpot spot = PanelWallGuard.Place(h.position, yaw, distance, PanelPlacementMath.MinDistance, false);
                Vector3 target = h.position + VrHudFollowMath.Direction(yaw, pitch) * spot.Distance + Vector3.down * 0.05f;
                position = Vector3.Lerp(position, target, 1f - Mathf.Exp(-6f * dt));
                shownScale = Mathf.Lerp(shownScale, spot.Scale, 1f - Mathf.Exp(-6f * dt));
            }
            else if (Time.unscaledTime >= nextWallCheck)
            {
                // Menu quieto: si al caminar en la sala quedo atras de una pared (o la pared ya no esta), se reubica.
                nextWallCheck = Time.unscaledTime + MenuWallCheckSeconds;
                Vector3 toPanel = position - h.position;
                float reach = new Vector2(toPanel.x, toPanel.z).magnitude;
                float clear = PanelWallGuard.Clearance(h.position, toPanel, reach + PanelPlacementMath.WallMargin);
                bool blocked = PanelPlacementMath.Room(clear, PanelPlacementMath.WallMargin) < reach - 0.02f;
                bool roomToGrow = menuDistance < distance - 0.05f;
                if (blocked || roomToGrow)
                {
                    PanelSpot spot = PanelWallGuard.Place(h.position, blocked ? PanelPlacementMath.YawOf(toPanel) : yaw, distance);
                    if (blocked || spot.Distance > menuDistance + 0.05f)
                    {
                        yaw = spot.Yaw;
                        menuDistance = spot.Distance;
                        shownScale = spot.Scale;
                        position = h.position + spot.Forward * spot.Distance + Vector3.down * 0.05f;
                    }
                }
            }
            wasMenu = menu;

            // Acercado delante de una pared se achica en proporcion: se ve del mismo tamaño (paneles24). La escala sale de donde se
            // ubico, no de la distancia real: acercarse caminando al menu no lo achica.
            Vector3 fromEye = position - h.position;
            float width = (menu ? MenuWidth : HudWidth) * shownScale;
            quad.SetPositionAndRotation(position, Quaternion.LookRotation(fromEye, Vector3.up));
            quad.localScale = new Vector3(width, width * Height / Width, 1f);
        }

        // ---------------------------------------------------------------- puntero

        /// <summary>
        /// Rayo + gatillo (mandos) o rayo + pellizco (manos: <see cref="PlayerInputReader.VrTrigger"/> ya trae el pellizco) como un
        /// mouse de verdad: se mandan PointerMove / PointerDown / PointerUp al panel en la posicion apuntada (hover, foco, ClickEvent de
        /// fondos y paginas) y <see cref="VrUiPress"/> asegura el <c>Button.clicked</c> de los botones del menu. Antes se mandaba solo
        /// un ClickEvent sintetico al boton y <c>Button.clicked</c> nunca se disparaba (KI-167).
        /// Manda la mano que apreto por ultima vez sobre el panel; si esa mano deja de apuntarlo y la otra lo apunta, pasa a la otra.
        /// </summary>
        private void HandlePointers()
        {
            VisualElement root = document.rootVisualElement;
            if (root == null || root.panel == null) { ReleasePointer(); return; }
            bool inL = PanelHit(false, out Vector2 posL, out Vector3 worldL);
            bool inR = PanelHit(true, out Vector2 posR, out Vector3 worldR);
            VrUiPointerMath.PointerAction action = VrUiPointerMath.Step(ref pointer, inL, inR, input.VrTrigger(false), input.VrTrigger(true));
            if ((action & VrUiPointerMath.PointerAction.UpBeforeSwitch) != 0) press.Cancel(root.panel, pointerPos);

            bool right = !pointer.Left;
            bool inside = right ? inR : inL;
            Vector2 pos = inside ? (right ? posR : posL) : VrUiPointerMath.Outside;
            if (inside != pointerInside || (pos - pointerPos).sqrMagnitude > 0.25f)
            {
                pointerInside = inside;
                pointerPos = pos;
                press.Move(root.panel, pos);
            }
            SetHover(inside ? InteractiveAt(root, pos) : null);

            if ((action & VrUiPointerMath.PointerAction.Down) != 0)
            {
                press.Down(root.panel, pos);
                Haptics.Pulse(right ? HandType.Right : HandType.Left, hovered != null ? 0.3f : 0.1f, 0.05f);
            }
            else if ((action & VrUiPointerMath.PointerAction.Up) != 0) press.Up(root.panel, pos);
            PlaceCursor(inside, right ? worldR : worldL);
        }

        /// <summary>Suelta el puntero, apaga el hover y esconde el cursor (al cerrar el menu o el lector).</summary>
        private void ReleasePointer()
        {
            VisualElement root = document != null ? document.rootVisualElement : null;
            if (root != null && root.panel != null)
            {
                if (pointer.Down) press.Cancel(root.panel, pointerPos);
                if (pointerInside) press.Move(root.panel, VrUiPointerMath.Outside);
            }
            pointer.Down = false;
            pointerInside = false;
            pointerPos = VrUiPointerMath.Outside;
            ClearHover();
            PlaceCursor(false, Vector3.zero);
        }

        /// <summary>
        /// Manda un PointerMove / PointerDown / PointerUp (el puntero del mouse) al panel en esa posicion del panel y sin objetivo:
        /// el panel elige el elemento igual que con el mouse. Publico para el harness (<c>HarnessPlaySmoke</c> lo usa sobre el menu
        /// de PC). <paramref name="scratch"/> se reutiliza: sin GC por cuadro.
        /// </summary>
        public static void SendPointerEvent(IPanel panel, Event scratch, EventType type, Vector2 panelPosition)
        {
            if (panel == null || scratch == null) return;
            scratch.type = type;
            scratch.mousePosition = panelPosition;
            scratch.button = 0;
            scratch.clickCount = 1;
            scratch.modifiers = EventModifiers.None;
            scratch.delta = Vector2.zero;
            scratch.pressure = type == EventType.MouseUp ? 0f : 1f;
            EventBase evt = type == EventType.MouseDown ? PointerDownEvent.GetPooled(scratch)
                : type == EventType.MouseUp ? PointerUpEvent.GetPooled(scratch)
                : (EventBase)PointerMoveEvent.GetPooled(scratch);
            using (evt) panel.visualTree.SendEvent(evt);
        }

        /// <summary>Donde corta el rayo de esa mano al cuadro (coordenadas del panel y punto del mundo); false si no lo toca.</summary>
        private bool PanelHit(bool right, out Vector2 panelPos, out Vector3 world)
        {
            Ray ray = interactor.VrPointerRay(right);
            float t = VrUiPointerMath.RayPlane(ray.origin, ray.direction, quad.position, quad.forward);
            world = ray.origin + ray.direction * t;
            if (t <= 0f || t > MaxPointerDistance) { panelPos = VrUiPointerMath.Outside; return false; }
            // Con ScaleWithScreenSize y la RT a la resolucion de referencia, 1 pixel de textura = 1 unidad del panel.
            return VrUiPointerMath.TryPanelPoint(quad.InverseTransformPoint(world), Width, Height, out panelPos);
        }

        /// <summary>Elemento interactivo bajo el puntero (boton o pagina del lector), para el resaltado y la vibracion.</summary>
        private static VisualElement InteractiveAt(VisualElement root, Vector2 panelPos)
        {
            VisualElement element = root.panel.Pick(panelPos);
            for (; element != null; element = element.parent)
                if (element is Button || element.name == "page-left" || element.name == "page-right" || element.name == "reader-backdrop") return element;
            return null;
        }

        /// <summary>
        /// [VR] Corta un rayo de mano en el panel de la interfaz si el menu o el lector estan abiertos y el rayo lo toca (asi el rayo
        /// dibujado termina en el panel en vez de atravesarlo). Lo usa <see cref="PlayerInteractor"/> al dibujar los rayos.
        /// </summary>
        public static bool ClipRay(Ray ray, ref Vector3 end)
        {
            VrUiPanel panel = active;
            if (panel == null || panel.quad == null || !(MainMenu.IsActive || BookReaderUI.IsOpen)) return false;
            Transform q = panel.quad;
            float t = VrUiPointerMath.RayPlane(ray.origin, ray.direction, q.position, q.forward);
            if (t <= 0f || t > MaxPointerDistance) return false;
            Vector3 hit = ray.origin + ray.direction * t;
            if (!VrUiPointerMath.TryPanelPoint(q.InverseTransformPoint(hit), Width, Height, out _)) return false;
            if ((hit - ray.origin).sqrMagnitude >= (end - ray.origin).sqrMagnitude) return false;
            end = hit;
            return true;
        }

        /// <summary>Punto de luz donde el rayo toca el panel (sin el no se sabia a donde se apuntaba); se achica al apretar.</summary>
        private void PlaceCursor(bool on, Vector3 world)
        {
            if (cursor == null) return;
            if (cursor.gameObject.activeSelf != on) cursor.gameObject.SetActive(on);
            if (!on || head == null) return;
            Vector3 toHead = head.transform.position - world;
            cursor.SetPositionAndRotation(world + toHead.normalized * 0.004f, quad.rotation);
            float size = pointer.Down ? CursorMeters * 0.75f : CursorMeters;
            cursor.localScale = new Vector3(size, size, 1f);
        }

        private Transform CreateCursor()
        {
            const int n = 32;
            cursorTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "VrUiCursor", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x + 0.5f - n * 0.5f, y + 0.5f - n * 0.5f).magnitude / (n * 0.5f);
                    // Punto claro con borde oscuro: se ve sobre el pergamino y sobre el cielo.
                    byte a = (byte)(255f * Mathf.Clamp01((1f - d) * 8f));
                    byte c = d < 0.65f ? (byte)255 : (byte)40;
                    pixels[y * n + x] = new Color32(c, c, c, a);
                }
            cursorTexture.SetPixels32(pixels);
            cursorTexture.Apply(false, true);
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "VrUiCursor";
            Destroy(go.GetComponent<Collider>());
            var rend = go.GetComponent<MeshRenderer>();
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            cursorMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = cursorTexture, renderQueue = 4002, color = new Color(1f, 0.93f, 0.7f) };
            rend.sharedMaterial = cursorMaterial;
            go.SetActive(false);
            return go.transform;
        }

        private const string HoverClass = "vr-hover";

        private void SetHover(VisualElement target)
        {
            if (hovered == target) return;
            ClearHover();
            hovered = target;
            if (hovered != null) hovered.AddToClassList(HoverClass);
        }

        private void ClearHover()
        {
            if (hovered == null) return;
            hovered.RemoveFromClassList(HoverClass);
            hovered = null;
        }

        private void OnDisable()
        {
            if (settings != null) ReleasePointer(); else ClearHover();
        }
    }
}
