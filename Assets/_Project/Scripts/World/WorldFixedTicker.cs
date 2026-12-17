using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// auditoria-quickwins (#5): un solo <c>FixedUpdate</c> para las poblaciones grandes que casi nunca trabajan. Antes cada
    /// <see cref="Respawnable"/> (277 en la pradera) y cada <see cref="Movable"/> (139) tenía su propio <c>FixedUpdate</c>, y Unity cruzaba
    /// de nativo a C# por cada uno en cada paso de física aunque solo preguntaran «¿me toca?». Ahora: los reposicionables se revisan en
    /// ronda (<see cref="RespawnPerStep"/> por paso) y solo se acarrean los movables que alguien lleva. Se crea solo, en Play.
    /// </summary>
    [AddComponentMenu("")]
    public sealed class WorldFixedTicker : MonoBehaviour
    {
        /// <summary>Reposicionables revisados por paso de física (con 277 y 50 Hz, cada uno cada ~0,18 s).</summary>
        public const int RespawnPerStep = 32;

        private static WorldFixedTicker instance;
        private static readonly List<Movable> carried = new List<Movable>(4);
        private int cursor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            carried.Clear();
        }

        /// <summary>Crea el objeto que corre el paso. Idempotente; fuera de Play no hace nada.</summary>
        public static void Ensure()
        {
            if (instance != null || !Application.isPlaying) return;
            var go = new GameObject("WorldFixedTicker");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<WorldFixedTicker>();
        }

        /// <summary>Alta de un movable que alguien lleva (se acarrea cada paso hasta <see cref="StopCarry"/>).</summary>
        internal static void StartCarry(Movable m)
        {
            if (m == null || carried.Contains(m)) return;
            carried.Add(m);
            Ensure();
        }

        internal static void StopCarry(Movable m) => carried.Remove(m);

        private void FixedUpdate()
        {
            for (int i = carried.Count - 1; i >= 0; i--)
            {
                Movable m = carried[i];
                if (m == null) { carried.RemoveAt(i); continue; }
                m.Carry();
            }

            List<Respawnable> all = Respawnable.Registered;
            float now = Time.fixedTime;
            int visits = RoundRobinMath.Visits(all.Count, RespawnPerStep);
            for (int k = 0; k < visits && all.Count > 0; k++)
            {
                cursor = RoundRobinMath.Wrap(cursor, all.Count);
                Respawnable r = all[cursor++];
                if (r != null) r.Check(now);
            }
        }
    }

    /// <summary>Recorrido en ronda de una lista que puede cambiar de tamaño entre pasos. Pura (la fija un test).</summary>
    public static class RoundRobinMath
    {
        /// <summary>Cuántos elementos se visitan en un paso: todos si caben en el presupuesto.</summary>
        public static int Visits(int count, int budget) => count <= 0 || budget <= 0 ? 0 : (count < budget ? count : budget);

        /// <summary>El cursor vuelve a 0 al pasarse del final (también si la lista se achicó).</summary>
        public static int Wrap(int cursor, int count) => cursor < 0 || cursor >= count ? 0 : cursor;
    }
}
