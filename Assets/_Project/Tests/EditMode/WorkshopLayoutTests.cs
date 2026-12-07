using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests
{
    /// <summary>Taller del bazar del Archivo: posicion relativa al Archivo, orientacion hacia afuera y separacion de otras zonas.</summary>
    public class WorkshopLayoutTests
    {
        [Test]
        public void Origin_IsBetween17And20MetersFromArchiveCenter()
        {
            float dist = Vector2.Distance(WorkshopLayout.Origin, ValleyShape.ArchiveCenter);
            Assert.GreaterOrEqual(dist, 17f);
            Assert.LessOrEqual(dist, 20f);
        }

        [Test]
        public void ToWorld_Forward_MovesAwayFromArchiveCenter()
        {
            float originDist = Vector2.Distance(WorkshopLayout.Origin, ValleyShape.ArchiveCenter);
            float aheadDist = Vector2.Distance(WorkshopLayout.ToWorld(new Vector2(0f, 3f)), ValleyShape.ArchiveCenter);
            Assert.Greater(aheadDist, originDist);
        }

        [Test]
        public void Origin_IsFarFromOldTrainingAndFireField()
        {
            Assert.Greater(Vector2.Distance(WorkshopLayout.Origin, ValleyShape.TrainingOrigin), 20f);
            Assert.Greater(Vector2.Distance(WorkshopLayout.Origin, ValleyShape.FireFieldCenter), 12f);
        }
    }
}
