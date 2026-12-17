using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>Quien crea piezas a través de <see cref="SpawnQueue"/>: recibe el pedido cuando le toca.</summary>
    public interface IQueuedSpawner
    {
        /// <summary>Crear ahora la pieza del pedido <paramref name="slot"/> (si todavía hace falta).</summary>
        void SpawnQueued(int slot);
    }

    /// <summary>
    /// auditoria-quickwins (#10): las primeras piezas de exhibidores, puntos de reposición y pilas de lienzos se crean de a pocas por
    /// cuadro, primero las más cercanas a la cámara. Antes eran ~80 <c>Instantiate</c> (cada uno con lienzo, textura y material) en el
    /// primer o segundo cuadro de la pradera, todos en el Archivo aunque el jugador estuviera lejos: carga más larga y un tirón.
    /// Sin clausuras: cada pedido es (spawner, hueco, posición). Fuera de Play se crea en el acto (tests, Editor).
    /// </summary>
    public static class SpawnQueue
    {
        private struct Request
        {
            public IQueuedSpawner Spawner;
            public Object Owner;   // para saber si el spawner se destruyó (comparación de Unity)
            public int Slot;
            public Vector3 Position;
        }

        private static readonly List<Request> queue = new List<Request>(128);
        private static readonly List<Vector3> positions = new List<Vector3>(128);
        private static System.Action tick;
        private static bool hooked;

        /// <summary>Pedidos que esperan su cuadro (para medir y para el harness).</summary>
        public static int Pending => queue.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            queue.Clear();
            positions.Clear();
            hooked = false;   // FrameBudget vacía su evento en el mismo momento
        }

        /// <summary>Pide crear la pieza <paramref name="slot"/> de <paramref name="spawner"/> en <paramref name="position"/>.</summary>
        public static void Enqueue<T>(T spawner, int slot, Vector3 position) where T : Object, IQueuedSpawner
        {
            if (!Application.isPlaying) { spawner.SpawnQueued(slot); return; }
            queue.Add(new Request { Spawner = spawner, Owner = spawner, Slot = slot, Position = position });
            if (hooked) return;
            tick ??= Tick;
            Rendering.FrameBudget.Ensure();
            Rendering.FrameBudget.FrameStarted += tick;
            hooked = true;
        }

        private static void Tick()
        {
            if (queue.Count == 0) return;
            Camera cam = Camera.main;
            Vector3 eye = cam != null ? cam.transform.position : Vector3.zero;
            int budget = SpawnQueueMath.PerFrame(Player.PlatformDetector.IsVR);
            while (budget > 0 && queue.Count > 0)
            {
                positions.Clear();
                for (int i = 0; i < queue.Count; i++) positions.Add(queue[i].Position);
                int best = SpawnQueueMath.Nearest(positions, eye);
                Request r = queue[best];
                queue[best] = queue[queue.Count - 1];
                queue.RemoveAt(queue.Count - 1);
                if (r.Owner == null) continue;   // el spawner se destruyó mientras esperaba: no gasta presupuesto
                r.Spawner.SpawnQueued(r.Slot);
                budget--;
            }
        }
    }

    /// <summary>Reglas de la cola de spawn. Pura (la fija un test).</summary>
    public static class SpawnQueueMath
    {
        /// <summary>Piezas por cuadro: 3 en el visor (lo pide la auditoría), 6 en PC.</summary>
        public static int PerFrame(bool vr) => vr ? 3 : 6;

        /// <summary>Índice de la posición más cercana a <paramref name="eye"/> (el primero en empate); -1 si no hay ninguna.</summary>
        public static int Nearest(IReadOnlyList<Vector3> positions, Vector3 eye)
        {
            int best = -1;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < positions.Count; i++)
            {
                Vector3 d = positions[i] - eye;
                float sqr = d.x * d.x + d.y * d.y + d.z * d.z;
                if (sqr < bestSqr) { bestSqr = sqr; best = i; }
            }
            return best;
        }
    }
}
