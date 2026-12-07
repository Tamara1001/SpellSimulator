using SpellSimulator.Interfaces;
using SpellSimulator.Lab;
using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Boton al pie de un atril de practica (Docs/TUTORIALES_PLAN.md): pasa al ejercicio siguiente del lienzo
    /// (<see cref="TutorialPaperGuide.NextPage"/>). Apuntar + E en PC; agarre/interaccion en VR.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class TutorialPageButton : MonoBehaviour, IPressable
    {
        [SerializeField] private TutorialPaperGuide guide;

        public bool PressWithClick => false;

        /// <summary>Lo llama el generador de escena (Editor).</summary>
        public void Configure(TutorialPaperGuide target) => guide = target;

        public string GetPressPrompt() => guide != null && guide.PageCount > 1
            ? $"Ejercicio {guide.Page + 1} de {guide.PageCount} (pasar al siguiente)"
            : "Ejercicio del atril";

        public void Press()
        {
            if (guide == null || guide.PageCount < 2) return;
            guide.NextPage();
            SpellSimulator.Player.Hud.Notify("tutpage", $"Ejercicio {guide.Page + 1} de {guide.PageCount}", 2f);
        }
    }
}
