using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Cuerpos que reflejan los espejos falsos (espejo18, <see cref="PlanarMirror"/>): el cuerpo del vestidor del jugador local y
    /// los de los jugadores remotos (los registra <c>PlayerAvatar</c> al armarlos). Los destruidos se limpian solos.
    /// </summary>
    public static class MirrorSubjects
    {
        private static readonly List<Transform> all = new List<Transform>(8);

        /// <summary>Los cuerpos registrados (puede haber destruidos: comparar con null).</summary>
        public static IReadOnlyList<Transform> All => all;

        /// <summary>
        /// avatar23: sube cada vez que cambia el aspecto de algún cuerpo (vestidor, aspecto que llega por red, manitos). Las copias del espejo
        /// lo comparan y se ponen al día en el mismo cuadro (antes esperaban hasta 30 cuadros).
        /// </summary>
        public static int Version { get; private set; }

        /// <summary>avatar23: avisa que cambió el aspecto de un cuerpo (lo llaman AvatarAppearance y las manitos).</summary>
        public static void Touch() => Version++;

        private static readonly Transform[] held = new Transform[2];

        /// <summary>
        /// espejo30: lo que el jugador local tiene agarrado (una entrada por mano; null = nada). No cuelga del cuerpo, así que el espejo
        /// lo refleja aparte. Lo llena <c>PlayerAvatar</c> cada cuadro (PC y VR).
        /// </summary>
        public static Transform[] Held => held;

        /// <summary>espejo30: anota lo agarrado por una mano (0 izquierda, 1 derecha).</summary>
        public static void SetHeld(int hand, Transform item) => held[hand & 1] = item;

        /// <summary>Suma un cuerpo (la raiz del modelo, con sus SkinnedMeshRenderer y el pelo colgando).</summary>
        public static void Register(Transform body)
        {
            if (body == null || all.Contains(body)) return;
            Prune();
            all.Add(body);
        }

        /// <summary>Saca los cuerpos destruidos.</summary>
        public static void Prune()
        {
            for (int i = all.Count - 1; i >= 0; i--) if (all[i] == null) all.RemoveAt(i);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { all.Clear(); Version = 0; held[0] = held[1] = null; }
    }
}
