using UnityEngine;
using UnityEngine.UI;
using SpellSimulator.Player;

namespace SpellSimulator.UI
{
    /// <summary>
    /// Mira del jugador (PC): muestra crosshair2-idle cuando no apunta a nada y crosshair2-selected cuando apunta a algo
    /// interactuable (cajas y objetos agarrables, papeles para pintar, botones y palancas: lo que PlayerInteractor marca
    /// como hover). Cambia el sprite solo cuando cambia el estado (sin GC por frame).
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class CrosshairSwap : MonoBehaviour
    {
        [SerializeField] private Sprite idle;
        [SerializeField] private Sprite selected;
        [SerializeField, Tooltip("Si queda vacio se busca en la escena.")] private PlayerInteractor interactor;
        [SerializeField, Tooltip("Escala de los sprites (tamaño en pixeles = sprite x escala).")] private float pixelScale = 0.65f;

        private Image image;
        private int shown = -1;

        private void Awake()
        {
            image = GetComponent<Image>();
            if (interactor == null) interactor = FindFirstObjectByType<PlayerInteractor>();
            Show(false);
        }

        private void LateUpdate()
        {
            bool hover = interactor != null && (interactor.HoverInteractable || interactor.HoveredObject != null);
            Show(hover);
        }

        private void Show(bool hover)
        {
            int state = hover ? 1 : 0;
            if (state == shown || image == null) return;
            shown = state;
            Sprite s = hover ? selected : idle;
            if (s == null) return;
            image.sprite = s;
            image.preserveAspect = true;
            image.rectTransform.sizeDelta = s.rect.size * pixelScale;
        }
    }
}
