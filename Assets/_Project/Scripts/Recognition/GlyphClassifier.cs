using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.InferenceEngine;
using SpellSimulator.Core;

namespace SpellSimulator.Recognition
{
    /// <summary>
    /// Reconocedor sin MonoBehaviour: rasteriza todos los candidatos x rotaciones TTA en un batch, infiere con
    /// Unity Inference Engine, aplica softmax y promedia. Lee tambien la cabeza de pose (angulo) y, si se calibro,
    /// devuelve la rotacion de cada glifo respecto de su plantilla. Lo usan SentisGlyphClassifier y los tests.
    /// </summary>
    public sealed class GlyphClassifier : IGlyphClassifier, IDisposable
    {
        private const string LogitsOutput = "class_logits";
        private const string AngleOutput = "angle";

        /// <summary>Candidatos para los que se reserva la entrada al crear el clasificador (crece si una lectura pide mas).</summary>
        public const int InitialCandidateCapacity = 8;
        /// <summary>De a cuantos candidatos crece la reserva, para no rearmarla por uno.</summary>
        public const int CandidateCapacityStep = 4;

        private static readonly float[] NoTtaRotations = { 0f };

        private readonly bool useRotationTta;
        private readonly BackendType backend;
        private Worker worker;
        // Entrada reutilizada (A3, auditoria de CPU 2026-12-08): el buffer, la copia nativa y el tensor se crean con la capacidad
        // maxima vista y solo crecen; cada Classify rasteriza, copia lo que usa y le cambia la forma al tensor. Antes eran 1-2 MB
        // nuevos por llamada (el buffer se rehacia con cada tamano de batch y el tensor copiaba el array entero).
        private float[] inputBuffer = new float[0];
        private NativeArray<float> inputStaging;
        private Tensor<float> inputTensor;
        private int capacityImages;

        // Calibracion de pose: direccion de equivarianza del modelo y angulo de cada clase en su pose de plantilla.
        private int poseSign;
        private float[] canonicalAngles;

        /// <summary>Entrada del ultimo batch (para la imagen de debug). El primer tensor es el primer candidato a 0 grados.</summary>
        public float[] LastInput => inputBuffer;

        public bool IsPoseCalibrated => canonicalAngles != null;

        public GlyphClassifier(ModelAsset model, BackendType backend, bool useRotationTta)
        {
            this.useRotationTta = useRotationTta;
            this.backend = backend;
            worker = new Worker(ModelLoader.Load(model), backend);
            EnsureCapacity(InitialCandidateCapacity * RotationCount);
        }

        private int RotationCount => useRotationTta ? ClassificationMath.TtaRotationsDeg.Length : 1;

        /// <summary>Imagenes que entran en la entrada reservada sin rearmarla (para tests y diagnostico).</summary>
        public int CapacityImages => capacityImages;

        /// <summary>Cuantas imagenes reservar para un batch: el pedido redondeado hacia arriba a pasos de candidatos.</summary>
        public static int CapacityFor(int images, int rotations)
        {
            int step = Math.Max(1, CandidateCapacityStep * rotations);
            return (images + step - 1) / step * step;
        }

