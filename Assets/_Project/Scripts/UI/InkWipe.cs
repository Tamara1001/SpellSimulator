using UnityEngine;
using UnityEngine.UIElements;

namespace SpellSimulator.UI
{
    /// <summary>
    /// Mancha de tinta a pantalla completa (plan estetico 7): manchas de borde ondulado que crecen desde la columna de botones
    /// hasta tapar todo (<see cref="MenuFxMath.InkBlobs"/>) y despues se retiran. Se dibuja con Painter2D (sin texturas) y solo
    /// se repinta cuando cambia <see cref="Progress"/>, es decir, durante la transicion.
    /// </summary>
    public sealed class InkWipe : VisualElement
    {
        /// <summary>Tinta oscura violacea, la misma familia que la sombra del menu.</summary>
        public static readonly Color InkColor = new Color(0.07f, 0.045f, 0.1f, 1f);

        private float progress;

        public InkWipe()
        {
            name = "ink-wipe";
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = 0f;
            style.top = 0f;
            style.right = 0f;
            style.bottom = 0f;
            style.display = DisplayStyle.None;
            generateVisualContent += Draw;
        }

        /// <summary>0 nada, 1 pantalla tapada.</summary>
        public float Progress
        {
            get => progress;
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Approximately(progress, value)) return;
                progress = value;
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext mgc)
        {
            if (progress <= 0f) return;
            Rect r = contentRect;
            float w = r.width, h = r.height;
            if (w <= 0f || h <= 0f) return;
            float diag = Mathf.Sqrt(w * w + h * h);
            Painter2D p = mgc.painter2D;
            p.fillColor = InkColor;
            Vector4[] blobs = MenuFxMath.InkBlobs;
            float step = 2f * Mathf.PI / MenuFxMath.InkSides;
            for (int i = 0; i < blobs.Length; i++)
            {
                float radius = MenuFxMath.InkRadius(progress, blobs[i]) * diag;
                if (radius < 1f) continue;
                var c = new Vector2(blobs[i].x * w, blobs[i].y * h);
                float phase = MenuFxMath.InkPhase(i);
                p.BeginPath();
                for (int k = 0; k < MenuFxMath.InkSides; k++)
                {
                    float a = k * step;
                    float rr = radius * MenuFxMath.InkWobble(a, phase);
                    var pt = new Vector2(c.x + Mathf.Cos(a) * rr, c.y + Mathf.Sin(a) * rr);
                    if (k == 0) p.MoveTo(pt); else p.LineTo(pt);
                }
                p.ClosePath();
                p.Fill();
            }
        }
    }
}
