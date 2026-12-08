using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>manos13: movilidad (pendientes, frenada al girar, margen del salto) y cuerpo (giro de cadera contra los hombros).</summary>
    public class MovementMathTests
    {
        [Test]
        public void Pendiente_GiroYSalto()
        {
            Vector3 ramp = Quaternion.Euler(-20f, 0f, 0f) * Vector3.up; // rampa que sube hacia +Z
            Vector3 up = MovementMath.AlongGround(Vector3.forward, ramp);
            Assert.Greater(up.y, 0.3f, "cuesta arriba el empuje sube por la rampa");
            Assert.AreEqual(1f, up.magnitude, 1e-4f);
            Assert.Less(MovementMath.AlongGround(Vector3.back, ramp).y, -0.3f, "cuesta abajo acompaña la rampa");
            Assert.AreEqual(Vector3.forward, MovementMath.AlongGround(Vector3.forward, Vector3.right), "una pared no cambia nada");

            Vector3 brake = MovementMath.TurnBrake(new Vector3(3f, 0f, 0f), Vector3.forward, 1f);
            Assert.Less(brake.x, -2.9f, "girando 90° frena todo el costado");
            Assert.AreEqual(Vector3.zero, MovementMath.TurnBrake(new Vector3(0f, 0f, 3f), Vector3.forward, 1f), "derecho no frena");
            Assert.AreEqual(2f, MovementMath.TurnBrake(new Vector3(0f, 0f, -2f), Vector3.forward, 1f).z, 1e-4f, "para atrás frena todo");

            Assert.IsTrue(MovementMath.CanJump(1.0f, 0.92f, 0.95f), "salió del borde hace 0,08 s");
            Assert.IsFalse(MovementMath.CanJump(1.0f, 0.8f, 1.0f), "demasiado tarde");
            Assert.IsTrue(MovementMath.CanJump(1.0f, 1.0f, 0.9f), "apretó 0,1 s antes de tocar el suelo");
            Assert.IsFalse(MovementMath.CanJump(1.0f, 1.0f, 0.8f), "botón viejo");
            Assert.IsTrue(MovementMath.IsWalkable(ramp));
            Assert.IsFalse(MovementMath.IsWalkable(Quaternion.Euler(60f, 0f, 0f) * Vector3.up));
        }

        [Test]
        public void Cuerpo_CaderaContraHombros()
        {
            Quaternion pelvis = AvatarBodyMath.PelvisTwist(0.8f, 0f);
            Quaternion chest = AvatarBodyMath.ChestCounter(0.8f);
            float pelvisYaw = Mathf.DeltaAngle(0f, pelvis.eulerAngles.y), chestYaw = Mathf.DeltaAngle(0f, chest.eulerAngles.y);
            Assert.Less(pelvisYaw * chestYaw, 0f, "cadera y hombros giran al revés");
            Assert.Greater(Mathf.Abs(pelvisYaw), 5f);
            float roll = Mathf.DeltaAngle(0f, AvatarBodyMath.PelvisTwist(0f, 1f).eulerAngles.z);
            Assert.Greater(roll, 2f, "peso en el pie derecho: sube la cadera derecha (baja la izquierda)");
            AvatarBodyMath.ToPlayerFrame(new Vector3(1f, 0f, 0f), 90f, new Vector3(1f, 1f, 1f), Quaternion.Euler(0f, 90f, 0f),
                out Vector3 local, out Quaternion rot);
            Assert.AreEqual(-1f, local.x, 1e-4f, "con la raíz girada 90°, adelante del mundo queda a la izquierda");
            Assert.AreEqual(0f, Quaternion.Angle(rot, Quaternion.identity), 1e-3f);
        }
    }
}
