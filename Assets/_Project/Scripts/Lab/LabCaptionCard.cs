using SpellSimulator.Rendering;
using SpellSimulator.World;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Tarjeta de la leyenda de LANZAR («Lanza el sello armado»…). Antes la leyenda flotaba sin tarjeta propia delante de la plaquita de 12 cm
    /// del mueble: con 19 a 20 cm de texto se salía por los dos lados y pisaba el marco del pergamino. Ahora tiene su tarjeta crema con
    /// marco, detrás del botón, y el texto parte en dos renglones. La arma <see cref="LabLaunchCue"/> al despertar (no hace falta regenerar
    /// el mapa); MapLab usa la misma <see cref="Place"/>. Medidas en metros, en el marco local de LabLaunch.
    /// </summary>
    public static class LabCaptionCard
    {
        public const float Width = 0.16f, Height = 0.056f, Depth = 0.008f, Frame = 0.005f, FontSize = 0.16f;
        /// <summary>Texto por delante del centro de la tarjeta: 6 mm de la cara crema (sin parpadeo).</summary>
        private const float TextForward = 0.0115f;
        /// <summary>Altura de la tapa de la mesa y medidas de las patitas.</summary>
        private const float TableY = -0.087f, LegTop = -0.004f, LegSize = 0.01f, LegX = 0.055f, LegZ = 0.14f;
        public const string CardName = "CaptionCard";

        /// <summary>Centro de la tarjeta: entre el marco del pergamino y el borde de la mesa, por encima y detrás del botón.</summary>
        public static readonly Vector3 Center = new Vector3(0.005f, 0.001f, 0.13f);
        /// <summary>Inclinada 45° hacia quien está parado frente al banco.</summary>
        private static readonly Quaternion Tilt = Quaternion.Euler(45f, 0f, 0f);
        private static readonly Color Cream = new Color(0.96f, 0.9f, 0.76f), Wood = new Color(0.45f, 0.29f, 0.17f);
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        /// <summary>Lugar para el texto: el interior del marco menos el margen de los costados.</summary>
        public static Vector2 TextBox => new Vector2((Width - Frame * 2f) * (1f - TextFitMath.Margin), Height - Frame * 2f);

        /// <summary>Pone la leyenda sobre la tarjeta: lugar, inclinación, letra y dos renglones.</summary>
        public static void Place(TMP_Text caption)
        {
            if (caption == null) return;
            RectTransform rect = caption.rectTransform;
            rect.sizeDelta = TextBox;
            rect.localRotation = Tilt;
            rect.anchoredPosition3D = Center + Tilt * new Vector3(0f, 0f, -TextForward);
            caption.fontSize = FontSize;
            caption.textWrappingMode = TextWrappingModes.Normal;
            caption.alignment = TextAlignmentOptions.Center;
        }

        /// <summary>Acomoda la leyenda y le arma la tarjeta (una sola vez).</summary>
        public static void Build(TMP_Text caption)
        {
            if (caption == null) return;
            Place(caption);
            Transform launch = caption.transform.parent;
            if (launch == null || launch.Find(CardName) != null) return;
            var card = new GameObject(CardName);
            card.layer = launch.gameObject.layer;
            card.transform.SetParent(launch, false);
            Piece(card.transform, "Frame", Center, Tilt, new Vector3(Width, Height, Depth), Wood);
            Piece(card.transform, "Face", Center + Tilt * new Vector3(0f, 0f, -0.0015f), Tilt, new Vector3(Width - Frame * 2f, Height - Frame * 2f, Depth), Cream);
            for (int side = -1; side <= 1; side += 2)
                Piece(card.transform, "Leg", new Vector3(Center.x + side * LegX, (TableY + LegTop) * 0.5f, LegZ), Quaternion.identity,
                    new Vector3(LegSize, LegTop - TableY, LegSize), Wood);
        }

        private static void Piece(Transform parent, string name, Vector3 local, Quaternion rotation, Vector3 size, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = parent.gameObject.layer;
            var collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false; // Destroy recién actúa al final del cuadro
                Object.Destroy(collider);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localRotation = rotation;
            go.transform.localScale = size;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = RuntimeMaterials.SharedLit;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            renderer.SetPropertyBlock(block);
        }
    }
}
