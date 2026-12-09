using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>
    /// terraza18 (Tamara, 2026-12-08): el tutorial de la terraza se corrio hacia adelante; el arranque queda donde termina el hueco de la
    /// escalera, con lugar alrededor, y el recorrido sigue cerrado (valla en el balcon, viga, muro, paso al centro y reja, en ese orden).
    /// </summary>
    public class TerraceLayoutTests
    {
        private static float AngleOf(Vector2 p) => Mathf.Repeat(Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg, 360f);

        [Test]
        public void Spawn_PasadoElHueco_ConLugarAlrededor()
        {
            Vector2 s = SpawnRules.TerraceOffset;
            float r = s.magnitude, a = AngleOf(s);
            Assert.Less(a, MapTutorial.HoleFrom - 5f, "fuera del hueco de la escalera");
            Assert.Greater(r, TowerBuilder.RampInner + 1f, "lejos de la baranda interior");
            Assert.Less(r, TowerBuilder.TerraceRadius - 1f, "lejos del parapeto");
            for (int i = 0; i < TowerBuilder.RoofPosts; i++)
            {
                Vector3 post = TowerBuilder.Polar(TowerBuilder.PostRadius, i * 36f, 0f);
                Assert.Greater(Vector2.Distance(s, new Vector2(post.x, post.z)), 1.2f, $"lejos del poste de {i * 36} grados");
            }
            Vector3 railEnd = TowerBuilder.Polar(TowerBuilder.InnerRadius, MapTutorial.HoleFrom, 0f);
            Assert.Greater(Vector2.Distance(s, new Vector2(railEnd.x, railEnd.z)), 1f, "lejos de la punta de la baranda del hueco");
        }

        [Test]
        public void Valla_CierraElBalconEntreElSpawnYLaBajada()
        {
            float spawn = AngleOf(SpawnRules.TerraceOffset);
            Assert.Greater(MapTutorial.FenceAngle, MapTutorial.HoleFrom, "la valla cruza el balcon donde el hueco tapa lo de adentro");
            Assert.Less(MapTutorial.FenceAngle, MapTutorial.HoleTo - 12f, "antes de que el balcon se junte con la boca de la rampa");
            Assert.Greater(MapTutorial.FenceAngle, spawn);
        }

        [Test]
        public void Recorrido_EnOrden_YCadaCosaIgualDeLejosDeSuPoste()
        {
            float spawn = AngleOf(SpawnRules.TerraceOffset);
            // En sentido horario desde el spawn: viga, muro, paso al centro y reja de la bajada.
            float Clockwise(float to) => Mathf.Repeat(spawn - to, 360f);
            Assert.Less(Clockwise(TerraceRules.BeamAngle), Clockwise(TerraceRules.JumpWallAngle));
            Assert.Less(Clockwise(TerraceRules.JumpWallAngle), Clockwise(TerraceRules.CenterGateAngle + TerraceRules.CenterGateHalfArc));
            Assert.Less(Clockwise(TerraceRules.CenterGateAngle - TerraceRules.CenterGateHalfArc), Clockwise(TerraceRules.GateAngle));
            Assert.AreEqual(0f, Mathf.Repeat(TerraceRules.TutorialShift, 36f), 1e-4f, "corrido un multiplo de la separacion de los postes");
            Assert.AreEqual(Mathf.Repeat(25f + TerraceRules.TutorialShift, 360f), TerraceRules.BeamAngle, 1e-4f);
            Assert.AreEqual(Mathf.Repeat(325f + TerraceRules.TutorialShift, 360f), TerraceRules.JumpWallAngle, 1e-4f);
            Assert.AreEqual(Mathf.Repeat(270f + TerraceRules.TutorialShift, 360f), TerraceRules.CenterGateAngle, 1e-4f);
        }
    }
}
