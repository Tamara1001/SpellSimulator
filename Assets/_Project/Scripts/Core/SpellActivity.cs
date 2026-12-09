using System;
using UnityEngine;

namespace SpellSimulator.Core
{
    /// <summary>
    /// Aviso local de que un jugador lanzo un hechizo (dueño y lugar). Lo dispara la red al mostrar hechizos ajenos; lo usa el
    /// director automatico del espectador para mostrar a quien esta haciendo algo. No viaja por la red.
    /// </summary>
    public static class SpellActivity
    {
        /// <summary>(dueño del jugador que lanzo, posicion del lienzo).</summary>
        public static event Action<int, Vector3> Cast;

        public static void Report(int ownerId, Vector3 position) => Cast?.Invoke(ownerId, position);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Cast = null;
    }
}
