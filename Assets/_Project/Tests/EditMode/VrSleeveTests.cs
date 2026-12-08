using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>manos9b: la manga de las manitos flotantes se abre hacia el codo, tiene boca hueca y lleva el color del puño de la túnica.</summary>
    public class VrSleeveTests
    {
        [Test]
        public void Manga_SeAbreHaciaElCodo_ConBocaHueca_YColorDeLaTunica()
        {
            Mesh mesh = VrFloatingHands.CuffMesh();
            float mouth = 0f, elbow = 0f, inner = float.MaxValue;
            foreach (Vector3 v in mesh.vertices)
            {
                float r = new Vector2(v.x, v.z).magnitude;
                if (v.y < -0.3f) mouth = Mathf.Max(mouth, r);
                if (v.y > 0.3f && v.y < 0.45f) elbow = Mathf.Max(elbow, r);
                if (v.y > -0.3f && v.y < 0f) inner = Mathf.Min(inner, r);
            }
            Assert.Greater(elbow, mouth * 1.2f, "del lado del codo tiene que ser más ancha que en la boca");
            Assert.Greater(inner, 0.5f, "la boca es hueca (adentro hay tela, no una tapa)");
            Assert.AreEqual(mesh.vertexCount, mesh.normals.Length);

            Color plain = VrFloatingHands.SleeveTint(0);
            Assert.AreEqual(0.843f, plain.r, 0.01f, "túnica de fábrica: el puño de Masculine_Cuff");
            Color chosen = VrFloatingHands.SleeveTint(5);
            Assert.AreEqual(65f / 255f * VrFloatingHands.CuffTone, chosen.r, 0.01f, "otra túnica: su color por el tono del puño");
            Assert.AreEqual(1f, chosen.a);
        }
    }
}
