using UnityEngine;
using TMPro;
using SpellSimulator.Interfaces;
using SpellSimulator.UI;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Ayuda en la mano: al mirar un control aparece un cartelito encima con los controles disponibles en ese momento
    /// (herramienta equipada o lo agarrado, mas lo que siempre sirve en esa mano). Texto 3D (TMP) con la tipografia del juego;
    /// el texto se rearma solo al cambiar el estado (sin allocations por frame).
    /// </summary>
    public class VrHandHelp : MonoBehaviour
    {
        private const float ShowCos = 0.866f;   // ~30 grados
        private const float HideCos = 0.766f;   // ~40 grados (histeresis)
        private const float MaxDistance = 0.8f;
        private const float Lift = 0.14f;
        private const float PanelWidth = 0.46f;
        private const float FontSize = 0.22f;   // TMP 3D: 10 puntos = 1 m; ~2,2 cm de letra
        private const float Padding = 0.03f;

        private PlayerInteractor interactor;
        private GameObject root;
        private TextMeshPro label;
        private Transform back;
        private bool shown;
        private int stateKey = int.MinValue;

        public void Init(PlayerInteractor owner) { interactor = owner; }

        private void OnDestroy() { if (root != null) Destroy(root); }

        private void LateUpdate()
        {
            if (interactor == null || !PlatformDetector.IsVR) return;
            Camera head = Camera.main;
            if (head == null) return;

            bool bestRight = false;
            float bestCos = -1f;
            for (int i = 0; i < 2; i++)
            {
                bool right = i == 1;
                Transform hand = interactor.VrHandTransform(right);
                if (hand == null) continue;
                Vector3 to = hand.position - head.transform.position;
                float dist = to.magnitude;
                if (dist < 0.05f || dist > MaxDistance) continue;
                float cos = Vector3.Dot(head.transform.forward, to / dist);
                if (cos > bestCos) { bestCos = cos; bestRight = right; }
            }

            bool want = bestCos >= (shown ? HideCos : ShowCos);
            if (!want)
            {
                if (shown) { root.SetActive(false); shown = false; }
                return;
            }
            if (root == null) Build();
            Refresh(bestRight);
            Transform handT = interactor.VrHandTransform(bestRight);
            Vector3 pos = handT.position + Vector3.up * Lift;
            root.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(pos - head.transform.position, Vector3.up));
            if (!shown) { root.SetActive(true); shown = true; }
        }

        private void Refresh(bool right)
        {
            GameObject main = interactor.MainItem;
            GameObject second = interactor.SecondaryItem;
            bool mainHere = main != null && interactor.VrMainIsRight == right;
            bool holdHere = second != null && interactor.VrSecondaryIsRight == right;
            int key = (right ? 1 : 0) | (mainHere ? main.GetInstanceID() * 8 : 0) | (holdHere ? 2 : 0)
                      | (holdHere && interactor.HoldsPageable ? 4 : 0);
            if (key == stateKey) return;
            stateKey = key;

            string hints = null;
            bool usesInk = false;
            if (mainHere)
            {
                IHudInfo info = main.GetComponent<IHudInfo>();
                if (info != null) { hints = info.HudHints; usesInk = info.HudGauge >= 0f; }
            }
            label.text = VrHandHelpText.Compose(right, hints, mainHere, usesInk, holdHere, holdHere && interactor.HoldsPageable);
            label.ForceMeshUpdate();
            float h = label.preferredHeight + Padding * 2f;
            back.localScale = new Vector3(PanelWidth, h, 1f);
            // El texto cuelga de arriba: el cartel crece hacia arriba desde la mano.
            label.rectTransform.sizeDelta = new Vector2(PanelWidth - Padding * 2f, h - Padding * 2f);
            back.localPosition = new Vector3(0f, h * 0.5f, 0.002f);
            label.rectTransform.localPosition = new Vector3(0f, h * 0.5f, -0.005f);
        }

        private void Build()
        {
            root = new GameObject("VrHandHelp");
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Fondo";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(root.transform, false);
            back = quad.transform;
            var rend = quad.GetComponent<MeshRenderer>();
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            rend.material = new Material(Shader.Find("Sprites/Default")) { color = new Color(0.1f, 0.075f, 0.05f, 0.9f), renderQueue = 3900 };

            var go = new GameObject("Texto");
            go.transform.SetParent(root.transform, false);
            label = go.AddComponent<TextMeshPro>();
            if (UiFonts.Body != null) label.font = UiFonts.Body;
            label.fontSize = FontSize;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.95f, 0.9f, 0.77f); // crema (UI_ESTETICA)
            label.richText = true;
            label.enableWordWrapping = true;
            label.overflowMode = TextOverflowModes.Overflow;
            root.SetActive(false);
        }
    }
}
