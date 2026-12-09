using System;
using UnityEngine;

namespace SpellSimulator.Core
{
    /// <summary>
    /// Estado del modo espectador (para grabar el multijugador desde afuera). Lo prende <c>Player.Spectator.SpectatorCamera</c>;
    /// la red lo lee para esconder el avatar propio (lo estaciona lejos y bajo tierra), sin tocar el protocolo.
    /// </summary>
    public static class SpectatorState
    {
        /// <summary>Lugar donde se estaciona el avatar de red del espectador: los demas no lo ven.</summary>
        public static readonly Vector3 ParkedPosition = new Vector3(0f, -400f, 0f);

        /// <summary>True mientras este cliente esta mirando como espectador.</summary>
        public static bool Active { get; private set; }

        /// <summary>Se dispara al entrar o salir del modo espectador.</summary>
        public static event Action Changed;

        public static void Set(bool active)
        {
            if (Active == active) return;
            Active = active;
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Active = false;
            Changed = null;
        }
    }
}
