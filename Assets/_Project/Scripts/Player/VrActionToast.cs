using SpellSimulator.Interfaces;
using TMPro;
using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Cartelito de <see cref="ActionFeedback"/>: placa oscura chica con texto TMP (ícono del botón del sprite asset de
    /// información + 2-3 palabras), 9 cm sobre la mano que apretó, mirando a los ojos. Dura <see cref="ActionFeedbackMath.ShowSeconds"/>
    /// y sube un poco mientras se desvanece; uno solo a la vez (el nuevo reemplaza al anterior). También da el segundo toque de la
    /// vibración doble de «no se puede». Se crea solo la primera vez que hace falta (no está en la escena) y sobrevive a los cambios
    /// de escena. Por frame: solo mueve y cambia la opacidad mientras se ve (sin GC).
    /// </summary>
    public sealed class VrActionToast : MonoBehaviour
    {
        private const float FontSize = 0.16f;          // ≈ 1,6 cm de letra: ~2° a 45 cm
        private const float Lift = 0.09f, TowardEyes = 0.04f, Rise = 0.03f;
        private const float PadX = 0.012f, PadY = 0.007f, PlateAlpha = 0.85f;
        private static readonly Color PlateColor = new Color(0.10f, 0.07f, 0.12f, PlateAlpha);
        private static readonly Color TextColor = new Color(0.97f, 0.92f, 0.80f, 1f);

        private static VrActionToast instance;

        private TextMeshPro label;
        private Transform plate;
        private Material plateMaterial;
        private PlayerInteractor interactor;
        private Camera head;
        private bool right;
        private float shownAt = -999f;
        private bool visible;
        private float secondPulseAt = -1f;
        private HandType secondPulseHand;

        /// <summary>Muestra el cartelito junto a la mano (lo llama <see cref="ActionFeedback"/>).</summary>
        public static void Present(string text, HandType hand, bool done)
        {
            if (instance == null)
            {
                var go = new GameObject("VrActionToast");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<VrActionToast>();
                instance.Build();
            }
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
            label.color = TextColor;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.richText = true;
            var icons = Resources.Load<TMP_SpriteAsset>("UI/InfoIcons");
            if (icons != null) label.spriteAsset = icons;
            label.rectTransform.sizeDelta = new Vector2(0.5f, 0.05f);

            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "Plate";
                Destroy(quad.GetComponent<Collider>());
                quad.transform.SetParent(transform, false);
                quad.transform.localPosition = new Vector3(0f, 0f, 0.003f); // detrás del texto (el texto mira hacia adelante)
                plateMaterial = new Material(shader) { color = PlateColor };
                var rend = quad.GetComponent<MeshRenderer>();
                rend.sharedMaterial = plateMaterial;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
                plate = quad.transform;
            }
            gameObject.SetActive(false);
        }

        private void Show(string text, HandType hand, bool done)
        {
            right = hand != HandType.Left;
            label.SetText(text);
            label.ForceMeshUpdate();
            if (plate != null)
            {
                Vector2 size = label.GetRenderedValues(false);
                plate.localScale = new Vector3(Mathf.Max(size.x, 0.02f) + PadX * 2f, Mathf.Max(size.y, 0.012f) + PadY * 2f, 1f);
            }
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
            float t = Time.unscaledTime - shownAt;
            float a = ActionFeedbackMath.Alpha(t);
            if (a <= 0f && t > 0.1f)
            {
                visible = false;
                if (secondPulseAt < 0f) gameObject.SetActive(false);
                return;
            }
            label.alpha = a;
            if (plateMaterial != null) { Color c = PlateColor; c.a = PlateAlpha * a; plateMaterial.color = c; }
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
            if (plateMaterial != null) Destroy(plateMaterial);
            if (instance == this) instance = null;
        }
    }
}
