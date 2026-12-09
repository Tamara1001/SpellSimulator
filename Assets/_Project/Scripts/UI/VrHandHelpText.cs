using System.Collections.Generic;

namespace SpellSimulator.UI
{
    /// <summary>
    /// Contenido y condiciones de la ayuda que se ve al mirar una mano en VR (logica pura). Solo lo que se puede hacer AHORA con
    /// esa mano (herramienta equipada o lo agarrado); con la mano vacia no hay cartel (la lista completa esta en el cartel de
    /// controles). El contenido se arma al cambiar el estado, nunca por frame.
    /// </summary>
    public static class VrHandHelpText
    {
        /// <summary>Filas de la ayuda de la palma. 6 (ui25-vr D7): la pluma tiene 6 pistas y «vista de frente» no salía nunca; la tarjeta
        /// de 480×320 px las contiene (6 filas de ~40 px + márgenes).</summary>
        public const int MaxRows = 6;
        /// <summary>Palma girada hacia la cara (coseno): para mostrar / para seguir mostrando.</summary>
        public const float ShowPalm = 0.6f, HidePalm = 0.35f;
        /// <summary>Mano en el centro de la mirada (coseno): para mostrar / para seguir mostrando.</summary>
        public const float ShowGaze = 0.9f, HideGaze = 0.8f;
        public const float MaxDistance = 0.6f;
        /// <summary>Segundos sosteniendo el gesto antes de que aparezca.</summary>
        public const float Dwell = 0.45f;

        /// <summary>
        /// Gesto de «mirar el reloj»: palma girada hacia la cara, mano mirada y cerca, y el jugador sin hacer otra cosa
        /// (<paramref name="busy"/>: gatillo apretado, caminando, mano en movimiento o menu abierto).
        /// </summary>
        public static bool Wants(bool shown, float palmDot, float gazeDot, float distance, bool busy)
        {
            if (busy || distance > MaxDistance) return false;
            return palmDot >= (shown ? HidePalm : ShowPalm) && gazeDot >= (shown ? HideGaze : ShowGaze);
        }

        /// <param name="mainHints">Pistas (IHudInfo.HudHints) de la herramienta equipada, o null.</param>
        /// <param name="mainIsThisHand">La herramienta equipada esta en esta mano.</param>
        /// <param name="mainUsesInk">La herramienta gasta tinta (pluma). Ya no agrega el renglón «Tintero»: recargar es la A y lo dicen las
        /// pistas de la herramienta (manos3, Tamara 2026-12-07); así entran las 5 filas útiles (p. ej. la vista de frente).</param>
        /// <param name="holding">Esta mano lleva algo agarrado (no herramienta).</param>
        /// <param name="holdingPageable">Lo agarrado tiene paginas.</param>
        /// <param name="hands">ui25-textos (B2): con las manos rastreadas; las filas de lo agarrado explican gestos, no gatillos ni botones.</param>
        public static List<HudText.Hint> Compose(string mainHints, bool mainIsThisHand, bool mainUsesInk, bool holding,
            bool holdingPageable, List<HudText.Hint> into = null, bool hands = false)
        {
            into ??= new List<HudText.Hint>(MaxRows);
            into.Clear();
            if (mainIsThisHand && !string.IsNullOrEmpty(mainHints))
            {
                HudText.ParseHints(ControlScheme.ConvertHints(mainHints, ControlDevice.Vr), into);
            }
            else if (holding && hands)
            {
                into.Add(new HudText.Hint("Abrir la mano", "Quieta: soltar · tirando: lanzar"));
                into.Add(new HudText.Hint("Palma arriba", "Abrila subiendo suave: dejar flotando"));
                if (holdingPageable) into.Add(new HudText.Hint("Pellizco en el borde", "Pasar página"));
            }
            else if (holding)
            {
                // controles21: de cerca queda pegado (otro toque del agarre lo suelta); de lejos, soltar el agarre lo arroja.
                into.Add(new HudText.Hint(ControlScheme.GripName, "De cerca: otro toque suelta · de lejos: soltar lanza"));
                into.Add(new HudText.Hint("B mantenido", "Dejar flotando"));
                if (holdingPageable) into.Add(new HudText.Hint("Stick a los lados", "Pasar página"));
            }
            if (into.Count > MaxRows) into.RemoveRange(MaxRows, into.Count - MaxRows);
            return into;
        }
    }
}
