using System;
using UnityEngine;

namespace SpellSimulator.DebugTools
{
    /// <summary>
    /// Bus de eventos estatico para comunicar el pipeline de inferencia y el compilador
    /// con la UI de diagnostico, sin generar acoplamiento de dependencias.
    /// </summary>
    public static class DiagnosticBus
    {
        /// <summary>
        /// Se emite cuando el motor de inferencia recorta y prepara el tensor de 96x96.
        /// Recibe una Texture2D con la imagen que se envio a la red neuronal.
        /// </summary>
        public static Action<Texture2D> OnTensorImageUpdated;

        /// <summary>
        /// Se emite cuando el motor de inferencia obtiene las predicciones.
        /// Envía el texto con el log del top 3.
        /// </summary>
        public static Action<string> OnPredictionUpdated;

        /// <summary>
        /// Se emite cuando el compilador finaliza de armar la estructura del hechizo.
        /// Envia un resumen detallado con metricas del hechizo.
        /// </summary>
        public static Action<string> OnDiagnosticsUpdated;
    }

    /// <summary>
    /// Salidas de desarrollo (grabar sellos en disco, imagen de lo que vio la red): solo en el Editor y en las builds de
    /// desarrollo, aunque el prefab las tenga prendidas. En una build final escribian un JSON y subian una textura en cada cast
    /// (A2, auditoria de CPU 2026-12-08).
    /// </summary>
    public static class DevOutputs
    {
        /// <summary>Regla pura (testeable): Editor o build de desarrollo.</summary>
        public static bool Allowed(bool isEditor, bool isDebugBuild) => isEditor || isDebugBuild;

        /// <summary>True en el Editor y en las Development Build; false en las builds finales.</summary>
        public static bool Enabled => Allowed(Application.isEditor, Debug.isDebugBuild);
    }
}
