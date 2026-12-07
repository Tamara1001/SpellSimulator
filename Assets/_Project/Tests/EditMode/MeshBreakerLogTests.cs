using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>KI-158: al regenerarse una pared sus cortes salen del registro que se manda a quien entra tarde.</summary>
    public class MeshBreakerLogTests
    {
        [Test]
        public void ForgetCuts_RemovesOnlyCutsTouchingTheZone()
        {
            MeshBreaker.Log.Clear();
            MeshBreaker.Log.Add(new MeshBreaker.CutRecord { Center = new Vector3(0f, 1f, 0f), Radius = 1f });
            MeshBreaker.Log.Add(new MeshBreaker.CutRecord { Center = new Vector3(2.5f, 1f, 0f), Radius = 1f });
            MeshBreaker.Log.Add(new MeshBreaker.CutRecord { Center = new Vector3(40f, 1f, 0f), Radius = 1f });
            var zone = new Bounds(new Vector3(1f, 1f, 0f), new Vector3(2f, 2f, 2f));
            Assert.AreEqual(2, MeshBreaker.ForgetCuts(zone));
            Assert.AreEqual(1, MeshBreaker.Log.Count);
            Assert.AreEqual(40f, MeshBreaker.Log[0].Center.x, 1e-4f, "la de otra pared queda");
            MeshBreaker.Log.Clear();
        }
    }
}
