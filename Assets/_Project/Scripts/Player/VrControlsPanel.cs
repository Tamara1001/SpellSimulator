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
            "mientras lo mantenés quedan en la mano y al soltarlo vuelven. El rayo sale del frente del mando.</color>";

        private PlayerInputReader input;
        private VrCard card;
        private bool open;
        private float closeAt;
        private float openAt;
        private bool autoShown;
        private bool builtForHands;
        /// <summary>El cartel de manos se abre solo la primera vez que se pasa a manos (KI-172: los gestos no se entendian).</summary>
        private bool handsShown;

        private const string HandsText =
            "<b>Agarrar</b>: llevá la mano al objeto (se resalta) y cerrala. De lejos: apuntá con la mano y cerrala.\n" +
            "     Abrir la mano = soltar; abrirla moviéndola = lanzar. Palma arriba y abrirla subiendo suave = flota\n" +
            "<b>Pintar</b>: estirá el índice y apoyalo en el lienzo (tinta común siempre)\n" +
            "<b>Usar</b> la herramienta y apretar botones: pellizco índice-pulgar con la mano derecha\n" +
            "<b>Caminar</b>: mano izquierda, pellizco en el aire y arrastrá hacia donde querés ir (más lejos: correr)\n" +
            "<b>Teletransporte</b>: señalá con el índice izquierdo (sale un arco al piso) y tocá\n" +
            "     el costado del dedo mayor con el pulgar\n" +
            "<b>Girar</b>: mano derecha, pellizco con el dedo mayor y golpe al costado (arriba salta, abajo agacha)\n" +
            "<b>Cambiar de herramienta</b>: mirá la palma izquierda (como un reloj) y tocá una celda con el\n" +
            "     índice derecho; tocar la que tenés en la mano la guarda (mano libre para pintar). O cerrá la mano en el cinturón\n" +
            "<b>Palma izquierda hacia la cara</b> + pellizco = menú\n" +
            "<b>Tintas de clase</b>: mojá el índice en un tintero o frasco, o tocá una tinta en la muñeca\n" +
            "<b>Atajos</b> (tocá el dorso con el índice de la otra mano):\n" +
            "     dorso de la muñeca izquierda = deshacer · dorso de la mano derecha = soltar (mantener: arrojar herramienta)\n" +
            "     dorso de la muñeca derecha = recargar (mantener: cambiar tinta)\n" +
            "<b>Grimorio</b>: juntá las palmas y separalas, como abriendo un libro · <b>Marco</b> con pulgares e índices = vista de frente\n" +
            "<b>Lo que flota</b>: empujalo con la palma abierta para lanzarlo, o tirá hacia vos para traerlo\n" +
            "<b>Sacudir la mano</b> abierta sobre la hoja = borra el trazo más cercano; lejos de la hoja = limpia la tinta del dedo";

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
