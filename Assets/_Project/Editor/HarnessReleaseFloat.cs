using UnityEngine;
using SpellSimulator.Player;
using SpellSimulator.World;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Chequeo del smoke para soltar con E (pedido de Tamara, 2026-12-07): con una hoja suelta agarrada, mantener la E carga el
    /// anillo, un toque la suelta (cae, sin efecto), mantenerla <see cref="Core.ReleaseHoldMath.HoldToFloatSeconds"/> la deja
    /// flotando con el efecto (<see cref="FloatVisual"/>), se vuelve a agarrar, y <see cref="PlayerInteractor.ReleaseFloating"/>
    /// (la API del gesto de manos) tambien la deja flotando. Al final la hoja vuelve a su lugar. Devuelve null si pasa.
    /// </summary>
    public static class HarnessReleaseFloat
    {
        public static string Run(PlayerInteractor interactor)
        {
            if (interactor == null) return "no hay interactor";
            PhysicalCanvas sheet = FindSheet();
            if (sheet == null) return "no hay una hoja suelta";
            GameObject go = sheet.gameObject;
            try
            {
                interactor.GrabItem(go);
                if (interactor.SecondaryItem != go) return "no se pudo agarrar " + go.name;

                // Apretada hace 0,1 s y todavia apretada: no decide, el anillo carga.
                interactor.SimulateReleasePress(0.1f, true);
                if (interactor.SecondaryItem != go) return "mantener 0,1 s ya la solto";
                if (go.GetComponent<FloatVisual>() == null || FloatVisual.IsFloatingVisual(go)) return "mantener no muestra la carga";

                // Toque: soltada antes del umbral, cae.
                interactor.SimulateReleasePress(0.15f, false);
                if (interactor.SecondaryItem != null) return "el toque no la solto";
                if (sheet.IsFloating) return "el toque la dejo flotando (debia caer)";
                if (FloatVisual.IsFloatingVisual(go)) return "el toque le puso el efecto de flotando";

                // Mantener hasta el umbral: queda flotando con el efecto.
                interactor.GrabItem(go);
                interactor.SimulateReleasePress(Core.ReleaseHoldMath.HoldToFloatSeconds + 0.05f, true);
                if (interactor.SecondaryItem != null) return "mantener no la solto";
                if (!sheet.IsFloating) return "mantener no la dejo flotando";
                if (!FloatVisual.IsFloatingVisual(go)) return "flotando sin el efecto";

                // Se vuelve a agarrar; la API del gesto la deja flotando otra vez.
                interactor.GrabItem(go);
                if (interactor.SecondaryItem != go) return "no se pudo volver a agarrar la hoja flotando";
                if (sheet.IsFloating) return "agarrada sigue marcada como flotando";
                if (!interactor.ReleaseFloating(true)) return "ReleaseFloating no encontro nada en la mano";
                if (!sheet.IsFloating || !FloatVisual.IsFloatingVisual(go)) return "ReleaseFloating no la dejo flotando con el efecto";
                return null;
            }
            finally
            {
                if (interactor.SecondaryItem == go) interactor.ForceRelease(go);
                FloatVisual.Detach(go);
                if (go.TryGetComponent(out Respawnable respawnable)) respawnable.Respawn("harness: soltar con E");
            }
        }

        private static PhysicalCanvas FindSheet()
        {
            foreach (PhysicalCanvas c in Object.FindObjectsByType<PhysicalCanvas>(FindObjectsSortMode.None))
            {
                if (c.Docked || c.IsHeld || c.IsFloating || c.transform.parent != null) continue;
                if (c.GetComponent<NotebookPages>() != null || c.GetComponent<Respawnable>() == null) continue;
                Collider col = c.GetComponent<Collider>();
                if (col == null || col.bounds.size.magnitude < 0.1f) continue;
                return c;
            }
            return null;
        }
    }
}
