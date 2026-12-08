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
        public void StockSlots_KeepAClearance()
        {
            Assert.IsTrue(StructureBreakMath.TouchesStock(Vector3.zero, 0.5f, new Vector3(0.9f, 0f, 0f)));
            Assert.IsFalse(StructureBreakMath.TouchesStock(Vector3.zero, 0.5f, new Vector3(1f, 0f, 0f)));
        }
    }
}
