using SpellSimulator.Interfaces;
using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Aviso de lo que hizo un botón: al apretarlo vibra el mando y aparece junto a esa mano un cartelito chico y breve con el
    /// ícono del botón y el nombre de la acción («[X] Deshacer»). Si no se pudo, vibra dos veces corto y el cartelito sale en gris,
    /// con el ícono tachado y el motivo en 2-3 palabras («Nada que deshacer»). En PC no hace nada (los avisos de PC siguen en el HUD).
    /// Quien ejecuta la acción llama <see cref="Done"/> o <see cref="Denied"/> donde ya sabe si funcionó; las reglas viven en
    /// <see cref="ActionFeedbackMath"/> y el cartelito en <see cref="VrActionToast"/>. Solo corre por eventos, nunca por frame.
    /// </summary>
    public static class ActionFeedback
    {
        private static PlayerAction lastAction;
        private static bool lastDone;
        private static float lastAt = -999f;

        /// <summary>Último aviso mostrado (lo usa el test de humo): texto TMP y si fue «se hizo».</summary>
        public static string LastText { get; private set; }
        public static bool LastDone { get; private set; }

        /// <summary>La acción se hizo. <paramref name="label"/> reemplaza al nombre por defecto («Grosor 3», «Pluma»).</summary>
        public static void Done(PlayerAction action, string label = null) => Raise(action, true, label);

        /// <summary>La acción no se pudo hacer; <paramref name="reason"/> en 2-3 palabras («Nada que deshacer»).</summary>
        public static void Denied(PlayerAction action, string reason) => Raise(action, false, reason);

        private static void Raise(PlayerAction action, bool done, string text)
        {
            // Lo que se hizo cuenta para apagar su renglón de la chuleta (también en PC: deshacer con clic derecho).
            if (done) ControlHintProgress.Record(action);
            if (!PlatformDetector.IsVR) return;
            float now = Time.unscaledTime;
            if (!ActionFeedbackMath.ShouldShow(action, done, now, lastAction, lastDone, lastAt)) return;
            lastAction = action;
            lastDone = done;
            lastAt = now;

            HandType hand = ActionFeedbackMath.ButtonHand(action, Haptics.MainHand);
            if (done) Haptics.Pulse(hand, ActionFeedbackMath.DoneAmplitude, ActionFeedbackMath.DoneSeconds);
            else Haptics.Pulse(hand, ActionFeedbackMath.DeniedAmplitude, ActionFeedbackMath.DeniedSeconds);

            // Con las manos rastreadas no hay botones: solo el texto.
            LastText = ActionFeedbackMath.Format(action, done, text, !PlatformDetector.HandsActive);
            LastDone = done;
            VrActionToast.Present(LastText, hand, done);
        }
    }
}
