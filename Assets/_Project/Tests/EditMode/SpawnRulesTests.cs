using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests
{
    /// <summary>Donde aparece el jugador: terraza (tutorial), nexo (salteo y reaparicion). Docs/MAPA_FLUJO_PLAN.md, D19-D23.</summary>
    public class SpawnRulesTests
    {
        [Test]
        public void TerraceHeight_MatchesTheTower()
        {
            Assert.AreEqual(TowerBuilder.TerraceY, SpawnRules.TerraceHeight, 0.001f);
        }

        [Test]
        public void Tutorial_StartsPastTheStairHoleLookingAtTheBeam()
        {
            Vector3 p = SpawnRules.Start(false, out float yaw);
            Vector2 tower = ValleyShape.TowerCenter;
            Vector2 local = new Vector2(p.x, p.z) - tower;
            Assert.Less(local.magnitude, TowerBuilder.TerraceRadius - 0.6f, "tiene que caer dentro de la terraza");
            Assert.Greater(p.y, ValleyShape.Height(tower.x, tower.y) + TowerBuilder.TerraceY);
            // terraza18 (Tamara, 2026-12-08): ya no en el balcon angosto del norte (r 6,6 a 90, rumbo 115) sino justo donde termina el
            // hueco de la escalera (r 5,8 a 50 grados), con todo el ancho de la terraza, mirando a la viga (rumbo 160).
            Assert.AreEqual(160f, yaw, 0.01f);
            Assert.AreEqual(5.8f, local.magnitude, 0.05f);
            float angle = Mathf.Repeat(Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg, 360f);
            Assert.AreEqual(50f, angle, 0.5f);
            Assert.Less(angle, MapTutorial.HoleFrom, "fuera del hueco de la escalera");
            Assert.Greater(local.magnitude, TowerBuilder.RampInner + 1f, "lejos de la baranda interior");
        }

        [Test]
        public void SkippedTutorial_StartsAtTheNexus()
        {
            Vector3 p = SpawnRules.Start(true, out _);
            Assert.AreEqual(ValleyShape.Spawn.x, p.x, 0.001f);
            Assert.AreEqual(ValleyShape.Spawn.y, p.z, 0.001f);
            Assert.AreEqual(SpawnRules.Nexus, p);
            Assert.Greater(p.y, ValleyShape.Height(p.x, p.z));
        }

        [Test]
        public void FellOut_OnlyBelowTheWorld()
        {
            Assert.IsFalse(SpawnRules.FellOut(-2f), "el fondo del lago no es una caida");
            Assert.IsFalse(SpawnRules.FellOut(SpawnRules.Nexus.y));
            Assert.IsTrue(SpawnRules.FellOut(SpawnRules.FallHeight - 0.1f));
        }

        [Test]
        public void FellFromSpawn_OnlyWhenFeetDropWellBelowTheTerraceFloor()
        {
            // KI-190: el pivote aparece BodyLift sobre el piso; caer hasta el piso (o un escalon) no es caerse del balcon.
            float spawnY = SpawnRules.Terrace.y, floor = spawnY - SpawnRules.BodyLift;
            Assert.IsFalse(SpawnRules.FellFromSpawn(spawnY, floor));
            Assert.IsFalse(SpawnRules.FellFromSpawn(spawnY, floor - 0.5f));
            Assert.IsTrue(SpawnRules.FellFromSpawn(spawnY, floor - SpawnRules.SpawnGuardDrop - 0.05f));
        }

        [Test]
        public void MapBoard_IsNextToTheNexusAndOffThePaths()
        {
            Vector2 board = SpawnRules.MapBoard;
            float d = Vector2.Distance(board, ValleyShape.Spawn);
            Assert.That(d, Is.InRange(3f, 7f), "el tablero se tiene que leer desde el nexo");
            Assert.Greater(ValleyShape.PathDistance(board.x, board.y), ValleyShape.PathWidth * 0.5f + 0.9f, "el tablero pisa un camino");
            Assert.IsFalse(ValleyShape.CanPlantTree(board.x, board.y), "no puede crecer un arbol sobre el tablero");
        }

        [Test]
        public void NexusFor_SpreadsPlayersOfARoom()
        {
            // mpbarrido25: en red cada jugador aparece en su lugar del nexo (antes, uno dentro del otro).
            Assert.AreEqual(Vector2.zero, SpawnRules.SpreadOffset(0), "el anfitrión, en el centro");
            for (int a = 1; a <= 5; a++)
            {
                Assert.AreEqual(SpawnRules.NexusSpread, SpawnRules.SpreadOffset(a).magnitude, 1e-4f);
                for (int b = 0; b < a; b++)
                    Assert.Greater(Vector2.Distance(SpawnRules.SpreadOffset(a), SpawnRules.SpreadOffset(b)), 0.9f, $"jugadores {a} y {b} separados");
            }
            Vector3 host = SpawnRules.NexusFor(0);
            Assert.AreEqual(SpawnRules.Nexus, host, "id 0: el nexo de siempre");
            Vector3 guest = SpawnRules.NexusFor(1);
            Assert.AreEqual(ValleyShape.Height(guest.x, guest.z) + SpawnRules.BodyLift, guest.y, 1e-4f, "a la altura del terreno de su punto");
        }
    }
}
