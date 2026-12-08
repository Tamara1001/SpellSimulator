using TMPro;
using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Cartel 3D chico: texto TMP en Nunito (con los íconos de botones de Resources/UI/InfoIcons) sobre un pergamino con el
    /// estilo de la interfaz (<see cref="VrPanelStyle"/>) que se ajusta al texto, mirando a los ojos. Lo usan la pista junto a lo apuntado y el cartel de cada mano (<see cref="VrWorldHud"/>). Cambiar el
    /// texto solo rearma la malla si el texto es otro; mover y cambiar la opacidad no aloca.
    /// </summary>
    public sealed class VrWorldLabel
    {
        // Margen del texto dentro del pergamino (el borde dorado ocupa VrPanelStyle.BorderMeters).
        private const float PadX = 0.012f, PadY = 0.009f;

        public readonly Transform Root;
        private readonly TextMeshPro label;
        private readonly SpriteRenderer plate;
        private string shown;
        private float alpha = -1f;

        /// <param name="pivot">Esquina del texto que queda en la posición (0,1 = arriba a la izquierda; 0,5;0,5 = centro).</param>
        public VrWorldLabel(string name, float fontSize, TextAlignmentOptions alignment, Vector2 pivot)
        {
            var root = new GameObject(name);
            Object.DontDestroyOnLoad(root);
            Root = root.transform;

            var textGo = new GameObject("Text");
            textGo.transform.SetParent(Root, false);
            label = textGo.AddComponent<TextMeshPro>();
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.richText = true;
            VrPanelStyle.StyleText(label);
            var icons = Resources.Load<TMP_SpriteAsset>("UI/InfoIcons");
            if (icons != null) label.spriteAsset = icons;
            label.rectTransform.pivot = pivot;
            label.rectTransform.sizeDelta = new Vector2(0.5f, 0.05f);

            plate = VrPanelStyle.CreatePlate(Root, "Plate");
            root.SetActive(false);
        }

        public bool Visible => Root != null && Root.gameObject.activeSelf;

        /// <summary>Cambia el texto (si es otro) y ajusta la placa. Vacío esconde el cartel.</summary>
        public void SetText(string text)
        {
            if (string.IsNullOrEmpty(text)) { SetVisible(false); return; }
            if (ReferenceEquals(text, shown) || text == shown) return;
            shown = text;
            label.SetText(text);
            label.ForceMeshUpdate();
            Bounds b = label.textBounds;
            Vector3 c = label.rectTransform.localPosition + b.center;
            plate.transform.localPosition = new Vector3(c.x, c.y, 0.003f); // detrás del texto (el texto mira hacia adelante)
            VrPanelStyle.SetSize(plate, new Vector2(Mathf.Max(b.size.x, 0.02f) + PadX * 2f, Mathf.Max(b.size.y, 0.012f) + PadY * 2f));
        }

        public void SetVisible(bool on)
        {
            if (Root != null && Root.gameObject.activeSelf != on) Root.gameObject.SetActive(on);
        }

        public void SetAlpha(float a)
        {
            if (Mathf.Abs(a - alpha) < 0.01f) return;
            alpha = a;
            label.alpha = a;
            VrPanelStyle.SetAlpha(plate, a);
        }

        /// <summary>Pone el cartel en <paramref name="position"/>, mirando a <paramref name="eye"/>, a la escala dada.</summary>
        public void Place(Vector3 position, Vector3 eye, Vector3 fallbackForward, float scale)
        {
            Vector3 look = position - eye;
            if (look.sqrMagnitude < 0.0001f) look = fallbackForward;
            Root.SetPositionAndRotation(position, Quaternion.LookRotation(look, Vector3.up));
            Root.localScale = new Vector3(scale, scale, scale);
        }

        public void Destroy()
        {
            if (Root != null) Object.Destroy(Root.gameObject);
        }
    }
}
