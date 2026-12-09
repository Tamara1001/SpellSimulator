using System;

namespace SpellSimulator.Casting
{
    /// <summary>
    /// Cuándo la lectura del sello va a un hilo de fondo (opt-faseB-cpu, fase C). Lógica pura. Solo la lectura que arranca la
    /// carga de un sello (cerrar el anillo con el retardo de lanzamiento activo) se hace en segundo plano: el sello lee mientras
    /// el cuadro sigue y la carga empieza cuando la lectura termina (unos pocos cuadros). Los lanzamientos inmediatos (runas,
    /// red, laboratorio, unión de mitades, <c>Cast</c>/<c>Compile</c>) siguen leyendo en el hilo principal, como antes.
    /// </summary>
    public static class SealReadPolicy
    {
        /// <summary>Argumento de arranque para volver a la lectura en el hilo principal (comparar o descartar un problema).</summary>
        public const string ForceSyncArg = "-lectura-sincronica";

        /// <summary>
        /// ¿Se lee en segundo plano? Hace falta: la opción encendida, hilos disponibles (WebGL no tiene), no forzado a sincrónico,
        /// el juego corriendo (fuera de Play nadie avanza la lectura), el retardo de lanzamiento activo (sin él el hechizo sale en
        /// el mismo cuadro), lugar para otra carga y ninguna lectura de fondo en curso (una a la vez).
        /// </summary>
        public static bool ShouldReadInBackground(bool enabled, bool threadsAvailable, bool forcedSync, bool playing,
            bool castDelayEnabled, int charges, int maxCharges, bool readPending)
        {
            return enabled && threadsAvailable && !forcedSync && playing && castDelayEnabled && charges < maxCharges && !readPending;
        }

        /// <summary>¿La plataforma tiene hilos para correr la lectura? En WebGL no.</summary>
        public static bool ThreadsAvailable
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return false;
#else
                return true;
#endif
            }
        }

        private static bool argsRead;
        private static bool forcedSync;

        /// <summary>¿Se pidió por argumento leer siempre en el hilo principal? Se lee una vez (desde el hilo principal).</summary>
        public static bool ForcedSync
        {
            get
            {
                if (argsRead) return forcedSync;
                argsRead = true;
                string[] args = Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length; i++)
                    if (string.Equals(args[i], ForceSyncArg, StringComparison.OrdinalIgnoreCase)) forcedSync = true;
                if (forcedSync) UnityEngine.Debug.Log("[Reconocimiento] lectura del sello en el hilo principal (por argumento).");
                return forcedSync;
            }
        }
    }
}
