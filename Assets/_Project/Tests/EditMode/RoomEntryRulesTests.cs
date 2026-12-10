using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Net;

namespace SpellSimulator.Tests
{
    /// <summary>inicio27: qué se limpia al entrar a una sala y al salir, y el kit inicial con el tutorial salteado.</summary>
    public class RoomEntryRulesTests
    {
        [Test]
        public void BeforeConnect_ClearsHandsCartridgesAndWorld_ButDoesNotMoveThePlayer()
        {
            CleanStart c = RoomEntryRules.For(RoomStep.BeforeConnect, false);
            Assert.IsTrue(c.ClearHands);
            Assert.IsTrue(c.ClearCartridges);
            Assert.IsTrue(c.ResetWorld, "el anfitrión abre la sala con el mundo inicial; un cliente no arrastra lienzos ni hechizos");
            Assert.IsFalse(c.PlaceAtNexus, "el lugar lo pone la entrada, con el nexo de la sala");
        }

        [Test]
        public void BeforeConnect_AlreadyInARoom_TouchesNothing()
        {
            Assert.IsFalse(RoomEntryRules.For(RoomStep.BeforeConnect, true).Any);
        }

        [Test]
        public void Entered_EmptyHandsAtTheRoomNexus_WithoutResettingTheHostWorld()
        {
            CleanStart c = RoomEntryRules.For(RoomStep.Entered, true);
            Assert.IsTrue(c.ClearHands);
            Assert.IsTrue(c.PlaceAtNexus);
            Assert.IsFalse(c.ResetWorld, "en un cliente reiniciar le pediría al anfitrión reiniciar a todos");
            Assert.IsFalse(c.ClearCartridges, "ya se vaciaron antes de conectar; el kit suma el suyo");
            Assert.IsFalse(RoomEntryRules.For(RoomStep.Entered, false).Any);
        }

        [Test]
        public void Left_EverythingBackToTheStart()
        {
            CleanStart c = RoomEntryRules.For(RoomStep.Left, false);
            Assert.IsTrue(c.ClearHands && c.ClearCartridges && c.ResetWorld && c.PlaceAtNexus);
        }

        [Test]
        public void Left_WaitsForTheSessionToCloseOrTheTimeout()
        {
            Assert.IsFalse(RoomEntryRules.LeftReady(true, true, 0.5f));
            Assert.IsFalse(RoomEntryRules.LeftReady(false, true, 0.5f), "el mundo compartido todavía no terminó: el cliente volvería a copiar al anfitrión");
            Assert.IsTrue(RoomEntryRules.LeftReady(false, false, 0f));
            Assert.IsTrue(RoomEntryRules.LeftReady(true, true, RoomEntryRules.WaitSeconds));
        }

        [Test]
        public void Kit_OnlyInARoomWithTheTutorialSkipped()
        {
            Assert.IsTrue(StarterKitRules.Wanted(true, true));
            Assert.IsFalse(StarterKitRules.Wanted(true, false), "con el tutorial las herramientas se juntan en la torre");
            Assert.IsFalse(StarterKitRules.Wanted(false, true), "en el modo Libre no hay kit");
        }

        [Test]
        public void Kit_OneNormalInkCartridge_NotDuplicatedOnReentry()
        {
            Assert.AreEqual(InkKind.Normal, StarterKitRules.CartridgeKind);
            Assert.AreEqual(1, StarterKitRules.MissingCartridges(0));
            Assert.AreEqual(0, StarterKitRules.MissingCartridges(1));
            Assert.AreEqual(0, StarterKitRules.MissingCartridges(3));
            Assert.AreEqual(1, StarterKitRules.MissingCartridges(-2));
        }

        [Test]
        public void Kit_CartridgeFitsAnEmptyStock()
        {
            var stock = new InkCartridgeStock();
            int missing = StarterKitRules.MissingCartridges(stock.CartridgeCount(StarterKitRules.CartridgeKind));
            for (int i = 0; i < missing; i++) Assert.IsTrue(stock.TryAdd(StarterKitRules.CartridgeKind));
            Assert.AreEqual(1, stock.CartridgeCount(InkKind.Normal));
            Assert.AreEqual(InkCartridgeStock.UsesPerCartridge, stock.UsesLeft(InkKind.Normal));
        }

        [Test]
        public void Kit_HostSpawnsOncePerPlayer_RepeatsTheNoticeAndCapsAbuse()
        {
            Assert.AreEqual(PenGrant.Spawn, StarterKitRules.Grant(false, 0));
            Assert.AreEqual(PenGrant.Resend, StarterKitRules.Grant(true, 1), "un pedido repetido no crea otra pluma");
            Assert.AreEqual(PenGrant.Spawn, StarterKitRules.Grant(false, 1), "si la perdió (se destruyó) se le da otra");
            Assert.AreEqual(PenGrant.Ignore, StarterKitRules.Grant(false, StarterKitRules.MaxGrantsPerPlayer));
        }

        [Test]
        public void Kit_RequestIsResentAFewTimes()
        {
            Assert.IsFalse(StarterKitRules.ShouldResend(true, 1f, 1));
            Assert.IsTrue(StarterKitRules.ShouldResend(true, StarterKitRules.ResendSeconds, 1));
            Assert.IsFalse(StarterKitRules.ShouldResend(false, 10f, 1), "ya respondió");
            Assert.IsFalse(StarterKitRules.ShouldResend(true, 10f, StarterKitRules.MaxRequests));
        }

        [Test]
        public void Kit_PenIsTakenOnlyWithItsCopyAndTheOwnId()
        {
            Assert.IsTrue(StarterKitRules.CanTake(true, 2, 2UL));
            Assert.IsTrue(StarterKitRules.CanTake(true, 0, 0UL), "el anfitrión");
            Assert.IsFalse(StarterKitRules.CanTake(false, 2, 2UL), "la copia todavía no llegó");
            Assert.IsFalse(StarterKitRules.CanTake(true, 0, 2UL), "sin avatar el id vale 0: el agarre quedaría a nombre del anfitrión");
        }

        [Test]
        public void Kit_PenAppearsAboveThePlayerNexus()
        {
            Vector3 nexus = new Vector3(4f, 2f, -3f);
            Vector3 spot = StarterKitRules.PenSpot(nexus);
            Assert.AreEqual(nexus.x, spot.x, 1e-5f);
            Assert.AreEqual(nexus.z, spot.z, 1e-5f);
            Assert.Greater(spot.y, nexus.y);
        }

        [Test]
        public void Replace_OnlyIfPlacedWithAnotherIdAndStillThere()
        {
            Assert.IsTrue(StarterKitRules.ShouldReplace(0, 2, 0.2f), "apareció en el lugar del anfitrión");
            Assert.IsFalse(StarterKitRules.ShouldReplace(2, 2, 0f));
            Assert.IsFalse(StarterKitRules.ShouldReplace(0, 2, 5f), "ya caminó: no se lo mueve");
        }
    }
}
