using System;
using System.Diagnostics;
using SpellSimulator.Core;
using SpellSimulator.Glyphs;
using SpellSimulator.Recognition;
using UnityEngine;

namespace SpellSimulator.Casting
{
    /// <summary>Lo que devuelve una lectura hecha por <see cref="SealReadJob.Run"/>.</summary>
    public sealed class SealReadResult
    {
        /// <summary>Sello compuesto (no null) o, si es null, sello simple en <see cref="Reading"/>.</summary>
        public NestedReading Nested;
        public SealReading Reading;
        public float Boost = 1f;
        public Vector2 Pivot;
        /// <summary>Milisegundos de trabajo en el hilo de fondo (sin contar la espera de la red).</summary>
        public double Milliseconds;
    }

    /// <summary>
    /// La lectura completa de un sello, la misma que hace <see cref="SpellCaster"/> al empezar la carga: primero como sello
    /// compuesto (<see cref="NestedSealReader"/>) y, si no lo es, como sello simple (limpieza con la amplificacion de los dibujos
    /// chicos + <see cref="SealReader"/>). Logica pura: no toca Unity (salvo tipos de valor como Vector2), asi que puede correr en un
    /// hilo de fondo (opt-faseB-cpu, fase C). Todo lo que depende del hilo principal (hora, opciones de reconocimiento, diccionario)
    /// llega ya resuelto.
    /// </summary>
    public static class SealReadJob
    {
        /// <summary>Extension (espacio isotropico) bajo la cual un dibujo se considera chico y se agranda para leerlo.</summary>
        public const float SmallDrawingExtent = 0.3f;
        public const float BoostedExtent = 0.42f;
        public const float MaxBoost = 8f;

        /// <param name="scaled">Copia de los trazos del lienzo ya pasada al espacio isotropico (<c>session.Scaled(iso)</c>). Se modifica.</param>
        public static SealReadResult Run(DrawingSession scaled, float tolerance, int splineResolution, IGlyphClassifier classifier,
            GlyphDictionary dictionary, float time, RecognitionOptions options)
        {
            if (scaled == null) throw new ArgumentNullException(nameof(scaled));
            var watch = Stopwatch.StartNew();
            var result = new SealReadResult();
            // El compuesto lee la copia sin tocarla (arma sub-sesiones nuevas); solo si no lo es, la limpieza la agranda en el lugar.
            if (!NestedSealReader.TryRead(scaled, tolerance, splineResolution, classifier, dictionary, time, out result.Nested, options))
            {
                result.Nested = null;
                DrawingSession cleaned = CleanScaled(scaled, tolerance, splineResolution, out result.Boost, out result.Pivot);
                result.Reading = SealReader.Read(cleaned, classifier, dictionary, time, options);
            }
            result.Milliseconds = watch.Elapsed.TotalMilliseconds;
            return result;
        }

        /// <summary>
        /// Limpia trazos ya isotropicos. Un dibujo chico (extension &lt; <see cref="SmallDrawingExtent"/>) se agranda alrededor de su
        /// centro hasta <see cref="BoostedExtent"/> (tope <see cref="MaxBoost"/>) antes de limpiarlo: <paramref name="scaled"/> se
        /// modifica en el lugar.
        /// </summary>
        public static DrawingSession CleanScaled(DrawingSession scaled, float tolerance, int splineResolution, out float boost, out Vector2 pivot)
        {
            boost = 1f;
            pivot = Vector2.zero;
            if (scaled.GetBounds(out Vector2 min, out Vector2 max))
            {
                float extent = Mathf.Max(max.x - min.x, max.y - min.y);
                if (extent > 1e-4f && extent < SmallDrawingExtent)
                {
                    boost = Mathf.Min(BoostedExtent / extent, MaxBoost);
                    pivot = (min + max) * 0.5f;
                    foreach (var stroke in scaled.Strokes)
                        for (int i = 0; i < stroke.Points.Count; i++)
                            stroke.Points[i] = pivot + (stroke.Points[i] - pivot) * boost;
                }
            }
            return StrokeCleaner.CleanSession(scaled, tolerance, splineResolution);
        }
    }
}
