using System;
using UnityEngine;
using UnityEngine.UIElements;
using SpellSimulator.UI;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Un clic del puntero de VR sobre un panel de UI Toolkit (KI-167). Manda PointerDown / PointerUp al panel en el punto apuntado
    /// (hover, foco, ClickEvent de fondos y paginas) y vigila el <c>Button.clicked</c> del boton apretado: si al soltar sobre el
    /// mismo boton el clic no llego (con eventos sinteticos el <c>Clickable</c> del boton no siempre lo dispara; el smoke del
    /// 2026-12-07 lo mostro), el menu ejecuta la accion de ese boton (<see cref="MainMenu.TryActivate"/>), una sola vez.
    /// Sin GC por clic: el contador es un delegado creado una vez.
    /// </summary>
    public sealed class VrUiPress
    {
        private readonly Event scratch = new Event();
        private readonly Action countClick;
        private Button pressed;
        private int clicks;

        public VrUiPress() { countClick = () => clicks++; }

        /// <summary>El ultimo clic lo disparo el boton solo (su Clickable), sin el respaldo. Para el harness.</summary>
        public bool LastWasNative { get; private set; }

        /// <summary>Hay un boton apretado esperando que se suelte.</summary>
        public bool Pressing => pressed != null;

        public void Move(IPanel panel, Vector2 panelPos) => VrUiPanel.SendPointerEvent(panel, scratch, EventType.MouseMove, panelPos);

        /// <summary>Aprieta en ese punto del panel.</summary>
        public void Down(IPanel panel, Vector2 panelPos)
        {
            Forget();
            // Pick valida estilos y layout del panel antes del evento: asi el panel ubica bien el puntero aunque recien se haya abierto algo.
            pressed = ButtonAt(panel, panelPos);
            clicks = 0;
            if (pressed != null) pressed.clicked += countClick;
            VrUiPanel.SendPointerEvent(panel, scratch, EventType.MouseDown, panelPos);
        }

        /// <summary>Suelta en ese punto. True si se activo un boton (por su cuenta o por el respaldo).</summary>
        public bool Up(IPanel panel, Vector2 panelPos)
        {
            VrUiPanel.SendPointerEvent(panel, scratch, EventType.MouseUp, panelPos);
            Button button = pressed;
            int fired = clicks;
            Forget();
            LastWasNative = fired > 0;
            if (button == null) return false;
            if (fired > 0) return true;
            if (ButtonAt(panel, panelPos) != button) return false; // solto fuera del boton: no es clic
            MainMenu menu = MainMenu.Instance;
            return menu != null && menu.TryActivate(button);
        }

        /// <summary>Suelta sin clic de respaldo (al cerrar el menu o pasar el puntero a la otra mano).</summary>
        public void Cancel(IPanel panel, Vector2 panelPos)
        {
            VrUiPanel.SendPointerEvent(panel, scratch, EventType.MouseUp, panelPos);
            Forget();
        }

        private void Forget()
        {
            if (pressed != null) pressed.clicked -= countClick;
            pressed = null;
        }

        /// <summary>El boton bajo ese punto del panel (o el boton que contiene al elemento apuntado); null si no hay.</summary>
        public static Button ButtonAt(IPanel panel, Vector2 panelPos)
        {
            if (panel == null) return null;
            for (VisualElement e = panel.Pick(panelPos); e != null; e = e.parent)
                if (e is Button b) return b;
            return null;
        }
    }
}
