using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    public class AvatarPoseMathTests
    {
        [Test]
        public void PlantarPie_ConservaLongitudesYDoblaHaciaAdelante()
        {
            var target = new Vector3(0.07f, -0.61f, 0.14f);
            AvatarPoseMath.SolveLeg(Vector3.zero, target, Vector3.forward, 0.39f, 0.33f, out var knee, out var ankle);
            Assert.That(Vector3.Distance(ankle, target), Is.LessThan(0.0001f));
            Assert.That(knee.magnitude, Is.EqualTo(0.39f).Within(0.0001f));
            Assert.That(Vector3.Distance(knee, ankle), Is.EqualTo(0.33f).Within(0.0001f));

            Vector3 direction = target.normalized;
            Vector3 projected = Vector3.Project(knee, direction);
            Assert.That(Vector3.Dot(knee - projected, Vector3.forward), Is.GreaterThan(0.1f));
        }

        [Test]
        public void PlantarPie_LimitaAlcanceYSigueSiLaDireccionCoincideConElPolo()
        {
            AvatarPoseMath.SolveLeg(Vector3.zero, Vector3.forward * 10f, Vector3.forward, 0.39f, 0.33f,
                out var knee, out var ankle);
            Assert.That(ankle.magnitude, Is.EqualTo(0.719f).Within(0.0001f));
            Assert.That(knee.magnitude, Is.EqualTo(0.39f).Within(0.0001f));
            Assert.That(Vector3.Distance(knee, ankle), Is.EqualTo(0.33f).Within(0.0001f));
        }

        [Test]
        public void Paso_ApoyaEnLosExtremosYLevantaEnElMedio()
        {
            Vector3 from = Vector3.zero;
            var to = new Vector3(0f, 0.12f, 0.4f);
            Assert.That(AvatarPoseMath.Swing(from, to, 0f, 0.15f), Is.EqualTo(from));
            Assert.That(AvatarPoseMath.Swing(from, to, 1f, 0.15f), Is.EqualTo(to));
            Assert.That(AvatarPoseMath.Swing(from, to, 0.5f, 0.15f).y, Is.EqualTo(0.21f).Within(0.0001f));
            Assert.That(Vector3.Distance(AvatarPoseMath.Swing(from, to, 0.01f, 0.15f), from), Is.LessThan(0.001f));
            Assert.That(Vector3.Distance(AvatarPoseMath.Swing(from, to, 0.99f, 0.15f), to), Is.LessThan(0.001f));
        }

        [TestCase(4.2f)]
        [TestCase(7.4f)]
        public void Paso_AterrizaPorDelanteDeLaPosicionFutura(float speed)
        {
            const float reach = 0.44f;
            var velocity = new Vector3(-0.6f, 0f, 0.8f) * speed;
            float duration = AvatarPoseMath.StepDuration(speed, 0.3f, 0f, reach);
            Vector3 lead = AvatarPoseMath.StepLead(velocity, duration, reach);
            Vector3 atLanding = lead - velocity * duration;
            Assert.That(Vector3.Dot(atLanding, velocity.normalized), Is.GreaterThan(0.15f));
            Assert.That(atLanding.magnitude, Is.LessThan(reach));
            Assert.That(Vector3.Cross(velocity, atLanding).magnitude, Is.LessThan(0.0001f));
        }

        [Test]
        public void Paso_SeAcortaCuandoElPieDeApoyoQuedaAtras()
        {
            const float speed = 4.2f;
            const float reach = 0.44f;
            float steady = AvatarPoseMath.StepDuration(speed, 0.3f, 0f, reach);
            float starting = AvatarPoseMath.StepDuration(speed, -0.06f, 0f, reach);
            float afterTurn = AvatarPoseMath.StepDuration(speed, -0.06f, 0.20f * 0.20f, reach);
            Assert.That(starting, Is.LessThan(steady));
            Assert.That(speed * starting + 0.06f, Is.EqualTo(reach).Within(0.0001f));
            Assert.That(afterTurn, Is.LessThan(starting));
        }

        [Test]
        public void Paso_RecorreMasDistanciaConUnApoyoBienAdelantado()
        {
            const float speed = 4.2f;
            const float reach = 0.50f;
            float duration = AvatarPoseMath.StepDuration(speed, 0.37f, 0f, reach);
            Assert.That(duration, Is.GreaterThan(0.20f));
            Assert.That(speed * duration, Is.GreaterThan(0.84f));
        }

        [Test]
        public void InvertirMarcha_ConservaElPieAdelantadoYPermiteVolverAApoyarlo()
        {
            const float front = 0.27f;
            const float back = -0.23f;
            Assert.That(AvatarPoseMath.TrailingFoot(front, back, 0, 0.05f), Is.EqualTo(1));
            Assert.That(AvatarPoseMath.TrailingFoot(-front, -back, 1, 0.05f), Is.EqualTo(0));

            Vector3 raised = new Vector3(0.03f, 0.14f, front);
            Vector3 landing = AvatarPoseMath.ReplantPoint(raised, Vector3.zero, 0.46f);
            Assert.That(landing, Is.EqualTo(new Vector3(raised.x, 0f, front)));
            Assert.That(AvatarPoseMath.ReplantPoint(Vector3.forward, Vector3.zero, 0.46f).z,
                Is.EqualTo(0.46f).Within(0.0001f));
        }

        [Test]
        public void InvertirMarcha_RecuperaSeparacionSiElPieEnVueloEstabaCruzandoElApoyo()
        {
            Vector3 crossing = new Vector3(0f, 0.11f, 0.02f);
            Vector3 oldPlant = Vector3.forward * 0.35f;
            Vector3 recovered = AvatarPoseMath.KeepReversalStance(crossing, oldPlant, Vector3.zero,
                Vector3.zero, Vector3.forward, 0.22f);
            Assert.That(recovered.z, Is.EqualTo(0.22f).Within(0.0001f));
            Assert.That(AvatarPoseMath.KeepReversalStance(crossing, oldPlant, Vector3.forward * 0.25f,
                Vector3.zero, Vector3.forward, 0.22f), Is.EqualTo(crossing));
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void ReapoyoLateral_SeparaLosPiesSinCambiarLaPosicionLongitudinal(float side)
        {
            Vector3 outward = Vector3.right * side;
            Vector3 landing = outward * 0.06f + Vector3.forward * 0.20f;
            Vector3 support = outward * 0.08f;
            Vector3 planted = AvatarPoseMath.SeparateLateralReplant(landing, Vector3.zero, support, outward, 0.46f, 0.13f);
            Assert.That(Vector3.Dot(planted - support, outward), Is.EqualTo(0.13f).Within(0.0001f));
            Assert.That(planted.z, Is.EqualTo(landing.z));
            Vector3 same = AvatarPoseMath.SeparateLateralReplant(planted, Vector3.zero, support, outward, 0.46f, 0.13f);
            Assert.That(Vector3.Distance(same, planted), Is.LessThan(0.0001f));
        }

        [Test]
        public void ReapoyoLateral_RespetaElAlcanceSiElApoyoEstaDemasiadoLejos()
        {
            Vector3 landing = new Vector3(0.12f, 0f, 0.40f);
            Vector3 planted = AvatarPoseMath.SeparateLateralReplant(landing, Vector3.zero, Vector3.right * 0.5f,
                Vector3.right, 0.45f, 0.13f);
            Assert.That(planted.magnitude, Is.EqualTo(0.45f).Within(0.0001f));
            Assert.That(planted.z, Is.EqualTo(landing.z));
        }

        [Test]
        public void Pelvis_SeAcercaConLimiteCuandoAmbosPiesQuedanDelMismoLado()
        {
            Assert.That(AvatarPoseMath.LateralSupportOffset(-0.64f, -0.41f, 1.35f), Is.EqualTo(-0.108f).Within(0.0001f));
            Assert.That(AvatarPoseMath.LateralSupportOffset(-0.64f, 0.08f, 1.35f), Is.Zero);
            Assert.That(AvatarPoseMath.LateralSupportOffset(0.15f, 0.10f, 1.35f), Is.Zero);
        }

        [Test]
        public void Pelvis_QuedaAltaEnReposoYBajaGradualmenteConLaVelocidad()
        {
            float rest = AvatarPoseMath.PelvisLowering(0f);
            float walk = AvatarPoseMath.PelvisLowering(3f);
            Assert.That(rest, Is.LessThan(0.025f));
            Assert.That(walk, Is.GreaterThan(rest));
            Assert.That(AvatarPoseMath.PelvisLowering(7.4f), Is.GreaterThan(walk));
        }

        [Test]
        public void Apoyo_BajarPelvisAlcanzaElPieQueQuedoDeLado()
        {
            var hipFromAnkle = new Vector3(0.45f, 0.85f, 0.1f);
            const float reach = 0.96f;
            float drop = AvatarPoseMath.SupportDrop(hipFromAnkle, reach);
            Assert.That(drop, Is.GreaterThan(0f));
            Assert.That((hipFromAnkle - Vector3.up * drop).magnitude, Is.EqualTo(reach).Within(0.0001f));
            Assert.That(AvatarPoseMath.SupportDrop(new Vector3(0f, 0.85f, 0f), reach), Is.Zero);
        }

        [Test]
        public void Brazos_AcompananLaPiernaOpuestaYReducenElBalanceoLateral()
        {
            float leftFootForward = AvatarPoseMath.ArmSwing(0.25f, 2f, 2f, 1.35f);
            float rightFootForward = AvatarPoseMath.ArmSwing(-0.25f, 2f, 2f, 1.35f);
            Assert.That(leftFootForward, Is.LessThan(0f));
            Assert.That(rightFootForward, Is.EqualTo(-leftFootForward));
            Assert.That(AvatarPoseMath.ArmSwing(0.25f, 0f, 2f, 1.35f), Is.Zero);
            Assert.That(AvatarPoseMath.ArmSwing(0.6f, 4.2f, 4.2f, 1.35f), Is.LessThan(-0.7f));
        }

        [Test]
        public void Brazos_LaManoDescansaMasAltaYElBrazoExteriorSeAbreAlIrDeLado()
        {
            AvatarPoseMath.ArmDirections(1f, Vector2.zero, Vector2.zero, 0f, out _, out Vector3 idle);
            Assert.That(idle.normalized.y, Is.GreaterThan(-0.92f));

            var side = new Vector2(0f, 0.85f);
            AvatarPoseMath.ArmDirections(1f, side, Vector2.zero, 1f, out Vector3 leading, out Vector3 delayed);
            AvatarPoseMath.ArmDirections(-1f, side, side, 1f, out Vector3 trailing, out _);
            AvatarPoseMath.ArmDirections(1f, side, side, 1f, out _, out Vector3 following);
            Assert.That(leading.x, Is.GreaterThan(Mathf.Abs(trailing.x) + 0.15f));
            Assert.That(delayed.x, Is.LessThan(following.x));
        }

        [Test]
        public void Torso_SeInclinaEnLaDireccionDeViaje()
        {
            Vector3 right = AvatarPoseMath.ChestMotion(AvatarPoseMath.TorsoLean(Vector3.right * 3f, Vector3.right), 0f, 0f) * Vector3.up;
            Vector3 back = AvatarPoseMath.ChestMotion(AvatarPoseMath.TorsoLean(Vector3.back * 3f, Vector3.back), 0f, 0f) * Vector3.up;
            Assert.That(right.x, Is.GreaterThan(0.05f));
            Assert.That(back.z, Is.LessThan(-0.05f));
            Assert.That(AvatarPoseMath.ChestMotion(Vector3.zero, 0f, 0f), Is.EqualTo(Quaternion.identity));
        }

        [Test]
        public void Torso_AnticipaElImpulsoAntesDeQueCambieElSentidoDeLaVelocidad()
        {
            Vector3 lean = AvatarPoseMath.TorsoLean(Vector3.back * 4.2f, Vector3.forward);
            Vector3 top = AvatarPoseMath.ChestMotion(lean, 0f, 0f) * Vector3.up;
            Assert.That(top.z, Is.GreaterThan(0.15f));
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void Torso_LimitaLaInclinacionAlInvertirDeLado(float side)
        {
            Vector3 lean = AvatarPoseMath.TorsoLean(Vector3.left * (side * 4.2f), Vector3.right * side);
            Vector3 up = AvatarPoseMath.ChestMotion(lean, 0f, 0f) * Vector3.up;
            Assert.That(Vector3.Angle(Vector3.up, up), Is.LessThanOrEqualTo(7.01f));
            Assert.That(up.x * side, Is.GreaterThan(0.06f));
        }

        [Test]
        public void Cabeza_SigueDireccionAunqueLaCamaraTengaRoll()
        {
            Quaternion plain = Quaternion.Euler(-18f, 36f, 0f);
            Quaternion rolled = plain * Quaternion.AngleAxis(42f, Vector3.forward);
            Quaternion aim = AvatarPoseMath.HeadAim(rolled * Vector3.forward);
            Assert.That(Quaternion.Angle(aim, plain), Is.LessThan(0.05f));
        }

        [Test]
        public void Torso_SprintaConMasInclinacionYRespetaElSentido()
        {
            Vector3 lean = AvatarPoseMath.TorsoLean(Vector3.forward * 4.2f, Vector3.forward);
            float walking = AvatarPoseMath.TorsoPitch(lean, 4.2f);
            float running = AvatarPoseMath.TorsoPitch(lean, 7.4f);
            Assert.That(walking, Is.GreaterThan(12f));
            Assert.That(running, Is.GreaterThan(walking + 6f));
            Assert.That(AvatarPoseMath.TorsoPitch(-lean, -7.4f), Is.EqualTo(-running));
        }

        [Test]
        public void Postura_SeEnderezaGradualmenteTrasMedioSegundo()
        {
            Assert.That(AvatarPoseMath.UprightWeight(0.49f), Is.Zero);
            Assert.That(AvatarPoseMath.UprightWeight(0.64f), Is.InRange(0.30f, 0.70f));
            Assert.That(AvatarPoseMath.UprightWeight(1f), Is.EqualTo(1f));
        }

        [TestCase(0, -1, 10, 9)]
        [TestCase(18, 1, 19, 0)]
        [TestCase(0, 1, 1, 0)]
        public void SelectorDePersonaje_ContinuaDesdeElOtroExtremo(int current, int step, int count, int target) =>
            Assert.That(AvatarAppearance.Cycle(current, step, count), Is.EqualTo(target));
    }
}
