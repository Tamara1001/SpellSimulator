namespace SpellSimulator.Core
{
    /// <summary>
    /// [VR] Contacto de la punta de una herramienta con un papel (logica pura). La "altura" es la distancia de la punta al plano,
    /// positiva del lado desde el que se escribe (donde esta el cuerpo de la pluma) y negativa si ya lo atraveso.
    /// </summary>
    public static class TipContactMath
    {
        /// <summary>Altura (m) a la que empieza el contacto y a la que se corta (histeresis).</summary>
        public const float StartHeight = 0.006f, KeepHeight = 0.035f;
        /// <summary>Cuanto (m) puede hundirse la mano mas alla del papel sin perder el trazo.</summary>
        public const float MaxDepth = 0.15f;
        /// <summary>La punta queda apoyada apenas sobre el papel.</summary>
        public const float RestHeight = 0.001f;
        /// <summary>Tiempo (s) que se perdona una perdida de contacto antes de cortar el trazo.</summary>
        public const float Grace = 0.15f;
        /// <summary>Altura (m) desde la que se muestra la marca de la punta sobre el papel (sin tocar todavia).</summary>
        public const float NearHeight = 0.06f;
        /// <summary>Haptica: pulso al apoyar y vibracion suave continua mientras toca; cada cuanto (s) se renueva.</summary>
        public const float LandAmplitude = 0.35f, LandSeconds = 0.05f, RestAmplitude = 0.05f, RestInterval = 0.06f;

        public static float Height(float signedDistance, float side) => signedDistance * side;

        public static bool Touches(float height, bool wasTouching) =>
            height <= (wasTouching ? KeepHeight : StartHeight) && height >= -MaxDepth;

        /// <summary>Cuanto hay que correr la herramienta hacia el lado de escritura para que la punta no atraviese.</summary>
        public static float PushOut(float height) => height < RestHeight ? RestHeight - height : 0f;

        /// <summary>Cercania de la punta al papel para la marca: 0 lejos (>= NearHeight), 1 apoyada (<= StartHeight).</summary>
        public static float Proximity(float height)
        {
            if (height <= StartHeight) return 1f;
            if (height >= NearHeight) return 0f;
            return 1f - (height - StartHeight) / (NearHeight - StartHeight);
        }

        /// <summary>True si el contacto recien empezo este cuadro (para el pulso al apoyar).</summary>
        public static bool JustLanded(bool wasTouching, bool touching) => touching && !wasTouching;

        /// <summary>True si toca renovar la vibracion suave de contacto.</summary>
        public static bool RestDue(float now, float lastPulse) => now - lastPulse >= RestInterval;
    }
}
