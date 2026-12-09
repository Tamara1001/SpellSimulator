using System;
using UnityEngine;

namespace SpellSimulator.Core
{
    /// <summary>
    /// Interruptor «Mundo destruible» de los ajustes del mundo (destruible22, aprobado por Tamara). Prendido por defecto y guardado en
    /// PlayerPrefs. Apagado, no se rompe nada en pedazos:
    /// - ningun reactivo pasa a roto, ni por impacto ni por quemarse;
    /// - los props pre-fracturados no sueltan piezas al arder;
    /// - el signo Crush y los golpes fuertes no cortan estructuras;
    /// - el vidrio no se parte y el muñeco derribado desaparece sin cubos.
    /// Lo inscribible y los hechizos siguen igual, y la tierra sigue marcando el suelo (crateres y zonas de bloques, que no son
    /// romper objetos).
    /// Cambiarlo vale para lo que se rompa desde ese momento: lo que ya estaba roto queda asi hasta el reinicio del mundo, que deja
    /// todo entero.
    /// En red manda el anfitrion: <see cref="ApplyFromHost"/> pisa la preferencia local mientras dura la sala y el cliente no la puede
    /// cambiar (<see cref="TrySet"/> devuelve false). Como el anfitrion es el unico que rompe, apagado no viaja ningun pedazo.
    /// </summary>
    public static class DestructibleWorld
    {
        public const string OnKey = "mundo.destruible";

        /// <summary>Cambio el valor efectivo (<see cref="On"/>), por el jugador o por el anfitrion.</summary>
        public static event Action Changed;

        private static bool hasHost, hostValue;

        /// <summary>Lo que eligio este jugador (preferencia guardada). Prendido si nunca se toco.</summary>
        public static bool Saved => PlayerPrefs.GetInt(OnKey, 1) == 1;

        /// <summary>¿Se rompen cosas en pedazos ahora? En una sala ajena, lo que decidio el anfitrion.</summary>
        public static bool On => hasHost ? hostValue : Saved;

        /// <summary>El valor viene del anfitrion (cliente en una sala): el menu lo muestra pero no lo deja cambiar.</summary>
        public static bool FromHost => hasHost;

        /// <summary>Guarda la preferencia. Devuelve false (y no cambia nada) si el valor lo decide el anfitrion.</summary>
        public static bool TrySet(bool on)
        {
            if (hasHost) return false;
            bool before = On;
            PlayerPrefs.SetInt(OnKey, on ? 1 : 0);
            PlayerPrefs.Save();
            if (before != On) Changed?.Invoke();
            return true;
        }

        public static bool Toggle() => TrySet(!On);

        /// <summary>Red: el anfitrion mando su valor (al entrar a la sala y cada vez que lo cambia).</summary>
        public static void ApplyFromHost(bool on)
        {
            bool before = On;
            hasHost = true;
            hostValue = on;
            if (before != On) Changed?.Invoke();
        }

        /// <summary>Red: se salio de la sala; vuelve a mandar la preferencia de este jugador.</summary>
        public static void ClearHost()
        {
            if (!hasHost) return;
            bool before = On;
            hasHost = false;
            if (before != On) Changed?.Invoke();
        }

        /// <summary>Texto del valor para el menu.</summary>
        public static string Label(bool on, bool fromHost) => (on ? "Sí" : "No") + (fromHost ? " (anfitrión)" : "");

        /// <summary>Vuelve al estado de fabrica (prendido, sin anfitrion). Para tests y harness.</summary>
        public static void ResetForTests()
        {
            bool before = On;
            hasHost = false;
            PlayerPrefs.DeleteKey(OnKey);
            if (before != On) Changed?.Invoke();
        }
    }
}
