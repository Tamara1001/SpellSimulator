using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Core;

namespace SpellSimulator.Input.Tools
{
    /// <summary>
    /// Lapiz: agrega puntos al trazo actual con un estabilizador low-pass (suaviza el temblor de la mano en VR).
    /// </summary>
    public class PenTool : IDrawingTool
    {
        /// <summary>Distancia UV minima entre puntos guardados.</summary>
        public const float MinPointSpacing = 0.005f;

        // Mayor = sigue mas rapido a la mano (menos lag, mas temblor).
        private readonly float stabilizerSpeed;
        private readonly float widthMeters;
        /// <summary>Velocidad minima del estabilizador ahora (apoyando la punta en VR sube: sin retraso, como un lapiz real).</summary>
        public float MinSpeed { get; set; }
        private Stroke currentStroke;
        private Vector2 smoothedUV;

        /// <param name="widthMeters">Ancho de la tinta (0 = el del lienzo). Lapiz y pincel difieren en esto y en la tinta.</param>
        public PenTool(float stabilizerSpeed = 8f, float widthMeters = 0f)
        {
            this.stabilizerSpeed = stabilizerSpeed;
            this.widthMeters = widthMeters;
        }

        public void OnPointerDown(Vector2 uv, DrawingCanvas canvas)
        {
            currentStroke = new Stroke { Width = widthMeters };
            currentStroke.AddPoint(uv);
            canvas.Session.AddStroke(currentStroke);
            smoothedUV = uv;
            canvas.DrawAt(uv, true, widthMeters);
        }

        public void OnPointerDrag(Vector2 uv, DrawingCanvas canvas)
        {
            if (currentStroke == null) return;

            // Suavizado exponencial independiente del framerate.
            float t = 1f - Mathf.Exp(-Mathf.Max(stabilizerSpeed, MinSpeed) * Time.deltaTime);
            smoothedUV = Vector2.Lerp(smoothedUV, uv, t);

            Vector2 last = currentStroke.Points[currentStroke.Points.Count - 1];
            if (Vector2.Distance(last, smoothedUV) > MinPointSpacing)
            {
                currentStroke.AddPoint(smoothedUV);
                canvas.DrawAt(smoothedUV, false, widthMeters);
            }
        }

        public void OnPointerUp()
        {
            currentStroke = null;
        }
    }
}
