using System.Collections;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Net
{
    /// <summary>
    /// inicio27: lo que se limpia al pasar del modo Libre a una sala y de vuelta (qué en cada paso: <see cref="RoomEntryRules.For"/>). El
    /// menú llama a <see cref="BeforeConnect"/> al crear o unirse y a <see cref="AfterLeave"/> al salir o perder la sala. Al entrar, el lugar
    /// del nexo y las manos vacías los pone <see cref="PlayerSpawn.Begin"/>, y el kit, <see cref="NetStarterKit"/>.
    /// </summary>
    public static class RoomFreshStart
    {
        /// <summary>Antes de conectar (sin sala todavía): manos y cartuchos vacíos y el mundo en su estado inicial, de esta máquina sola.</summary>
        public static void BeforeConnect()
        {
            CleanStart clean = RoomEntryRules.For(RoomStep.BeforeConnect, NetSession.InRoom);
            if (!clean.Any) return;
            Apply(clean, "antes de entrar a la sala");
        }

        /// <summary>
        /// Al salir: espera a que la sesión esté cerrada del todo (antes, el reinicio corría con la sala abierta y un cliente volvía a copiar
        /// las poses del anfitrión) y deja manos, cartuchos y mundo como al empezar, con el jugador en el nexo. Correr como corrutina.
        /// </summary>
        public static IEnumerator AfterLeave()
        {
            float start = Time.unscaledTime;
            while (!RoomEntryRules.LeftReady(NetSession.InRoom, NetWorld.Active != null, Time.unscaledTime - start)) yield return null;
            yield return null; // un cuadro más: NetWorld.End destruye las copias al final del cuadro
            if (NetSession.InRoom) yield break; // ya se entró a otra sala: esa entrada limpia lo suyo
            Apply(RoomEntryRules.For(RoomStep.Left, false), "al salir de la sala");
        }

        private static void Apply(CleanStart clean, string when)
        {
            PlayerInteractor interactor = Object.FindFirstObjectByType<PlayerInteractor>();
            if (clean.ClearHands && interactor != null)
            {
                try { interactor.ClearHands(); }
                catch (System.Exception e) { Debug.LogException(e); }
            }
            if (clean.ClearCartridges)
            {
                InkSupply supply = interactor != null && interactor.TryGetComponent(out InkSupply own) ? own : Object.FindFirstObjectByType<InkSupply>();
                if (supply != null) supply.Cartridges.Clear();
            }
            if (clean.ResetWorld)
            {
                var world = Object.FindFirstObjectByType<Reactions.MagicWorld>();
                if (world != null) world.ResetWorld();
            }
            if (clean.PlaceAtNexus)
            {
                PlayerSpawn spawn = Object.FindFirstObjectByType<PlayerSpawn>();
                if (spawn != null) spawn.PlaceAtNexus();
            }
            Debug.Log("[Sala] arranque limpio " + when);
        }
    }
}
