using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] El boton de agarrar de cada mano, el mismo para todo (agarre17, prueba de Tamara de la build de la tanda 15):
    /// - con mandos, el gatillo del indice: lo del mundo, las herramientas del cinturon, el frasco y el grimorio;
    /// - con manos rastreadas, el gesto de agarre de siempre (el «grip» que arma PlayerInputReader.Hands).
    /// Con histeresis: agarra al pasar <see cref="GrabTriggerMath.Press"/> y suelta al bajar de <see cref="GrabTriggerMath.Release"/>.
    /// Antes soltaba en el mismo 0,5 con que agarraba y un gatillo apoyado justo ahi soltaba y volvia a agarrar.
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
            else state.Step(reader.VrTrigger(isRight));
        }
    }

    /// <summary>Gatillo como boton de agarrar, con histeresis (pura, con test EditMode).</summary>
    public static class GrabTriggerMath
    {
        /// <summary>Gatillo mas apretado que esto = agarra.</summary>
        public const float Press = 0.5f;
        /// <summary>Gatillo menos apretado que esto = suelta.</summary>
        public const float Release = 0.25f;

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
