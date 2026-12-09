using System;
using System.Collections.Generic;
using System.Threading;
using SpellSimulator.Core;

namespace SpellSimulator.Recognition
{
    /// <summary>
    /// Clasificador para la lectura del sello en segundo plano (opt-faseB-cpu, fase C). La lectura (SealReader) corre en un hilo
    /// de fondo y llama a <see cref="Classify"/> como a cualquier <see cref="IGlyphClassifier"/>: el relay rasteriza el batch en
    /// ese hilo, deja el pedido y espera. El hilo principal, una vez por cuadro, llama a <see cref="Pump"/>: sube la entrada y
    /// agenda la red (<see cref="GlyphClassifier.BeginInfer"/>) y, cuando las salidas llegaron, las baja sin bloquear
    /// (<see cref="GlyphClassifier.TryEndInfer"/>) y despierta al hilo de fondo con las predicciones. Asi el cuadro nunca espera
    /// a la GPU ni al resto de la lectura (agrupaciones, plantillas, compilador), que corre entero fuera del hilo principal.
    /// Un relay por lectura; si la lectura se cancela, el hilo de fondo deja de esperar enseguida.
    /// </summary>
    public sealed class AsyncGlyphRelay : IGlyphClassifier
    {
        private const int Idle = 0, Requested = 1, Inferring = 2;

        private readonly bool useRotationTta;
        private readonly CancellationToken token;
        private readonly SemaphoreSlim answered = new SemaphoreSlim(0, 1);

        // Los escribe el hilo de fondo antes de publicar el pedido (Volatile.Write de state) y los lee el principal despues.
        private float[] buffer = new float[0];
        private int count;
        private bool firstEmpty;
        // Los escribe el hilo principal antes de despertar al de fondo (Release hace de barrera).
        private GlyphPrediction[] result;
        private string error;

        private int state;
        private int ticket;

        public AsyncGlyphRelay(bool useRotationTta, CancellationToken token)
        {
            this.useRotationTta = useRotationTta;
            this.token = token;
        }

        /// <summary>Clasificaciones pedidas por la lectura (cada una cuesta al menos un cuadro de ida y vuelta).</summary>
        public int Requests { get; private set; }

        /// <summary>Entrada del ultimo batch (para la imagen de debug, como <see cref="GlyphClassifier.LastInput"/>).</summary>
        public float[] LastInput => buffer;

        /// <summary>El primer candidato del ultimo batch estaba vacio (la imagen de debug no se publica, como en el camino sincronico).</summary>
        public bool LastFirstEmpty => firstEmpty;

        /// <summary>Hay un pedido esperando al hilo principal (o una inferencia en curso).</summary>
        public bool IsWaiting => Volatile.Read(ref state) != Idle;

        /// <summary>Hilo de fondo: rasteriza, pide la inferencia al hilo principal y espera la respuesta.</summary>
        public GlyphPrediction[] Classify(IReadOnlyList<DrawingSession> candidates)
        {
            token.ThrowIfCancellationRequested();
            if (candidates == null || candidates.Count == 0) return new GlyphPrediction[0];

            int floats = GlyphClassifier.BatchFloats(candidates.Count, useRotationTta);
            if (buffer.Length < floats) buffer = new float[floats];
            GlyphClassifier.RasterizeBatch(candidates, useRotationTta, buffer);
            count = candidates.Count;
            firstEmpty = candidates[0] == null || candidates[0].IsEmpty;
            result = null;
            error = null;
            Requests++;
            Volatile.Write(ref state, Requested);

            answered.Wait(token);
            GlyphPrediction[] predictions = result;
            if (predictions == null) throw new InvalidOperationException("[Reconocimiento] inferencia sin respuesta: " + (error ?? "?"));
            return predictions;
        }

        /// <summary>
        /// Hilo principal, una vez por cuadro (o mas): avanza el pedido pendiente. Devuelve true en el llamado que entrega las
        /// predicciones al hilo de fondo.
        /// </summary>
        public bool Pump(GlyphClassifier classifier)
        {
            int current = Volatile.Read(ref state);
            if (current == Idle || classifier == null) return false;
            if (token.IsCancellationRequested)
            {
                // Nadie espera ya la respuesta; la inferencia que haya quedado la descarta el clasificador en su proximo uso.
                Volatile.Write(ref state, Idle);
                return false;
            }

            if (current == Requested)
            {
                ticket = classifier.BeginInfer(buffer, count);
                if (ticket == 0)
                {
                    Answer(null, "no se pudo agendar la red");
                    return false;
                }
                Volatile.Write(ref state, Inferring);
            }

            if (!classifier.TryEndInfer(ticket, out GlyphPrediction[] predictions)) return false;
            Answer(predictions, predictions == null ? "la inferencia se descarto" : null);
            return predictions != null;
        }

        private void Answer(GlyphPrediction[] predictions, string why)
        {
            result = predictions;
            error = why;
            Volatile.Write(ref state, Idle);
            answered.Release();
        }
    }
}
