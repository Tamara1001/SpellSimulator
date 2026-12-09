using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Qué herramienta está dibujando, borrando o limpiando sobre un lienzo ahora (null si ninguna), a partir de
    /// <see cref="PhysicalTool.UseChanged"/>. Cubre también el trazo por contacto de la punta en VR, que no pasa por el botón de usar.
    /// Lo leen las pistas de lo apuntado para no ofrecer «Agarrar» mientras hay un trazo en curso (tooltips18). Sin allocations: guarda
    /// una referencia; si la herramienta se destruye a mitad de trazo, el null de Unity la da por terminada.
    /// </summary>
    public static class ToolUseTracker
    {
        private static PhysicalTool current;

        /// <summary>Hay una herramienta dibujando, borrando o limpiando ahora.</summary>
        public static bool Active => current != null && current.isActiveAndEnabled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Init()
        {
            current = null;
            PhysicalTool.UseChanged -= OnUseChanged;
            PhysicalTool.UseChanged += OnUseChanged;
        }

        private static void OnUseChanged(PhysicalTool tool, bool inUse)
        {
            if (inUse) current = tool;
            else if (current == tool) current = null;
        }
    }
}
