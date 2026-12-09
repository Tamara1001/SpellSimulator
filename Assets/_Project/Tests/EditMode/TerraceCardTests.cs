using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests
{
    /// <summary>
    /// Carteles de la terraza: fijos y bajo los ojos (Tamara, 2026-12-07: «los carteles voladores molestan») y, desde torre23, parados contra
    /// el parapeto, fuera del pasillo de juego (2026-12-09: «algunos carteles siguen muy en medio del camino»).
    /// </summary>
    public class TerraceCardTests
    {
        [Test]
        public void CardPose_ContraElParapeto_DeFrenteAQuienLlega_YBajoLosOjos()
        {
            float y = TowerBuilder.TerraceY;
            Vector3 viewer = TowerBuilder.Polar(6.6f, 90f, y);
            Vector3 at = TerraceRules.CardPose(72f, y, viewer, out Vector3 facing);

            Assert.AreEqual(y + TerraceRules.CardHeight, at.y, 1e-4f, "alto del centro");
            Assert.Less(TerraceRules.CardHeight + 0.25f, 1.7f, "el borde de arriba queda bajo los ojos de VR (1,75 m)");
            Vector3 toViewer = viewer - at;
            toViewer.y = 0f;
            Assert.Greater(Vector3.Dot(facing, toViewer.normalized), 0.5f, "el texto mira hacia quien llega");
            Vector3 inward = -new Vector3(at.x, 0f, at.z).normalized;
            Assert.LessOrEqual(Vector3.Angle(inward, facing), TerraceRules.CardMaxYaw + 0.01f, "girado como mucho CardMaxYaw desde el centro");
            Assert.IsFalse(TerraceRules.CardInLane(at, facing, TerraceRules.CardHalfWidth), "fuera del pasillo de juego");
        }

        /// <summary>
        /// torre23b: la cara de adentro del parapeto es un poligono (TowerBuilder.Sides caras, vertices en TerraceRadius). Ninguna punta del
        /// marco de ningun cartel puede pasar el plano de la cara de su segmento (en cualquier angulo y hacia cualquier lado que mire).
        /// </summary>
        [Test]
        public void CardPose_NingunaPuntaDelMarcoTocaLaCaraDelParapeto()
        {
            Assert.AreEqual(TowerBuilder.Sides, TerraceRules.ParapetSides, "mismas caras que el parapeto de verdad");
            float y = TowerBuilder.TerraceY, step = 360f / TowerBuilder.Sides;
            float apothem = TowerBuilder.TerraceRadius * Mathf.Cos(Mathf.PI / TowerBuilder.Sides);
            for (float angle = 0f; angle < 360f; angle += 1.5f)
                foreach (float side in new[] { -60f, 0f, 60f })
                {
                    Vector3 viewer = TowerBuilder.Polar(6f, angle + side, y);
                    Vector3 at = TerraceRules.CardPose(angle, y, viewer, out Vector3 facing);
                    Vector3 right = Vector3.Cross(Vector3.up, facing) * (TerraceRules.CardHalfWidth + TerraceRules.CardTrim);
                    foreach (Vector3 corner in new[] { at + right, at - right })
                    {
                        float a = Mathf.Repeat(Mathf.Atan2(corner.z, corner.x) * Mathf.Rad2Deg, 360f);
                        Vector3 normal = TowerBuilder.Polar(1f, Mathf.Round(a / step) * step, 0f);
                        float intoStone = corner.x * normal.x + corner.z * normal.z - apothem;
                        Assert.LessOrEqual(intoStone, -TerraceRules.CardWallGap + 1e-3f, $"cartel a {angle}° (quien llega a {side:+0;-0}°): la punta entra al parapeto");
                    }
                    Assert.IsFalse(TerraceRules.CardInLane(at, facing, TerraceRules.CardHalfWidth), $"cartel a {angle}°: fuera del pasillo");
                }
        }

        [Test]
        public void CartelEnUnPosteDelTecho_CaeEnElPasillo()
        {
            // Lo que habia antes de torre23: un cartel de 1,3 m clavado en un poste (r 6,1) cae adentro del pasillo de juego.
            Vector3 onPost = TowerBuilder.Polar(TowerBuilder.PostRadius - 0.19f, 0f, TowerBuilder.TerraceY + 1.35f);
            Assert.IsTrue(TerraceRules.CardInLane(onPost, Vector3.left, TerraceRules.CardHalfWidth));
        }
    }
}
