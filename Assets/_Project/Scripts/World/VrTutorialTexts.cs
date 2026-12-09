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
            { "Note_Tutorial_Skip", "[Agarre] y bajá la palanca · Saltear tutorial\nTirá hasta el tope (clic): vas al Nexo" },
            { "Note_Tutorial_Move", "[Stick izq.] · Caminar\n[Stick der.] · Girar" },
            { "Note_Tutorial_Crouch", "[Stick der.] abajo · Agacharse\nPasá bajo la viga" },
            // Salto con el stick derecho hacia arriba (aprobado por Tamara el 2026-12-07; vr-manos, tanda manos3). La A ya no salta: recarga la tinta.
            { "Note_Tutorial_Jump", "[Stick der.] arriba · Saltar\nPasá sobre el muro" },
            // pisos22: piso 2 en el orden del camino (1 a 5) con el mapeo de controles21 (textos de vr-agarre, 2026-12-09): [Agarre] agarra;
            // de cerca queda pegado (otro toque suelta, con envion arroja); de lejos se sostiene mientras se mantiene y al soltar se arroja;
            // [B] mantenido deja flotando.
            { "Note_Tutorial_Practice", "Seguí los números: estaciones <b>1</b> a <b>5</b>\nBrilla la que sigue · de cerca queda en la mano · de lejos: mantené y soltá" },
            { "Note_Tutorial_Grab", "<b>1</b> · Agarrar y soltar · [Agarre]\nDe cerca queda en la mano (otro toque: soltar) · de lejos (la maceta): mantené y soltá" },
            { "Note_Tutorial_Pin", "<b>2</b> · Dejá algo flotando en el cubo\nMantené [B] (o mantené el [Agarre] en lo que tenés pegado)" },
            // piso2-23: alejar / acercar el lienzo (CanvasReachMath y PlayerInteractor.HandReach); acercado del todo vuelve a la mano.
            { "Note_Tutorial_Upright", "<b>3</b> · Acomodá el lienzo\n[Stick der.] arriba / abajo: alejalo o acercalo (al mínimo vuelve a la mano) · manos: pellizcalo con la otra mano y arrastrá\nLlevalo al fantasma, girá la muñeca y mantené [B]" },
            { "Note_Tutorial_Target", "<b>4</b> · Tirá una caja a la diana\nDesde la alfombra del centro: [Agarre], envión y soltá" },
            { "Note_Tutorial_Pile", "<b>5</b> · Mové las cajas con el [Agarre]\nDe lejos, el stick las acerca o aleja" },
            // pisos22: piso de dibujo, 7 estaciones (los carteles 3 a 5 y el 7 no nombran controles: valen igual en VR).
            { "Note_Tutorial_Refill", "<b>1</b> · Pluma y tinta\n[Agarre] la pluma y metela en el tintero (o [A] apuntándolo)" },
            { "Note_Tutorial_Book", "<b>2</b> · Cómo se arma un hechizo\n[Agarre] en el libro del atril: leelo" },
            { "Note_Tutorial_Erase", "<b>6</b> · Borrar: sacá las dos rayas de más\nGoma: un trazo · [X] con la pluma: deshace · trapo: todo" },
        };

        private static bool applied;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => applied = false;

        /// <summary>Cambia los textos de los carteles por los de VR. No hace nada en PC ni si ya se aplico.</summary>
        public static void Apply()
        {
            if (applied || !PlatformDetector.IsVR) return;
            applied = true;
            var labels = Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < labels.Length; i++)
            {
                Transform note = labels[i].transform.parent;
                if (note != null && Texts.TryGetValue(note.name, out string text)) labels[i].text = SpellSimulator.UI.ControlScheme.ToRich(text);
            }
        }
    }
}
