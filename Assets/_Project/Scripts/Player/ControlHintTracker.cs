using SpellSimulator.Interfaces;
using SpellSimulator.Learning;
using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Cuenta los usos que no pasan por <see cref="ActionFeedback.Done"/> (porque no tienen aviso de botón) para apagar sus pistas
    /// (<see cref="ControlHintProgress"/>): dibujar (empezar a usar la herramienta), agarrar (entra un objeto a la mano o a la barra),
    /// abrir el grimorio y, en PC, cambiar el tamaño con la rueda. Mira el estado del jugador cada frame sin tocar el input ni alocar.
    /// Lo crea <see cref="VrWorldHud"/> (corre en PC y en VR).
    /// </summary>
    public sealed class ControlHintTracker : MonoBehaviour
    {
        private const float FindPeriod = 1f;

        private PlayerInteractor interactor;
        private PlayerInputReader input;
        private float findTimer;
        private bool wasUsing, wasBookOpen, primed;
        private int lastItems = -1;
        private GameObject widthItem;
        private int lastWidth = -1;

        private void Update()
        {
            if (!Resolve()) return;

            // Dibujar: flanco de «usar la herramienta» con una pluma o goma en la mano.
            GameObject main = interactor.MainItem;
            bool using_ = input.IsUsingTool && main != null && main.TryGetComponent(out World.PhysicalTool _);
            if (using_ && !wasUsing && primed) ControlHintProgress.Record(PlayerAction.Draw);
            wasUsing = using_;

            // Agarrar: sube la cantidad de cosas que llevo (barra + mano secundaria).
            int items = interactor.SecondaryItem != null ? 1 : 0;
            for (int i = 0; i < interactor.SlotCount; i++) if (interactor.HotbarItem(i) != null) items++;
            if (primed && lastItems >= 0 && items > lastItems) ControlHintProgress.Record(PlayerAction.Grab);
            lastItems = items;

            // Grimorio: se abre.
            Grimoire book = Grimoire.Instance;
            bool open = book != null && book.IsOpen;
            if (open && !wasBookOpen && primed) ControlHintProgress.Record(PlayerAction.Grimoire);
            wasBookOpen = open;

            // PC: la rueda cambia el tamaño (en VR lo cuenta el aviso del stick).
            if (!PlatformDetector.IsVR)
            {
                int width = main != null && main.TryGetComponent(out IWidthSelectable w) ? w.WidthIndex : -1;
                if (primed && ReferenceEquals(main, widthItem) && width >= 0 && lastWidth >= 0 && width != lastWidth)
                    ControlHintProgress.Record(PlayerAction.Width);
                widthItem = main;
                lastWidth = width;
            }
            // El primer frame solo toma el estado inicial (lo que ya se lleva al cargar no cuenta como agarrar).
            primed = true;
        }

        private bool Resolve()
        {
            if (interactor != null && input != null) return true;
            primed = false;
            lastItems = -1;
            findTimer -= Time.unscaledDeltaTime;
            if (findTimer > 0f) return false;
            findTimer = FindPeriod;
            interactor = VrWorldHud.FindLocalInteractor();
            input = interactor != null ? interactor.GetComponent<PlayerInputReader>() : null;
            return interactor != null && input != null;
        }
    }
}
