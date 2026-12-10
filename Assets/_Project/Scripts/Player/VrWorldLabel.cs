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
        private static readonly Vector2 MinPlate = new Vector2(0.02f + PadX * 2f, 0.012f + PadY * 2f);

        public readonly Transform Root;
        private readonly TextMeshPro label;
        private readonly SpriteRenderer plate;
        private readonly Vector2 pivot;
        private string shown;
        private float alpha = -1f;
        private bool measuredHidden;
        private Rect plateRect;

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
            this.pivot = pivot;
            label.rectTransform.pivot = pivot;
            label.rectTransform.sizeDelta = new Vector2(0.5f, 0.05f);

            plate = VrPanelStyle.CreatePlate(Root, "Plate");
            root.SetActive(false);
        }

        public bool Visible => Root != null && Root.gameObject.activeSelf;
        /// <summary>Tamaño del fondo en el espacio del cartel (harness, paneles24).</summary>
        public Vector2 PlateSize => plateRect.size;
        /// <summary>Tamaño preferido del texto actual según TMP (harness, paneles24).</summary>
        public Vector2 TextSize => shown == null ? Vector2.zero : label.GetPreferredValues(shown);

        /// <summary>Cambia el texto (si es otro) y ajusta la placa. Vacío esconde el cartel.</summary>
        public void SetText(string text)
        {
            if (string.IsNullOrEmpty(text)) { SetVisible(false); return; }
            if (ReferenceEquals(text, shown) || text == shown) return;
            shown = text;
            label.SetText(text);
            Measure();
        }

        /// <summary>
        /// Mide el fondo con el texto ya armado (paneles24): el tamaño preferido de TMP (vale aunque el cartel esté oculto) y, si está
        /// visible, también los límites de la malla tras <c>ForceMeshUpdate</c>. Antes salía solo de <c>textBounds</c>, que con el cartel
        /// oculto (la primera vez que se le pone texto lo está) venía vacío o del texto anterior: el fondo quedaba corto. Si se midió
        /// oculto, se vuelve a medir al mostrarlo.
        /// </summary>
        private void Measure()
        {
            Vector2 preferred = label.GetPreferredValues(shown);
            // El rectángulo del texto pasa a ser justo el del texto: así el pivote dice de verdad dónde queda.
            label.rectTransform.sizeDelta = new Vector2(preferred.x + 0.001f, preferred.y + 0.001f);
            bool live = Root.gameObject.activeInHierarchy;
            // avisos28: la malla se arma también con el cartel oculto (ignoreActiveState + reparseo), así el fondo toma el tamaño real del
            // texto desde el primer cuadro y no queda el cuadradito por defecto del sprite hasta que se muestre.
            label.ForceMeshUpdate(true, true);
            Bounds b = label.textBounds;
            Vector3 c = label.rectTransform.localPosition + b.center;
            Vector2 bc = new Vector2(c.x, c.y), bs = new Vector2(b.size.x, b.size.y);
            measuredHidden = !live;
            plateRect = TooltipLayoutMath.ContainText(pivot, preferred, true, bc, bs, new Vector2(PadX, PadY), MinPlate);
            plate.transform.localPosition = new Vector3(plateRect.center.x, plateRect.center.y, 0.003f); // detrás del texto
            VrPanelStyle.SetSize(plate, plateRect.size);
        }

        public void SetVisible(bool on)
        {
            if (Root == null) return;
            if (Root.gameObject.activeSelf != on) Root.gameObject.SetActive(on);
            if (on && measuredHidden && shown != null) Measure();
        }

        /// <summary>
        /// Orden de dibujo (paneles24): fondo en 2·prioridad y texto en 2·prioridad+1, así el texto de un cartel de atrás nunca se
        /// dibuja encima del fondo de otro de adelante. Las tarjetas de la muñeca y la palma (VrCard, cola 4001) van siempre encima.
        /// </summary>
        public void SetDrawOrder(int priority)
        {
            plate.sortingOrder = priority * 2;
            label.sortingOrder = priority * 2 + 1;
        }

        /// <summary>Rectángulo del fondo en el plano de la vista a 1 m de <paramref name="head"/> y su profundidad; false si queda detrás.</summary>
        public bool TryViewRect(Transform head, out Rect view, out float depth)
        {
            view = default;
            depth = head.InverseTransformPoint(Root.position).z;
            float xMin = float.PositiveInfinity, yMin = float.PositiveInfinity, xMax = float.NegativeInfinity, yMax = float.NegativeInfinity;
            for (int i = 0; i < 4; i++)
            {
                Vector3 local = new Vector3(plateRect.center.x + ((i & 1) == 0 ? -0.5f : 0.5f) * plateRect.width,
                    plateRect.center.y + ((i & 2) == 0 ? -0.5f : 0.5f) * plateRect.height, 0f);
                Vector3 world = Root.TransformPoint(local);
                if (!TooltipLayoutMath.ToView(head.InverseTransformPoint(world), out Vector2 v)) return false;
                xMin = Mathf.Min(xMin, v.x); xMax = Mathf.Max(xMax, v.x);
                yMin = Mathf.Min(yMin, v.y); yMax = Mathf.Max(yMax, v.y);
            }
            view = Rect.MinMaxRect(xMin, yMin, xMax, yMax);
            return true;
        }

        /// <summary>Corre el cartel un poco en el mundo (para no pisar otro).</summary>
        public void Nudge(Vector3 offset) => Root.position += offset;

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
