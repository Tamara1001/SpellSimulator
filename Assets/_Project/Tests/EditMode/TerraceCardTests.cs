using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.Tests
{
    /// <summary>Carteles de la terraza clavados en los postes del techo, bajo los ojos (Tamara, 2026-12-07: «los carteles voladores molestan»).</summary>
    public class TerraceCardTests
    {
        [Test]
        public void PostCard_PegadoAlPoste_DelLadoDeQuienLlega_YBajoLosOjos()
        {
            float y = TowerBuilder.TerraceY;
            Vector3 viewer = TowerBuilder.Polar(6.6f, 90f, y);
            Vector3 at = MapTutorial.PostCardAt(72f, y, viewer);
            Vector3 post = TowerBuilder.Polar(TowerBuilder.PostRadius, 72f, y + MapTutorial.PostCardHeight);

            Assert.AreEqual(y + MapTutorial.PostCardHeight, at.y, 1e-4f, "alto del centro");
            Assert.Less(MapTutorial.PostCardHeight + 0.25f, 1.65f, "el borde de arriba queda bajo los ojos de VR (1,75 m)");
            Assert.AreEqual(MapTutorial.PostCardGap, Vector3.Distance(at, post), 1e-4f, "pegado al poste");
            Assert.Less(Vector3.Distance(at, viewer), Vector3.Distance(post, viewer), "del lado de quien llega");
        }
    }
}
