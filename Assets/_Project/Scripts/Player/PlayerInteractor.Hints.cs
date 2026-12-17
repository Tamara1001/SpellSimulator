using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Interfaces;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Parte de <see cref="PlayerInteractor"/>: MIRAR. Rayo de la mira (o del controlador en VR), que se puede agarrar o
    /// apretar, pistas junto a la mira para la HUD y objetivo de la vista completa. Solo lectura del mundo: no cambia estado.
    /// </summary>
    public partial class PlayerInteractor
    {
        private static readonly RaycastHit[] hoverHits = new RaycastHit[24];

        private IInteractable currentHovered;
        private IPressable hoveredPressable;
        private IFlippable hoveredFlippable;
        private IManipulable hoveredManipulable;
        private IInkSource hoveredInkSource;
        private float hoverDistance;

        /// <summary>Texto de lo que se mira (compatibilidad; la HUD nueva solo muestra la tecla).</summary>
        public string HoverPrompt { get; private set; } = "";
        /// <summary>True si lo que se mira se aprieta con clic (botones del grimorio) y no con E.</summary>
        public bool HoverUsesClick => hoveredPressable != null && hoveredPressable.PressWithClick;
        /// <summary>True si lo que se mira se puede agarrar o apretar con E (la HUD muestra el simbolo [E]).</summary>
        public bool HoverInteractable => (hoveredPressable != null && !hoveredPressable.PressWithClick) || (hoveredPressable == null && currentHovered != null);
        /// <summary>Lo que se esta mirando y se puede agarrar o apretar (null si nada).</summary>
        public GameObject HoveredObject => currentHovered is MonoBehaviour mb ? mb.gameObject : hoveredPressable is MonoBehaviour pb ? pb.gameObject
            : hoveredManipulable is MonoBehaviour mm ? mm.gameObject : null;

        /// <summary>Pistas junto a la mira ("E: Agarrar | V: Vista completa | R: Recargar tinta"), vacio si no hay nada que hacer.</summary>
        public string HoverHints { get; private set; } = "";
        /// <summary>Punto del mundo donde pega el rayo (o la mira) en lo apuntado; vale mientras <see cref="HoverHints"/> no está vacío.</summary>
        public Vector3 HoverPoint => hoverHit.point;

        /// <summary>
        /// Lo que la HUD muestra de <see cref="HoverHints"/>: vacío hasta que el jugador se frena mirando lo mismo (<see cref="HintDwellMath"/>,
        /// prueba del 2026-12-08: las pistas salían demasiado). Lo leen la pista junto a la mira (PC) y la de junto al objeto (VR).
        /// </summary>
        public string ShownHoverHints { get; private set; } = "";

        private HintDwellState hintDwell;
        private Vector3 lastAimDirection;

        // Primeras veces (tooltips-primeras18): temas de las pistas armadas este cuadro (HintTopics.Bit*), si ya estaban a la vista,
        // lo agarrable apuntado el cuadro anterior (si ahora está en la mano, fue un agarre) y si ya se contó la vista completa.
        private int hintBits;
        private bool hintsWereShown;
        private GameObject hintGrabCandidate;
        private bool hintFullViewCounted;

        // Superficie mirada que admite vista completa (V): un lienzo, o una parte de una superficie del ambiente.
        private DrawingCanvas viewCanvas;
        private bool viewSurface;
        private IFocusPanel viewPanel;
        private Vector3 viewPoint, viewNormal;
        // Lo apuntado es un lienzo (también del grimorio y en VR, a diferencia de viewCanvas): con algo que marca, lo probable es dibujar.
        private bool aimCanvas;

        private static readonly string[] HoverHintTable = BuildHoverHintTable();
        private IPressable hintPressable;
        private string hintPressableText = "";
        private string hintPressablePrompt;
        private bool hintPressableTrigger;

        // Pistas del tintero apuntado. Fijo: "Tintero fijo | R: Recargar tinta". Portatil: "<clase> | E: Guardar tintero".
        // Un string por (clase, fijo/portatil), armado la primera vez y reutilizado: sin allocations por frame.
        private readonly string[,] inkwellHints = new string[3, 2];

        private static string[] BuildHoverHintTable()
        {
            // Mascara: 1 = agarrar, 2 = vista completa, 4 = recargar tinta.
            var table = new string[8];
            for (int mask = 0; mask < 8; mask++)
            {
                string text = "";
                if ((mask & 1) != 0) text += "E: Agarrar";
                if ((mask & 2) != 0) text += (text.Length > 0 ? " | " : "") + "Tab: Vista completa";
                if ((mask & 4) != 0) text += (text.Length > 0 ? " | " : "") + "R: Recargar tinta";
                table[mask] = text;
            }
            return table;
        }

        private string ComputeHoverHints()
        {
            hintBits = 0;
            // Perilla, deslizador o selector: su propia ayuda (cadena cacheada, sin armar nada por frame).
            IManipulable manipulable = activeManipulable ?? hoveredManipulable;
            if (manipulable != null) return manipulable.HelpText ?? "";
            if (hoveredPressable != null)
            {
                if (hoveredPressable is World.Map.MapZoneMarker)
                    return viewPanel != null ? "Clic: Resaltar | Tab: Vista completa" : "Clic: Resaltar";
                if (hoveredPressable.PressWithClick) return viewPanel != null ? HoverHintTable[2] : "";
                // PC con algo en la mano secundaria: esa E lo suelta, no aprieta lo apuntado (tooltips14).
                if (!HoverHintMath.ShowPressHint(HintContext())) return "";
                // «E: Abrir», «E: Bajar la palanca»...: solo las primeras veces (tooltips-primeras18).
                if (!HintTopics.Pending(HintTopics.BitPress)) return "";
                // Se rearma si cambia lo mirado o su texto (puerta: Abrir/Cerrar). Los textos son constantes cacheadas:
                // comparar referencias no aloca.
                string p = hoveredPressable.GetPressPrompt();
                // ui25-vr C1: con mandos se aprieta con el Gatillo de arriba («Clic» → «Gatillo de arriba» en ControlScheme), no con el
                // de abajo, que con la pluma en la mano la suelta.
                bool trigger = VrPadPressesWithTrigger;
                if (!ReferenceEquals(hintPressable, hoveredPressable) || !ReferenceEquals(hintPressablePrompt, p) || trigger != hintPressableTrigger)
                {
                    hintPressable = hoveredPressable;
                    hintPressablePrompt = p;
                    hintPressableTrigger = trigger;
                    string key = trigger ? "Clic" : "E";
                    hintPressableText = string.IsNullOrEmpty(p) ? key : key + ": " + p;
                }
                hintBits = HintTopics.BitPress;
                return hintPressableText;
            }
            hintPressable = null;
            int mask = 0;
            if (currentHovered != null) mask |= 1;
            if (viewCanvas != null || viewSurface || viewPanel != null) mask |= 2;
            if (hoveredInkSource != null && !(hoveredInkSource is InkSupply)) mask |= 4;
            // Según la mano y la acción probable (tooltips14): sin «E: Agarrar» con la pluma sobre un lienzo ni con algo en la mano
            // secundaria, y sin «R: Recargar» si la mano no tiene una herramienta con tinta.
            HoverHintContext context = HintContext();
            if (hoveredInkSource is World.Inkwell well)
            {
                int wellBit = well.Portable ? HintTopics.BitPocket : HintTopics.BitReload;
                if (!HoverHintMath.ShowInkwellHint(well.Portable, context) || !HintTopics.Pending(wellBit)) return "";
                hintBits = wellBit;
                return InkwellHint(mask, well);
            }
            // Y solo las primeras veces: «Agarrar», «Vista completa» y «Recargar» se van tras unos usos (tooltips-primeras18).
            int shown = HintTopics.FilterMask(HoverHintMath.FilterMask(mask, context));
            hintBits = shown;
            return HoverHintTable[shown];
        }

        /// <summary>Lo que hay en la mano y lo apuntado, para <see cref="HoverHintMath"/>. Struct: sin allocations.</summary>
        private HoverHintContext HintContext()
        {
            return new HoverHintContext
            {
                MarkingTool = mainUsable is World.PhysicalTool || mainUsable is World.Stamp,
                OnCanvas = aimCanvas,
                ReleasesWithE = !PlatformDetector.IsVR && (IsDragging || inventory.HandSecondary != null),
                InkTool = mainUsable is IInkUser user && user.UsesInk,
                Vr = PlatformDetector.IsVR,
                // Trazo en curso: el botón de usar apretado con la herramienta (clic en PC; gatillo, o Agarre con la pluma sostenida
                // por el gatillo, en VR) o una herramienta dibujando sobre un lienzo (también por contacto de la punta) (tooltips18).
                Stroking = wasUsingTool || ToolUseTracker.Active,
                AimFromToolHand = !PlatformDetector.IsVR || rayRight == vrMainRight,
            };
        }

        private string InkwellHint(int mask, World.Inkwell well)
        {
            int k = (int)well.Kind;
            int f = well.Portable ? 1 : 0;
            string text = inkwellHints[k, f];
            if (text != null) return text;
            text = well.Portable
                ? SpellSimulator.Core.InkKindInfo.DisplayName(well.Kind) + " | E: Guardar tintero"
                : "Tintero fijo (" + SpellSimulator.Core.InkKindInfo.DisplayName(well.Kind) + ") | R: Recargar tinta"
                    + (World.PhysicalTool.InkCycleAvailable ? " | V: cambiar tinta" : "");
            inkwellHints[k, f] = text;
            return text;
        }

        /// <summary>Cambio el stock de cartuchos: rehace las pistas de "V: cambiar tinta" (se cachean; no se arman por frame).</summary>
        private void RefreshInkCycleHints()
        {
            World.PhysicalTool.InkCycleAvailable = inkSupply != null && inkSupply.Cartridges.CanCycle;
            System.Array.Clear(inkwellHints, 0, inkwellHints.Length);
        }

        /// <summary>Decide si lo mirado admite vista completa: lienzos (no del grimorio) y superficies dibujables del ambiente (no el suelo).</summary>
        private void FindViewTarget(RaycastHit hit)
        {
            if (PlatformDetector.IsVR) return;
            Collider c = hit.collider;
            // Cuadro fijo del mundo (mapa de la torre): Tab lo encuadra entero.
            IFocusPanel panel = c.GetComponentInParent<IFocusPanel>();
            if (panel != null)
            {
                viewPanel = panel;
                return;
            }
            DrawingCanvas canvas = c.GetComponentInParent<DrawingCanvas>();
            if (canvas != null)
            {
                if (canvas.GetComponentInParent<Learning.Grimoire>() != null) return;
                viewCanvas = canvas;
                return;
            }
            if (c is TerrainCollider || hit.normal.y > 0.7f) return;
            if (World.Inscribable.FindFor(c) == null) return;
            viewSurface = true;
            viewPoint = hit.point;
            viewNormal = hit.normal;
        }

        /// <summary>En vista completa no se mira nada: limpia lo apuntado y las pistas (la superficie de la vista se conserva).</summary>
        private void ClearHover()
        {
            currentHovered = null;
            hoveredPressable = null;
            hoveredFlippable = null;
            hoveredManipulable = null;
            hoveredInkSource = null;
            StopManipulation();
            HoverHints = "";
            ShownHoverHints = "";
            hintDwell = default;
            hintsWereShown = false;
            // Vista completa de una superficie o un cuadro: cuenta como uso de «Tab: Vista completa» (una vez por vista).
            if (!hintFullViewCounted && (SurfaceFocus.IsActive || FocusMode.Active))
            {
                HintMemory.CountDone(HintTopics.FullView);
                hintFullViewCounted = true;
            }
        }

        /// <summary>
        /// Dentro de la vista completa de un cuadro del mundo (mapa de la torre): apunta con el cursor y solo reconoce lo del propio
        /// cuadro (sus botones con clic). Nada se agarra ni se manipula, y el modo dibujo no cambia.
        /// </summary>
        private void HandlePanelHover()
        {
            ClearHover();
            Camera cam = cameraTransform.GetComponent<Camera>();
            if (cam == null) return;
            Ray ray = FocusMode.GetRay(cam);
            if (!PickHit(ray.origin, ray.direction, out RaycastHit hit)) return;
            if (hit.collider.GetComponentInParent<IFocusPanel>() == null) return;
            hoverHit = hit;
            hoverDistance = hit.distance;
            hoveredPressable = hit.collider.GetComponentInParent<IPressable>();
        }

        // ---------------------------------------------------------------- mirar

        private void HandleHover()
        {
            Transform vrRayHand = VrRayController;
            bool vrRay = vrRayHand != null;
            Transform origin = vrRay ? vrRayHand : cameraTransform;
            if (origin == null) return;

            Ray aim = vrRay ? VrPointerRay(rayRight) : new Ray(origin.position, origin.forward);
            Vector3 direction = aim.direction;
            Vector3 end = aim.origin + direction * Reach;

            currentHovered = null;
            hoveredPressable = null;
            hoveredInkSource = null;
            hoveredFlippable = null;
            hoveredManipulable = null;
            viewCanvas = null;
            viewSurface = false;
            viewPanel = null;
            aimCanvas = false;
            if (PickHit(aim.origin, direction, out RaycastHit hit))
            {
                end = hit.point;
                hoverHit = hit;
                hoverDistance = hit.distance;
                hoveredInkSource = hit.collider.GetComponentInParent<IInkSource>();
                hoveredPressable = hit.collider.GetComponentInParent<IPressable>();
                hoveredFlippable = hit.collider.GetComponentInParent<IFlippable>();
                hoveredManipulable = hit.collider.GetComponentInParent<IManipulable>();
                var interactable = hit.collider.GetComponentInParent<IInteractable>();
                if (interactable != null) currentHovered = interactable;
                aimCanvas = hit.collider.GetComponentInParent<DrawingCanvas>() != null;
                FindViewTarget(hit);
            }
            HoverPrompt = hoveredPressable != null ? (hoveredPressable.PressWithClick ? "" : hoveredPressable.GetPressPrompt())
                : currentHovered != null ? currentHovered.GetInteractionPrompt() : "";
            HoverHints = ComputeHoverHints();
            UpdateShownHints(direction, hit.collider);

            // VR: se ven los dos rayos siempre. El de la mano activa es el que interactua (hover de arriba); el de la otra mano
            // solo se dibuja hasta lo que toca (al apretar grip/gatillo en esa mano pasa a ser la activa: cada mano con su rayo).
            if (vrRay) VrUiPanel.ClipRay(aim, ref end); // con el menu abierto el rayo termina en el panel (KI-167)
            LineRenderer line = vrRay && !rayRight ? vrPointerLineL : vrPointerLine;
            // controles21: la mano con algo al lado (agarre de cerca) no muestra rayo; lo agarrable se marca con el contorno de cerca.
            if (vrPointerLine != null) vrPointerLine.enabled = vrRay && !VrNearActive(true);
            if (vrPointerLineL != null) vrPointerLineL.enabled = vrRay && !VrNearActive(false);
            if (line != null)
            {
                line.SetPosition(0, aim.origin);
                line.SetPosition(1, end);
            }
            if (vrRay) DrawIdleVrRay(!rayRight);
        }

        /// <summary>
        /// Deja pasar las pistas a la HUD solo cuando el jugador se frenó mirando lo mismo (<see cref="HintDwellMath"/>). Lo mirado se
        /// identifica por su collider (moverse sobre un lienzo grande no reinicia la espera); girando una perilla salen enseguida.
        /// </summary>
        private void UpdateShownHints(Vector3 aimDirection, Collider hitCollider)
        {
            TrackHintSuccess();
            float dt = Time.deltaTime;
            float degreesPerSecond = dt > 0f && lastAimDirection != Vector3.zero ? Vector3.Angle(lastAimDirection, aimDirection) / dt : 0f;
            lastAimDirection = aimDirection;
            bool hasHints = !string.IsNullOrEmpty(HoverHints);
            int target = hasHints && hitCollider != null ? hitCollider.GetInstanceID() : 0;
            bool show = HintDwellMath.Step(ref hintDwell, target, degreesPerSecond, dt, activeManipulable != null);
            ShownHoverHints = show && hasHints ? HoverHints : "";
            // Al aparecer las pistas (no mientras siguen), una muestra por tema.
            bool shownNow = ShownHoverHints.Length > 0;
            if (shownNow && !hintsWereShown) HintTopics.CountShows(hintBits);
            hintsWereShown = shownNow;
        }

        /// <summary>
        /// Éxitos que apagan las pistas de primeras veces (tooltips-primeras18): agarrar lo que se apuntaba, apretar con E lo que se
        /// aprieta y guardar un tintero portátil. Recargar lo cuenta ActionFeedback y la vista completa, ClearHover. Sin allocations.
        /// </summary>
        private void TrackHintSuccess()
        {
            hintFullViewCounted = false;
            if (hintGrabCandidate != null && (IsInMyHands(hintGrabCandidate.transform) || hintGrabCandidate == DraggedObject()))
            {
                HintMemory.CountDone(HintTopics.Grab);
                hintGrabCandidate = null;
            }
            if (inputReader != null && inputReader.IsInteracting && !HintContext().ReleasesWithE)
            {
                if (hoveredPressable != null && !hoveredPressable.PressWithClick) HintMemory.CountDone(HintTopics.Press);
                else if (hoveredInkSource is World.Inkwell well && well.Portable) HintMemory.CountDone(HintTopics.PocketInkwell);
            }
            hintGrabCandidate = currentHovered is MonoBehaviour mb && mb != null ? mb.gameObject : null;
        }

        /// <summary>[VR] Dibuja el rayo de la mano que no esta activa: un raycast solo visual, sin hover ni interacciones.</summary>
        private void DrawIdleVrRay(bool right)
        {
            LineRenderer line = right ? vrPointerLine : vrPointerLineL;
            Transform hand = VrController(right);
            if (line == null || hand == null) return;
            Ray aim = VrPointerRay(right);
            Vector3 end = PickHit(aim.origin, aim.direction, out RaycastHit hit) ? hit.point : aim.origin + aim.direction * interactRange;
            VrUiPanel.ClipRay(aim, ref end);
            line.SetPosition(0, aim.origin);
            line.SetPosition(1, end);
        }

        /// <summary>
        /// Primer golpe util del rayo: ignora el propio cuerpo, lo que se lleva en la mano (salvo botones) y los volumenes
        /// disparadores que no se pueden usar (agua, campos magicos).
        /// </summary>
        private bool PickHit(Vector3 origin, Vector3 direction, out RaycastHit best)
        {
            int count = Physics.RaycastNonAlloc(origin, direction, hoverHits, Reach, interactLayer, QueryTriggerInteraction.Collide);
            best = default;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hoverHits[i];
                if (hit.distance >= bestDistance) continue;
                Collider c = hit.collider;
                if (c.transform.IsChildOf(transform)) continue;
                // «pressable» solo importa para lo que llevo en la mano y para los triggers: los GetComponentInParent se hacen solo ahí
                // (en VR PickHit corre dos veces por cuadro, hasta 24 golpes cada vez).
                bool held = IsInMyHands(c.transform);
                if (held || c.isTrigger)
                {
                    bool pressable = c.GetComponentInParent<IPressable>() != null || c.GetComponentInParent<IManipulable>() != null;
                    if (held && !pressable) continue;
                    if (c.isTrigger && !pressable && c.GetComponentInParent<IInteractable>() == null &&
                        c.GetComponentInParent<IInkSource>() == null && c.GetComponentInParent<IFlippable>() == null) continue;
                }
                best = hit;
                bestDistance = hit.distance;
            }
            return bestDistance < float.MaxValue;
        }

        /// <summary>
        /// True si el collider es de lo que llevo EN LA MANO (principal o secundaria en VR). No usa <see cref="World.Holdable"/>
        /// a proposito: lo arrastrado por el movedor tambien esta "sostenido" pero se sigue pudiendo mirar (pistas iguales a antes).
        /// </summary>
        private bool IsInMyHands(Transform t)
        {
            GameObject main = inventory.HeldMain;
            GameObject hand = inventory.HandSecondary;
            return (main != null && t.IsChildOf(main.transform)) || (hand != null && t.IsChildOf(hand.transform));
        }
    }
}
