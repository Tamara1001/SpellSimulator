using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Tests.EditMode
{
    public class StructureBreakMathTests
    {
        [Test]
        public void Targets_AreCabinsCragsStonesShrineAndBazaarStalls_Only()
        {
            Assert.IsTrue(StructureBreakMath.IsTarget("Struct_Cabin_1", "Structures", "Map"));
            Assert.IsTrue(StructureBreakMath.IsTarget("Struct_Crag_3", null, null));
            Assert.IsTrue(StructureBreakMath.IsTarget("Struct_StoneCircle", null, null));
            Assert.IsTrue(StructureBreakMath.IsTarget("Struct_Shrine", null, null));
            Assert.IsTrue(StructureBreakMath.IsTarget("Frame", "Tienda de plumas", StructureBreakMath.BazaarRoot));
            Assert.IsFalse(StructureBreakMath.IsTarget("Frame", "Otra cosa", "Map"), "una malla Frame fuera del bazar");
            Assert.IsFalse(StructureBreakMath.IsTarget("RecyclingAltar", "Struct_Shrine", "Structures"));
            Assert.IsFalse(StructureBreakMath.IsTarget("Struct_Watchtower", null, null));
            Assert.IsFalse(StructureBreakMath.IsTarget("Struct_Archive", null, null));
            Assert.IsFalse(StructureBreakMath.IsTarget("Struct_EarthWorkshop", null, null));
            Assert.IsFalse(StructureBreakMath.IsTarget("Tut_Earth_CrushWall", null, null));
            Assert.IsFalse(StructureBreakMath.IsTarget("Tower", null, null));
        }

        [Test]
        public void Debris_FollowsTheMaterial()
        {
            Assert.AreEqual(StructureBreakMath.Debris.Wood, StructureBreakMath.DebrisFor("Struct_Cabin_2", null, null));
            Assert.AreEqual(StructureBreakMath.Debris.Wood, StructureBreakMath.DebrisFor("Frame", "Puesto de tintas", StructureBreakMath.BazaarRoot));
            Assert.AreEqual(StructureBreakMath.Debris.Stone, StructureBreakMath.DebrisFor("Struct_Crag_0", null, null));
            Assert.AreEqual(StructureBreakMath.Debris.Stone, StructureBreakMath.DebrisFor("Struct_Shrine", null, null));
            Assert.AreEqual(StructureBreakMath.Debris.Default, StructureBreakMath.DebrisFor("Tut_Archive_CrushBlock", null, null));
        }

        [Test]
        public void Radius_GrowsWithImpulse_WithinHalfToOneMeter()
        {
            Assert.AreEqual(0.5f, StructureBreakMath.RadiusFor(StructureBreakMath.MinImpulse), 1e-5f);
            Assert.AreEqual(0.75f, StructureBreakMath.RadiusFor(1600f), 1e-5f);
            Assert.AreEqual(1f, StructureBreakMath.RadiusFor(50000f), 1e-5f);
        }

        [Test]
        public void FloorAndFlatRoofFaces_AreNeverCut()
        {
            Assert.IsTrue(StructureBreakMath.FloorFace(Vector3.up));
            Assert.IsTrue(StructureBreakMath.FloorFace(Vector3.down));
            Assert.IsTrue(StructureBreakMath.FloorFace(new Vector3(0.3f, 0.95f, 0f)));
            Assert.IsFalse(StructureBreakMath.FloorFace(Vector3.right));
            Assert.IsFalse(StructureBreakMath.FloorFace(new Vector3(1f, 0.6f, 0f)), "pared algo inclinada");
        }

        [Test]
        public void Tower_OnlyShellAndRoofBreak_TheRestIsProtected()
        {
            Assert.IsTrue(StructureBreakMath.IsTarget("TowerShell", "Tower", "Map"));
            Assert.IsTrue(StructureBreakMath.IsTarget("TowerRoof", "Tower", "Map"));
            Assert.IsFalse(StructureBreakMath.IsTarget("TowerShell", "Otra", "Map"), "solo la de la torre");
            foreach (string n in new[] { "TowerWall", "TowerTop", "TowerFloor_0", "TowerFloor_3", "TowerRamp_1" })
            {
                Assert.IsFalse(StructureBreakMath.IsTarget(n, "Tower", "Map"), n);
                Assert.IsTrue(StructureBreakMath.TowerProtected(n), n);
            }
            Assert.IsFalse(StructureBreakMath.TowerProtected("TowerShell"));
            Assert.IsFalse(StructureBreakMath.TowerProtected("TowerRoof"));
            Assert.AreEqual(StructureBreakMath.Debris.Ashlar, StructureBreakMath.DebrisFor("TowerShell", "Tower", "Map"));
            Assert.AreEqual(StructureBreakMath.Debris.Tile, StructureBreakMath.DebrisFor("TowerRoof", "Tower", "Map"));
        }

        [Test]
        public void Tower_ShellBreaksOnlyFromOutside()
        {
            Vector3 c = new Vector3(10f, 0f, -5f);
            Vector3 wall = c + new Vector3(6.4f, 3f, 0f);
            Assert.IsTrue(StructureBreakMath.OutsideTowerHit(c, wall, Vector3.right), "de afuera, normal hacia afuera");
            Assert.IsFalse(StructureBreakMath.OutsideTowerHit(c, wall, Vector3.left), "normal hacia adentro");
            Assert.IsFalse(StructureBreakMath.OutsideTowerHit(c, c + new Vector3(5.8f, 3f, 0f), Vector3.left), "cara interior");
            Assert.IsFalse(StructureBreakMath.OutsideTowerHit(c, wall, Vector3.up), "cara horizontal (talud, cornisa)");
        }

        [Test]
        public void StockSlots_KeepAClearance()
        {
            Assert.IsTrue(StructureBreakMath.TouchesStock(Vector3.zero, 0.5f, new Vector3(0.9f, 0f, 0f)));
            Assert.IsFalse(StructureBreakMath.TouchesStock(Vector3.zero, 0.5f, new Vector3(1f, 0f, 0f)));
        }
    }
}
