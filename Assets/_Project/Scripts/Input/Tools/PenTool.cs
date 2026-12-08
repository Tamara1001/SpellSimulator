using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Core;

namespace SpellSimulator.Input.Tools
{
    /// <summary>
    /// Lapiz: agrega puntos al trazo actual con un estabilizador low-pass (suaviza el temblor de la mano en VR).
    /// Con <see cref="MouseSmoothing"/> (mouse en PC) usa <see cref="MouseStrokeSmoother"/>: filtro One Euro y curva, y lo que
    /// se dibuja es exactamente lo que se guarda en el trazo.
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
        private readonly MouseStrokeSmoother curve;
        private readonly List<Vector2> curvePoints = new List<Vector2>(64);
        private DrawingCanvas currentCanvas;

        /// <param name="widthMeters">Ancho de la tinta (0 = el del lienzo). Lapiz y pincel difieren en esto y en la tinta.</param>
        /// <param name="mouseSmoothing">Solo para el mouse de PC: suaviza con filtro y curva en vez del estabilizador.</param>
        public PenTool(float stabilizerSpeed = 8f, float widthMeters = 0f, MouseSmoothing? mouseSmoothing = null)
        {
            this.stabilizerSpeed = stabilizerSpeed;
            this.widthMeters = widthMeters;
            if (mouseSmoothing.HasValue) curve = new MouseStrokeSmoother(mouseSmoothing.Value);
        }

        public void OnPointerDown(Vector2 uv, DrawingCanvas canvas)
        {
            currentStroke = new Stroke { Width = widthMeters };
            currentStroke.AddPoint(uv);
            canvas.Session.AddStroke(currentStroke);
            smoothedUV = uv;
            currentCanvas = canvas;
            curve?.Begin(uv);
            canvas.DrawAt(uv, true, widthMeters);
        }

        public void OnPointerDrag(Vector2 uv, DrawingCanvas canvas)
        {
            if (currentStroke == null) return;
            if (curve != null)
            {
                curvePoints.Clear();
                curve.Add(uv, Time.deltaTime, curvePoints);
                AppendCurve(canvas);
                return;
            }

            // Suavizado exponencial independiente del framerate.
            float t = 1f - Mathf.Exp(-Mathf.Max(stabilizerSpeed, MinSpeed) * Time.deltaTime);
            smoothedUV = Vector2.Lerp(smoothedUV, uv, t);

            Vector2 last = currentStroke.Points[currentStroke.Points.Count - 1];
            if (Vector2.Distance(last, smoothedUV) > MinPointSpacing)
            {
                currentStroke.AddPoint(smoothedUV);
                // Desde el punto anterior DE ESTE trazo: otro jugador puede estar pintando en el mismo lienzo (red).
                canvas.DrawSegment(last, smoothedUV, widthMeters);
            }
        }

        public void OnPointerUp()
        {
            if (curve != null && currentStroke != null && currentCanvas != null)
            {
                curvePoints.Clear();
                curve.End(curvePoints);
                AppendCurve(currentCanvas);
            }
            currentStroke = null;
            currentCanvas = null;
        }

        private void AppendCurve(DrawingCanvas canvas)
        {
            for (int i = 0; i < curvePoints.Count; i++)
            {
                Vector2 last = currentStroke.Points[currentStroke.Points.Count - 1];
                currentStroke.AddPoint(curvePoints[i]);
                canvas.DrawSegment(last, curvePoints[i], widthMeters);
            }
        }
    }
}
