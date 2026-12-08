using SpellSimulator.Interfaces;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Acciones de botón que avisan con vibración y un cartelito junto a la mano (VR). Ver <see cref="ActionFeedback"/>. Draw y Grab no
    /// avisan (pasan todo el tiempo): solo se cuentan para la chuleta de controles (<see cref="ControlHintProgress"/>).
    /// </summary>
    public enum PlayerAction { Undo, NextSlot, Width, Throw, Reload, Grimoire, ResetWorld, Recalibrate, Crouch, Stand, Controls, Draw, Grab, InkCycle, Jump }

    /// <summary>
    /// Reglas puras del aviso de acción (sin MonoBehaviour; test en Tests/EditMode/ActionFeedbackMathTests): qué botón la dispara
    /// (ícono del sprite asset de información), qué mano vibra, el nombre corto, el patrón de vibración (un pulso si se hizo, dos
    /// cortos si no se pudo) y el freno de repetición. Los textos se arman solo al pasar algo (eventos), nunca por frame.
    /// </summary>
    public static class ActionFeedbackMath
    {
        /// <summary>Lo que dura el cartelito, en segundos (aparece, queda y se desvanece en el último tercio).</summary>
        public const float ShowSeconds = 1.3f;
        /// <summary>La misma acción con el mismo resultado no se repite antes de esto (mantener un botón, golpes seguidos del stick).</summary>
        public const float RepeatSeconds = 0.35f;

        // Vibración: «se hizo» = un toque claro; «no se puede» = dos toques cortos y más suaves, separados.
        public const float DoneAmplitude = 0.35f, DoneSeconds = 0.05f;
        public const float DeniedAmplitude = 0.25f, DeniedSeconds = 0.035f, DeniedGap = 0.09f;

        // «No se pudo»: tinta de aviso del HUD (.notice--warn .notice-text), sobre el pergamino de aviso.
        private const string GrayColor = "#6E2814";

        /// <summary>Nombre corto que se muestra si quien avisa no pasa otro.</summary>
        public static string DefaultLabel(PlayerAction action)
        {
            switch (action)
            {
                case PlayerAction.Undo: return "Deshacer";
                case PlayerAction.NextSlot: return "Otro objeto";
                case PlayerAction.Width: return "Grosor";
                case PlayerAction.Throw: return "Arrojar";
                case PlayerAction.Reload: return "Tinta cargada";
                case PlayerAction.Grimoire: return "Grimorio";
                case PlayerAction.ResetWorld: return "Mundo reiniciado";
                case PlayerAction.Recalibrate: return "Altura re-centrada";
                case PlayerAction.Crouch: return "Agachado";
                case PlayerAction.Stand: return "De pie";
                case PlayerAction.Controls: return "Controles";
                case PlayerAction.Draw: return "Dibujar";
                case PlayerAction.Grab: return "Agarrar";
                case PlayerAction.InkCycle: return "Tinta cambiada";
                case PlayerAction.Jump: return "Salto";
                default: return "";
            }
        }

        /// <summary>
        /// Ícono del botón que la dispara con los mandos (nombre del sprite en Resources/UI/InfoIcons), o null si no tiene uno fijo
        /// (mojar la pluma en un frasco es un gesto). Coincide con PlayerInputReader: X deshace, B cambia de objeto (toque) o arroja
        /// (mantener), stick derecho arriba/abajo = grosor y agacharse, Y = grimorio (toque) o reiniciar (mantener), clic del
        /// stick izquierdo = cartel de controles y altura.
        /// </summary>
        public static string ButtonSprite(PlayerAction action)
        {
            switch (action)
            {
                case PlayerAction.Undo: return "vr_x";
                case PlayerAction.NextSlot:
                case PlayerAction.Throw: return "vr_b";
                case PlayerAction.Width:
                case PlayerAction.Crouch:
                case PlayerAction.Stand: return "vr_stick_updown";
                case PlayerAction.Grimoire:
                case PlayerAction.ResetWorld: return "vr_y";
                case PlayerAction.Recalibrate:
                case PlayerAction.Controls: return "vr_stick_click";
                case PlayerAction.Reload: return "vr_a"; // A toque (manos3); con las manos rastreadas no hay ícono
                case PlayerAction.Draw: return "vr_trigger";
                case PlayerAction.Grab: return "vr_grip";
                case PlayerAction.InkCycle: return "vr_a";
                case PlayerAction.Jump: return "vr_stick_updown";
                default: return null;
            }
        }

        /// <summary>Mano del botón (X, Y y el clic izquierdo están en la izquierda; B y el stick derecho, en la derecha).</summary>
        public static HandType ButtonHand(PlayerAction action, HandType mainHand)
        {
            switch (action)
            {
                case PlayerAction.Undo:
                case PlayerAction.Grimoire:
                case PlayerAction.ResetWorld:
                case PlayerAction.Recalibrate:
                case PlayerAction.Controls: return HandType.Left;
                case PlayerAction.NextSlot:
                case PlayerAction.Throw:
                case PlayerAction.Width:
                case PlayerAction.Crouch:
                case PlayerAction.Stand:
                case PlayerAction.InkCycle:
                case PlayerAction.Jump:
                case PlayerAction.Reload: return HandType.Right;
                default: return mainHand == HandType.Left ? HandType.Left : HandType.Right;
            }
        }

        /// <summary>
        /// Texto TMP del cartelito: «[ícono] Deshacer» si se hizo; si no se pudo, todo en tinta de aviso, con el ícono tachado y el motivo
        /// («Nada que deshacer»). Sin ícono con las manos rastreadas (no hay botón) o si la acción no tiene uno.
        /// </summary>
        public static string Format(PlayerAction action, bool done, string text, bool showIcon)
        {
            if (string.IsNullOrEmpty(text)) text = DefaultLabel(action);
            string sprite = showIcon ? ButtonSprite(action) : null;
            if (done) return sprite == null ? text : "<sprite name=\"" + sprite + "\"> " + text;
            string icon = sprite == null ? "" : "<s><sprite name=\"" + sprite + "\" tint=1></s> ";
            return "<color=" + GrayColor + ">" + icon + text + "</color>";
        }

        /// <summary>True si hay que mostrar el aviso: otra acción, otro resultado o pasó el freno de repetición.</summary>
        public static bool ShouldShow(PlayerAction action, bool done, float now, PlayerAction lastAction, bool lastDone, float lastAt)
        {
            if (action != lastAction || done != lastDone) return true;
            return now - lastAt >= RepeatSeconds;
        }

        /// <summary>Opacidad del cartelito a los t segundos: entra en 0,08 s, queda y se desvanece en el último tercio.</summary>
        public static float Alpha(float t)
        {
            if (t < 0f || t >= ShowSeconds) return 0f;
            if (t < 0.08f) return t / 0.08f;
            float fadeStart = ShowSeconds * 2f / 3f;
            return t <= fadeStart ? 1f : 1f - (t - fadeStart) / (ShowSeconds - fadeStart);
        }
    }
}
