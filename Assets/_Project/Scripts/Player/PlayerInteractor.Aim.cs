using UnityEngine;

namespace SpellSimulator.Player
{
    public partial class PlayerInteractor
    {
        private Rendering.AimOutline aimOutline;
        private bool aimOutlineTried;

        /// <summary>Lo que el contorno de punteria marca ahora (null si nada). Lo usa el harness.</summary>
        public GameObject AimOutlined => aimOutline != null ? aimOutline.Target : null;

        /// <summary>
        /// Contorno dorado que late sobre lo apuntado que se agarra o se usa (PC: la reticula; VR: el rayo, que con el agarre de
        /// cerca y la ayuda de punteria ya apunta al objeto). Corre despues de Update, cuando lo apuntado ya esta decidido.
        /// </summary>
        private void LateUpdate()
        {
            TickVrCanvasView(); // vista de frente en VR (agarre-vr5): la pose del lienzo presentado gana a todo lo de Update
            if (aimOutline == null)
            {
                if (aimOutlineTried) return;
                aimOutlineTried = true; // una sola vez: si no hay shader, sin contorno
                aimOutline = Rendering.AimOutline.Create();
                if (aimOutline == null) return;
            }
            GameObject outlined = AimOutlineTarget();
            // controles21: lo que se toma de cerca (la mano al lado) se marca con otro color que lo apuntado con el rayo.
            aimOutline.Near = outlined != null && PlatformDetector.IsVR && VrNearActive(rayRight);
            aimOutline.Show(outlined);
        }

        /// <summary>
        /// Lo que hay que marcar: lo interactuable apuntado, salvo en vista completa, leyendo o si ya se lleva. Antes solo lo agarrable;
        /// desde apuntado17 también lo que se aprieta (palancas, botones, atriles, puertas), se manipula (perillas) o se da vuelta.
        /// </summary>
        private GameObject AimOutlineTarget()
        {
            GameObject target = AimedObject(currentHovered) ?? AimedObject(hoveredPressable) ?? AimedObject(hoveredManipulable) ?? AimedObject(hoveredFlippable);
            // VR: con la mano del rayo en la cintura el Agarre es del cinturon (su ranura resalta): el rayo no marca nada (vr-cinturon).
            bool beltHand = PlatformDetector.IsVR && VrRayController != null && VrBeltCanGrab(rayRight);
            bool busy = FocusMode.Active || SurfaceFocus.IsActive || UI.BookReaderUI.IsOpen || beltHand;
            bool held = target != null && (IsInMyHands(target.transform) || target == DraggedObject());
            return Rendering.AimOutlineMath.Shows(target != null, busy, held) ? target : null;
        }

        // GameObject vivo detrás de una interfaz (null si no hay o si se destruyó: el ?? de C# no ve el null de Unity).
        private static GameObject AimedObject(object aimed) => aimed is MonoBehaviour mb && mb != null ? mb.gameObject : null;

        private void OnDisable()
        {
            EndVrCanvasView(true);
            if (aimOutline != null) aimOutline.Show(null);
        }
    }
}
