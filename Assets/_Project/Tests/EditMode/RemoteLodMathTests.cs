using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>LOD de los jugadores remotos (opt-faseB-red).</summary>
    public class RemoteLodMathTests
    {
        [Test]
        public void Distance_PicksLevels_WithHysteresis()
        {
            Assert.AreEqual(RemoteLod.Near, RemoteLodMath.ByDistance(5f, RemoteLod.Near));
            Assert.AreEqual(RemoteLod.Near, RemoteLodMath.ByDistance(13f, RemoteLod.Near), "dentro del margen sigue cerca");
            Assert.AreEqual(RemoteLod.Mid, RemoteLodMath.ByDistance(14.5f, RemoteLod.Near));
            Assert.AreEqual(RemoteLod.Mid, RemoteLodMath.ByDistance(13f, RemoteLod.Mid), "para volver a cerca hay que bajar de 12 m");
            Assert.AreEqual(RemoteLod.Near, RemoteLodMath.ByDistance(11.9f, RemoteLod.Mid));
            Assert.AreEqual(RemoteLod.Mid, RemoteLodMath.ByDistance(31f, RemoteLod.Mid), "dentro del margen sigue a media distancia");
            Assert.AreEqual(RemoteLod.Far, RemoteLodMath.ByDistance(33f, RemoteLod.Mid));
            Assert.AreEqual(RemoteLod.Far, RemoteLodMath.ByDistance(30.5f, RemoteLod.Far));
            Assert.AreEqual(RemoteLod.Mid, RemoteLodMath.ByDistance(29.5f, RemoteLod.Far));
            Assert.AreEqual(RemoteLod.Near, RemoteLodMath.ByDistance(float.NaN, RemoteLod.Far), "sin cámara: todo el detalle");
        }

        [Test]
        public void OutOfView_OnlyHidesWhenNotNear()
        {
            Assert.AreEqual(RemoteLod.Near, RemoteLodMath.Level(3f, false, RemoteLod.Near), "cerca y a la espalda: sigue (puede verse en el espejo)");
            Assert.AreEqual(RemoteLod.Hidden, RemoteLodMath.Level(20f, false, RemoteLod.Mid));
            Assert.AreEqual(RemoteLod.Hidden, RemoteLodMath.Level(50f, false, RemoteLod.Far));
            Assert.AreEqual(RemoteLod.Far, RemoteLodMath.Level(50f, true, RemoteLod.Hidden), "al girar vuelve a su nivel por distancia");
            Assert.AreEqual(RemoteLod.Far, RemoteLodMath.Level(31f, true, RemoteLod.Hidden), "desde oculto la histéresis es la de lejos");
            Assert.AreEqual(RemoteLod.Near, RemoteLodMath.Level(8f, false, RemoteLod.Hidden), "se acercó a la espalda: cerca");
        }

        [Test]
        public void Interval_AndDue_SpreadPlayersAcrossFrames()
        {
            Assert.AreEqual(1, RemoteLodMath.Interval(RemoteLod.Near));
            Assert.AreEqual(2, RemoteLodMath.Interval(RemoteLod.Mid));
            Assert.AreEqual(4, RemoteLodMath.Interval(RemoteLod.Far));
            Assert.AreEqual(8, RemoteLodMath.Interval(RemoteLod.Hidden));
            for (int f = 0; f < 16; f++) Assert.IsTrue(RemoteLodMath.Due(f, 1, 3));
            int hits = 0, both = 0;
            for (int f = 0; f < 400; f++)
            {
                bool a = RemoteLodMath.Due(f, 4, 1), b = RemoteLodMath.Due(f, 4, 2);
                if (a) hits++;
                if (a && b) both++;
            }
            Assert.AreEqual(100, hits, "uno de cada cuatro cuadros");
            Assert.AreEqual(0, both, "dos remotos con distinto desfase no caen en el mismo cuadro");
            Assert.IsTrue(RemoteLodMath.Due(-3, 4, 3), "desfase negativo no rompe el módulo");
        }

        [Test]
        public void Detail_ShadowsFingersAndSkinQuality()
        {
            Assert.IsTrue(RemoteLodMath.Shadows(RemoteLod.Near));
            Assert.IsFalse(RemoteLodMath.Shadows(RemoteLod.Mid));
            Assert.IsTrue(RemoteLodMath.Fingers(RemoteLod.Mid));
            Assert.IsFalse(RemoteLodMath.Fingers(RemoteLod.Far));
            Assert.IsFalse(RemoteLodMath.Fingers(RemoteLod.Hidden));
            Assert.IsTrue(RemoteLodMath.BuddyAlwaysSkinned(RemoteLod.Near));
            Assert.IsFalse(RemoteLodMath.BuddyAlwaysSkinned(RemoteLod.Mid));

            Assert.AreEqual(SkinQuality.Auto, RemoteLodMath.Quality(RemoteLod.Near, SkinQuality.Auto));
            Assert.AreEqual(SkinQuality.Bone2, RemoteLodMath.Quality(RemoteLod.Mid, SkinQuality.Auto));
            Assert.AreEqual(SkinQuality.Bone2, RemoteLodMath.Quality(RemoteLod.Mid, SkinQuality.Bone4));
            Assert.AreEqual(SkinQuality.Bone1, RemoteLodMath.Quality(RemoteLod.Mid, SkinQuality.Bone1), "nunca sube");
            Assert.AreEqual(SkinQuality.Bone1, RemoteLodMath.Quality(RemoteLod.Far, SkinQuality.Bone4));
            Assert.AreEqual(SkinQuality.Bone1, RemoteLodMath.Quality(RemoteLod.Hidden, SkinQuality.Auto));
        }

        [Test]
        public void MirrorReach_IsInsideNear()
        {
            // Un espejo falso solo se prende con el que mira a ≤ DefaultMaxDistance de la luna y refleja cuerpos a ≤ ReflectRange delante
            // y ≤ ReflectHalfWidth al costado: un remoto reflejado nunca está más lejos que esto, así que nunca queda «fuera de vista».
            float pane = 0.75f; // media luna (1,30 m de ancho, espejo21) con margen
            float reach = Mathf.Max(FakeMirrorMath.ShowDistance, FakeMirrorMath.ShowDistanceVr) + pane
                          + Mathf.Sqrt(FakeMirrorMath.ReflectRange * FakeMirrorMath.ReflectRange + FakeMirrorMath.ReflectHalfWidth * FakeMirrorMath.ReflectHalfWidth);
            Assert.LessOrEqual(reach, RemoteLodMath.NearDistance);
        }
    }
}
