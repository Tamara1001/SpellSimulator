using SpellSimulator.Interfaces;

namespace SpellSimulator.Player
{
    /// <summary>
    /// API de las pistas contextuales de primeras veces (tooltips-primeras18): «al agarrar un cuaderno, cómo pasar de página».
    /// <code>Hints.Show("hojear", "Stick: pasar de página", 6f, HandType.Left);</code>
    /// Sale solo mientras el tema esté pendiente (<see cref="DefaultMaxShows"/> muestras o un éxito, salvo que se pidan otros topes),
    /// dura unos segundos y se va. En PC es un aviso de la HUD; en VR, el cartelito de pergamino junto a la mano. Cuando el jugador
    /// hace la acción, llamar <see cref="Done"/> y deja de salir. Se guarda entre partidas (<see cref="HintMemory"/>) y vuelve con
    /// «Volver a mostrar ayudas» (grimorio o Ajustes).
    /// </summary>
    public static class Hints
    {
        public const float DefaultSeconds = 5f;
        public const int DefaultMaxShows = 3, DefaultMaxDones = 1;

        /// <summary>
        /// Muestra la pista del tema si todavía corresponde y la cuenta como mostrada. Devuelve true si salió. Llamarla una vez por
        /// ocasión (al agarrar, al abrir), no por frame.
        /// </summary>
        public static bool Show(string topic, string text, float seconds = DefaultSeconds, HandType hand = HandType.Right,
            int maxShows = DefaultMaxShows, int maxDones = DefaultMaxDones)
        {
            if (string.IsNullOrEmpty(topic) || string.IsNullOrEmpty(text)) return false;
            topic = HintMemoryMath.CleanTopic(topic);
            if (!HintMemory.Pending(topic, maxShows, maxDones)) return false;
            HintMemory.CountShow(topic);
            if (PlatformDetector.IsVR) VrActionToast.Present(text, hand, true, seconds);
            else Hud.Notify("hint:" + topic, text, seconds);
            return true;
        }

        /// <summary>El jugador hizo la acción del tema con éxito (con el tope por defecto, la pista ya no sale).</summary>
        public static void Done(string topic)
        {
            if (string.IsNullOrEmpty(topic)) return;
            HintMemory.CountDone(HintMemoryMath.CleanTopic(topic));
        }

        /// <summary>True si la pista del tema todavía saldría.</summary>
        public static bool Pending(string topic, int maxShows = DefaultMaxShows, int maxDones = DefaultMaxDones) =>
            !string.IsNullOrEmpty(topic) && HintMemory.Pending(HintMemoryMath.CleanTopic(topic), maxShows, maxDones);

        /// <summary>«Volver a mostrar ayudas»: estas pistas, las de lo apuntado y la chuleta de controles.</summary>
        public static void ResetAll() => ControlHintProgress.ResetAll();
    }

    /// <summary>
    /// Temas de las pistas de lo apuntado que pasan a ser de primeras veces (tooltips-primeras18), con sus topes. Los bits coinciden
    /// con <see cref="HoverHintMath"/> (1 agarrar, 2 vista completa, 4 recargar) y suman lo que se aprieta (8) y guardar el tintero (16).
    /// </summary>
    public static class HintTopics
    {
        public const string Grab = "apuntar.agarrar", FullView = "apuntar.vista", Press = "apuntar.apretar", PocketInkwell = "apuntar.tintero";
        /// <summary>Recargar: los éxitos los cuenta <see cref="ActionFeedback"/> por <see cref="ControlHintProgress.Record(PlayerAction)"/>.</summary>
        public static string Reload => HintMemory.ActionTopic(PlayerAction.Reload);

        public const int BitGrab = 1, BitFullView = 2, BitReload = 4, BitPress = 8, BitPocket = 16;

        // Topes: muestras / éxitos. «Agarrar» se va después de unos agarres (pedido de Tamara).
        public const int GrabShows = 10, GrabDones = 3;
        public const int FullViewShows = 8, FullViewDones = 2;
        public const int ReloadShows = 10, ReloadDones = 2;
        public const int PressShows = 10, PressDones = 3;
        public const int PocketShows = 6, PocketDones = 2;

        public static bool Pending(int bit)
        {
            switch (bit)
            {
                case BitGrab: return HintMemory.Pending(Grab, GrabShows, GrabDones);
                case BitFullView: return HintMemory.Pending(FullView, FullViewShows, FullViewDones);
                case BitReload: return HintMemory.Pending(Reload, ReloadShows, ReloadDones);
                case BitPress: return HintMemory.Pending(Press, PressShows, PressDones);
                case BitPocket: return HintMemory.Pending(PocketInkwell, PocketShows, PocketDones);
                default: return true;
            }
        }

        /// <summary>Saca de la máscara de pistas (1, 2, 4) los temas ya aprendidos.</summary>
        public static int FilterMask(int mask)
        {
            if ((mask & BitGrab) != 0 && !Pending(BitGrab)) mask &= ~BitGrab;
            if ((mask & BitFullView) != 0 && !Pending(BitFullView)) mask &= ~BitFullView;
            if ((mask & BitReload) != 0 && !Pending(BitReload)) mask &= ~BitReload;
            return mask;
        }

        /// <summary>Cuenta una muestra de cada tema de <paramref name="bits"/> (al aparecer las pistas, no por frame).</summary>
        public static void CountShows(int bits)
        {
            if ((bits & BitGrab) != 0) HintMemory.CountShow(Grab);
            if ((bits & BitFullView) != 0) HintMemory.CountShow(FullView);
            if ((bits & BitReload) != 0) HintMemory.CountShow(Reload);
            if ((bits & BitPress) != 0) HintMemory.CountShow(Press);
            if ((bits & BitPocket) != 0) HintMemory.CountShow(PocketInkwell);
        }
    }
}