        /// <summary>
        /// Deja la entrada (buffer, copia nativa y tensor) con lugar para <paramref name="images"/> imagenes. Solo crece.
        /// El tensor se fija al backend con la forma maxima: si lo fijara Schedule con un batch chico, el dato en la GPU
        /// mediria ese batch y un Reshape mas grande despues fallaria.
        /// </summary>
        private void EnsureCapacity(int images)
        {
            if (images <= capacityImages) return;
            capacityImages = CapacityFor(images, RotationCount);
            int floats = capacityImages * TensorRasterizer.PixelCount;

            inputTensor?.Dispose();
            if (inputStaging.IsCreated) inputStaging.Dispose();
            inputBuffer = new float[floats];
            inputStaging = new NativeArray<float>(floats, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            inputTensor = new Tensor<float>(new TensorShape(capacityImages, 1, TensorRasterizer.Size, TensorRasterizer.Size), clearOnInit: false);
            if (backend == BackendType.GPUCompute) ComputeTensorData.Pin(inputTensor);
        }

        public GlyphPrediction[] Classify(IReadOnlyList<DrawingSession> candidates)
        {
            var predictions = Run(candidates, out float[][] poseOutputs, out float[] rotations);
            if (canonicalAngles == null || rotations.Length < 2) return predictions;

            for (int c = 0; c < predictions.Length; c++)
            {
                float canonical = canonicalAngles[predictions[c].BestIndex];
                if (float.IsNaN(canonical)) continue;
                float pose = PoseMath.Aggregate(poseOutputs[c], rotations, poseSign);
                // Con la equivarianza calibrada: salida = canonica + sign * rotacion real.
                predictions[c].RotationDeg = PoseMath.Normalize(poseSign * PoseMath.SignedDelta(canonical, pose));
            }
            return predictions;
        }

        /// <summary>
        /// Calibra la pose una vez: infiere la plantilla de cada clase en su pose canonica (con TTA), vota la direccion
        /// de equivarianza del modelo y guarda el angulo canonico por clase (ensureCanonicalAngles de la referencia).
        /// </summary>
        /// <param name="templates">Indice de clase -> trazos de plantilla (null si la clase no tiene).</param>
        public void CalibratePose(IReadOnlyList<DrawingSession> templates)
        {
            var indices = new List<int>();
            var sessions = new List<DrawingSession>();
            for (int i = 0; i < templates.Count; i++)
            {
                if (templates[i] == null || templates[i].IsEmpty) continue;
                indices.Add(i);
                sessions.Add(templates[i]);
            }
            if (sessions.Count == 0 || !useRotationTta) return;

            // Una sola vez y con todas las plantillas: entrada propia, para no dejar reservado un batch enorme para siempre.
            Run(sessions, out float[][] outputs, out float[] rotations, reuseInput: false);

            float plus = 0f, minus = 0f;
            foreach (var o in outputs)
            {
                plus += PoseMath.Concentration(PoseMath.DeRotate(o, rotations, 1));
                minus += PoseMath.Concentration(PoseMath.DeRotate(o, rotations, -1));
            }
            poseSign = plus >= minus ? 1 : -1;

            canonicalAngles = new float[templates.Count];
            for (int i = 0; i < canonicalAngles.Length; i++) canonicalAngles[i] = float.NaN;
            for (int k = 0; k < indices.Count; k++)
                canonicalAngles[indices[k]] = PoseMath.Aggregate(outputs[k], rotations, poseSign);
        }

        private GlyphPrediction[] Run(IReadOnlyList<DrawingSession> candidates, out float[][] poseOutputs, out float[] rotations, bool reuseInput = true)
        {
            rotations = useRotationTta ? ClassificationMath.TtaRotationsDeg : NoTtaRotations;
            poseOutputs = new float[candidates.Count][];
            if (worker == null || candidates.Count == 0) return new GlyphPrediction[0];

            int batch = candidates.Count * rotations.Length;
            int needed = batch * TensorRasterizer.PixelCount;
            var shape = new TensorShape(batch, 1, TensorRasterizer.Size, TensorRasterizer.Size);
            float[] logits, angles;

            if (reuseInput)
            {
                EnsureCapacity(batch);
                Rasterize(candidates, rotations, inputBuffer);
                // Solo se copia y se sube lo que usa este batch; el resto de la reserva queda como estaba (fuera de la forma).
                NativeArray<float>.Copy(inputBuffer, 0, inputStaging, 0, needed);
                inputTensor.Reshape(shape);
                inputTensor.Upload(inputStaging.GetSubArray(0, needed));
                worker.Schedule(inputTensor);
                logits = (worker.PeekOutput(LogitsOutput) as Tensor<float>).DownloadToArray();
                angles = (worker.PeekOutput(AngleOutput) as Tensor<float>).DownloadToArray();
            }
            else
            {
                // Tensor<float>(shape, array) copia el array entero: aca el array mide exactamente el batch.
                var once = new float[needed];
                Rasterize(candidates, rotations, once);
                using (var input = new Tensor<float>(shape, once))
                {
                    worker.Schedule(input);
                    logits = (worker.PeekOutput(LogitsOutput) as Tensor<float>).DownloadToArray();
                    angles = (worker.PeekOutput(AngleOutput) as Tensor<float>).DownloadToArray();
                }
            }

            // angle: [batch, 2] = (sin, cos) por render.
            for (int c = 0; c < candidates.Count; c++)
            {
                poseOutputs[c] = new float[rotations.Length];
                for (int r = 0; r < rotations.Length; r++)
                {
                    int row = (c * rotations.Length + r) * 2;
                    poseOutputs[c][r] = PoseMath.AngleFromSinCos(angles[row], angles[row + 1]);
                }
            }

            return ClassificationMath.AggregateTta(logits, candidates.Count, rotations.Length, logits.Length / batch);
        }

        private static void Rasterize(IReadOnlyList<DrawingSession> candidates, float[] rotations, float[] buffer)
        {
            for (int c = 0; c < candidates.Count; c++)
                for (int r = 0; r < rotations.Length; r++)
                    TensorRasterizer.Rasterize(candidates[c], rotations[r], buffer,
                        (c * rotations.Length + r) * TensorRasterizer.PixelCount);
        }

        public void Dispose()
        {
            worker?.Dispose();
            worker = null;
            inputTensor?.Dispose();
            inputTensor = null;
            if (inputStaging.IsCreated) inputStaging.Dispose();
            capacityImages = 0;
        }
    }
}
