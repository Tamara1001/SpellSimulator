using System;

namespace SpellSimulator.Learning
{
    /// <summary>
    /// Logica pura del menu de pausa del grimorio (pagina "Pausa"): confirmacion con vencimiento del reinicio del mundo
    /// y ciclado de opciones. Los pasos de sensibilidad/volumen viven en <see cref="GrimoireOptions"/> y la calidad grafica
    /// en Rendering.GraphicsQuality (no se duplican aca). Tests EditMode: PauseMenuMathTests.
    /// </summary>
    public static class PauseMenuMath
    {
        /// <summary>Segundos que dura armada la confirmacion («¿Seguro? Clic de nuevo»).</summary>
        public const float ConfirmSeconds = 3f;

        /// <summary>Valor de "no armado" (un instante muy anterior a cualquier tiempo de juego).</summary>
        public const float Disarmed = float.NegativeInfinity;

        /// <summary>True si la confirmacion se armo en armedAt y todavia no vencio en now.</summary>
        public static bool IsArmed(float armedAt, float now) =>
            !float.IsNegativeInfinity(armedAt) && now >= armedAt && now - armedAt <= ConfirmSeconds;

        /// <summary>Rotulo del boton de reinicio segun si esta armado.</summary>
        public static string ResetLabel(bool armed) => armed ? "¿Seguro? Clic de nuevo" : "Reiniciar el mundo";

        /// <summary>
        /// Segundos despues de cerrar la pausa en que Esc no la vuelve a abrir (tanda esc20): con Esc repetido, cerrar y reabrir
        /// al instante reiniciaba el viaje de la camara hasta la torre y se veia en bucle.
        /// </summary>
        public const float ReopenLockSeconds = 0.4f;

        /// <summary>¿Esc puede abrir la pausa? No durante el bloqueo de <see cref="ReopenLockSeconds"/> tras cerrarla.</summary>
        public static bool CanOpenPause(float now, float closedAt) => float.IsNegativeInfinity(closedAt) || now - closedAt >= ReopenLockSeconds;

        /// <summary>
        /// ¿Esc puede cerrar la pausa? Solo con la entrada ya mostrada y la camara llegada a la torre: mientras viaja se ignora
        /// (no se corta ni se reinicia la transicion).
        /// </summary>
        public static bool CanClosePause(bool revealing, bool cameraBlending) => !revealing && !cameraBlending;

        /// <summary>Siguiente (dir &gt; 0) o anterior indice de una lista circular de count elementos.</summary>
        public static int Cycle(int index, int count, int dir)
        {
            if (count <= 0) return 0;
            int next = (index + Math.Sign(dir)) % count;
            return next < 0 ? next + count : next;
        }
    }
}
