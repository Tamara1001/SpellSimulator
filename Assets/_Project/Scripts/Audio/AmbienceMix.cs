using UnityEngine;

namespace SpellSimulator.Audio
{
    /// <summary>
    /// audio21 (pedidos de Lucio): cuánto bajan los ambientes según dónde está el jugador. En el menú principal (la cámara gira alrededor de la
    /// torre) los emisores 3D del mapa (cascada, arroyo, viento en los árboles) casi no se oyen; dentro de la torre el fondo del bosque (pájaros)
    /// baja. Los cambios van con un fundido corto. Lógica pura; la fija un test.
    /// </summary>
    public static class AmbienceMix
    {
        /// <summary>Volumen (fracción) de los emisores 3D del mapa con el menú abierto.</summary>
        public const float MenuEmitters = 0.15f;
        /// <summary>Volumen (fracción) del fondo del bosque con el jugador dentro de la torre.</summary>
        public const float IndoorBed = 0.3f;
        /// <summary>Segundos del fundido al entrar o salir (de la torre o del menú).</summary>
        public const float FadeSeconds = 1.2f;
        /// <summary>Cada cuánto (s) se mira si el oyente está dentro de la torre.</summary>
        public const float IndoorCheck = 0.25f;

        public static float EmittersTarget(bool menuOpen) => menuOpen ? MenuEmitters : 1f;
        public static float BedTarget(bool indoors) => indoors ? IndoorBed : 1f;

        /// <summary>Un paso del fundido hacia <paramref name="target"/> (de 0 a 1 en <see cref="FadeSeconds"/>).</summary>
        public static float Step(float current, float target, float dt) => Mathf.MoveTowards(current, target, dt / FadeSeconds);
    }
}
