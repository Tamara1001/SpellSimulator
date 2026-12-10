using UnityEngine;
using SpellSimulator.Core;

namespace SpellSimulator.Net
{
    /// <summary>Momento del paso entre el modo Libre y una sala (inicio27).</summary>
    public enum RoomStep
    {
        /// <summary>Se apretó Crear sala, Unirse o una sala de la lista: todavía sin conexión.</summary>
        BeforeConnect,
        /// <summary>Ya conectado: el jugador aparece en el mundo de la sala.</summary>
        Entered,
        /// <summary>Se salió de la sala (o se perdió) y la sesión ya se cerró del todo.</summary>
        Left,
    }

    /// <summary>Qué se limpia en cada paso. Todo en false = no se toca nada.</summary>
    public readonly struct CleanStart
    {
        public readonly bool ClearHands, ClearCartridges, ResetWorld, PlaceAtNexus;

        public CleanStart(bool clearHands, bool clearCartridges, bool resetWorld, bool placeAtNexus)
        {
            ClearHands = clearHands;
            ClearCartridges = clearCartridges;
            ResetWorld = resetWorld;
            PlaceAtNexus = placeAtNexus;
        }

        public bool Any => ClearHands || ClearCartridges || ResetWorld || PlaceAtNexus;
    }

    /// <summary>
    /// inicio27 (Tamara, 2026-12-09): el menú está encima del mundo del modo Libre, que sigue vivo detrás (es una sola escena; no hay sala ni
    /// anfitrión hasta que se crea o se une a una). Entrar a una sala heredaba ese mundo: lo que se tenía en la mano y los cartuchos, el lugar
    /// donde se estaba (en VR) y, siendo anfitrión, los objetos movidos y rotos. Al salir, el reinicio corría con la sesión todavía abierta y un
    /// cliente volvía a copiar las poses del anfitrión. Estas reglas dicen qué se limpia en cada paso y cuándo se da el kit inicial. Sin escena.
    /// El cinturón no se quita: es un objeto que se destruye al ponérselo y no vuelve con el reinicio.
    /// </summary>
    public static class RoomEntryRules
    {
        /// <summary>Segundos máximos de espera a que la sesión se cierre del todo (o a conocer el id propio) antes de seguir igual.</summary>
        public const float WaitSeconds = 6f;

        /// <summary>
        /// Qué limpiar en ese paso. Antes de conectar: manos, cartuchos y mundo (todavía es local; así el anfitrión abre la sala con el mundo
        /// inicial y un cliente no arrastra lienzos ni hechizos propios). Al entrar: manos y lugar del nexo de la sala; el mundo es el del
        /// anfitrión y no se reinicia (en un cliente eso le pediría al anfitrión reiniciar a todos). Al salir: todo, ya sin sesión.
        /// </summary>
        public static CleanStart For(RoomStep step, bool inRoom)
        {
            switch (step)
            {
                case RoomStep.BeforeConnect: return inRoom ? default : new CleanStart(true, true, true, false);
                case RoomStep.Entered: return inRoom ? new CleanStart(true, false, false, true) : default;
                case RoomStep.Left: return new CleanStart(true, true, true, true);
                default: return default;
            }
        }

        /// <summary>Al salir, el reinicio espera a que la sesión esté cerrada del todo (sin sala ni mundo compartido), o al tope de espera.</summary>
        public static bool LeftReady(bool inRoom, bool sharedWorldActive, float waited) =>
            (!inRoom && !sharedWorldActive) || waited >= WaitSeconds;
    }

    /// <summary>
    /// inicio27: kit con el que se empieza en una sala con el tutorial salteado: una pluma y un tintero, guardados en el inventario (no en la
    /// mano). La pluma es un objeto compartido: la clona el anfitrión y el jugador la agarra y la guarda por el flujo de siempre (agarre con
    /// aviso al anfitrión). El tintero en el inventario es un cartucho de tinta normal, que es local, como cuando se guarda uno a mano.
    /// </summary>
    public static class StarterKitRules
    {
        /// <summary>Cartuchos de tinta con los que se empieza.</summary>
        public const int Cartridges = 1;
        /// <summary>Clase de tinta del tintero inicial.</summary>
        public const InkKind CartridgeKind = InkKind.Normal;
        /// <summary>Segundos sin respuesta del anfitrión antes de volver a pedir la pluma.</summary>
        public const float ResendSeconds = 3f;
        /// <summary>Pedidos de pluma como máximo por entrada a la sala.</summary>
        public const int MaxRequests = 3;
        /// <summary>Segundos que se espera la copia de la pluma (y el id propio) antes de abandonar.</summary>
        public const float PenWaitSeconds = 8f;
        /// <summary>Pedidos que el anfitrión atiende por jugador y por sesión (con pluma viva solo se repite el aviso).</summary>
        public const int MaxGrantsPerPlayer = 6;
        /// <summary>Altura de la pluma sobre el nexo del jugador (se agarra enseguida: solo importa si nadie la agarra).</summary>
        public const float PenLift = 1.1f;

        /// <summary>Se da el kit solo en una sala y con el tutorial salteado (con el tutorial, las herramientas se juntan en la torre).</summary>
        public static bool Wanted(bool inRoom, bool skippedTutorial) => inRoom && skippedTutorial;

        /// <summary>Cartuchos que faltan para el kit (si ya tiene, no se suman: entrar dos veces no duplica).</summary>
        public static int MissingCartridges(int have) => Mathf.Max(0, Cartridges - Mathf.Max(0, have));

        /// <summary>¿Se vuelve a pedir la pluma? Esperando respuesta, pasado el tiempo y sin agotar los pedidos.</summary>
        public static bool ShouldResend(bool waiting, float sinceSent, int sent) =>
            waiting && sent < MaxRequests && sinceSent >= ResendSeconds;

        /// <summary>
        /// Lo que hace el anfitrión con un pedido: si el jugador ya tiene su pluma viva, solo repite el aviso (el pedido se pudo repetir); si
        /// no, crea una, salvo que ya haya atendido demasiados pedidos de ese jugador.
        /// </summary>
        public static PenGrant Grant(bool hasLivePen, int granted) =>
            hasLivePen ? PenGrant.Resend : granted >= MaxGrantsPerPlayer ? PenGrant.Ignore : PenGrant.Spawn;

        /// <summary>
        /// ¿Ya se puede agarrar la pluma? Hace falta su copia y saber el id propio. Un cliente lo conoce cuando aparece su avatar; antes vale
        /// 0, el del anfitrión, y el agarre quedaría a nombre de otro.
        /// </summary>
        public static bool CanTake(bool hasBody, int localOwnerId, ulong localClientId) =>
            hasBody && localOwnerId == (int)localClientId;

        /// <summary>Donde nace la pluma: sobre el nexo del jugador.</summary>
        public static Vector3 PenSpot(Vector3 nexus) => nexus + Vector3.up * PenLift;

        /// <summary>
        /// Un cliente que apareció antes de saber su id quedó en el lugar del nexo del anfitrión: se lo corre al suyo, solo si sigue cerca
        /// de donde apareció (si ya caminó, no se lo mueve).
        /// </summary>
        public static bool ShouldReplace(int placedAs, int localOwnerId, float movedSince) =>
            placedAs != localOwnerId && movedSince < 1.5f;
    }

    /// <summary>Respuesta del anfitrión a un pedido de pluma.</summary>
    public enum PenGrant { Spawn, Resend, Ignore }
}
