using System.Text;

namespace SpellSimulator.UI
{
    /// <summary>
    /// Texto de la ayuda que se ve al mirar una mano en VR (logica pura). Primero lo que se puede hacer AHORA con esa mano (la
    /// herramienta equipada o lo agarrado), despues lo que siempre sirve en esa mano. Devuelve texto enriquecido de TMP.
    /// Solo se arma cuando cambia el estado, nunca por frame.
    /// </summary>
    public static class VrHandHelpText
    {
        private const string LeftFixed =
            "[Stick] caminar\n[Clic stick] agacharse\n[Y] cambiar tinta\n[Menú] grimorio";
        private const string RightFixed =
            "[Stick a los lados] girar\n[Stick arriba/abajo] tamaño de la goma\n[A] deshacer\n[B] otro objeto";

        /// <param name="right">Mano que se mira.</param>
        /// <param name="mainHints">Pistas (IHudInfo.HudHints) de la herramienta equipada, o null.</param>
        /// <param name="mainIsThisHand">La herramienta equipada esta en esta mano.</param>
        /// <param name="mainUsesInk">La herramienta gasta tinta (pluma).</param>
        /// <param name="holding">Esta mano lleva algo agarrado (no herramienta).</param>
        /// <param name="holdingPageable">Lo agarrado tiene paginas.</param>
        public static string Compose(bool right, string mainHints, bool mainIsThisHand, bool mainUsesInk, bool holding, bool holdingPageable)
        {
            var sb = new StringBuilder(256);
            sb.Append("<b>").Append(right ? "MANO DERECHA" : "MANO IZQUIERDA").Append("</b>\n");
            bool context = false;
            if (mainIsThisHand && !string.IsNullOrEmpty(mainHints))
            {
                var parsed = HudText.ParseHints(ControlScheme.ConvertHints(mainHints, ControlDevice.Vr));
                for (int i = 0; i < parsed.Count; i++) AppendLine(sb, parsed[i]);
                if (mainUsesInk) sb.Append("Mojá la punta en un [tintero]: recarga\n");
                context = true;
            }
            else if (holding)
            {
                sb.Append("Soltá el [Agarre] casi quieto: queda en el aire\n");
                sb.Append("Soltalo moviendo la mano: lo lanzás\n");
                sb.Append("Girá la mano: lo rotás\n");
                if (holdingPageable) sb.Append("[Stick a los lados] pasar página\n");
                context = true;
            }
            if (context) sb.Append("— siempre —\n");
            sb.Append(right ? RightFixed : LeftFixed);
            return ControlScheme.ToRich(sb.ToString());
        }

        private static void AppendLine(StringBuilder sb, HudText.Hint h)
        {
            if (h.Key.Length > 0) sb.Append('[').Append(h.Key).Append("] ");
            sb.Append(h.Action).Append('\n');
        }
    }
}
