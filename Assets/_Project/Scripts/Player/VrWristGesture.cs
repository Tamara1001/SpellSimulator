using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Estado del gesto «mirar el reloj» de una muñeca (velocidad de la mano y tiempo sostenido), con las reglas puras de
    /// <see cref="VrWristWatchMath"/>. Lo usan los dos menús de muñeca: <see cref="VrWristHotbar"/> (izquierda) y <see cref="VrWristActions"/>
    /// (derecha). Se abre uno solo a la vez: con una muñeca abierta, la otra no abre. Sin allocations por cuadro.
    /// </summary>
    public sealed class VrWristGesture
    {
        private static readonly bool[] open = new bool[2];

        /// <summary>
        /// [Calibración, PC1] Con true escribe en la consola, dos veces por segundo, lo que mide cada muñeca (para ajustar los umbrales
        /// con el visor puesto). Se prende desde un RunCommand en Play: <c>VrWristGesture.LogPoses = true;</c>
        /// </summary>
        public static bool LogPoses;

        /// <summary>True si el menú de esa muñeca está abierto (lo usan la chuleta de la mano y la otra muñeca).</summary>
        public static bool IsOpen(bool right) => open[right ? 1 : 0];

        private readonly bool right;
        private float held, speed, logAt;
        private Vector3 lastPosition;
        private bool hasLast;
        // Cerrado por un botón (Menú, Cinturón aquí): no vuelve a abrir hasta que la muñeca deja la pose.
        private bool latched;

        public VrWristGesture(bool right) { this.right = right; }

        public bool Shown => open[right ? 1 : 0];

        /// <summary>
        /// Un cuadro del gesto. <paramref name="busy"/> lo cierra (menú, libro); <paramref name="blockOpen"/> solo impide abrirlo (gatillo
        /// o agarre de esa mano). Devuelve si el menú queda abierto.
        /// </summary>
        public bool Step(Transform hand, Transform head, bool busy, bool blockOpen, float dt)
        {
            int i = right ? 1 : 0;
            Vector3 position = hand.position;
            if (hasLast && dt > 0f) speed = Mathf.Lerp(speed, (position - lastPosition).magnitude / dt, 0.3f);
            lastPosition = position;
            hasLast = true;
            WristPose pose = VrWristWatchMath.Measure(position, hand.right, hand.forward, right, head.position, head.forward, speed);
            if (latched)
            {
                if (!VrWristWatchMath.Wants(true, pose, false)) latched = false; // con los umbrales de seguir: bajó de verdad
                open[i] = false;
                held = 0f;
                return false;
            }
            bool shown = open[i];
            bool wants = VrWristWatchMath.Wants(shown, pose, busy || (!shown && (blockOpen || open[1 - i])));
            open[i] = VrWristWatchMath.StepDwell(ref held, wants, shown, dt);
            if (LogPoses && Time.unscaledTime >= logAt)
            {
                logAt = Time.unscaledTime + 0.5f;
                Debug.Log($"[Muñeca {(right ? "der" : "izq")}] dorso {pose.Back:0.00} mirada {pose.Gaze:0.00} costado {pose.Across:0.00} " +
                          $"dist {pose.Distance:0.00} vel {pose.Speed:0.00} abierta {open[i]}");
            }
            return open[i];
        }

        /// <summary>Cierra después de apretar un botón que abre otra cosa: no vuelve a abrir hasta bajar o girar la muñeca.</summary>
        public void CloseUntilLowered()
        {
            Close();
            latched = true;
        }

        /// <summary>Cierra sin esperar al gesto (sin mano, sin cámara, al destruir el menú).</summary>
        public void Close()
        {
            open[right ? 1 : 0] = false;
            held = 0f;
            hasLast = false;
        }
    }
}
