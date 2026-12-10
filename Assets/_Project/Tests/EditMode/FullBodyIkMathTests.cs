using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>IK de cuerpo completo liviano (multiplayer22): torso que sigue a la cabeza con retardo y peso de los brazos hacia las manos.</summary>
    public class FullBodyIkMathTests
    {
        [Test]
        public void Torso_FollowsHeadWithDelay()
        {
            var t = new FullBodyIkMath.Torso();
            FullBodyIkMath.StepTorso(ref t, 0f, 0f, 0.016f); // arranca derecho
            FullBodyIkMath.StepTorso(ref t, 40f, 0f, 0.016f);
            Assert.Greater(t.Twist, 0f, "empieza a girar hacia la cabeza");
            Assert.Less(t.Twist, 40f * FullBodyIkMath.TwistShare * 0.2f, "pero con retardo: no llega en un cuadro");
            for (int i = 0; i < 120; i++) FullBodyIkMath.StepTorso(ref t, 40f, 0f, 1f / 60f);
            Assert.AreEqual(40f * FullBodyIkMath.TwistShare, t.Twist, 0.2f, "en dos segundos hace su parte del giro");
        }

        [Test]
        public void Torso_ClampedAndSharesPitch()
        {
            FullBodyIkMath.TorsoTarget(170f, 0f, out float twist, out _);
            Assert.AreEqual(FullBodyIkMath.MaxTwist, twist, 1e-4f, "con la cabeza muy girada, el torso topa (el resto lo hace la cadera)");
            FullBodyIkMath.TorsoTarget(-170f, 0f, out twist, out _);
            Assert.AreEqual(-FullBodyIkMath.MaxTwist, twist, 1e-4f);
            FullBodyIkMath.TorsoTarget(0f, 30f, out _, out float bow);
            Assert.AreEqual(30f * FullBodyIkMath.BowShare, bow, 1e-4f, "mirar abajo encorva un poco");
            FullBodyIkMath.TorsoTarget(0f, 89f, out _, out bow);
            Assert.AreEqual(FullBodyIkMath.MaxBow, bow, 1e-4f);
        }

        [Test]
        public void Reach_BlendsWithoutJumps()
        {
            float w = 0f;
            w = FullBodyIkMath.StepReach(w, true, 0.05f);
            Assert.AreEqual(FullBodyIkMath.ReachRate * 0.05f, w, 1e-4f, "sube de a poco");
            for (int i = 0; i < 30; i++) w = FullBodyIkMath.StepReach(w, true, 0.05f);
            Assert.AreEqual(1f, w, 1e-6f);
            w = FullBodyIkMath.StepReach(w, false, 0.05f);
            Assert.Less(w, 1f);
            Assert.AreEqual(0f, FullBodyIkMath.Ease(0f), 1e-6f);
            Assert.AreEqual(1f, FullBodyIkMath.Ease(1f), 1e-6f);
            Assert.AreEqual(0.5f, FullBodyIkMath.Ease(0.5f), 1e-6f);
        }

        [Test]
        public void RestWrist_HangsBelowShoulderOnItsSide()
        {
            Vector3 left = FullBodyIkMath.RestWrist(-1f, 0.6f, 0f);
            Vector3 right = FullBodyIkMath.RestWrist(1f, 0.6f, 0f);
            Assert.Less(left.x, 0f);
            Assert.Greater(right.x, 0f);
            Assert.Less(left.y, -0.5f, "cuelga casi estirado");
            Assert.Less(left.magnitude, 0.6f + 1e-4f, "no pide más largo que el brazo");
        }

        [Test]
        public void KeepClear_HandBesideBodyStaysOutsideTheShoulder()
        {
            // avatar23: la mano suelta pegada al torso (Tamara) se aparta hasta un poco por fuera del hombro, de su lado.
            const float half = 0.27f;
            Vector3 left = FullBodyIkMath.KeepClear(new Vector3(-0.1f, -0.6f, 0f), -1f, half);
            Assert.AreEqual(-half * FullBodyIkMath.HandClearance, left.x, 1e-4f);
            Assert.AreEqual(-0.6f, left.y, 1e-6f, "solo se corre al costado");
            Vector3 right = FullBodyIkMath.KeepClear(new Vector3(0.05f, -0.6f, -0.1f), 1f, half);
            Assert.AreEqual(half * FullBodyIkMath.HandClearance, right.x, 1e-4f);
            Vector3 wide = new Vector3(0.5f, -0.5f, 0f);
            Assert.AreEqual(wide, FullBodyIkMath.KeepClear(wide, 1f, half), "si ya está afuera, no se toca");
            Vector3 ahead = new Vector3(0f, -0.2f, half * 2f);
            Assert.AreEqual(ahead, FullBodyIkMath.KeepClear(ahead, 1f, half), "delante del cuerpo queda libre");
            Vector3 mid = FullBodyIkMath.KeepClear(new Vector3(0f, -0.4f, half * 0.75f), 1f, half);
            Assert.Greater(mid.x, 0f);
            Assert.Less(mid.x, half * FullBodyIkMath.HandClearance, "entre el costado y adelante, una transición suave");
        }

        // ---- brazos25: el brazo llega siempre a la muñeca, codo según la mano y la palma, giro del antebrazo, largo y manos a escala

        private const float Upper = 0.2f, Lower = 0.18f;

        [Test]
        public void ElbowPole_RestIsDownBackAndOut()
        {
            Vector3 pole = FullBodyIkMath.ElbowPole(new Vector3(0.02f, -0.36f, 0.02f), Vector3.zero, 1f, Upper + Lower);
            Assert.AreEqual(new Vector3(0.4f, -0.6f, -0.7f).normalized.x, pole.x, 1e-3f, "colgando y sin palma, como antes");
            Assert.AreEqual(new Vector3(0.4f, -0.6f, -0.7f).normalized.z, pole.z, 1e-3f);
        }

        [Test]
        public void ElbowPole_PalmUpFarFromBody_ElbowDownAndOut()
        {
            // Tamara: «giro las manos para verme las palmas, lejos del cuerpo»: brazo estirado, codo abajo y afuera (no atrás).
            Vector3 wrist = new Vector3(0f, -0.08f, 0.36f);
            Vector3 right = FullBodyIkMath.ElbowPole(wrist, Vector3.up, 1f, Upper + Lower);
            Assert.Less(right.y, -0.85f, "abajo");
            Assert.Greater(right.x, 0.3f, "afuera (a la derecha)");
            Assert.Less(Mathf.Abs(right.z), 0.2f, "ni adelante ni atrás");
            Vector3 left = FullBodyIkMath.ElbowPole(new Vector3(-wrist.x, wrist.y, wrist.z), Vector3.up, -1f, Upper + Lower);
            Assert.AreEqual(-right.x, left.x, 1e-4f, "el izquierdo, en espejo");
            Assert.AreEqual(right.y, left.y, 1e-4f);
            Vector3 down = FullBodyIkMath.ElbowPole(wrist, Vector3.down, 1f, Upper + Lower);
            Assert.Greater(down.x, right.x, "con la palma abajo el codo sale más afuera");
            Vector3 bent = FullBodyIkMath.ElbowPole(new Vector3(0f, -0.05f, 0.08f), Vector3.up, 1f, Upper + Lower);
            Assert.Less(Vector3.Angle(bent, FullBodyIkMath.ElbowPole(new Vector3(0f, -0.05f, 0.08f), Vector3.zero, 1f, Upper + Lower)), 1f, "doblado, la palma casi no cambia el codo");
        }

        [Test]
        public void ElbowPole_RaisedHandGoesOutToTheSide()
        {
            Vector3 pole = FullBodyIkMath.ElbowPole(new Vector3(0.1f, 0.3f, 0.15f), Vector3.zero, 1f, Upper + Lower);
            Assert.Greater(pole.x, 0.8f, "mano arriba: el codo al costado");
        }

        [Test]
        public void SolveArm_ForearmAlwaysEndsAtTheWrist()
        {
            Vector3 shoulder = new Vector3(0.2f, 1.3f, 0f);
            Vector3 pole = new Vector3(0.4f, -0.6f, -0.7f).normalized;
            Vector3[] wrists =
            {
                shoulder + new Vector3(0f, -0.3f, 0.1f),      // al alcance
                shoulder + new Vector3(0.05f, -0.1f, 0.5f),   // un poco lejos
                shoulder + new Vector3(0.3f, 0.4f, 0.9f),     // muy lejos (cuerpo chico, jugador alto)
                shoulder + new Vector3(0f, 0f, 0.05f),        // cerca del hombro
            };
            foreach (float scale in new[] { 1f, 1.35f })
            foreach (Vector3 wrist in wrists)
            {
                Vector3 elbow = FullBodyIkMath.SolveArm(shoulder, wrist, pole, Upper, Lower, scale, out float stretch);
                Assert.GreaterOrEqual(stretch, 1f);
                Assert.AreEqual(Upper * scale * stretch, Vector3.Distance(shoulder, elbow), 1e-4f, "el brazo con su largo (alargado o estirado)");
                Assert.AreEqual(Lower * scale * stretch, Vector3.Distance(elbow, wrist), 2e-3f, "y el antebrazo termina justo en la muñeca: sin hueco");
            }
            FullBodyIkMath.SolveArm(shoulder, shoulder + Vector3.forward * 0.3f, pole, Upper, Lower, 1f, out float near);
            Assert.AreEqual(1f, near, 1e-6f, "al alcance no se estira");
            Vector3 bentElbow = FullBodyIkMath.SolveArm(shoulder, shoulder + new Vector3(0f, -0.25f, 0.1f), pole, Upper, Lower, 1f, out _);
            Vector3 mid = shoulder + new Vector3(0f, -0.25f, 0.1f) * (Upper / (Upper + Lower));
            Assert.Greater(Vector3.Dot(bentElbow - mid, pole), 0f, "el codo sale hacia el pole");
        }

        [Test]
        public void ArmScale_CalibratedToPlayerHeight()
        {
            const float model = 0.42f;
            Assert.AreEqual(1.6f * FullBodyIkMath.ArmPerEyeHeight / model, FullBodyIkMath.ArmScale(1.6f, model), 1e-4f);
            Assert.AreEqual(1f, FullBodyIkMath.ArmScale(0.9f, model), 1e-6f, "un jugador bajito no acorta el brazo del modelo");
            Assert.AreEqual(FullBodyIkMath.MaxArmScale, FullBodyIkMath.ArmScale(3f, model), 1e-6f, "con tope");
            Assert.AreEqual(1f, FullBodyIkMath.ArmScale(0f, model), 1e-6f, "sin dato, el del modelo");

            float eye = FullBodyIkMath.TrackEyeHeight(0f, 1.6f, 0.016f);
            Assert.AreEqual(1.6f, eye, 1e-6f, "arranca en la vista");
            for (int i = 0; i < 60; i++) eye = FullBodyIkMath.TrackEyeHeight(eye, 0.9f, 1f / 60f);
            Assert.AreEqual(1.6f - FullBodyIkMath.EyeFallRate, eye, 1e-3f, "agacharse un segundo casi no la baja");
            for (int i = 0; i < 30; i++) eye = FullBodyIkMath.TrackEyeHeight(eye, 1.7f, 1f / 60f);
            Assert.AreEqual(1.7f, eye, 1e-4f, "pararse más alto la sube enseguida");
        }

        [Test]
        public void ForearmRoll_SharesWristTurn()
        {
            Vector3 hanging = Vector3.down;
            Assert.AreEqual(0f, FullBodyIkMath.ForearmRoll(hanging, Vector3.left, Vector3.left), 1e-3f, "colgando con la palma hacia el cuerpo: neutra");
            float right = FullBodyIkMath.ForearmRoll(Vector3.forward, Vector3.up, Vector3.left);
            float left = FullBodyIkMath.ForearmRoll(Vector3.forward, Vector3.up, Vector3.right);
            Assert.Greater(Mathf.Abs(right), 90f, "brazo adelante con la palma arriba: la muñeca gira mucho");
            Assert.AreEqual(-right, left, 1e-3f, "en espejo");
            Assert.AreEqual(0f, FullBodyIkMath.ForearmRoll(Vector3.forward, Vector3.zero, Vector3.left), 1e-6f, "sin palma no gira");
            Assert.That(FullBodyIkMath.ForearmTwistShare, Is.GreaterThan(0f).And.LessThan(1f), "se reparte entre antebrazo y mano");
        }

        [Test]
        public void HandScale_MatchesTheBodyHand()
        {
            Assert.AreEqual(0.27f / 0.18f, FullBodyIkMath.HandScale(0.27f, 0.18f), 1e-4f, "manito agrandada al largo de la mano del cuerpo");
            Assert.AreEqual(FullBodyIkMath.MaxHandScale, FullBodyIkMath.HandScale(5f, 0.18f), 1e-6f);
            Assert.AreEqual(FullBodyIkMath.MinHandScale, FullBodyIkMath.HandScale(0.01f, 0.18f), 1e-6f);
            Assert.AreEqual(1f, FullBodyIkMath.HandScale(0f, 0.18f), 1e-6f, "sin dato, como en primera persona");
            float scaled = FullBodyIkMath.HandScale(0.2f * 1.3f, 0.18f);
            Assert.Greater(scaled, FullBodyIkMath.HandScale(0.2f, 0.18f), "con el brazo alargado (jugador más alto), la mano también");

            Assert.AreEqual(0.25f * FullBodyIkMath.HandPerForearm, FullBodyIkMath.AvatarHandLength(0f, 0.25f), 1e-6f, "sin malla, la proporción de una persona");
            Assert.AreEqual(0.2f, FullBodyIkMath.AvatarHandLength(0.2f, 0.25f), 1e-6f, "medida razonable: tal cual");
            Assert.AreEqual(0.25f * 1.2f, FullBodyIkMath.AvatarHandLength(2f, 0.25f), 1e-6f, "medida absurda: acotada");
        }

        [Test]
        public void KeepClear_NeverPullsTheArmIntoTheBody()
        {
            // brazos25: KeepClear solo empuja hacia afuera, y con el brazo en la mano (peso 1) la muñeca es la mano real tal cual.
            const float half = 0.27f;
            for (float x = -0.6f; x <= 0.6f; x += 0.05f)
            for (float z = -0.3f; z <= 0.6f; z += 0.1f)
            {
                var p = new Vector3(x, -0.4f, z);
                Assert.GreaterOrEqual(FullBodyIkMath.KeepClear(p, 1f, half).x, p.x - 1e-6f, "derecha: nunca hacia adentro");
                Assert.LessOrEqual(FullBodyIkMath.KeepClear(p, -1f, half).x, p.x + 1e-6f, "izquierda: nunca hacia adentro");
            }
            Vector3 cleared = FullBodyIkMath.KeepClear(new Vector3(0.05f, -0.5f, 0f), 1f, half);
            Vector3 hand = new Vector3(0.02f, 0.1f, 0.45f);
            Assert.AreEqual(hand, Vector3.Lerp(cleared, hand, FullBodyIkMath.Ease(1f)), "en la mano, la muñeca no se aparta");
        }

        [Test]
        public void PalmOffset_RecoversThePalmFromTheWristBone()
        {
            Quaternion wrist = Quaternion.Euler(10f, 20f, 30f);
            Vector3 index = new Vector3(0.02f, 0f, 0.08f), pinky = new Vector3(-0.02f, 0f, 0.08f);
            Vector3 openTip = new Vector3(0.01f, 0f, 0.18f), closedTip = new Vector3(0.01f, -0.05f, 0.1f);
            Quaternion offset = VrArmMath.PalmOffset(wrist, Vector3.zero, index, pinky, openTip, closedTip);
            Quaternion palm = wrist * Quaternion.Inverse(offset);
            Assert.Less(Vector3.Angle(palm * Vector3.up, Vector3.down), 0.01f, "la palma mira hacia donde se cierran los dedos");
            Assert.Less(Vector3.Angle(palm * Vector3.forward, Vector3.forward), 0.01f, "adelante, los nudillos");
            Quaternion turn = Quaternion.Euler(0f, 0f, 180f);
            Quaternion turned = turn * wrist * Quaternion.Inverse(offset);
            Assert.Less(Vector3.Angle(turned * Vector3.up, Vector3.up), 0.01f, "girando la muñeca, la palma gira con ella");
        }

        // ---- altura25: el cuerpo se escala para que sus ojos queden a la altura de la cámara (sin mover la cámara)

        [Test]
        public void BodyScale_EyesMatchTheHeadsetFrom140To190()
        {
            // Anclaje del visor a 1,32 m sobre las suelas con multiplicador 1 (el modelo de prueba) y la cadera baja 1,2 cm parado.
            const float unitEye = 1.32f, drop = 0.012f;
            for (float target = 1.4f; target <= 1.9001f; target += 0.01f)
            {
                float scale = FullBodyIkMath.BodyScale(target, unitEye, drop, 1.35f);
                float eye = FullBodyIkMath.StandingEye(scale, unitEye, drop);
                Assert.AreEqual(target, eye, 0.02f, $"ojos a {target:0.00} m: ±2 cm");
                Assert.AreEqual(target, eye, 1e-4f, "(en la cuenta, exactos)");
                // Lo que viaja por red (mm) tampoco corre los ojos más de 2 cm.
                float sent = FullBodyIkMath.UnpackEye(FullBodyIkMath.PackEye(target));
                Assert.AreEqual(target, FullBodyIkMath.StandingEye(FullBodyIkMath.BodyScale(sent, unitEye, drop, 1.35f), unitEye, drop), 0.02f);
            }
        }

        [Test]
        public void BodyScale_VrUsesTheFixedCharacterEye()
        {
            // En VR la cámara queda a la altura fija del personaje (KI-171): el cuerpo se ajusta a ella, no al revés.
            const float unitEye = 1.32f, drop = 0.012f;
            float scale = FullBodyIkMath.BodyScale(VrHeadHeight.StandEye, unitEye, drop, 1.35f);
            Assert.AreEqual(VrHeadHeight.StandEye, FullBodyIkMath.StandingEye(scale, unitEye, drop), 0.02f);
            Assert.Less(FullBodyIkMath.StandingEye(1.35f, unitEye, drop) - VrHeadHeight.StandEye, 0.5f, "(sanidad del modelo de prueba)");
        }

        [Test]
        public void BodyScale_FallbackAndRescaleRule()
        {
            Assert.AreEqual(1.35f, FullBodyIkMath.BodyScale(0f, 1.32f, 0.012f, 1.35f), 1e-6f, "sin altura: la escala del prefab");
            Assert.AreEqual(1.35f, FullBodyIkMath.BodyScale(1.7f, 0f, 0f, 1.35f), 1e-6f, "sin modelo medido: la del prefab");
            Assert.AreEqual(FullBodyIkMath.MaxBodyScale, FullBodyIkMath.BodyScale(9f, 1.32f, 0f, 1.35f), 1e-6f, "con tope");
            Assert.IsFalse(FullBodyIkMath.NeedsRescale(1.75f, 1.76f), "un centímetro no rearma el cuerpo");
            Assert.IsTrue(FullBodyIkMath.NeedsRescale(1.75f, 1.6f), "pasar de VR a PC sí");
            Assert.IsTrue(FullBodyIkMath.NeedsRescale(0f, 1.75f), "armado sin dato y llegó la altura: sí");
            Assert.IsFalse(FullBodyIkMath.NeedsRescale(1.75f, 0f), "sin dato no se toca");
            Assert.Less(FullBodyIkMath.EyeRescaleTolerance, 0.02f);
            Assert.AreEqual(0, FullBodyIkMath.PackEye(0f));
            Assert.AreEqual(1750, FullBodyIkMath.PackEye(1.75f));
        }

        // ---- altura25b (Tamara: «los jugadores se ven gigantes, en multijugador y en los espejos»; «la mano de un jugador de PC con algo en
        // la mano se ve casi en el piso»): en PC la altura de los ojos se tomaba de la cámara del menú, que orbita la torre a varios metros.

        private const float UnitEye = 1.32f, Drop = 0.012f, Prefab = 1.35f; // el modelo de prueba (ver BodyScale_EyesMatchTheHeadsetFrom140To190)

        [Test]
        public void BodyScale_NormalHumanFor175AndNotGiantFromMenuCamera()
        {
            float character = FullBodyIkMath.BodyScale(FullBodyIkMath.PlausibleEye(VrHeadHeight.StandEye), UnitEye, Drop, Prefab);
            Assert.AreEqual(Prefab, character, Prefab * 0.1f, "1,75 m: escala humana, cerca de la del prefab (±10 %)");
            // Lo que pasaba: la cámara del menú, a ~4 m sobre los pies, se tomaba como la altura de los ojos (casi el doble de escala).
            Assert.AreEqual(0f, FullBodyIkMath.PlausibleEye(4.2f), "la cámara orbitando no es una altura de ojos");
            Assert.Greater(FullBodyIkMath.BodyScale(4.2f, UnitEye, Drop, Prefab), Prefab * 1.8f, "(sin el filtro, el gigante)");
            Assert.AreEqual(Prefab, FullBodyIkMath.BodyScale(FullBodyIkMath.PlausibleEye(4.2f), UnitEye, Drop, Prefab), 1e-6f, "con el filtro, la del prefab");
            // Por red: un jugador con la versión vieja manda 4200 mm; acá se toma como sin dato.
            Assert.AreEqual(0f, FullBodyIkMath.UnpackEye(4200));
            Assert.AreEqual(1.75f, FullBodyIkMath.UnpackEye(1750), 1e-4f);
        }

        [Test]
        public void EyesMatchFaceToFace()
        {
            // Frente a frente, parados: el cuerpo propio y el del otro (armado con lo que llega por red) tienen los ojos a la misma altura (±2 cm).
            float local = FullBodyIkMath.StandingEye(FullBodyIkMath.BodyScale(VrHeadHeight.StandEye, UnitEye, Drop, Prefab), UnitEye, Drop);
            float sent = FullBodyIkMath.UnpackEye(FullBodyIkMath.PackEye(VrHeadHeight.StandEye));
            float remote = FullBodyIkMath.StandingEye(FullBodyIkMath.BodyScale(sent, UnitEye, Drop, Prefab), UnitEye, Drop);
            Assert.AreEqual(local, remote, 0.02f);
            Assert.AreEqual(VrHeadHeight.StandEye, remote, 0.02f, "a la altura de los ojos del visor");
        }

        [Test]
        public void PcHeldHand_StaysAtChestOfTheScaledBody()
        {
            // La mano de un jugador de PC con algo agarrado va donde está el objeto (~0,4 m bajo los ojos). Con el cuerpo a escala humana eso
            // es el pecho: entre el 60 % y el 85 % de la altura de los ojos. Con el cuerpo gigante (ojos de la cámara del menú) caía a las rodillas.
            float bodyEye = FullBodyIkMath.StandingEye(FullBodyIkMath.BodyScale(VrHeadHeight.StandEye, UnitEye, Drop, Prefab), UnitEye, Drop);
            float hand = bodyEye - 0.4f;
            Assert.That(hand / bodyEye, Is.InRange(0.6f, 0.85f), "a la altura del pecho del cuerpo");
            float giantEye = FullBodyIkMath.StandingEye(FullBodyIkMath.BodyScale(4.2f, UnitEye, Drop, Prefab), UnitEye, Drop);
            Assert.Less(hand / giantEye, 0.4f, "(con el gigante quedaba por debajo de la cintura)");
        }
    }
}
