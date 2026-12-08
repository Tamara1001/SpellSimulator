namespace SpellSimulator.Lab
{
    /// <summary>
    /// Estado de las lentes de tinta del laboratorio: <see cref="Visible"/> lo ponen las <see cref="InkLenses"/> y el reinicio del
    /// mundo, y lo leen <see cref="LabLensGate"/> y <see cref="LabGazeTagPresenter"/>. Antes era el overlay v5 (32 etiquetas TMP y 8
    /// flechas que se creaban, precalentaban y suscribian a SpellCompiled sin dibujar nada: KI L8 de HUD_ANALISIS); de el queda solo
    /// el estado. Se conserva el nombre para no tocar a quien lo usa.
    /// </summary>
    public static class LabOverlay
    {
        private static bool visible;

        /// <summary>Lentes puestas (false por defecto). Las lentes lo encienden; el reinicio del mundo lo apaga.</summary>
        public static bool Visible
        {
            get => visible;
            set
            {
                if (visible == value) return;
                visible = value;
                VisibleChanged?.Invoke(value);
            }
        }

        /// <summary>Se emite cuando <see cref="Visible"/> cambia.</summary>
        public static event System.Action<bool> VisibleChanged;

        // Con Enter Play Mode sin recarga de dominio el estado estatico sobreviviria entre sesiones de Play.
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            visible = false;
            VisibleChanged = null;
        }
    }
}
