using UnityEngine;
using SpellSimulator.Net;
using SpellSimulator.Player;

namespace SpellSimulator.UI
{
    /// <summary>
    /// «Volver al inicio del tutorial» (tanda menus28): lleva al jugador a la terraza de la torre con el tutorial rearmado
    /// (barrera, faroles, trabas, puerta y palanca de saltear). Usa el mismo camino que «Hacer el tutorial» del menú principal:
    /// <see cref="PlayerSpawn.Begin"/> con <c>skipTutorial = false</c> y, si el menú está abierto, <see cref="MainMenu.EnterSandbox"/>.
    /// Lo llaman el botón de Ajustes y la palanca física de la salida de la torre. En una sala multijugador no hace nada:
    /// los objetos del tutorial son compartidos y rearmarlos le cambiaría la partida a los demás.
    /// </summary>
    public static class TutorialRestart
    {
        /// <summary>Explicación corta que muestra el botón de Ajustes cuando no se puede usar.</summary>
        public const string BlockedReason = "No disponible en una sala multijugador.";

        /// <summary>False en una sala multijugador (<see cref="NetSession.InRoom"/>).</summary>
        public static bool Available => !NetSession.InRoom;

        /// <summary>Vuelve al inicio del tutorial. Devuelve false si no se pudo (sala multijugador o escena sin jugador).</summary>
        public static bool Restart()
        {
            if (!Available)
            {
                Debug.Log("[Tutorial] volver al inicio: no disponible en una sala multijugador");
                return false;
            }
            PlayerSpawn spawn = Object.FindFirstObjectByType<PlayerSpawn>();
            if (spawn == null)
            {
                Debug.LogWarning("[Tutorial] volver al inicio: no hay PlayerSpawn en la escena");
                return false;
            }
            try { spawn.Begin(false); }
            catch (System.Exception e) { Debug.LogException(e, spawn); }
            finally
            {
                // VR: si el jugador seguía quieto en el nexo (menú del arranque), se lo suelta; Begin ya lo puso en la terraza.
                if (spawn.TryGetComponent(out PlayerMovement movement) && movement.IsHeld) movement.Hold(false);
                // Como ChooseTutorial(false): el menú ya no vuelve a preguntar por el tutorial y, si estaba abierto (Ajustes), se cierra.
                MainMenu menu = MainMenu.Instance;
                if (menu != null) menu.LeaveForTutorialRestart();
            }
            Debug.Log("[Tutorial] el jugador vuelve al inicio del tutorial");
            return true;
        }
    }
}
