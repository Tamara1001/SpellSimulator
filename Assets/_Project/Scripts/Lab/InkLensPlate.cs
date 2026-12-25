using System.Text;
using TMPro;
using UnityEngine;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Placa de las lentes de tinta (lentes22) con el estilo de las etiquetas del laboratorio (<see cref="LabGazeTagPresenter"/>): borde
    /// dorado, cara oscura y texto crema TMP. Se crea una vez; despues solo cambia su texto, posicion y visibilidad (sin allocations).
    /// La placa (+Z) mira en contra del ojo: la cara oscura y el texto van hacia -Z, delante del borde.
    /// </summary>
    public sealed class InkLensPlate
    {
        public static readonly Color BorderColor = new Color(0.66f, 0.43f, 0.16f, 0.96f);
        public static readonly Color FaceColor = new Color(0.035f, 0.025f, 0.045f, 0.9f);
        public static readonly Color TextColor = new Color(1f, 0.91f, 0.72f);

        private readonly GameObject root;
        private readonly TextMeshPro label;

        public Transform Transform => root.transform;
        public bool Visible => root.activeSelf;

        /// <summary>
        /// Arma la placa bajo <paramref name="parent"/>. <paramref name="size"/> en metros; <paramref name="textSize"/> en tamano TMP
        /// (0,5 ≈ 5 cm por linea). Los materiales se comparten entre placas.
        /// </summary>
        public InkLensPlate(Transform parent, string name, Vector2 size, float textSize, TextAlignmentOptions alignment,
            Material border, Material face, float borderMeters = 0.012f)
        {
            root = new GameObject(name);
            root.transform.SetParent(parent, false);
            Quad("InkLensGoldBorder", root.transform, Vector3.zero, size, border);
            Quad("InkLensDarkFace", root.transform, new Vector3(0f, 0f, -0.002f), size - Vector2.one * (borderMeters * 2f), face);
            GameObject text = new GameObject("InkLensText");
            text.transform.SetParent(root.transform, false);
            text.transform.localPosition = new Vector3(0f, 0f, -0.006f);
            label = text.AddComponent<TextMeshPro>();
            label.alignment = alignment;
            label.fontSize = textSize;
            label.color = TextColor;
            label.richText = true;
            label.enableWordWrapping = true;
            label.overflowMode = TextOverflowModes.Truncate;
            label.rectTransform.sizeDelta = size - Vector2.one * (borderMeters * 4f);
            root.SetActive(false);
        }

        /// <summary>Materiales de borde y cara (crearlos una vez por presentador).</summary>
        public static Material NewMaterial(Color color)
        {
            Shader shader = Shader.Find("Sprites/Default");
            return new Material(shader) { color = color };
        }

        /// <summary>Escribe el texto y lo achica si no entra (con Truncate se perdían los últimos renglones). Solo al cambiar.</summary>
        public void SetText(StringBuilder text)
        {
            label.SetText(text);
            SpellSimulator.World.WorldTextFit.Fit(label);
        }

        public void Show(bool on)
        {
            if (root.activeSelf == on) return;
            root.SetActive(on);
            if (on) SpellSimulator.World.WorldTextFit.Fit(label); // el texto se escribe con la placa apagada: recién acá se puede medir
        }

        /// <summary>Ubica la placa en <paramref name="position"/> mirando al ojo.</summary>
        public void Place(Vector3 position, Vector3 eye)
        {
            root.transform.SetPositionAndRotation(position, LabGazeTags.FacingRotation(position, eye));
        }

        public void Destroy()
        {
            if (root != null) Object.Destroy(root);
        }

        private static void Quad(string name, Transform parent, Vector3 local, Vector2 size, Material material)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = local;
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            Collider collider = quad.GetComponent<Collider>();
            if (collider != null) Object.Destroy(collider);
            quad.GetComponent<Renderer>().sharedMaterial = material;
        }
    }
}
