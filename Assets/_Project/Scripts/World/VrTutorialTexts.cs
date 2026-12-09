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
            { "Note_Tutorial_Practice", "[Agarre] · Agarrar · otro toque: soltar\nMantené el [Agarre]: queda flotando" },
            { "Note_Tutorial_Pile", "[Agarre] · Mover las cajas\nDespejá la bajada" },
            { "Note_Tutorial_Pin", "<b>1</b> · Dejá algo flotando en el cubo\nAgarralo y mantené el [Agarre] (un toque lo suelta)" },
            { "Slate_Exercise_Pin", "[Agarre] toque: cae\nmantenido: flota" },
            { "Note_Tutorial_Float", "<b>2</b> · Lienzo en el aire\nLlevalo al fantasma y mantené el [Agarre]" },
            { "Note_Tutorial_Upright", "<b>3</b> · Lienzo vertical\nGirá la muñeca y mantené el [Agarre]" },
            { "Note_Tutorial_Target", "<b>4</b> · Tirá una caja a la diana\nDesde la alfombra: envión y soltá, o mantené [B]" },
            { "Note_Tutorial_Ink", "Seguí los pedestales <b>1</b> a <b>5</b>\nPrimero: agarrá la pluma y metela en el tintero" },
            { "Note_Tutorial_Book", "[Agarre] · Leé el Tomo II\nEn la mesa: es la tierra" },
            { "Note_Tutorial_Refill", "<b>1</b> · Pluma y tinta: [Agarre] la pluma\nMetela en el tintero o [A] apuntándolo: vacía no dibuja" },
            { "Note_Tutorial_Erase", "<b>5</b> · Borrar: sacá las dos rayas de más\nGoma + [Gatillo] · o [X] deshace el último trazo" },
            { "Slate_Tutorial_Refill", "1 [Agarre]: la pluma\n2 metela en el tintero (o [A] apuntándolo)\n3 [Gatillo]: dibujá" },
            { "Slate_Tutorial_Erase", "Goma + [Gatillo]\n[X] deshace" },
            { "Note_Tutorial_Cloth", "Calcá la tierra marrón\n[Gatillo] y apuntá a la puerta" },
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
