using System;
using UnityEngine;

namespace SpellSimulator.Core
{
    /// <summary>
    /// optim27b: reglas que elige el anfitrión al crear la sala, en «▸ Más opciones» (optim27, aprobado por Tamara). Se guardan en
    /// PlayerPrefs, como «Mundo destruible» (<see cref="DestructibleWorld"/>):
    /// - <b>Jugadores</b> (<see cref="SavedMaxPlayers"/>, de 2 a 4): el máximo de la sala que se crea. Con un visor de anfitrión conviene
    ///   2 o 3, porque la subida del anfitrión crece con el cuadrado de los jugadores.
    /// - <b>Mundo vivo</b> (<see cref="LivingWorld"/>): prendido, el fuego se propaga y lo quemado rebrota. Apagado («calmo») es más
    ///   liviano. Lo lee el mundo (optim27a). <b>Fuera de sala siempre es true</b>: la preferencia vale solo para las salas propias.
    /// En red manda el anfitrión: el valor viaja en <c>fx.mundo</c> (bit 1 = calmo; un anfitrión viejo manda 0 = vivo) y el cliente lo usa
    /// mientras dura la sala (<see cref="ApplyFromHost"/>). En Ajustes › Juego lo ve con «(anfitrión)» y no lo puede cambiar.
    /// </summary>
    public static class RoomRules
    {
        public const string LivingKey = "sala.mundovivo", PlayersKey = "sala.jugadores";
        public const int MinPlayers = 2, MaxPlayers = 4;

        /// <summary>Cambió el valor efectivo de <see cref="LivingWorld"/> (lo cambió el anfitrión, se entró o se salió de una sala).</summary>
        public static event Action Changed;

        private static bool hosting, hasHost, hostLiving;

        /// <summary>«Mundo vivo» que eligió este jugador para sus salas. Prendido si nunca se tocó.</summary>
        public static bool SavedLivingWorld => PlayerPrefs.GetInt(LivingKey, 1) == 1;

        /// <summary>Máximo de jugadores para las salas que crea este jugador (2 a 4; 4 si nunca se tocó).</summary>
        public static int SavedMaxPlayers => ClampPlayers(PlayerPrefs.GetInt(PlayersKey, MaxPlayers));

        /// <summary>¿El fuego se propaga y lo quemado rebrota ahora? Fuera de sala, siempre; en la propia, lo elegido; en una ajena, lo del anfitrión.</summary>
        public static bool LivingWorld => Effective(hosting, hasHost, hostLiving, SavedLivingWorld);

        /// <summary>El valor viene del anfitrión (cliente en una sala): el menú lo muestra pero no lo deja cambiar.</summary>
        public static bool FromHost => hasHost;

        /// <summary>Este jugador es anfitrión de una sala abierta: cambiar la preferencia cambia el mundo de todos.</summary>
        public static bool Hosting => hosting;

        /// <summary>Regla pura del valor efectivo (ver <see cref="LivingWorld"/>).</summary>
        public static bool Effective(bool hosting, bool hasHost, bool hostValue, bool saved) =>
            hasHost ? hostValue : hosting ? saved : true;

        public static int ClampPlayers(int n) => n < MinPlayers ? MinPlayers : n > MaxPlayers ? MaxPlayers : n;

        /// <summary>Paso del − y + de «Jugadores»: se queda en los bordes (no da la vuelta).</summary>
        public static int StepPlayers(int current, int dir) => ClampPlayers(ClampPlayers(current) + Math.Sign(dir));

        /// <summary>Guarda el máximo de jugadores (acotado a 2–4). Vale para la próxima sala que se cree.</summary>
        public static void SetMaxPlayers(int n)
        {
            PlayerPrefs.SetInt(PlayersKey, ClampPlayers(n));
            PlayerPrefs.Save();
        }

        /// <summary>Guarda «Mundo vivo». Devuelve false (y no cambia nada) si el valor lo decide el anfitrión de la sala.</summary>
        public static bool TrySetLivingWorld(bool on)
        {
            if (hasHost) return false;
            bool before = LivingWorld;
            PlayerPrefs.SetInt(LivingKey, on ? 1 : 0);
            PlayerPrefs.Save();
            if (before != LivingWorld) Changed?.Invoke();
            return true;
        }

        /// <summary>Fila de Ajustes: cambia la preferencia (fuera de sala, para las próximas salas propias).</summary>
        public static bool ToggleLivingWorld() => TrySetLivingWorld(!SavedLivingWorld);

        /// <summary>Red: este jugador abrió una sala; desde ahora vale su preferencia.</summary>
        public static void BeginHosting()
        {
            bool before = LivingWorld;
            hosting = true;
            hasHost = false;
            if (before != LivingWorld) Changed?.Invoke();
        }

        /// <summary>Red: el anfitrión mandó su valor (al entrar a la sala y cada vez que lo cambia).</summary>
        public static void ApplyFromHost(bool living)
        {
            bool before = LivingWorld;
            hasHost = true;
            hostLiving = living;
            if (before != LivingWorld) Changed?.Invoke();
        }

        /// <summary>Red: se cerró o se dejó la sala; fuera de sala el mundo vuelve a estar vivo.</summary>
        public static void EndRoom()
        {
            if (!hosting && !hasHost) return;
            bool before = LivingWorld;
            hosting = false;
            hasHost = false;
            if (before != LivingWorld) Changed?.Invoke();
        }

        /// <summary>Byte de <c>fx.mundo</c>: bit 0 = mundo destruible (destruible22), bit 1 = calmo (mundo vivo apagado).</summary>
        public static byte PackWorldFlags(bool destructible, bool living) => (byte)((destructible ? 1 : 0) | (living ? 0 : 2));

        public static bool UnpackDestructible(byte flags) => (flags & 1) != 0;

        public static bool UnpackLiving(byte flags) => (flags & 2) == 0;

        /// <summary>Texto del valor en Ajustes › Juego.</summary>
        public static string Label(bool saved, bool hosting, bool fromHost, bool effective)
        {
            if (fromHost) return (effective ? "Sí" : "No") + " (anfitrión)";
            if (hosting) return saved ? "Sí" : "No";
            return saved ? "Sí" : "No (en tus salas)";
        }

        /// <summary>Valor de la fila «Jugadores» al crear la sala.</summary>
        public static string PlayersLabel(int n) => ClampPlayers(n).ToString();

        /// <summary>Texto del pliegue de «Crear sala».</summary>
        public static string MoreOptionsLabel(bool open) => open ? "▾ Menos opciones" : "▸ Más opciones";

        /// <summary>Texto actual de la fila de Ajustes.</summary>
        public static string CurrentLabel() => Label(SavedLivingWorld, hosting, hasHost, LivingWorld);

        /// <summary>Vuelve al estado de fábrica (sin sala, preferencias borradas). Para tests y harness.</summary>
        public static void ResetForTests()
        {
            bool before = LivingWorld;
            hosting = false;
            hasHost = false;
            PlayerPrefs.DeleteKey(LivingKey);
            PlayerPrefs.DeleteKey(PlayersKey);
            if (before != LivingWorld) Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { hosting = false; hasHost = false; }
    }
}
