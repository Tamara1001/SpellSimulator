using NUnit.Framework;
using SpellSimulator.World.Map;
using UnityEngine;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>pisos22: el piso 2 se recorre en orden por la baranda. pisos24: sin cerco, y el estante deja pasar libre a la bajada.</summary>
    public class GrabFloorRulesTests
    {
        [Test]
        public void Estaciones_EnElOrdenDelCamino()
        {
            float[] st = GrabFloorRules.StationAngles;
            Assert.AreEqual(5, st.Length);
            for (int i = 1; i < st.Length; i++)
                Assert.Greater(GrabFloorRules.AlongPath(st[i]), GrabFloorRules.AlongPath(st[i - 1]), $"la {i + 1} va despues de la {i}");
            // La llegada (0°) queda entre la 1 y la 2; la pila, despues de la diana y antes del estante.
            Assert.Less(GrabFloorRules.AlongPath(GrabFloorRules.GrabAngle), GrabFloorRules.AlongPath(5f));
            Assert.Greater(GrabFloorRules.AlongPath(GrabFloorRules.ShelfAngle), GrabFloorRules.AlongPath(GrabFloorRules.PileAngle));
        }

        [Test]
        public void Diana_SeTiraDesdeElCentro()
        {
            // La alfombra de tiro esta en el centro y la diana a ~3 m.
            float shot = GrabFloorRules.TargetR - GrabFloorRules.ThrowMatR;
            Assert.That(shot, Is.InRange(2.5f, 3.5f));
        }

        [Test]
        public void Estante_LejosDeLaBajadaYDeLasCajas()
        {
            // pisos24 (Tamara): entre la pila de cajas (198°, cajas grandes de 0,8 m a r 4,58 y 5,34) y el estante se pasa libre.
            float r = 4.6f;
            float arc = (GrabFloorRules.ShelfAngle - GrabFloorRules.PileAngle) * Mathf.Deg2Rad * r;
            Assert.GreaterOrEqual(arc - 0.45f - GrabFloorRules.ShelfDepth * 0.5f, GrabFloorRules.MinPass, "pasillo entre la pila y el estante");
            // Y entre el final de la baranda del hueco (205°) y el estante, a la altura de la baranda (r 4,1).
            float rail = (GrabFloorRules.ShelfAngle - 205f) * Mathf.Deg2Rad * 4.1f - GrabFloorRules.ShelfDepth * 0.5f;
            Assert.GreaterOrEqual(rail, GrabFloorRules.MinPass, "pasillo entre la bajada y el estante");
            // El estante no entra al pasillo de las estaciones (se para quien usa la pila a r 4,3, 210°).
            Assert.Greater(GrabFloorRules.ShelfInner, GrabFloorRules.AisleR + 0.3f);
            Vector2 stand = GrabFloorRules.StandXZ(4);
            Vector2 shelfMid = GrabFloorRules.Flat((GrabFloorRules.ShelfInner + 5.6f) * 0.5f, GrabFloorRules.ShelfAngle);
            Assert.Greater((stand - shelfMid).magnitude, 1.2f);
        }

        [Test]
        public void Carteles_DelanteDeLaBaranda()
        {
            for (int i = 1; i <= 2; i++)
            {
                float a = GrabFloorRules.StationAngles[i];
                float limit = a < TutorialLecternRules.StairEnd ? 3.98f : 4.02f;
                Assert.Less(GrabFloorRules.StationR + TutorialLecternRules.SignBehind(a) + 0.03f, limit, $"el cartel de {a}° choca");
            }
            // Los postes de la diana (14 cm detras del tablero) quedan delante de la baranda.
            Assert.Less(GrabFloorRules.TargetR + 0.14f + 0.04f, 4.06f);
        }
    }
}
