using UnityEngine;
using UnityEngine.UIElements;
using SpellSimulator.UI;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Cartel flotante con TODOS los controles explicados simple. Aparece solo al empezar (unos segundos) y se abre / cierra
    /// manteniendo 0,8 s el clic del stick izquierdo (<see cref="PlayerInputReader.VrControlsToggle"/>). Se planta delante de la cabeza
    /// al abrirse y se queda quieto (no sigue la mirada), mirando al jugador. Sin interfaz de PC: es texto 3D (TextMeshPro).
    /// </summary>
    public class VrControlsPanel : MonoBehaviour
    {
        private const float Distance = 1.1f, PanelWidth = 0.95f, AutoCloseSeconds = 15f, AutoOpenDelay = 3f;
        private const int PixelWidth = 1100, PixelHeight = 620;

        private const string Title = "<b>CONTROLES VR</b>";
        private const string Left =
            "<b><color=#8A5410>MANO IZQUIERDA</color></b>\n" +
            "<b>Stick</b>: caminar\n" +
            "<b>Clic del stick</b>: mantener 1 s = abrir / cerrar este cartel\n" +
            "     seguir 3 s = recalibrar la altura\n" +
            "<b>Gatillo</b>: usar (si lleva la pluma)\n" +
            "<b>Agarre</b>: agarrar\n" +
            "<b>X</b>: deshacer el último trazo\n" +
            "<b>Y</b> o <b>Menú</b>: grimorio | mantener Y = reiniciar\n" +
            "<b>Girar la muñeca hacia vos</b>: barra de objetos y tintas\n" +
            "     (tocá una celda con el otro control, o apuntá + Gatillo)";
        private const string Right =
            "<b><color=#2C5C8A>MANO DERECHA</color></b>\n" +
            "<b>Stick izq. o der.</b> (un golpe): girar / pasar página\n" +
            "<b>Stick abajo</b>: agacharse / levantarse\n" +
            "<b>Stick arriba</b>: levantarse / tamaño de la goma\n" +
            "<b>Clic del stick</b>: menú del juego\n" +
            "<b>Gatillo</b>: dibujar / usar la herramienta\n" +
            "<b>Agarre</b>: agarrar. Toque corto = queda pegado\n" +
            "     (otro Agarre lo suelta). Soltar moviendo = lanzar\n" +
            "<b>A</b>: saltar\n" +
            "<b>B</b>: toque = otro objeto | mantener = arrojar";
        private const string Footer =
            "<color=#6E5238><b>Agarre</b> = botón del dedo medio · <b>Gatillo</b> = dedo índice. Mirá tu mano: te muestra qué podés hacer.\n" +
            "Dibujar: apoyá la punta de la pluma en el papel (o apuntá y apretá el gatillo).\n" +
            "<b>Cintura</b>: con el Agarre sacás herramientas, frascos de tinta (mojá la pluma) y el grimorio;\n" +
            "con la herramienta en la mano, el Agarre en la cintura la guarda. La herramienta va en la mano que la agarró.</color>";

        private PlayerInputReader input;
        private VrCard card;
        private bool open;
        private float closeAt;
        private float openAt;
        private bool autoShown;
        private bool builtForHands;

        private const string HandsText =
            "<b>Pellizco</b> (índice y pulgar): usar, apretar botones; sobre un objeto, agarrarlo\n" +
            "<b>Puño</b>: agarrar (cerrar rápido = queda pegado). Abrir moviendo = lanzar\n" +
            "<b>Pellizco con el dedo mayor y arrastrar</b>: izquierda = caminar; derecha = girar (lados),\n" +
            "     saltar (arriba), agacharse (abajo)\n" +
            "<b>Palma izquierda hacia la cara</b>: barra de objetos y botones · + pellizco = menú\n" +
            "<b>Tinta en el dedo</b>: mojá el índice en un tintero o frasco, o tocá una tinta en la muñeca,\n" +
            "     y pintá apoyándolo en un lienzo. Las plumas se agarran para otros grosores";

        public void Init(PlayerInputReader reader)
        {
            input = reader;
            // Ayuda sobre la mano al mirarla (controles de ese momento).
            var owner = GetComponent<PlayerInteractor>();
            if (owner != null && GetComponent<VrHandHelp>() == null) gameObject.AddComponent<VrHandHelp>().Init(owner, reader);
            openAt = Time.unscaledTime + AutoOpenDelay;
            autoShown = true; // Apertura manual: no tapa la visión al inicio (UI2-05)
            Hud.Notify("vrcontrols", "Mantené el clic del stick izq.: controles", 8f);
        }

        private void Update()
        {
            if (input == null) return;
            if (!autoShown && Time.unscaledTime >= openAt && Camera.main != null)
            {
                autoShown = true;
                if (!open) Show();
            }
            if (input.VrControlsToggle)
            {
                autoShown = true;
                if (open) Hide(); else Show();
            }
            if (open && (Time.unscaledTime >= closeAt || input.MoveValue.sqrMagnitude > 0.2f)) Hide();
        }

        private void OnDestroy() { card?.Destroy(); card = null; }

        private void Show()
        {
            Camera head = Camera.main;
            if (head == null) return;
            if (card != null && builtForHands != PlatformDetector.HandsActive) { card.Destroy(); card = null; }
            if (card == null) Build();
            if (card == null) return;
            Vector3 flat = head.transform.forward; flat.y = 0f;
            if (flat.sqrMagnitude < 0.01f) flat = Vector3.forward;
            flat.Normalize();
            Vector3 position = head.transform.position + flat * Distance;
            position.y = head.transform.position.y - 0.05f;
            card.Transform.SetPositionAndRotation(position, Quaternion.LookRotation(position - head.transform.position, Vector3.up));
            card.Visible = true;
            open = true;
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
            card = VrCard.Create(FindFirstObjectByType<UIDocument>(), "VrControlsPanel", PixelWidth, PixelHeight, PanelWidth);
            if (card == null) return;
            builtForHands = PlatformDetector.HandsActive;
            if (builtForHands)
            {
                card.AddTitle("Controles con las manos");
                card.Card.Add(Text(HandsText, "vrcard-column"));
                return;
            }
            card.AddTitle(Title);
            var columns = new VisualElement();
            columns.AddToClassList("vrcard-columns");
            columns.Add(Text(Left, "vrcard-column"));
            columns.Add(Text(Right, "vrcard-column"));
            card.Card.Add(columns);
            card.Card.Add(Text(Footer, "vrcard-footer"));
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
