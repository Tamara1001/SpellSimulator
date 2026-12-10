using System.Collections.Generic;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// Frecuencia del visor (rendimiento26, V4: «Frecuencia» 72 / 80 / 90 / 120 Hz). Unity no trae una forma de pedirla: la pide la feature
    /// de OpenXR <c>SpellSimulator.XrFeatures.DisplayRefreshRateFeature</c> (extensión XR_FB_display_refresh_rate de Meta), que se registra
    /// acá como <see cref="Backend"/> al crear la sesión. Sin ella (feature apagada en Project Settings → XR → OpenXR, o visor sin la
    /// extensión) no hay backend: la fila no se muestra y el visor queda en su frecuencia (72 Hz en Quest).
    /// </summary>
    public static class VrRefreshRate
    {
        /// <summary>Lo que sabe hablar con el visor.</summary>
        public interface IBackend
        {
            /// <summary>Llena <paramref name="into"/> con las frecuencias que ofrece el visor; false si no se pudo.</summary>
            bool TryGetSupported(List<float> into);
            /// <summary>Pide la frecuencia (una de las ofrecidas).</summary>
            bool Request(float hz);
        }

        private static IBackend backend;
        private static float wanted;
        private static readonly List<float> Supported = new List<float>(8);

        /// <summary>¿Se puede cambiar la frecuencia en este visor?</summary>
        public static bool Available => backend != null;

        /// <summary>Frecuencia pedida por última vez al visor (0 = ninguna).</summary>
        public static float Current { get; private set; }

        /// <summary>La feature de OpenXR se registra al crear la sesión (null al destruirla) y se aplica lo pedido.</summary>
        public static void SetBackend(IBackend value)
        {
            backend = value;
            if (value == null) Current = 0f;
            Apply();
        }

        /// <summary>Pide <paramref name="hz"/> (la más cercana que ofrezca el visor); 0 = no tocar.</summary>
        public static void Request(float hz)
        {
            wanted = hz;
            Apply();
        }

        private static void Apply()
        {
            if (backend == null || wanted <= 0f) return;
            Supported.Clear();
            if (!backend.TryGetSupported(Supported)) return;
            float hz = GraphicsOptions.NearestRefreshRate(wanted, Supported);
            if (hz <= 0f || hz == Current) return;
            if (backend.Request(hz)) Current = hz;
        }
    }
}
