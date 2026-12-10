using System.Collections.Generic;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// smoke29: «camina» al jugador de la prueba a velocidad fija en CADA paso de fisica (el freno de reposo de PlayerMovement le gana a una
    /// velocidad puesta una vez por tick del Editor, y los ticks no son pasos de fisica). Es un sistema del PlayerLoop (un MonoBehaviour del
    /// Editor no se puede agregar a un objeto) que corre justo despues de los FixedUpdate de los scripts y antes de la simulacion: solo toca
    /// la velocidad horizontal; la vertical, el piso y los escalones los resuelve PlayerMovement como siempre. Solo para el harness.
    /// </summary>
    public static class HarnessSmokeWalker
    {
        private struct WalkerSystem { }

        private static Rigidbody body;
        private static Vector3 direction;
        private static float speed;

        /// <summary>Cuantos pasos de fisica corrio el sistema desde <see cref="Start"/> (para diagnosticar en el smoke).</summary>
        public static int Steps { get; private set; }

        /// <summary>Empieza a caminar <paramref name="rb"/> hacia <paramref name="dir"/> (horizontal, unitaria) a <paramref name="metersPerSecond"/>.</summary>
        public static void Start(Rigidbody rb, Vector3 dir, float metersPerSecond)
        {
            body = rb;
            Steps = 0;
            direction = dir;
            speed = metersPerSecond;
            PlayerLoopSystem loop = PlayerLoop.GetCurrentPlayerLoop();
            if (Find(loop)) return;
            for (int i = 0; i < loop.subSystemList.Length; i++)
            {
                if (loop.subSystemList[i].type != typeof(FixedUpdate)) continue;
                var subs = new List<PlayerLoopSystem>(loop.subSystemList[i].subSystemList);
                int at = subs.FindIndex(s => s.type == typeof(FixedUpdate.ScriptRunBehaviourFixedUpdate));
                subs.Insert(at >= 0 ? at + 1 : 0, new PlayerLoopSystem { type = typeof(WalkerSystem), updateDelegate = Step });
                loop.subSystemList[i].subSystemList = subs.ToArray();
            }
            PlayerLoop.SetPlayerLoop(loop);
        }

        /// <summary>Deja de caminar y saca el sistema del PlayerLoop.</summary>
        public static void Stop()
        {
            body = null;
            PlayerLoopSystem loop = PlayerLoop.GetCurrentPlayerLoop();
            for (int i = 0; i < loop.subSystemList.Length; i++)
            {
                if (loop.subSystemList[i].type != typeof(FixedUpdate)) continue;
                var subs = new List<PlayerLoopSystem>(loop.subSystemList[i].subSystemList);
                subs.RemoveAll(s => s.type == typeof(WalkerSystem));
                loop.subSystemList[i].subSystemList = subs.ToArray();
            }
            PlayerLoop.SetPlayerLoop(loop);
        }

        private static bool Find(PlayerLoopSystem loop)
        {
            if (loop.type == typeof(WalkerSystem)) return true;
            if (loop.subSystemList == null) return false;
            for (int i = 0; i < loop.subSystemList.Length; i++) if (Find(loop.subSystemList[i])) return true;
            return false;
        }

        private static void Step()
        {
            if (body == null) return;
            Steps++;
            Vector3 v = body.linearVelocity;
            body.linearVelocity = new Vector3(direction.x * speed, v.y, direction.z * speed);
        }
    }
}
