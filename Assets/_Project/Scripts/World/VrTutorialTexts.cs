using System.Collections.Generic;
using TMPro;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.World
{
    /// <summary>
    /// [VR] Los carteles del tutorial se hornean con los controles de teclado y mouse. En VR se les cambia el texto por los de los
    /// controles Touch (misma regla: 2 lineas cortas). Se aplica una sola vez, al empezar el tutorial. La tabla se indexa por el
    /// nombre del objeto del cartel (<c>Note_Tutorial_*</c>, ver Editor/Map/MapTutorial.cs); si cambian los controles de VR,
    /// actualizar tambien Docs/GAME_DESIGN.md y Learning/GrimoireTexts.cs.
    /// </summary>
    public static class VrTutorialTexts
    {
        private static readonly Dictionary<string, string> Texts = new Dictionary<string, string>
        {
            { "Note_Tutorial_Skip", "<b>Saltear tutorial</b>\n[Gatillo de abajo] en la palanca\nBajala hasta el tope: al Nexo" },
            { "Note_Tutorial_Move", "<b>Caminar</b> · [Stick izq.]\n<b>Girar</b> · [Stick der.]" },
            { "Note_Tutorial_Crouch", "<b>Agacharse</b>\n[Stick der.] abajo" },
            // Salto con el stick derecho hacia arriba (aprobado por Tamara el 2026-12-07; vr-manos, tanda manos3). La A ya no salta: recarga la tinta.
            { "Note_Tutorial_Jump", "<b>Saltar</b>\n[Stick der.] arriba" },
            // pisos22: piso 2 en el orden del camino (1 a 5) con el mapeo de controles21 (textos de vr-agarre, 2026-12-09): [Agarre] agarra;
            // de cerca queda pegado (otro toque suelta, con envion arroja); de lejos se sostiene mientras se mantiene y al soltar se arroja;
            // [B] mantenido deja flotando.
            { "Note_Tutorial_Practice", "<b>Estaciones 1 a 5</b>\nBrilla la que sigue\nCerca: queda en la mano\nLejos: mantené y soltá" },
            { "Note_Tutorial_Grab", "<b>1 · Agarrar y soltar</b>\n[Gatillo de abajo]\nCerca: queda en la mano\nOtro toque: la soltás\nLejos: mantené y soltá" },
            { "Note_Tutorial_Pin", "<b>2 · Que flote en el cubo</b>\nMantené [B]\no el [Gatillo de abajo]\nen lo que tenés pegado" },
            // piso2-23: alejar / acercar el lienzo (CanvasReachMath y PlayerInteractor.HandReach); acercado del todo vuelve a la mano.
            { "Note_Tutorial_Upright", "<b>3 · Acomodá el lienzo</b>\n[Stick der.] arriba o abajo:\nalejar o acercar\nAl mínimo vuelve a la mano\nManos: pellizcá con la otra\nAl fantasma: girá la muñeca\ny mantené [B]" },
            { "Note_Tutorial_Target", "<b>4 · Tirá a la diana</b>\nDesde la alfombra:\n[Gatillo de abajo],\nenvión y soltá" },
            { "Note_Tutorial_Pile", "<b>5 · Mové las cajas</b>\n[Gatillo de abajo]\nDe lejos, el stick las acerca" },
            // pisos22: piso de dibujo, 7 estaciones (los carteles 3 a 5 y el 7 no nombran controles: valen igual en VR).
            { "Note_Tutorial_Refill", "<b>1 · Pluma y tinta</b>\n[Gatillo de abajo]: la pluma\nMetela en el tintero\no apuntalo y [A]" },
            { "Note_Tutorial_Book", "<b>2 · Cómo es un hechizo</b>\n[Gatillo de abajo]\nen el libro: leelo" },
            { "Note_Tutorial_Erase", "<b>6 · Borrar</b>\nSacá las dos rayas de más\nGoma: un trazo\n[X] con la pluma: deshacer\nTrapo: todo" },
            { "Note_Tutorial_Stone", "<b>Tirá la piedra</b>\n[Gatillo de abajo]: envión\ny soltá, ¡a la puerta!" },
        };

        /// <summary>
        /// ui25-textos (fila 25 de textos24, confirmada por Tamara): los mismos carteles con las manos, con los gestos de la guía
        /// (Docs/GAME_DESIGN.md → «Manos sin mandos»): sin gatillos, stick ni botones. Lo que no está acá usa el texto de mandos.
        /// </summary>
        private static readonly Dictionary<string, string> HandTexts = new Dictionary<string, string>
        {
            { "Note_Tutorial_Skip", "<b>Saltear tutorial</b>\nCerrá la mano en la palanca\nBajala hasta el tope: al Nexo" },
            { "Note_Tutorial_Move", "<b>Caminar</b> · pellizco izq.\nen el aire y arrastrá\n<b>Girar</b> · pulgar arriba der.\ny golpe al costado" },
            { "Note_Tutorial_Crouch", "<b>Agacharse</b>\nPulgar arriba der.\ny golpe hacia abajo" },
            { "Note_Tutorial_Jump", "<b>Saltar</b>\nPulgar arriba der.\ny golpe hacia arriba" },
            { "Note_Tutorial_Practice", "<b>Estaciones 1 a 5</b>\nBrilla la que sigue\nCerrá la mano: agarrar\nAbrila quieta: soltar" },
            { "Note_Tutorial_Grab", "<b>1 · Agarrar y soltar</b>\nCerrá la mano: agarrar\nAbrila quieta: soltar\nDe lejos: apuntá y cerrala" },
            { "Note_Tutorial_Pin", "<b>2 · Que flote en el cubo</b>\nPalma arriba: abrí la mano\nsubiéndola suave\nO «Dejar flotando»\nen el reloj derecho" },
            { "Note_Tutorial_Upright", "<b>3 · Acomodá el lienzo</b>\nPellizcalo con la otra mano\ny arrastrá: alejar o acercar\nAl mínimo vuelve a la mano\nAl fantasma: girá la muñeca\ny abrí la mano, palma arriba" },
            { "Note_Tutorial_Target", "<b>4 · Tirá a la diana</b>\nDesde la alfombra:\ncerrá la mano, envión\ny abrila tirando" },
            { "Note_Tutorial_Pile", "<b>5 · Mové las cajas</b>\nCerrá la mano\nDe lejos: pellizco de la otra\ny arrastrá para acercarlas" },
            { "Note_Tutorial_Refill", "<b>1 · Pluma y tinta</b>\nPellizcá la pluma\nMetela en el tintero\no «Recargar» del reloj der." },
            { "Note_Tutorial_Book", "<b>2 · Cómo es un hechizo</b>\nCerrá la mano\nen el libro: leelo" },
            { "Note_Tutorial_Erase", "<b>6 · Borrar</b>\nSacá las dos rayas de más\nGoma: un trazo\nDeshacer: reloj derecho\nTrapo: todo" },
            { "Note_Tutorial_Stone", "<b>Tirá la piedra</b>\nCerrá la mano, envión\ny abrila: ¡a la puerta!" },
        };

        /// <summary>Dispositivo con el que se aplicaron los textos (-1: todavía no).</summary>
        private static int appliedDevice = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => appliedDevice = -1;

        /// <summary>Texto de un cartel en VR (con manos o con mandos), o null si ese cartel no cambia. Lógica pura (tests).</summary>
        public static string TextFor(string note, bool hands)
        {
            if (string.IsNullOrEmpty(note)) return null;
            if (hands && HandTexts.TryGetValue(note, out string handText)) return handText;
            return Texts.TryGetValue(note, out string text) ? text : null;
        }

        /// <summary>
        /// Cambia los textos de los carteles por los del dispositivo de VR en uso (mandos o manos). No hace nada en PC ni si ya están
        /// los de ese dispositivo. Lo llaman el tutorial al empezar o saltearse y <see cref="Refresh"/> al cambiar entre mandos y manos.
        /// </summary>
        public static void Apply()
        {
            if (!PlatformDetector.IsVR) return;
            HintDevice device = ControlHintProgress.CurrentDevice;
            if ((int)device == appliedDevice) return;
            appliedDevice = (int)device;
            bool hands = device == HintDevice.Hands;
            var labels = Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < labels.Length; i++)
            {
                Transform note = labels[i].transform.parent;
                // textos23: solo el texto del cartel («Label» y «LabelBack»); el ícono de iconos23 («Icon») es otro TMP hijo y lo maneja SignIcon.
                if (note == null || !labels[i].name.StartsWith("Label", System.StringComparison.Ordinal)) continue;
                string text = TextFor(note.name, hands);
                if (text != null) labels[i].text = SpellSimulator.UI.ControlScheme.ToRich(text);
            }
        }

        /// <summary>ui25-textos: al pasar de mandos a manos (o al revés) se rearman, si ya se habían aplicado (VrHandInput).</summary>
        public static void Refresh()
        {
            if (appliedDevice >= 0) Apply();
        }
    }
}
