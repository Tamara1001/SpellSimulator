using UnityEngine;

namespace SpellSimulator.World.Companion
{
    /// <summary>
    /// Lo que lee <see cref="BrushbuddyRig"/> para animar al gusano. Lo da el Brushbuddy local (<see cref="Brushbuddy"/>, con cerebro y física)
    /// o la copia que ven los demás jugadores en red (<see cref="BrushbuddyPuppet"/>, que lo saca de lo que manda el dueño).
    /// </summary>
    public interface IBuddyMotion
    {
        BuddyState State { get; }
        float TimeInState { get; }
        /// <summary>Rapidez horizontal (m/s).</summary>
        float GroundSpeed { get; }
        /// <summary>Hacia dónde mira la cabeza cuando está quieto (mundo), o cero.</summary>
        Vector3 LookTarget { get; }
        /// <summary>Su jugador lo está mirando.</summary>
        bool PlayerLooking { get; }
        /// <summary>Distancia horizontal (m) a su jugador.</summary>
        float DistanceToPlayer { get; }
        /// <summary>Segundos que lleva quieto su jugador.</summary>
        float PlayerStillTime { get; }
    }

    /// <summary>
    /// Aspecto del gusano que sigue al de su jugador (el sombrerito con el color de la ropa; lo modela la sesión de modelos). El componente que
    /// lo implementa se agrega al gusano escuchando <see cref="BrushbuddySpawner.Spawned"/>. En la copia de red, <see cref="BrushbuddyPuppet"/>
    /// le pasa el aspecto del vestidor del dueño (el mismo array que <c>AvatarAppearance.LocalLook()</c>, en orden <c>AvatarOption</c>), que ya
    /// viaja por red: el sombrero no agrega nada a la red.
    /// </summary>
    public interface IBuddyLook
    {
        void ApplyLook(int[] look);
    }
}
