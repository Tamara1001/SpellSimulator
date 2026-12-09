using UnityEditor;
using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// iconos23 (Tamara): ícono del set InfoIcons a la izquierda de un cartel del mundo, sobre un recuadro de pergamino; el texto queda a la
    /// derecha. El ícono sale de <see cref="SignIconMath"/> por el nombre del cartel y en el juego lo cambia <see cref="SignIcon"/> según el
    /// dispositivo. Con flecha (saltar / agacharse) se arma también una flecha dorada que solo se ve con mandos.
    /// </summary>
    internal static class SignIcons
    {
        private static readonly Color Back = new Color(0.91f, 0.84f, 0.68f), Gold = new Color(0.86f, 0.66f, 0.25f);
        private const float Margin = 0.05f, Gap = 0.04f;

        /// <summary>
        /// Pone el ícono del cartel <paramref name="board"/> (su nombre decide cuál). El tablero mide <paramref name="width"/> x
        /// <paramref name="height"/>, centrado en <paramref name="center"/> (local) y con la cara del texto en z = <paramref name="faceZ"/>
        /// (negativa: se lee desde -Z). Devuelve el ancho que ocupa a la izquierda (0 si el cartel no lleva ícono), para correr el texto.
        /// </summary>
        internal static float Add(GameObject board, Material material, Vector3 center, float width, float height, float faceZ)
        {
            if (!SignIconMath.TryGet(board.name, out var set)) return 0f;
            var icons = AssetDatabase.LoadAssetAtPath<TMPro.TMP_SpriteAsset>(InfoIconsBuilder.SpriteAssetPath);
            if (icons == null) return 0f; // sin atlas (InfoIconsBuilder no corrió): el cartel queda como antes
            float size = SignIconMath.IconSize(width, height, set.Big);
            if (size < 0.1f) return 0f;
            float x = center.x - width * 0.5f + Margin + size * 0.5f;

            var bb = new LowPolyMesh();
            bb.Box(Matrix4x4.identity, new Vector3(size, size, 0.004f), Back);
            var back = MapBuilder.Place("IconBack", board.transform, MapBuilder.SaveMesh(bb.Build($"SignIcon_Back_{Cm(size)}")), material,
                Vector3.zero, Quaternion.identity);
            back.transform.localPosition = new Vector3(x, center.y, faceZ - 0.002f);
            back.transform.localRotation = Quaternion.identity;
            back.isStatic = board.isStatic;

            var labelGo = new GameObject("Icon");
            labelGo.transform.SetParent(board.transform, false);
            labelGo.transform.localPosition = new Vector3(x, center.y, faceZ - 0.006f);
            var label = labelGo.AddComponent<TMPro.TextMeshPro>();
            label.spriteAsset = icons;
            label.rectTransform.sizeDelta = new Vector2(size * 0.92f, size * 0.92f);
            label.alignment = TMPro.TextAlignmentOptions.Center;
            label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMin = 0.1f;
            label.fontSizeMax = 20f;
            label.color = Color.white; // el sprite no se tiñe

            float used = Margin + size + Gap;
            GameObject arrow = null;
            if (set.Arrow != SignArrow.None)
            {
                float w = size * 0.32f;
                arrow = Arrow(board, material, set.Arrow == SignArrow.Up, new Vector3(x + size * 0.5f + Gap + w * 0.5f, center.y, faceZ - 0.004f), w, size * 0.8f);
                used += w + Gap;
            }
            board.AddComponent<SignIcon>().Setup(label, arrow, set);
            return used;
        }

        /// <summary>Flecha dorada (palo y punta) de <paramref name="w"/> x <paramref name="h"/>, apuntando arriba o abajo.</summary>
        private static GameObject Arrow(GameObject board, Material material, bool up, Vector3 at, float w, float h)
        {
            var b = new LowPolyMesh();
            float t = w * 0.28f, head = w * 0.75f;
            b.Box(Matrix4x4.identity, new Vector3(t, h - t, 0.004f), Gold);
            Vector3 tip = new Vector3(0f, (up ? 1f : -1f) * (h * 0.5f - t * 0.5f), 0f);
            Vector3 back = up ? Vector3.down : Vector3.up;
            for (int side = -1; side <= 1; side += 2)
            {
                // Cada brazo de la punta sale de la punta hacia atrás, abierto 40 grados.
                Quaternion r = Quaternion.Euler(0f, 0f, side * 40f);
                b.Box(Matrix4x4.TRS(tip + r * back * (head * 0.5f), r, Vector3.one), new Vector3(t, head, 0.004f), Gold);
            }
            var go = MapBuilder.Place(up ? "IconArrowUp" : "IconArrowDown", board.transform,
                MapBuilder.SaveMesh(b.Build($"SignIcon_Arrow{(up ? "Up" : "Down")}_{Cm(w)}x{Cm(h)}")), material, Vector3.zero, Quaternion.identity);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.identity;
            go.isStatic = false; // se prende y apaga según el dispositivo
            return go;
        }

        private static int Cm(float meters) => Mathf.RoundToInt(meters * 100f);
    }
}
