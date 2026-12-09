using System.Collections.Generic;
using UnityEngine;
using Unity.InferenceEngine;
using SpellSimulator.Core;
using SpellSimulator.DebugTools;

namespace SpellSimulator.Recognition
{
    /// <summary>
    /// Componente de escena que envuelve GlyphClassifier (Unity Inference Engine / Sentis).
    /// Modelo: GlyphStudent (CNN destilada, 96x96) de wha-spell-simulator.
    /// </summary>
    public class SentisGlyphClassifier : MonoBehaviour, IGlyphClassifier
    {
        [SerializeField] private ModelAsset modelAsset;
        [SerializeField, Tooltip("GPUCompute en PC y Quest. CPU como fallback si el dispositivo no soporta compute.")]
        private BackendType backend = BackendType.GPUCompute;
        [SerializeField, Tooltip("Promediar 8 rotaciones (como la referencia). Mas robusto, 8x el costo.")]
        private bool useRotationTta = true;
        [SerializeField, Tooltip("Publica en el DiagnosticBus la imagen que vio la red para el primer candidato. Solo en el Editor y en builds de desarrollo.")]
        private bool publishDebugImage = true;

        private GlyphClassifier classifier;

        public bool IsReady => classifier != null;

        private void Awake()
        {
            if (modelAsset == null)
            {
                Debug.LogError("[Reconocimiento] Falta asignar el ModelAsset.", this);
                return;
            }

#if (UNITY_WEBGL || UNITY_ANDROID) && !UNITY_EDITOR
            // WebGL no tiene compute shaders; en Quest (Android/Vulkan) GPUCompute compite con el render estéreo y depende del
            // driver de Adreno. La red es chica (96x96) y por cast corre una vez: CPU (Burst) es lo seguro.
            backend = BackendType.CPU;
#endif
            // Sin GPU de computo (ejecutable sin graficos: bots de prueba, servidores; equipos viejos) la red corre en la CPU.
            if (backend == BackendType.GPUCompute
                && (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null || !SystemInfo.supportsComputeShaders))
                backend = BackendType.CPU;
            classifier = new GlyphClassifier(modelAsset, backend, useRotationTta);
            // Calentar: la primera ejecucion compila kernels y causaria un tiron en el primer cast.
            classifier.Classify(new[] { new DrawingSession() });
        }

        private void OnDestroy()
        {
            classifier?.Dispose();
            classifier = null;
        }

        /// <summary>Calibra la cabeza de pose con las plantillas del diccionario (una vez, al iniciar).</summary>
        public void CalibratePose(IReadOnlyList<DrawingSession> templates)
        {
            if (classifier == null) return;
            classifier.CalibratePose(templates);
            Debug.Log($"[Reconocimiento] Pose calibrada: {classifier.IsPoseCalibrated}");
        }

        /// <summary>Relay para una lectura en segundo plano (opt-faseB-cpu); null si el clasificador no esta listo.</summary>
        public AsyncGlyphRelay CreateRelay(System.Threading.CancellationToken token) =>
            classifier != null ? new AsyncGlyphRelay(classifier.UsesRotationTta, token) : null;

        /// <summary>
        /// Hilo principal: avanza el pedido del relay (sube y agenda la red, o baja las salidas si llegaron). Publica la imagen de
        /// debug igual que <see cref="Classify"/>.
        /// </summary>
        public void Pump(AsyncGlyphRelay relay)
        {
            if (classifier == null || relay == null) return;
            if (relay.Pump(classifier) && publishDebugImage && DevOutputs.Enabled && !relay.LastFirstEmpty)
                DiagnosticBus.OnTensorImageUpdated?.Invoke(TensorRasterizer.DebugTensorToTexture(relay.LastInput));
        }

        public GlyphPrediction[] Classify(IReadOnlyList<DrawingSession> candidates)
        {
            if (classifier == null) return new GlyphPrediction[0];
            var predictions = classifier.Classify(candidates);
            // Fuera del Editor y de las builds de desarrollo no se arma la textura aunque el prefab lo pida (DevOutputs).
            if (publishDebugImage && DevOutputs.Enabled && candidates.Count > 0 && !candidates[0].IsEmpty)
                DiagnosticBus.OnTensorImageUpdated?.Invoke(TensorRasterizer.DebugTensorToTexture(classifier.LastInput));
            return predictions;
        }
    }
}
