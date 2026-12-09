using UnityEngine;
using UnityEngine.UIElements;
using SpellSimulator.UI;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Cartel flotante con TODOS los controles explicados simple. Se abre / cierra manteniendo 0,8 s el clic del stick izquierdo
    /// (<see cref="PlayerInputReader.VrControlsToggle"/>), con el botón «Controles» del reloj de la muñeca (manos) o desde el cinturón
    /// (<see cref="Toggle"/>). Con manos aparece solo una vez, durante el tutorial y a los 3 s de estar en el mundo (manos21: antes salía
    /// en el menú y lo tapaba). Se planta delante de la cabeza y se queda quieto; se agarra (puño o gatillo con la mano sobre el
    /// cartel) y se mueve, y una vez movido no se cierra solo. Con el menú del juego abierto se esconde.
    /// </summary>
    public class VrControlsPanel : MonoBehaviour
    {
        private const float Distance = 1.1f, PanelWidth = 0.95f, AutoCloseSeconds = 15f, AutoOpenDelay = 3f;
        private const int PixelWidth = 1100, PixelHeight = 680, HandsPixelHeight = 960;

        private const string Title = "<b>CONTROLES VR</b>";
        private const string Left =
            "<b><color=#8A5410>MANO IZQUIERDA</color></b>\n" +
            "<b>Stick</b>: caminar\n" +
            "<b>Clic del stick</b>: toque en marcha = correr hasta parar\n" +
            "     mantener 0,8 s = controles; 2,5 s = recalibrar altura\n" +
            "<b>Gatillo de abajo</b> (dedo mayor): agarrar y sostener\n" +
            "<b>Gatillo de arriba</b> (índice): usar la herramienta y apretar botones\n" +
            "<b>X</b>: deshacer el último trazo (mano principal derecha)\n" +
            "<b>Y</b>: grimorio | mantener = reiniciar\n" +
            "<b>Menú</b> (≡): pausa (menú del juego)\n" +
            "<b>Mirar la hora</b> (dorso de la muñeca a los ojos): izquierda, objetos y tintas; derecha, deshacer, fijar grimorio, ayuda, menú\n" +
            "     (tocá una celda con el otro control, o apuntá + Gatillo de arriba)";
        private const string Right =
            "<b><color=#2C5C8A>MANO DERECHA</color></b>\n" +
            "<b>Stick</b> a los lados: girar\n" +
            "<b>Stick abajo</b>: agacharse / levantarse\n" +
            "<b>Stick arriba</b>: saltar (agachado: levantarse)\n" +
            "<b>Stick arriba / abajo</b> con una hoja o algo arrastrado: alejar / acercar\n" +
            "     (acercada del todo, la hoja vuelve a la mano)\n" +
            "<b>Clic del stick</b>: vista de frente del lienzo\n" +
            "<b>Gatillo de abajo</b> (dedo mayor): agarrar y sostener\n" +
            "<b>Gatillo de arriba</b> (índice): usar la herramienta y apretar botones\n" +
            "<b>A</b>: recargar la tinta | mantener = cambiar de tinta\n" +
            "<b>B</b>: mantener 0,4 s = dejar flotando\n" +
            "     (mano principal izquierda: un toque de B deshace)";
        private const string Footer =
            "<color=#6E5238><b>Gatillo de abajo</b> (dedo mayor): agarra todo · <b>Gatillo de arriba</b> (índice): dibuja, borra y aprieta botones.\n" +
            "<b>De cerca</b> (la mano al lado, contorno celeste): queda pegado a la mano; otro toque del Gatillo de abajo lo suelta.\n" +
            "<b>De lejos</b> (con el rayo): mantené el Gatillo de abajo; el stick lo acerca o aleja y al soltar lo arrojás.\n" +
            "<b>Herramientas</b>: quedan en la mano; otro toque del Gatillo de abajo las suelta (junto a la cintura, a su funda; lejos caen despacio y brillan). Dibujar: apoyá la punta; a distancia, el Gatillo de arriba.\n" +
            "<b>Cintura</b>: con el Gatillo de abajo sacás herramientas, frascos de tinta (mojá la pluma) y el grimorio. <b>Hojear</b> (atril, libro o cuaderno): agarrá el borde\n" +
            "con el Gatillo de arriba y arrastralo (el de abajo agarra el libro), o barré la página sin agarrar (stick a los lados: también pasa); las pestañas de colores se tocan o se apuntan + Gatillo de arriba.</color>";

        private const string HandsFooter =
            "<color=#6E5238>Cerrá la mano sobre este cartel para moverlo. Para volver a verlo: botón «Ayuda» del reloj derecho (dos toques) o la nota del cinturón.</color>";
        private const string PadFooter =
            "<color=#6E5238>Gatillo de abajo con la mano sobre este cartel: moverlo. Para volver a verlo: mantené el clic del stick izq. o tocá la nota del cinturón.</color>";

        private PlayerInputReader input;
        private VrCard card;
        private bool open;
        private float closeAt;
        private float openAt;
        private bool autoShown;
        private bool builtForHands;
        /// <summary>El cartel de manos se abre solo la primera vez que se pasa a manos (KI-172: los gestos no se entendian).</summary>
        private bool handsShown;
        /// <summary>manos21: segundos seguidos en el mundo (sin menú) antes de la apertura sola del tutorial.</summary>
        public const float TutorialOpenDelay = 3f;
        /// <summary>Distancia (m) desde la mano al cartel para agarrarlo: al plano y por fuera del borde.</summary>
        public const float GrabDepth = 0.15f, GrabMargin = 0.08f;
        private float inWorldSince = -1f;
        private int grabbedBy = -1; // 0 izquierda, 1 derecha
        private Vector3 grabOffset;
        private Quaternion grabRotation;
        private bool placedByHand;
        private readonly bool[] wasGripping = new bool[2];
        private PlayerInteractor interactor;
        private static VrControlsPanel instance;
        private static int pendingToggles;

        /// <summary>Abre o cierra el cartel (botón del reloj, nota del cinturón). Se aplica en el próximo cuadro.</summary>
        public static void Toggle() => pendingToggles++;

        /// <summary>Abre el cartel delante del jugador (si ya está abierto, lo trae al frente).</summary>
        public static void Open()
        {
            if (instance != null) { instance.autoShown = true; instance.handsShown = true; instance.Show(); }
        }

        // manos18: primero los cuatro gestos de base (apuntar, pellizco, puño, reloj de la palma); los extras van aparte. Los toques en el
        // dorso siguen andando, escondidos: la ayuda enseña los botones del reloj.
        /// <summary>
        /// [manos21] Resumen corto de los gestos con manos para la nota del cinturón (vr-cinturon): fuente única junto con
        /// <see cref="HandsText"/>. Rich text de TMP / UI Toolkit (negritas y saltos de línea).
        /// </summary>
        public const string HandGestureNote =
            "<b>Gestos con las manos</b>\n" +
            "<b>Pellizco</b> índice-pulgar: usar · botones · dibujar de lejos\n" +
            "<b>Puño</b>: agarrar · abrir quieta = soltar · tirar rápido = lanzar\n" +
            "<b>Caminar</b>: pellizco izq. en el aire y arrastrar (poco = despacio)\n" +
            "<b>Girar</b>: pulgar arriba der. y golpe al costado (arriba: saltar · abajo: agacharse)\n" +
            "<b>Reloj</b>: girá la muñeca como para mirar la hora (izq. herramientas · der. botones)\n" +
            "<b>Menú</b>: palma izq. a la cara + pellizco (adentro: pellizcá «Volver»)\n" +
            "<b>Hoja en la mano</b>: pellizcala con la otra mano y arrastrá = alejar / acercar\n" +
            "<b>Pintar</b>: índice estirado sobre el lienzo";

        /// <summary>Texto completo del cartel de controles con manos (también fuente para otras ayudas).</summary>
        public const string HandsText =
            "<b>Apuntar</b>: el rayo sale de la mano hacia donde la estirás (se queda quieto al pellizcar)\n" +
            "<b>Pellizco</b> índice-pulgar = usar la herramienta, apretar botones y pintar de lejos (el anillo se cierra antes del clic)\n" +
            "<b>Puño</b> = agarrar: llevá la mano al objeto (se resalta) o apuntalo de lejos y cerrala. Abrir = soltar; abrir moviendo = lanzar\n" +
            "<b>Caminar</b>: mano izquierda, pellizco en el aire y arrastrá (aparece un aro; más allá del aro = correr)\n" +
            "<b>Girar</b>: mano derecha, pulgar arriba y golpe al costado · <b>saltar</b>: golpe arriba · <b>agacharse</b>: golpe abajo\n" +
            "<b>Reloj</b>: girá la muñeca como para mirar la hora. Izquierda: herramientas (tocá una celda con el índice derecho).\n" +
            "     Derecha: deshacer, dejar flotando, recargar, fijar grimorio, ayuda, menú, cinturón aquí, altura y limpiar dedo · palma izq. a la cara + pellizco = menú\n" +
            "<b>Pintar</b>: estirá el índice y apoyalo en el lienzo · <b>Tintas de clase</b>: mojá el índice en un tintero\n" +
            "<b>Hoja en la mano</b>: pellizcala con la otra mano y arrastrá hacia adelante = alejarla; hacia vos = acercarla (del todo vuelve a la mano)\n" +
            "     · lo sostenido a distancia: pellizco de la otra mano y arrastrar · <b>menú</b>: pellizcá «Volver» para retroceder\n" +
            "<b>Teletransporte</b>: señalá con el índice izquierdo (sale un arco al piso) y tocá el costado del dedo mayor con el pulgar, o pellizcá\n" +
            "<b>Extras</b>: juntar las palmas y separarlas = grimorio\n" +
            "     · marco con pulgares e índices = vista de frente · empujar o tirar lo que flota con la palma abierta\n" +
            "     · sacudir la mano abierta sobre la hoja = borra el trazo más cercano (lejos: limpia el dedo)\n" +
            "<b>Hojear</b> (atril, libro o cuaderno): pellizcá el borde y arrastralo al otro lado (cerrar la mano agarra el libro), o barré la página con la mano abierta · tocá una pestaña de colores: salta a esa hoja";

        public void Init(PlayerInputReader reader)
        {
            input = reader;
            instance = this;
            // Ayuda sobre la mano al mirarla (controles de ese momento).
            var owner = GetComponent<PlayerInteractor>();
            interactor = owner;
            if (owner != null && GetComponent<VrHandHelp>() == null) gameObject.AddComponent<VrHandHelp>().Init(owner, reader);
            openAt = Time.unscaledTime + AutoOpenDelay;
            autoShown = true; // Apertura manual: no tapa la visión al inicio (UI2-05)
            // ui25-textos (B3): el aviso sale unos segundos después, cuando ya se sabe si se juega con manos o con mandos.
            startHintAt = Time.unscaledTime + VrStartHints.Delay;
        }

        private float startHintAt = -1f;

        private void Update()
        {
            if (input == null) return;
            if (startHintAt > 0f && Time.unscaledTime >= startHintAt)
            {
                startHintAt = -1f;
                Hud.Notify("vrcontrols", VrStartHints.Controls(PlatformDetector.HandsActive), 8f);
            }
            if (!autoShown && Time.unscaledTime >= openAt && Camera.main != null)
            {
                autoShown = true;
                if (!open) Show();
            }
            // Con manos: una sola vez, en el tutorial y a los 3 s de estar en el mundo (no en el menú; manos21).
            bool inWorld = !UI.MainMenu.IsActive;
            if (!inWorld) inWorldSince = -1f;
            else if (inWorldSince < 0f) inWorldSince = Time.unscaledTime;
            if (open && !inWorld) { ReleaseGrab(); Hide(); }
            bool tutorial = World.TowerTutorial.Instance != null && World.TowerTutorial.Instance.IsActive;
            if (!handsShown && PlatformDetector.HandsActive && inWorld && tutorial && Camera.main != null
                && Time.unscaledTime - inWorldSince >= TutorialOpenDelay)
            {
                handsShown = true;
                autoShown = true;
                Show();
            }
            bool toggle = input.VrControlsToggle;
            if (pendingToggles > 0) { pendingToggles = 0; toggle = true; }
            if (toggle && inWorld)
            {
                autoShown = true;
                handsShown = true;
                if (open) { ReleaseGrab(); Hide(); } else Show();
            }
            if (open) UpdateGrab();
            if (open && grabbedBy < 0 && !placedByHand && (Time.unscaledTime >= closeAt || input.MoveValue.sqrMagnitude > 0.2f)) Hide();
        }

        private void OnDestroy()
        {
            card?.Destroy();
            card = null;
            if (instance == this) instance = null;
        }

        /// <summary>Agarrar y mover el cartel: puño (manos) o gatillo (mandos) con la mano sobre el cartel; sigue a la mano hasta soltar.</summary>
        private void UpdateGrab()
        {
            if (card == null || interactor == null) return;
            for (int i = 0; i < 2; i++)
            {
                bool right = i == 1;
                Transform hand = interactor.VrControllerTransform(right);
                bool grip = PlatformDetector.HandsActive
                    ? input.Hands != null && input.Hands.Get(right).Tracked && input.Hands.Get(right).Grip
                    : VrGrabInput.Held(input, right);
                bool down = grip && !wasGripping[i];
                wasGripping[i] = grip;
                if (hand == null) continue;
                if (grabbedBy == i)
                {
                    if (!grip) { ReleaseGrab(); continue; }
                    card.Transform.SetPositionAndRotation(hand.position + hand.rotation * grabOffset, hand.rotation * grabRotation);
                }
                else if (grabbedBy < 0 && down && OverCard(hand.position))
                {
                    grabbedBy = i;
                    grabOffset = Quaternion.Inverse(hand.rotation) * (card.Transform.position - hand.position);
                    grabRotation = Quaternion.Inverse(hand.rotation) * card.Transform.rotation;
                    placedByHand = true;
                }
            }
        }

        private bool OverCard(Vector3 point)
        {
            Vector3 local = card.Transform.InverseTransformPoint(point);
            Vector3 scale = card.Transform.lossyScale;
            float x = Mathf.Abs(local.x) * scale.x, y = Mathf.Abs(local.y) * scale.y, z = Mathf.Abs(local.z) * scale.z;
            return x <= scale.x * 0.5f + GrabMargin && y <= scale.y * 0.5f + GrabMargin && z <= GrabDepth;
        }

        private void ReleaseGrab() => grabbedBy = -1;

        private void Show()
        {
            Camera head = Camera.main;
            if (head == null) return;
            if (card != null && builtForHands != PlatformDetector.HandsActive) { card.Destroy(); card = null; }
            if (card == null) Build();
            if (card == null) return;
            // En un interior, delante de la pared (achicado en proporcion) o girado al lado libre (paneles24).
            Vector3 eye = head.transform.position;
            PanelSpot spot = PanelWallGuard.Place(eye, PanelPlacementMath.YawOf(head.transform.forward), Distance);
            Vector3 position = eye + spot.Forward * spot.Distance;
            position.y = eye.y - 0.05f;
            card.Transform.SetPositionAndRotation(position, Quaternion.LookRotation(position - eye, Vector3.up));
            card.Transform.localScale = new Vector3(PanelWidth, card.Height, 1f) * spot.Scale;
            card.Visible = true;
            open = true;
            placedByHand = false;
            grabbedBy = -1;
            closeAt = Time.unscaledTime + AutoCloseSeconds;
        }

        private void Hide()
        {
            if (card != null) card.Visible = false;
            open = false;
        }

        /// <summary>Misma tarjeta de pergamino que el resto de la interfaz (<see cref="VrCard"/>).</summary>
        private void Build()
        {
            card = VrCard.Create(FindFirstObjectByType<UIDocument>(), "VrControlsPanel", PixelWidth,
                PlatformDetector.HandsActive ? HandsPixelHeight : PixelHeight, PanelWidth); // manos: + atajos de dos manos (manos4)
            if (card == null) return;
            builtForHands = PlatformDetector.HandsActive;
            if (builtForHands)
            {
                card.AddTitle("Controles con las manos");
                card.Card.Add(Text(HandsText, "vrcard-column"));
                card.Card.Add(Text(HandsFooter, "vrcard-footer"));
                return;
            }
            card.AddTitle(Title);
            var columns = new VisualElement();
            columns.AddToClassList("vrcard-columns");
            columns.Add(Text(Left, "vrcard-column"));
            columns.Add(Text(Right, "vrcard-column"));
            card.Card.Add(columns);
            card.Card.Add(Text(Footer, "vrcard-footer"));
            card.Card.Add(Text(PadFooter, "vrcard-footer"));
        }

        private static Label Text(string text, string style)
        {
            var label = new Label(text) { enableRichText = true };
            label.AddToClassList("vrcard-text");
            label.AddToClassList(style);
            return label;
        }
    }
}
