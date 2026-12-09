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
        private static void ResetStatics() => all.Clear();
    }
}
