using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Net
{
    /// <summary>
    /// mpbarrido25d: los ejercicios de física del tutorial (dejar el papel flotando o parado, la diana, fijar en el aire y borrar) los decide
    /// el anfitrión y les avisa a los demás (<see cref="TutorialExerciseRules.SharedByHost"/>). En un cliente los cuerpos compartidos van
    /// cinemáticos y sin flotar propio, así que esos ejercicios no se completaban nunca. El anfitrión ve la caja del cliente pegar en la diana y
    /// su papel quedar flotando. El resto de los ejercicios se cuenta en la máquina de cada jugador, como el progreso. Mensaje con nombre, sin
    /// NetworkObject. Quien entra tarde no recibe los ya hechos (el progreso es de cada uno).
    /// </summary>
    public sealed class NetTutorial
    {
        private const string MDone = "tut.ex";

        private readonly NetworkManager nm;
        private readonly bool isServer;

        public NetTutorial(NetworkManager manager)
        {
            nm = manager;
            isServer = manager.IsServer;
        }

        public void Begin()
        {
            nm.CustomMessagingManager.RegisterNamedMessageHandler(MDone, OnDone);
            if (isServer) TutorialExercise.Completed += OnCompleted;
        }

        public void End()
        {
            TutorialExercise.Completed -= OnCompleted;
            if (nm != null && nm.CustomMessagingManager != null) nm.CustomMessagingManager.UnregisterNamedMessageHandler(MDone);
        }

        private void OnCompleted(TutorialExercise exercise)
        {
            if (exercise == null || !TutorialExerciseRules.SharedByHost(exercise.Mode)) return;
            using (var w = new FastBufferWriter(1 + 12, Allocator.Temp))
            {
                w.WriteValueSafe((byte)exercise.Mode);
                w.WriteValueSafe(exercise.transform.position);
                nm.CustomMessagingManager.SendNamedMessageToAll(MDone, w, NetworkDelivery.Reliable);
            }
        }

        private void OnDone(ulong sender, FastBufferReader r)
        {
            if (isServer) return;
            r.ReadValueSafe(out byte kind);
            r.ReadValueSafe(out Vector3 spot);
            var mode = (TutorialExercise.Kind)kind;
            if (!TutorialExerciseRules.SharedByHost(mode)) return;
            TutorialExercise exercise = TutorialExercise.Find(mode, spot);
            if (exercise != null && !exercise.Done) exercise.Complete();
        }
    }
}
