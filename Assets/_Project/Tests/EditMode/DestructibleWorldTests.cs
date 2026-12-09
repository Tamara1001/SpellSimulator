using NUnit.Framework;
using SpellSimulator.Core;
using SpellSimulator.Reactions;

namespace SpellSimulator.Tests
{
    /// <summary>destruible22: interruptor «Mundo destruible» (preferencia, anfitrion) y que apagado nada pase a roto.</summary>
    public class DestructibleWorldTests
    {
        private const float Dt = 1f / MagicWorld.TickRate;
        private bool hadKey;
        private int savedValue;

        [SetUp]
        public void SaveUserPref()
        {
            hadKey = UnityEngine.PlayerPrefs.HasKey(DestructibleWorld.OnKey);
            savedValue = UnityEngine.PlayerPrefs.GetInt(DestructibleWorld.OnKey, 1);
            DestructibleWorld.ResetForTests();
        }

        [TearDown]
        public void RestoreUserPref()
        {
            DestructibleWorld.ResetForTests();
            if (hadKey) UnityEngine.PlayerPrefs.SetInt(DestructibleWorld.OnKey, savedValue);
        }

        private static ReactionEvents Run(ref ReactiveState s, MaterialParams m, Exposure e, float seconds, bool canBreak)
        {
            var all = ReactionEvents.None;
            for (float t = 0f; t < seconds; t += Dt) all |= ReactionModel.Step(ref s, m, e, Dt, canBreak);
            return all;
        }

        [Test]
        public void DefaultsOn_AndRemembersThePlayersChoice()
        {
            Assert.IsTrue(DestructibleWorld.On, "prendido por defecto");
            int changes = 0;
            void Count() => changes++;
            DestructibleWorld.Changed += Count;
            try
            {
                Assert.IsTrue(DestructibleWorld.TrySet(false));
                Assert.IsFalse(DestructibleWorld.On);
                Assert.IsFalse(DestructibleWorld.Saved, "queda guardado en las preferencias");
                Assert.IsTrue(DestructibleWorld.TrySet(false));
                Assert.AreEqual(1, changes, "solo avisa cuando cambia");
            }
            finally { DestructibleWorld.Changed -= Count; }
        }

        [Test]
        public void HostDecides_ClientCannotChange_AndLeavingRestoresOwnChoice()
        {
            DestructibleWorld.TrySet(true);
            DestructibleWorld.ApplyFromHost(false);
            Assert.IsFalse(DestructibleWorld.On, "manda el anfitrion");
            Assert.IsTrue(DestructibleWorld.FromHost);
            Assert.IsFalse(DestructibleWorld.TrySet(true), "el cliente no lo cambia");
            Assert.IsFalse(DestructibleWorld.On);
            Assert.IsTrue(DestructibleWorld.Saved, "la preferencia propia no se toca");
            Assert.AreEqual("No (anfitrión)", DestructibleWorld.Label(DestructibleWorld.On, DestructibleWorld.FromHost));
            DestructibleWorld.ClearHost();
            Assert.IsTrue(DestructibleWorld.On, "al salir de la sala vuelve a la propia");
            Assert.IsFalse(DestructibleWorld.FromHost);
        }

        [Test]
        public void NotDestructible_EarthDoesNotBreakWood_NorWearsItDown()
        {
            var s = ReactiveState.Fresh;
            var earth = new Exposure { Impact = 1.2f };
            ReactionEvents events = Run(ref s, MaterialParams.Wood, earth, 1f, false);
            Assert.AreEqual(ReactionEvents.None, events & ReactionEvents.Broken);
            Assert.IsFalse(s.Broken);
            Assert.AreEqual(1f, s.Integrity, "no queda a punto de romperse al prenderlo");

            var on = ReactiveState.Fresh;
            Assert.AreNotEqual(ReactionEvents.None, Run(ref on, MaterialParams.Wood, earth, 1f, true) & ReactionEvents.Broken, "prendido se rompe como siempre");
        }

        [Test]
        public void NotDestructible_BurnedWoodStaysCharred()
        {
            var s = ReactiveState.Fresh;
            Run(ref s, MaterialParams.Wood, new Exposure { Heat = 3f }, 1f, false);
            Assert.IsTrue(s.Burning, "el fuego sigue funcionando");
            ReactionEvents events = Run(ref s, MaterialParams.Wood, default, 13f, false);
            Assert.AreNotEqual(ReactionEvents.None, events & ReactionEvents.BurnedOut, "se consume");
            Assert.AreEqual(ReactionEvents.None, events & ReactionEvents.Broken, "pero no se parte");
            Assert.IsFalse(s.Broken);
            Assert.AreEqual(1f, s.BurnProgress);
        }
    }
}
