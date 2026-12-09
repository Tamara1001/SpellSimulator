using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Net;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>mpbarrido25d: reglas puras de red del tutorial, del acople de lienzos en un cliente y del reintento de agarre.</summary>
    public class NetTutorialRulesTests
    {
        [Test]
        public void SharedByHost_OnlyPhysicsAndErase()
        {
            Assert.IsTrue(TutorialExerciseRules.SharedByHost(TutorialExercise.Kind.Float));
            Assert.IsTrue(TutorialExerciseRules.SharedByHost(TutorialExercise.Kind.Upright));
            Assert.IsTrue(TutorialExerciseRules.SharedByHost(TutorialExercise.Kind.Hit), "la diana: en el cliente la caja es cinemática");
            Assert.IsTrue(TutorialExerciseRules.SharedByHost(TutorialExercise.Kind.Pin));
            Assert.IsTrue(TutorialExerciseRules.SharedByHost(TutorialExercise.Kind.Erase), "el papel de borrar lo arma el anfitrión");
            Assert.IsFalse(TutorialExerciseRules.SharedByHost(TutorialExercise.Kind.Trace), "calcar: lo hace cada uno");
            Assert.IsFalse(TutorialExerciseRules.SharedByHost(TutorialExercise.Kind.Refill));
            Assert.IsFalse(TutorialExerciseRules.SharedByHost(TutorialExercise.Kind.Read));
            Assert.IsFalse(TutorialExerciseRules.SharedByHost(TutorialExercise.Kind.Cast));
            Assert.IsFalse(TutorialExerciseRules.SharedByHost(TutorialExercise.Kind.Grab));
        }

        [Test]
        public void SameExercise_MatchesBySpot()
        {
            var spot = new Vector3(10f, 25f, -3f);
            Assert.IsTrue(TutorialExerciseRules.SameExercise(spot, spot + new Vector3(0.1f, 0f, 0.1f)), "redondeo de red");
            Assert.IsFalse(TutorialExerciseRules.SameExercise(spot, spot + Vector3.right * 1.2f), "otra estación del mismo piso");
        }

        [Test]
        public void NetDocked_HasHysteresis()
        {
            Assert.IsTrue(CanvasRules.NetDocked(false, 0.02f), "en el slot: se acopla");
            Assert.IsFalse(CanvasRules.NetDocked(false, 0.15f), "llegando todavía: no");
            Assert.IsTrue(CanvasRules.NetDocked(true, 0.15f), "ya acoplado, un temblor de interpolación: sigue");
            Assert.IsFalse(CanvasRules.NetDocked(true, 0.6f), "lo sacaron: se suelta");
        }

        [Test]
        public void ShouldResendGrab_OnlyWhileWaitingAndHolding()
        {
            Assert.IsFalse(NetBodyMath.ShouldResendGrab(true, true, 0.2f), "recién mandado");
            Assert.IsTrue(NetBodyMath.ShouldResendGrab(true, true, NetBodyMath.GrabResendSeconds + 0.01f), "sin respuesta: se repite");
            Assert.IsFalse(NetBodyMath.ShouldResendGrab(false, true, 5f), "ya confirmado");
            Assert.IsFalse(NetBodyMath.ShouldResendGrab(true, false, 5f), "ya lo soltó");
        }
    }
}
