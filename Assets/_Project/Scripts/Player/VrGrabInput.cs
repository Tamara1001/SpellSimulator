using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] El boton de agarrar de cada mano, el mismo para todo:
    /// - con mandos, el grip (gatillo inferior, dedo mayor): lo del mundo, las herramientas del cinturon, el frasco, libros, el
    ///   grimorio y la esquina para hojear. Es la convencion del Quest (controles21, aprobado por Tamara; en agarre17 era el gatillo
    ///   del indice, que ahora solo usa: dibujar, borrar y apretar botones);
    /// - con manos rastreadas, el gesto de agarre de siempre (el «grip» que arma PlayerInputReader.Hands).
    /// Con histeresis sobre el recorrido analogico: agarra al pasar <see cref="GrabTriggerMath.Press"/> y suelta al bajar de
    /// <see cref="GrabTriggerMath.Release"/> (un grip apoyado justo en el umbral no suelta y vuelve a agarrar).
    /// Se calcula una vez por cuadro, la primera vez que alguien pregunta: no depende del orden entre componentes.
    /// </summary>
    public static class VrGrabInput
    {
        private static int frame = -1;
        private static PlayerInputReader source;
        private static readonly GrabTriggerMath.State left = new GrabTriggerMath.State(), right = new GrabTriggerMath.State();

        /// <summary>Se apreto este cuadro.</summary>
        public static bool Down(PlayerInputReader reader, bool isRight) => Get(reader, isRight).Down;

        /// <summary>Se solto este cuadro.</summary>
        public static bool Up(PlayerInputReader reader, bool isRight) => Get(reader, isRight).Up;

        /// <summary>Sigue apretado.</summary>
        public static bool Held(PlayerInputReader reader, bool isRight) => Get(reader, isRight).Held;

        private static GrabTriggerMath.State Get(PlayerInputReader reader, bool isRight)
        {
            if (reader != null && (frame != Time.frameCount || source != reader))
            {
                frame = Time.frameCount;
                source = reader;
                Step(reader, false, left);
                Step(reader, true, right);
            }
            return isRight ? right : left;
        }

        private static void Step(PlayerInputReader reader, bool isRight, GrabTriggerMath.State state)
        {
            if (PlatformDetector.HandsActive) state.Set(reader.VrGripHeld(isRight));
            else state.Step(reader.VrGripValue(isRight));
        }
    }

    /// <summary>Gatillo analogico (desde controles21, el grip) como boton de agarrar, con histeresis, y cierre de los dedos (pura, con test EditMode).</summary>
    public static class GrabTriggerMath
    {
        /// <summary>Gatillo mas apretado que esto = agarra.</summary>
        public const float Press = 0.5f;
        /// <summary>Gatillo menos apretado que esto = suelta.</summary>
        public const float Release = 0.25f;
        /// <summary>Dedos con la mano vacía (puno19; controles21: el grip cierra mayor, anular y meñique, el gatillo el índice): por debajo de esto el dedo queda abierto y por encima cerrado del todo.</summary>
        public const float FistStart = 0.05f, FistFull = 0.9f;

        /// <summary>
        /// Cierre (0..1) de los dedos de una mano vacía según el gatillo, analógico: apretar cierra el puño y soltar lo abre (Tamara,
        /// tanda 19). El apoyo del dedo en el gatillo (casi 0) no mueve la mano y el final del recorrido ya es el puño cerrado.
        /// </summary>
        public static float FistCurl(float trigger) => Mathf.Clamp01((trigger - FistStart) / (FistFull - FistStart));

        public sealed class State
        {
            public bool Held, Down, Up;

            /// <summary>Avanza un cuadro con el valor analogico del gatillo (0..1).</summary>
            public void Step(float trigger) => Set(Held ? trigger >= Release : trigger > Press);

            /// <summary>Avanza un cuadro con un boton digital (manos rastreadas).</summary>
            public void Set(bool held)
            {
                Down = held && !Held;
                Up = !held && Held;
                Held = held;
            }
        }
    }
}
