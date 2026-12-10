using System;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Core;

namespace SpellSimulator.Tests
{
    /// <summary>optim27b: reglas de la sala que elige el anfitrión («Jugadores» y «Mundo vivo»), su byte de red y sus textos.</summary>
    public class RoomRulesTests
    {
        private bool hadLiving, hadPlayers;
        private int savedLiving, savedPlayers;
        private int changes;
        private Action onChanged;

        [SetUp]
        public void SaveUserPrefs()
        {
            hadLiving = PlayerPrefs.HasKey(RoomRules.LivingKey);
            hadPlayers = PlayerPrefs.HasKey(RoomRules.PlayersKey);
            savedLiving = PlayerPrefs.GetInt(RoomRules.LivingKey, 1);
            savedPlayers = PlayerPrefs.GetInt(RoomRules.PlayersKey, RoomRules.MaxPlayers);
            RoomRules.ResetForTests();
            changes = 0;
            onChanged = () => changes++;
            RoomRules.Changed += onChanged;
        }

        [TearDown]
        public void RestoreUserPrefs()
        {
            RoomRules.Changed -= onChanged;
            RoomRules.ResetForTests();
            if (hadLiving) PlayerPrefs.SetInt(RoomRules.LivingKey, savedLiving);
            if (hadPlayers) PlayerPrefs.SetInt(RoomRules.PlayersKey, savedPlayers);
        }

        [Test]
        public void Players_DefaultFour_ClampedTwoToFour_NoWrap()
        {
            Assert.AreEqual(4, RoomRules.SavedMaxPlayers, "4 si nunca se tocó");
            Assert.AreEqual(3, RoomRules.StepPlayers(4, -1));
            Assert.AreEqual(2, RoomRules.StepPlayers(2, -1), "abajo de 2 no baja");
            Assert.AreEqual(4, RoomRules.StepPlayers(4, +1), "arriba de 4 no sube ni da la vuelta");
            Assert.AreEqual(3, RoomRules.StepPlayers(9, -5), "valor guardado roto: se acota antes de mover");
            RoomRules.SetMaxPlayers(2);
            Assert.AreEqual(2, RoomRules.SavedMaxPlayers);
            RoomRules.SetMaxPlayers(7);
            Assert.AreEqual(4, RoomRules.SavedMaxPlayers, "se guarda acotado");
            PlayerPrefs.SetInt(RoomRules.PlayersKey, 1);
            Assert.AreEqual(2, RoomRules.SavedMaxPlayers, "lo guardado fuera de rango se lee acotado");
            Assert.AreEqual("3", RoomRules.PlayersLabel(3));
        }

        [Test]
        public void LivingWorld_AlwaysOnOutsideARoom()
        {
            Assert.IsTrue(RoomRules.LivingWorld, "prendido por defecto");
            Assert.IsTrue(RoomRules.TrySetLivingWorld(false));
            Assert.IsFalse(RoomRules.SavedLivingWorld, "la preferencia se guarda");
            Assert.IsTrue(RoomRules.LivingWorld, "fuera de sala el mundo sigue vivo");
            Assert.AreEqual(0, changes, "fuera de sala no cambia el valor efectivo");
            Assert.AreEqual("No (en tus salas)", RoomRules.CurrentLabel());
        }

        [Test]
        public void LivingWorld_HostUsesItsChoice_AndCanChangeIt()
        {
            RoomRules.TrySetLivingWorld(false);
            RoomRules.BeginHosting();
            Assert.IsFalse(RoomRules.LivingWorld, "en la sala propia vale lo elegido");
            Assert.AreEqual(1, changes);
            Assert.AreEqual("No", RoomRules.CurrentLabel());
            Assert.IsTrue(RoomRules.ToggleLivingWorld(), "el anfitrión lo puede cambiar en la sala");
            Assert.IsTrue(RoomRules.LivingWorld);
            Assert.AreEqual(2, changes, "y avisa (para mandarlo a los clientes)");
            RoomRules.TrySetLivingWorld(false);
            RoomRules.EndRoom();
            Assert.IsTrue(RoomRules.LivingWorld, "al cerrar la sala vuelve a estar vivo");
            Assert.AreEqual(4, changes);
        }

        [Test]
        public void LivingWorld_ClientFollowsHost_AndCannotChangeIt()
        {
            RoomRules.ApplyFromHost(false);
            Assert.IsFalse(RoomRules.LivingWorld);
            Assert.IsTrue(RoomRules.FromHost);
            Assert.IsFalse(RoomRules.TrySetLivingWorld(true), "el cliente no lo cambia");
            Assert.IsFalse(RoomRules.LivingWorld);
            Assert.IsTrue(RoomRules.SavedLivingWorld, "ni toca su preferencia");
            Assert.AreEqual("No (anfitrión)", RoomRules.CurrentLabel());
            RoomRules.EndRoom();
            Assert.IsTrue(RoomRules.LivingWorld, "al salir vuelve a estar vivo");
            Assert.IsFalse(RoomRules.FromHost);
            Assert.AreEqual(2, changes);
            RoomRules.EndRoom();
            Assert.AreEqual(2, changes, "salir dos veces no avisa de nuevo");
        }

        [Test]
        public void Effective_Table()
        {
            Assert.IsTrue(RoomRules.Effective(false, false, false, false), "sin sala: vivo aunque la preferencia diga que no");
            Assert.IsFalse(RoomRules.Effective(true, false, true, false), "anfitrión: su preferencia");
            Assert.IsFalse(RoomRules.Effective(false, true, false, true), "cliente: lo del anfitrión");
            Assert.IsTrue(RoomRules.Effective(false, true, true, false));
        }

        [Test]
        public void WorldFlags_RoundTrip_AndOldHostMeansLiving()
        {
            foreach (bool destructible in new[] { false, true })
            foreach (bool living in new[] { false, true })
            {
                byte b = RoomRules.PackWorldFlags(destructible, living);
                Assert.AreEqual(destructible, RoomRules.UnpackDestructible(b));
                Assert.AreEqual(living, RoomRules.UnpackLiving(b));
            }
            Assert.AreEqual(1, RoomRules.PackWorldFlags(true, true), "vivo y destruible = el byte de destruible22");
            Assert.IsTrue(RoomRules.UnpackLiving(1), "un anfitrión de antes de optim27b (solo bit 0) = mundo vivo");
            Assert.IsTrue(RoomRules.UnpackLiving(0));
        }

        [Test]
        public void Labels()
        {
            Assert.AreEqual("Sí (anfitrión)", RoomRules.Label(false, false, true, true));
            Assert.AreEqual("Sí", RoomRules.Label(true, true, false, true));
            Assert.AreEqual("Sí", RoomRules.Label(true, false, false, true));
            Assert.AreEqual("No (en tus salas)", RoomRules.Label(false, false, false, true));
            Assert.AreEqual("▸ Más opciones", RoomRules.MoreOptionsLabel(false));
            Assert.AreEqual("▾ Menos opciones", RoomRules.MoreOptionsLabel(true));
        }
    }
}
