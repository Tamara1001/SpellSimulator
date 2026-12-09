using SpellSimulator.Interfaces;
using TMPro;
using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Cartelito de <see cref="ActionFeedback"/>: pergamino chico con el estilo de la interfaz (<see cref="VrPanelStyle"/>; el de
    /// aviso si no se pudo) y texto TMP en Nunito (ícono del botón del sprite asset de
    /// información + 2-3 palabras), 9 cm sobre la mano que apretó, mirando a los ojos. Dura <see cref="ActionFeedbackMath.ShowSeconds"/>
    /// y sube un poco mientras se desvanece; uno solo a la vez (el nuevo reemplaza al anterior). También da el segundo toque de la
    /// vibración doble de «no se puede». Se crea solo la primera vez que hace falta (no está en la escena) y sobrevive a los cambios
    /// de escena. Por frame: solo mueve y cambia la opacidad mientras se ve (sin GC).
    /// </summary>
    public sealed class VrActionToast : MonoBehaviour
    {
        private const float FontSize = VrTextMath.ToastFont; // ≈ 1,7 cm de letra: 0,94° de altura de x a 50 cm (avisos25)
        private const float Lift = 0.09f, TowardEyes = 0.04f, Rise = 0.03f;
        // Margen del texto dentro del pergamino (el borde dorado ocupa VrPanelStyle.BorderMeters).
        private const float PadX = 0.012f, PadY = 0.008f;

        private static VrActionToast instance;

        private TextMeshPro label;
        private SpriteRenderer plate;
        private PlayerInteractor interactor;
        private Camera head;
        private bool right;
        private float shownAt = -999f;
        private bool visible;
        private float secondPulseAt = -1f;
        private HandType secondPulseHand;
        // Segundos que el cartel se queda quieto y entero antes de subir y desvanecerse (0 = el aviso corto de siempre).
        private float holdSeconds;

        /// <summary>Muestra el cartelito junto a la mano (lo llama <see cref="ActionFeedback"/>).</summary>
        public static void Present(string text, HandType hand, bool done) => Present(text, hand, done, 0f);

        /// <summary>
        /// Igual, pero el cartel se queda <paramref name="holdSeconds"/> a la vista antes de irse (pistas de <see cref="Hints"/>).
        /// </summary>
        public static void Present(string text, HandType hand, bool done, float holdSeconds)
        {
            if (instance == null)
            {
                var go = new GameObject("VrActionToast");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<VrActionToast>();
                instance.Build();
            }
            instance.holdSeconds = Mathf.Max(0f, holdSeconds);
            instance.Show(text, hand, done);
        }

        /// <summary>Si el cartelito está a la vista ahora (lo usa el test de humo).</summary>
        public static bool IsShowing => instance != null && instance.visible;

        private void Build()
        {
            var textGo = new GameObject("Text");
            textGo.transform.SetParent(transform, false);
            label = textGo.AddComponent<TextMeshPro>();
            label.fontSize = FontSize;
            VrPanelStyle.StyleText(label);
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.richText = true;
            var icons = Resources.Load<TMP_SpriteAsset>("UI/InfoIcons");
            if (icons != null) label.spriteAsset = icons;
            label.rectTransform.sizeDelta = new Vector2(0.5f, 0.05f);

            plate = VrPanelStyle.CreatePlate(transform, "Plate");
            plate.transform.localPosition = new Vector3(0f, 0f, 0.003f); // detrás del texto (el texto mira hacia adelante)
            gameObject.SetActive(false);
        }

        private void Show(string text, HandType hand, bool done)
        {
            right = hand != HandType.Left;
            label.color = done ? VrPanelStyle.Ink : VrPanelStyle.WarnInk;
            label.SetText(text);
            label.ForceMeshUpdate();
            Vector2 size = label.GetRenderedValues(false);
            VrPanelStyle.SetWarn(plate, !done);
            VrPanelStyle.SetSize(plate, new Vector2(Mathf.Max(size.x, 0.02f) + PadX * 2f, Mathf.Max(size.y, 0.012f) + PadY * 2f));
            shownAt = Time.unscaledTime;
            visible = true;
            secondPulseAt = done ? -1f : Time.unscaledTime + ActionFeedbackMath.DeniedGap;
            secondPulseHand = hand;
            gameObject.SetActive(true);
            Place(0f);
        }

        private void LateUpdate()
        {
            if (secondPulseAt > 0f && Time.unscaledTime >= secondPulseAt)
            {
                secondPulseAt = -1f;
                Haptics.Pulse(secondPulseHand, ActionFeedbackMath.DeniedAmplitude, ActionFeedbackMath.DeniedSeconds);
                if (!visible) { gameObject.SetActive(false); return; }
            }
            if (!visible) return;
            float t = Mathf.Max(0f, Time.unscaledTime - shownAt - holdSeconds);
            float a = ActionFeedbackMath.Alpha(t);
            if (a <= 0f && t > 0.1f)
            {
                visible = false;
                if (secondPulseAt < 0f) gameObject.SetActive(false);
                return;
            }
            label.alpha = a;
            VrPanelStyle.SetAlpha(plate, a);
            Place(t);
        }

        private void Place(float t)
        {
            if (head == null) head = Camera.main;
            if (interactor == null) interactor = FindFirstObjectByType<PlayerInteractor>();
            Transform hand = interactor != null ? interactor.VrHandTransform(right) : null;
            if (head == null || hand == null) return;
            Vector3 eye = head.transform.position;
            Vector3 toEye = eye - hand.position;
            toEye.y = 0f;
            if (toEye.sqrMagnitude > 0.0001f) toEye.Normalize();
            Vector3 position = hand.position + Vector3.up * (Lift + Rise * t) + toEye * TowardEyes;
            Vector3 look = position - eye;
            if (look.sqrMagnitude < 0.0001f) look = head.transform.forward;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(look, Vector3.up));
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
