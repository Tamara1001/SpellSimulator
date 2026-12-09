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
        private const int PixelWidth = 1100, PixelHeight = 620, HandsPixelHeight = 840;

        private const string Title = "<b>CONTROLES VR</b>";
        private const string Left =
            "<b><color=#8A5410>MANO IZQUIERDA</color></b>\n" +
            "<b>Stick</b>: caminar\n" +
            "<b>Clic del stick</b>: toque en marcha = correr hasta parar\n" +
            "     mantener 0,8 s = controles; 2,5 s = recalibrar altura\n" +
            "<b>Gatillo</b>: agarrar y sostener (mundo, cinturón, frascos)\n" +
            "<b>Agarre</b>: con herramienta, dibujar a distancia\n" +
            "<b>X</b>: deshacer el último trazo\n" +
            "<b>Y</b>: grimorio | mantener = reiniciar\n" +
            "<b>Menú</b> (≡): pausa (menú del juego)\n" +
            "<b>Girar la muñeca hacia vos</b>: barra de objetos y tintas\n" +
            "     (tocá una celda con el otro control, o apuntá + Gatillo)";
        private const string Right =
            "<b><color=#2C5C8A>MANO DERECHA</color></b>\n" +
            "<b>Stick</b> a los lados: girar\n" +
            "<b>Stick abajo</b>: agacharse / levantarse\n" +
            "<b>Stick arriba</b>: saltar (agachado: levantarse)\n" +
            "<b>Stick arriba / abajo</b> con una hoja o algo arrastrado: alejar / acercar\n" +
            "     (acercada del todo, la hoja vuelve a la mano)\n" +
            "<b>Clic del stick</b>: vista de frente del lienzo\n" +
            "<b>Gatillo</b>: agarrar y sostener (mundo, cinturón, frascos)\n" +
            "<b>Agarre</b>: con herramienta, dibujar a distancia\n" +
            "<b>Soltar gatillo</b>: la herramienta vuelve al cinturón; el objeto cae\n" +
            "     Grimorio: apuntá a los botones y apretá el gatillo\n" +
            "<b>A</b>: recargar la tinta | mantener = cambiar de tinta\n" +
            "<b>B</b>: toque = soltar | mantener 0,4 s = dejar flotando";
        private const string Footer =
            "<color=#6E5238><b>Gatillo</b> = dedo índice: agarra todo · <b>Agarre</b> = botón del dedo medio. Mirá tu mano: te muestra qué podés hacer.\n" +
            "Dibujar: apoyá la punta de la pluma en el papel; a distancia, apuntá con la pluma y apretá el Agarre.\n" +
            "<b>Cintura</b>: con el gatillo sacás herramientas, frascos de tinta (mojá la pluma) y el grimorio;\n" +
            "mientras lo mantenés quedan en la mano y al soltarlo vuelven. El rayo sale del frente del mando.\n" +
            "<b>Hojear</b> un cuaderno o el libro en la mano: con el gatillo de la otra mano agarrá el borde de la hoja y arrastrala al otro lado (stick a los lados: también pasa). Las pestañas de colores de arriba del cuaderno saltan a esa hoja (tocala o apuntá + gatillo).</color>";

        private PlayerInputReader input;
        private VrCard card;
        private bool open;
        private float closeAt;
        private float openAt;
        private bool autoShown;
        private bool builtForHands;
        /// <summary>El cartel de manos se abre solo la primera vez que se pasa a manos (KI-172: los gestos no se entendian).</summary>
        private bool handsShown;

        // manos18: primero los cuatro gestos de base (apuntar, pellizco, puño, reloj de la palma); los extras van aparte. Los toques en el
        // dorso siguen andando, escondidos: la ayuda enseña los botones del reloj.
        private const string HandsText =
            "<b>Apuntar</b>: el rayo sale de la mano hacia donde la estirás (se queda quieto al pellizcar)\n" +
            "<b>Pellizco</b> índice-pulgar = usar la herramienta, apretar botones y pintar de lejos (el anillo se cierra antes del clic)\n" +
            "<b>Puño</b> = agarrar: llevá la mano al objeto (se resalta) o apuntalo de lejos y cerrala. Abrir = soltar; abrir moviendo = lanzar\n" +
            "<b>Caminar</b>: mano izquierda, pellizco en el aire y arrastrá (aparece un aro; más allá del aro = correr)\n" +
            "<b>Girar</b>: mano derecha, pulgar arriba y golpe al costado (arriba salta, abajo agacha)\n" +
            "<b>Reloj</b>: mirá la palma izquierda: herramientas (tocá una celda con el índice derecho) y botones de\n" +
            "     deshacer, soltar, recargar, grimorio, ayuda, altura y limpiar dedo · palma izquierda a la cara + pellizco = menú\n" +
            "<b>Pintar</b>: estirá el índice y apoyalo en el lienzo · <b>Tintas de clase</b>: mojá el índice en un tintero\n" +
            "<b>Extras</b>: teletransporte (señalá con el índice izquierdo y pellizcá) · juntar las palmas y separarlas = grimorio\n" +
            "     · marco con pulgares e índices = vista de frente · empujar o tirar lo que flota con la palma abierta\n" +
            "     · sacudir la mano abierta sobre la hoja = borra el trazo más cercano (lejos: limpia el dedo)\n" +
            "<b>Hojear</b>: con el cuaderno o el libro en una mano, pellizcá el borde de la hoja con la otra y arrastrala al otro lado · tocá una pestaña de colores: salta a esa hoja";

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
            if (!handsShown && PlatformDetector.HandsActive && Camera.main != null)
            {
                handsShown = true;
                autoShown = true;
                Show();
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
            card = VrCard.Create(FindFirstObjectByType<UIDocument>(), "VrControlsPanel", PixelWidth,
                PlatformDetector.HandsActive ? HandsPixelHeight : PixelHeight, PanelWidth); // manos: + atajos de dos manos (manos4)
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
