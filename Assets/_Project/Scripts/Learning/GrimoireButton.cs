using System;
using TMPro;
using UnityEngine;
using SpellSimulator.Rendering;
using SpellSimulator.Interfaces;
using SpellSimulator.Lab;
using SpellSimulator.Player;

namespace SpellSimulator.Learning
{
    /// <summary>
    /// Boton del grimorio: una placa de cuero con marco dorado y su rotulo. Se aprieta apuntando y haciendo clic
    /// (<see cref="PressWithClick"/>). El grimorio lo toma de un pool fijo y lo reubica al cambiar de pantalla
    /// (<see cref="Layout"/>); nunca se crea ni se destruye durante el juego.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class GrimoireButton : MonoBehaviour, IPressable
    {
        /// <summary>Grosor de la placa y ancho del marco dorado (m).</summary>
        private const float Depth = 0.005f, Border = 0.0026f;

        private static readonly Color LabelColor = new Color(0.97f, 0.91f, 0.76f);
        private static readonly Color LabelHover = new Color(1f, 0.84f, 0.42f);

        private string prompt;
        private Action action;
        private BoxCollider box;
        private Transform frame, plate;
        private Renderer plateRenderer;
        private TextMeshPro label;
        private Material normal, hover;
        private Material swatchMaterial;
        private MaterialPropertyBlock swatchBlock;
        private Color swatchColor;
        private bool selectedSwatch;

        public bool Hovered { get; private set; }

        // ui25-vr C4: en VR también se aprieta tocándolo con la yema (manos) o con la punta del mando, como los botones del laboratorio
        // (LabPokeTips / LabPokeMath). Antes la hoja «Este libro» lo decía y no andaba.
        private const float HapticAmplitude = 0.45f, HapticSeconds = 0.04f, NearRange = 0.08f;
        private readonly LabPokeState[] poke = new LabPokeState[2];
        private float width, height;

        /// <summary>Crea marco, placa y rotulo (una sola vez, al construir el libro).</summary>
        public void Build(Material gold, Material leather, Material leatherHover)
        {
            normal = leather;
            hover = leatherHover != null ? leatherHover : leather;
            box = GetComponent<BoxCollider>();
            box.isTrigger = true;
            frame = Piece("Marco", gold);
            plate = Piece("Placa", leather);
            plateRenderer = plate.GetComponent<Renderer>();
            label = GrimoireTexts.MakeText("Rotulo", transform, new Vector2(0.1f, 0.03f), 0.08f, TextAlignmentOptions.Center, LabelColor);
            label.characterSpacing = 2f;
            label.overflowMode = TextOverflowModes.Overflow;
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private Transform Piece(string name, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(transform, false);
            DestroyImmediate(go.GetComponent<Collider>());
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = material != null ? material : RuntimeMaterials.SharedLit; // sin material propio: el por defecto de CreatePrimitive sale magenta en Quest (KI-178)
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>Tamano (m), rotulo y accion. Solo al cambiar de pantalla.</summary>
        public void Layout(float width, float height, string text, float fontSize, Action onPress)
        {
            prompt = text;
            action = onPress;
            this.width = width;
            this.height = height;
            poke[0] = poke[1] = default;
            selectedSwatch = false;
            if (swatchMaterial != null)
            {
                swatchMaterial = null;
                plateRenderer.SetPropertyBlock(null);
            }
            box.size = new Vector3(width, height, Depth + 0.002f);
            box.center = new Vector3(0f, 0f, -Depth * 0.5f);
            frame.localScale = new Vector3(width, height, Depth * 0.6f);
            frame.localPosition = new Vector3(0f, 0f, -Depth * 0.3f);
            plate.localScale = new Vector3(width - 2f * Border, height - 2f * Border, Depth);
            plate.localPosition = new Vector3(0f, 0f, -Depth * 0.5f - 0.0006f);
            label.rectTransform.sizeDelta = new Vector2(width - 2f * Border - 0.006f, height);
            label.transform.localPosition = new Vector3(0f, -height * 0.04f, -Depth - 0.0014f);
            label.enableAutoSizing = true;
            label.fontSizeMax = fontSize;
            label.fontSizeMin = fontSize * 0.55f;
            label.text = text;
            SetHovered(false);
        }

        internal void SetSwatch(Material material, Color color, bool selected)
        {
            swatchMaterial = material;
            swatchColor = color;
            selectedSwatch = selected;
            label.text = selected ? "+" : "";
            SetHovered(false);
        }

        /// <summary>Resalta la placa mientras se la apunta (cambia solo cuando cambia el estado).</summary>
        public void SetHovered(bool on)
        {
            Hovered = on;
            if (plateRenderer == null) return;
            plateRenderer.sharedMaterial = swatchMaterial != null ? swatchMaterial : on ? hover : normal;
            if (swatchMaterial != null)
            {
                swatchBlock ??= new MaterialPropertyBlock();
                swatchBlock.SetColor("_BaseColor", on ? Color.Lerp(swatchColor, Color.white, 0.25f) : swatchColor);
                plateRenderer.SetPropertyBlock(swatchBlock);
            }
            if (label != null)
                label.color = selectedSwatch && swatchColor.grayscale > 0.55f ? Color.black : on ? LabelHover : LabelColor;
        }

        public bool PressWithClick => true;

        public string GetPressPrompt() => prompt ?? "";

        internal void SetPrompt(string text) => prompt = text;

        public void Press() => action?.Invoke();

        private void Update()
        {
            if (!PlatformDetector.IsVR || action == null) return;
            int n = LabPokeTips.Count;
            Vector2 half = new Vector2(width * 0.5f, height * 0.5f);
            float reach = Mathf.Max(half.x, half.y) + NearRange;
            Vector3 center = transform.position;
            for (int i = 0; i < poke.Length; i++)
            {
                if (i >= n) { poke[i] = default; continue; }
                Vector3 tip = LabPokeTips.Tip(i);
                if ((tip - center).sqrMagnitude > reach * reach) { poke[i].Armed = false; poke[i].Down = false; continue; }
                if (LabPokeMath.Step(ref poke[i], GrimoireButtonPokeMath.ToPokeSpace(transform.InverseTransformPoint(tip), Depth), half, Time.unscaledTime))
                {
                    Haptics.Pulse(LabPokeTips.IsRight(i) ? HandType.Right : HandType.Left, HapticAmplitude, HapticSeconds);
                    Press();
                }
            }
        }
    }
}
