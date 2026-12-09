using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Interfaces;
using SpellSimulator.World;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Hojear un cuaderno con la otra mano (hojear18, pedido de Tamara). Con el cuaderno en una mano, la otra agarra el borde
    /// o una esquina de la hoja (Gatillo de arriba con mandos desde libros24, pellizco con las manos) y la arrastra al otro lado: la hoja se dobla siguiendo
    /// la mano; si pasa de la mitad da vuelta y vibra, si no vuelve sola. El borde derecho pasa a la siguiente, el del espiral
    /// (izquierdo) trae la anterior. El stick derecho a los lados sigue pasando de pagina (PlayerInteractor.HandlePageKeys).
    /// El libro abierto en la mano tiene su propia hoja (<see cref="VrHeldBook"/>); los dos comparten <see cref="PageFlipMath"/>,
    /// <see cref="PageLeafMesh"/> y <see cref="PageGrabInput"/>.
    /// La hoja que se ve es una foto de la pagina (una copia de su textura al empezar, no cada cuadro): hacia adelante el cuaderno
    /// ya muestra la siguiente debajo; hacia atras, una tapa con la foto de la actual la cubre hasta que la anterior baja encima.
    /// </summary>
    public class VrPageFlip : MonoBehaviour
    {
        private static VrPageFlip instance;

        /// <summary>Altura (m) de la hoja que se pasa sobre el papel (sin parpadeo con la pagina de abajo).</summary>
        private const float LeafLift = 0.003f;

        private enum State { Idle, Drag, Settle }

        private PlayerInteractor interactor;
        private PlayerInputReader reader;
        private State state;
        private Component pagesComponent;
        private IPageable pages;
        private DrawingCanvas canvas;
        private Transform page;
        private bool freeRight, forward;
        private float angle, grab, settleFrom, settleTo, settleT;
        private bool walkClaim;
        // Pestañas de los cuadernos (hojear18b): la resaltada por el dedo o el rayo, y el toque armado (salta una vez por toque).
        private NotebookTabs hotTabs;
        private bool tabTouchArmed = true;
        /// <summary>Hasta donde se eligen pestañas con el rayo (m).</summary>
        private const float TabReach = 3f;

        // ---- modelo (se arma la primera vez)
        private Transform leafRoot;
        private MeshRenderer leafRenderer;
        private PageLeafMesh leafMesh;
        private float leafWidth, leafHeight;
        private MeshRenderer under;
        private Material frontMaterial, backMaterial, underMaterial;
        private Material materialSource;
        private RenderTexture leafShot, underShot;
        private readonly Material[] leafMaterials = new Material[2];

        /// <summary>True mientras una hoja de cuaderno se arrastra o termina de caer (el stick no pasa otra encima).</summary>
        public static bool Busy => instance != null && instance.state != State.Idle;

        /// <summary>
        /// True si el boton de la hoja de esa mano (Gatillo de arriba desde libros24; pellizco con las manos) es de una hoja este
        /// cuadro: la esta arrastrando, o lo acaba de apretar sobre el borde de un cuaderno sostenido, del libro abierto en la mano o de
        /// un libro de atril. El interactor lo consulta para no dibujar con ese mismo apretón (el Gatillo de abajo ya no se reserva:
        /// siempre agarra, <see cref="LeafGrabRule"/>); no depende del orden de ejecucion entre componentes.
        /// </summary>
        public static bool ClaimsGrab(bool right) => (instance != null && instance.Claims(right)) || VrHeldBook.ClaimsGrab(right);

        public void Init(PlayerInteractor owner, PlayerInputReader input)
        {
            interactor = owner;
            reader = input;
            instance = this;
        }

        // ---------------------------------------------------------------- cuadro a cuadro

        private void Update()
        {
            if (interactor == null || reader == null) return;
            if (!PlatformDetector.IsVR)
            {
                if (state != State.Idle) Finish(HeldBookMath.Completes(angle, forward));
                return;
            }

            GameObject held = interactor.VrHeldPageable(out bool holdRight);
            if (state != State.Idle && (held == null || held.transform != page || pagesComponent == null))
            {
                Finish(HeldBookMath.Completes(angle, forward));
                held = null;
            }

            bool tabUsed = UpdateTabs(held, holdRight);

            switch (state)
            {
                case State.Idle:
                    if (held != null && !VrHeldBook.IsReading && !tabUsed) TryBegin(held, !holdRight);
                    break;
                case State.Drag:
                    if (!PageGrabInput.Held(interactor, reader, freeRight)) { Release(); break; }
                    angle = HeldBookMath.LeafAngle(PivotLocal(interactor.VrGrabPoint(freeRight)));
                    leafMesh.Pose(angle, grab, forward, 0f);
                    break;
                case State.Settle:
                    float span = Mathf.Abs(settleTo - settleFrom) / 180f;
                    settleT += span <= 0.001f ? 1f : Time.unscaledDeltaTime / (HeldBookMath.TurnSeconds * span);
                    angle = HeldBookMath.AnimatedAngle(settleFrom, settleTo, settleT);
                    leafMesh.Pose(angle, grab, forward, 0f);
                    if (settleT >= 1f) Finish(HeldBookMath.Completes(settleTo, forward));
                    break;
            }

            // Manos: el pellizco de la mano libre sobre el borde no camina (llega como Gatillo). El libro en la mano ya lo bloquea
            // mientras se lee; aca solo se pide mientras la pinza esta sobre el borde o arrastrando.
            bool want = PlatformDetector.HandsActive && (state == State.Drag || (held != null && ZoneAt(held.transform, !holdRight, out _)));
            // Libros abiertos en los atriles (libros23): el pellizco sobre su borde tampoco camina.
            want |= VrHeldBook.LecternClaimsWalk;
            if (want != walkClaim)
            {
                walkClaim = want;
                VrHandInput.WalkBlocked = want || VrHeldBook.IsReading;
            }
        }

        private void TryBegin(GameObject held, bool free)
        {
            if (!PageGrabInput.Down(interactor, reader, free)) return;
            bool onEdge = ZoneAt(held.transform, free, out bool next);
            if (!LeafGrabRule.TakesLeaf(true, interactor.VrHandFreeForPage(free), onEdge)) return;
            Begin(held, free, next);
        }

        // ---------------------------------------------------------------- pestañas (hojear18b)

        /// <summary>
        /// Pestañas de colores: la yema de la mano libre sobre una del cuaderno sostenido salta a esa hoja al tocarla; el rayo de una
        /// mano libre resalta la que apunta y el gatillo (o el pellizco) la elige, en cualquier cuaderno a la vista. True si este cuadro
        /// el dedo o el apretón fueron de una pestaña (entonces no empieza a pasar la hoja).
        /// </summary>
        private bool UpdateTabs(GameObject held, bool holdRight)
        {
            NotebookTabs nextHot = null;
            int nextIndex = -1;
            bool used = false;
            if (state == State.Idle)
            {
                // Con mandos, la mano que sostiene algo con el gatillo (la pluma) no salta de hoja al rozar una pestaña.
                bool canTouch = PlatformDetector.HandsActive || interactor.VrHandFreeForPage(!holdRight);
                NotebookTabs tabs = held != null && canTouch ? held.GetComponent<NotebookTabs>() : null;
                int touched = tabs != null ? tabs.PickTouch(TouchPoint(!holdRight)) : -1;
                if (touched >= 0)
                {
                    nextHot = tabs;
                    nextIndex = touched;
                    used = true;
                    if (tabTouchArmed) { tabTouchArmed = false; tabs.Jump(touched); Pulse(!holdRight); }
                }
                else tabTouchArmed = true;

                for (int h = 0; h < 2 && nextHot == null; h++)
                {
                    bool right = h == 1;
                    if (!interactor.VrHandFreeForPage(right) || !TabUnderRay(right, out NotebookTabs rayTabs, out int rayIndex)) continue;
                    bool down = PageGrabInput.Down(interactor, reader, right);
                    if (right != interactor.VrRayRight && !down) continue;
                    nextHot = rayTabs;
                    nextIndex = rayIndex;
                    if (down) { rayTabs.Jump(rayIndex); Pulse(right); used = true; }
                }
            }
            if (hotTabs != null && hotTabs != nextHot) hotTabs.SetHot(-1);
            hotTabs = nextHot;
            if (hotTabs != null) hotTabs.SetHot(nextIndex);
            return used;
        }

        /// <summary>Pestaña bajo el rayo de esa mano, sin nada en el medio.</summary>
        private bool TabUnderRay(bool right, out NotebookTabs tabs, out int index)
        {
            Ray ray = interactor.VrPointerRay(right);
            if (!NotebookTabs.Pick(ray, TabReach, out tabs, out index, out float distance)) return false;
            return interactor.RayClearTo(ray, distance, tabs.transform);
        }

        /// <summary>Con las manos, la yema del indice; con mandos, el frente del mando.</summary>
        private Vector3 TouchPoint(bool right)
        {
            if (PlatformDetector.HandsActive)
            {
                Vector3 tip = interactor.VrIndexTip(right);
                if (tip != Vector3.zero) return tip;
            }
            return interactor.VrGrabPoint(right);
        }

        private static void Pulse(bool right) => Haptics.Pulse(right ? HandType.Right : HandType.Left, 0.3f, 0.05f);

        private bool Claims(bool right)
        {
            if (state == State.Drag) return right == freeRight;
            if (state != State.Idle || !PlatformDetector.IsVR || interactor == null) return false;
            // Apretón apuntando a una pestaña de cuaderno: es para saltar de hoja, no para agarrar ni dibujar.
            if (PageGrabInput.Down(interactor, reader, right) && interactor.VrHandFreeForPage(right) && TabUnderRay(right, out _, out _)) return true;
            if (VrHeldBook.IsReading) return false;
            GameObject held = interactor.VrHeldPageable(out bool holdRight);
            if (held == null || right == holdRight) return false;
            return LeafGrabRule.TakesLeaf(PageGrabInput.Down(interactor, reader, right), interactor.VrHandFreeForPage(right), ZoneAt(held.transform, right, out _));
        }

        /// <summary>True si la mano libre esta sobre un borde que se puede pasar; <paramref name="next"/>: el derecho (a la siguiente).</summary>
        private bool ZoneAt(Transform pageTransform, bool free, out bool next)
        {
            next = false;
            var p = pageTransform.GetComponent<IPageable>();
            if (p == null) return false;
            Vector3 s = pageTransform.lossyScale;
            if (s.x <= 0.0001f || s.y <= 0.0001f) return false;
            Vector3 l = Local(pageTransform, interactor.VrGrabPoint(free));
            float half = s.x * 0.5f, halfH = s.y * 0.5f;
            if (p.Page < p.PageCount - 1 && PageFlipMath.InGrabZone(l.x, l.y, l.z, half, halfH)) { next = true; return true; }
            return p.Page > 0 && PageFlipMath.InGrabZone(-l.x, l.y, l.z, half, halfH);
        }

        /// <summary>Punto del mundo en metros sobre la hoja: origen en su centro, x a la derecha, y arriba, z hacia la tapa (+).</summary>
        private static Vector3 Local(Transform t, Vector3 world)
        {
            Vector3 l = t.InverseTransformPoint(world);
            Vector3 s = t.lossyScale;
            return new Vector3(l.x * s.x, l.y * s.y, l.z * s.z);
        }

        /// <summary>Punto agarrado desde el espiral (borde izquierdo), donde gira la hoja.</summary>
        private Vector3 PivotLocal(Vector3 world)
        {
            Vector3 l = Local(page, world);
            l.x += page.lossyScale.x * 0.5f;
            return l;
        }

        // ---------------------------------------------------------------- empezar, soltar, terminar

        private void Begin(GameObject held, bool free, bool next)
        {
            page = held.transform;
            pagesComponent = held.GetComponent<IPageable>() as Component;
            pages = pagesComponent as IPageable;
            canvas = held.GetComponent<DrawingCanvas>();
            if (pages == null || canvas == null || canvas.GetRenderTexture() == null) return;
            freeRight = free;
            forward = next;
            Vector3 s = page.lossyScale;
            grab = PageFlipMath.GrabHeight(Local(page, interactor.VrGrabPoint(free)).y, s.y * 0.5f);
            Prepare(held, s.x, s.y);

            // Hacia adelante: la hoja lleva la foto de la actual y el cuaderno ya muestra la siguiente debajo.
            // Hacia atras: la tapa lleva la foto de la actual, el cuaderno pasa a la anterior y la hoja trae su foto.
            RenderTexture live = canvas.GetRenderTexture();
            if (forward)
            {
                Graphics.Blit(live, leafShot);
                pages.Turn(1);
                angle = 0f;
                under.gameObject.SetActive(false);
            }
            else
            {
                Graphics.Blit(live, underShot);
                pages.Turn(-1);
                Graphics.Blit(live, leafShot);
                angle = 180f;
                under.gameObject.SetActive(true);
            }
            leafMesh.Pose(angle, grab, forward, 0f);
            leafRoot.gameObject.SetActive(true);
            state = State.Drag;
            Haptics.Pulse(free ? HandType.Right : HandType.Left, 0.2f, 0.04f);
        }

        private void Release()
        {
            bool completes = HeldBookMath.Completes(angle, forward);
            settleFrom = angle;
            settleTo = completes == forward ? 180f : 0f;
            settleT = 0f;
            state = State.Settle;
        }

        /// <summary>Deja todo quieto: si no paso, el cuaderno vuelve a la pagina de antes.</summary>
        private void Finish(bool completed)
        {
            if (pagesComponent != null && !completed) pages.Turn(forward ? -1 : 1);
            if (leafRoot != null) leafRoot.gameObject.SetActive(false);
            if (under != null) under.gameObject.SetActive(false);
            if (completed && state != State.Idle)
            {
                Haptics.Pulse(freeRight ? HandType.Right : HandType.Left, 0.45f, 0.07f);
                if (PlatformDetector.IsVR) PageHints.Done(); // el harness (PC) no la da por aprendida
            }
            state = State.Idle;
            if (leafRoot != null && page != null && leafRoot.parent == page) leafRoot.SetParent(transform, false);
            if (under != null && page != null && under.transform.parent == page) under.transform.SetParent(transform, false);
            page = null;
            pagesComponent = null;
            pages = null;
            canvas = null;
        }

        // ---------------------------------------------------------------- modelo

        /// <summary>Arma (una vez) o ajusta la hoja y la tapa para este cuaderno, y copia su material (sin Shader.Find: KI-178).</summary>
        private void Prepare(GameObject held, float width, float height)
        {
            if (leafRoot == null)
            {
                leafRoot = new GameObject("HojaDeCuaderno").transform;
                leafRoot.SetParent(transform, false);
                leafRoot.gameObject.AddComponent<MeshFilter>();
                leafRenderer = leafRoot.gameObject.AddComponent<MeshRenderer>();
                leafRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                DestroyImmediate(quad.GetComponent<Collider>());
                quad.name = "TapaDeCuaderno";
                quad.transform.SetParent(transform, false);
                under = quad.GetComponent<MeshRenderer>();
                under.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (leafMesh == null || !Mathf.Approximately(width, leafWidth) || !Mathf.Approximately(height, leafHeight))
            {
                leafMesh?.Destroy();
                leafMesh = new PageLeafMesh("HojaDeCuaderno", width, height);
                leafWidth = width;
                leafHeight = height;
                leafRoot.GetComponent<MeshFilter>().sharedMesh = leafMesh.Mesh;
            }

            RenderTexture live = canvas.GetRenderTexture();
            leafShot = Shot(leafShot, live);
            underShot = Shot(underShot, live);
            Renderer pageRenderer = held.GetComponent<Renderer>();
            Material source = pageRenderer != null ? pageRenderer.sharedMaterial : null;
            if (source != null && source != materialSource)
            {
                DestroyMaterials();
                materialSource = source;
                frontMaterial = new Material(source) { name = "HojaFrente", mainTexture = leafShot };
                backMaterial = new Material(source) { name = "HojaDorso", mainTexture = Texture2D.whiteTexture };
                underMaterial = new Material(source) { name = "TapaFoto", mainTexture = underShot };
                leafMaterials[0] = frontMaterial;
                leafMaterials[1] = backMaterial;
                leafRenderer.sharedMaterials = leafMaterials;
                under.sharedMaterial = underMaterial;
            }
            if (frontMaterial != null) frontMaterial.mainTexture = leafShot;
            if (underMaterial != null) underMaterial.mainTexture = underShot;

            // La hoja gira sobre el espiral (borde izquierdo), un poco delante del papel; sin la escala del cuaderno.
            Vector3 ls = held.transform.localScale;
            leafRoot.SetParent(held.transform, false);
            leafRoot.localScale = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z);
            leafRoot.localPosition = new Vector3(-0.5f, 0f, -LeafLift / Mathf.Max(0.0001f, held.transform.lossyScale.z));
            leafRoot.localRotation = Quaternion.identity;
            under.transform.SetParent(held.transform, false);
            under.transform.localScale = Vector3.one;
            under.transform.localPosition = new Vector3(0f, 0f, -LeafLift * 0.5f / Mathf.Max(0.0001f, held.transform.lossyScale.z));
            under.transform.localRotation = Quaternion.identity;
        }

        /// <summary>Textura para la foto de una pagina, del tamaño de la del cuaderno (se reutiliza si ya sirve).</summary>
        private static RenderTexture Shot(RenderTexture current, RenderTexture like)
        {
            if (current != null && current.width == like.width && current.height == like.height) return current;
            if (current != null) { current.Release(); Destroy(current); }
            var rt = new RenderTexture(like.width, like.height, 0, RenderTextureFormat.ARGB32) { name = "FotoDePagina", filterMode = FilterMode.Bilinear };
            rt.Create();
            return rt;
        }

        private void DestroyMaterials()
        {
            if (frontMaterial != null) Destroy(frontMaterial);
            if (backMaterial != null) Destroy(backMaterial);
            if (underMaterial != null) Destroy(underMaterial);
            frontMaterial = backMaterial = underMaterial = null;
        }

        private void OnDestroy()
        {
            if (state != State.Idle) Finish(HeldBookMath.Completes(angle, forward));
            if (walkClaim) VrHandInput.WalkBlocked = VrHeldBook.IsReading;
            DestroyMaterials();
            leafMesh?.Destroy();
            if (leafShot != null) { leafShot.Release(); Destroy(leafShot); }
            if (underShot != null) { underShot.Release(); Destroy(underShot); }
            if (instance == this) instance = null;
        }

        // ---------------------------------------------------------------- harness

        /// <summary>Harness (sin visor): empieza a pasar la hoja del cuaderno <paramref name="held"/> como si la mano libre la agarrara.</summary>
        internal bool HarnessBegin(GameObject held, bool next)
        {
            if (state != State.Idle || held == null) return false;
            var p = held.GetComponent<IPageable>();
            if (p == null || (next ? p.Page >= p.PageCount - 1 : p.Page <= 0)) return false;
            Begin(held, true, next);
            return state == State.Drag;
        }

        /// <summary>Harness: lleva la hoja a ese angulo y la suelta; termina en el acto (sin esperar la caida).</summary>
        internal void HarnessReleaseAt(float leafAngle)
        {
            if (state != State.Drag) return;
            angle = Mathf.Clamp(leafAngle, 0f, 180f);
            leafMesh.Pose(angle, grab, forward, 0f);
            Finish(HeldBookMath.Completes(angle, forward));
        }

        internal static VrPageFlip Instance => instance;
    }

    /// <summary>
    /// [VR] El boton de agarrar una hoja con la otra mano (hojear18). Con mandos, desde libros24 el <b>Gatillo de arriba</b> (usar,
    /// indice) con la histeresis de <see cref="GrabTriggerMath"/>: antes era el Gatillo de abajo (agarre) y al errarle al borde se
    /// agarraba el libro entero (Tamara); ahora el de abajo siempre es del libro (<see cref="LeafGrabRule"/>). Con las manos, el
    /// pellizco del indice, que ya hace de Gatillo de arriba (no el puño, que es agarrar, manos18). Se calcula una vez por cuadro,
    /// la primera vez que alguien pregunta.
    /// </summary>
    public static class PageGrabInput
    {
        private static int frame = -1, triggerFrame = -1;
        private static readonly GrabTriggerMath.State left = new GrabTriggerMath.State(), right = new GrabTriggerMath.State();
        private static readonly GrabTriggerMath.State triggerLeft = new GrabTriggerMath.State(), triggerRight = new GrabTriggerMath.State();

        public static bool Down(PlayerInteractor interactor, PlayerInputReader reader, bool isRight) =>
            PlatformDetector.HandsActive ? Pinch(interactor, isRight).Down : Trigger(reader, isRight).Down;

        public static bool Held(PlayerInteractor interactor, PlayerInputReader reader, bool isRight) =>
            PlatformDetector.HandsActive ? Pinch(interactor, isRight).Held : Trigger(reader, isRight).Held;

        private static GrabTriggerMath.State Trigger(PlayerInputReader reader, bool isRight)
        {
            if (triggerFrame != Time.frameCount && reader != null)
            {
                triggerFrame = Time.frameCount;
                triggerLeft.Step(reader.VrTrigger(false));
                triggerRight.Step(reader.VrTrigger(true));
            }
            return isRight ? triggerRight : triggerLeft;
        }

        private static GrabTriggerMath.State Pinch(PlayerInteractor interactor, bool isRight)
        {
            if (frame != Time.frameCount && interactor != null)
            {
                frame = Time.frameCount;
                left.Set(interactor.VrIndexPinching(false));
                right.Set(interactor.VrIndexPinching(true));
            }
            return isRight ? right : left;
        }
    }
}
