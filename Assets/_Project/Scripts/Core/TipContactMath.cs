using UnityEngine;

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

        // ---------------------------------------------------------------- salida del trazo (dibujo-vr18)

        /// <summary>
        /// Altura (m) desde la que alejar la punta rapido corta el trazo. Mas abajo nunca se corta por velocidad: es el ida y vuelta
        /// normal de la mano contra el papel.
        /// </summary>
        public const float LiftHeight = 0.01f;
        /// <summary>Velocidad (m/s) de alejamiento normal al papel que cuenta como «levantar la pluma».</summary>
        public const float LiftSpeed = 0.12f;
        /// <summary>Suavizado (s) de esa velocidad: el temblor de la mano no corta el trazo.</summary>
        public const float LiftSpeedTau = 0.05f;
        /// <summary>
        /// Cuadros seguidos fuera (y tiempo minimo) antes de cortar: un cuadro suelto (un salto del seguimiento, la punta que pasa
        /// por el borde) no corta el trazo.
        /// </summary>
        public const int ExitFrames = 2;
        public const float ExitSeconds = 0.015f;
        /// <summary>Haptica al levantar la pluma (al apoyar ya habia un pulso).</summary>
        public const float LiftAmplitude = 0.2f, LiftSeconds = 0.03f;

        /// <summary>
        /// Cuando termina un trazo por contacto (prueba de Tamara, dibujo-vr18). Antes el trazo seguia hasta que la punta pasaba
        /// <see cref="KeepHeight"/> (3,5 cm) y despues <see cref="Grace"/> (0,15 s) mas: al terminar un sigilo o una columna la tinta
        /// se pasaba varios centimetros. Ahora corta antes si la punta se aleja del papel rapido (levantar la pluma), y el margen de
        /// 3,5 cm queda solo para alejarse despacio (un circulo largo en el que la mano se va yendo). Un cuadro suelto fuera no corta.
        /// </summary>
        public sealed class StrokeExit
        {
            private float lastHeight, speed, outSince;
            private int outFrames;

            /// <summary>Velocidad suavizada de alejamiento normal al papel (m/s, positiva = alejandose).</summary>
            public float Speed => speed;

            /// <summary>Empieza un contacto a esa altura.</summary>
            public void Begin(float height)
            {
                lastHeight = height;
                speed = 0f;
                outFrames = 0;
            }

            /// <summary>Un cuadro con la punta sobre el mismo papel a <paramref name="height"/>. False = cortar el trazo.</summary>
            public bool Keep(float height, float dt, float now)
            {
                if (dt > 1e-5f)
                {
                    float raw = (height - lastHeight) / dt;
                    speed += (raw - speed) * (1f - Mathf.Exp(-dt / LiftSpeedTau));
                }
                lastHeight = height;
                bool lifting = height > LiftHeight && speed > LiftSpeed;
                bool outside = height > KeepHeight || height < -MaxDepth || lifting;
                return Tolerate(outside, now);
            }

            /// <summary>Un cuadro sin papel bajo la punta (se fue del borde o salto la mano). False = cortar el trazo.</summary>
            public bool KeepLost(float now) => Tolerate(true, now);

            private bool Tolerate(bool outside, float now)
            {
                if (!outside)
                {
                    outFrames = 0;
                    return true;
                }
                if (outFrames == 0) outSince = now;
                outFrames++;
                return outFrames < ExitFrames || now - outSince < ExitSeconds;
            }
        }
    }
}
