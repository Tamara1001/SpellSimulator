using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Trailer;
using SpellSimulator.EditorTools.Trailer;

namespace SpellSimulator.Tests
{
    public class TrailerMathTests
    {
        private static List<List<Vector2>> TwoStrokes() => new List<List<Vector2>>
        {
            new List<Vector2> { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(2f, 0f) },  // largo 2
            new List<Vector2> { new Vector2(0f, 1f), new Vector2(0f, 2f) },                       // largo 1
        };

        [Test]
        public void VecCompletaConCeros()
        {
            Assert.AreEqual(new Vector3(1f, 2f, 0f), TrailerMath.Vec(new[] { 1f, 2f }));
            Assert.AreEqual(Vector3.zero, TrailerMath.Vec(null));
        }

        [Test]
        public void AnilloEnElCuadradoCentral()
        {
            Vector2 iso = new Vector2(1f, 0.5f); // lienzo apaisado
            Assert.That(Vector2.Distance(TrailerMath.RingToUv(Vector2.zero, iso), new Vector2(0.5f, 0.5f)), Is.LessThan(1e-5f));
            // radio 1 hacia arriba: 0,42 del lado menor (0,5) -> 0,21 en iso -> 0,42 en UV vertical
            Vector2 top = TrailerMath.RingToUv(Vector2.up, iso);
            Assert.AreEqual(0.5f + 0.42f, top.y, 1e-4f);
            Vector2 right = TrailerMath.RingToUv(Vector2.right, iso);
            Assert.AreEqual(0.5f + 0.21f, right.x, 1e-4f);
        }

        [Test]
        public void PlumaRecorreLosTrazosAVelocidadConstante()
        {
            var s = TwoStrokes();
            float total = TrailerMath.TotalLength(s);
            Assert.AreEqual(3f, total, 1e-5f);
            TrailerMath.PenProgress(s, total, 0f, out int stroke, out int points);
            Assert.AreEqual((0, 1), (stroke, points));
            TrailerMath.PenProgress(s, total, 0.4f, out stroke, out points); // 1,2 de 3: segundo punto del primer trazo
            Assert.AreEqual((0, 2), (stroke, points));
            TrailerMath.PenProgress(s, total, 0.8f, out stroke, out points); // 2,4: dentro del segundo trazo
            Assert.AreEqual((1, 1), (stroke, points));
            TrailerMath.PenProgress(s, total, 1f, out stroke, out points);
            Assert.AreEqual(2, stroke);
        }

        [Test]
        public void CaminarLlegaSinPasarse()
        {
            Vector3 p = Vector3.zero, to = new Vector3(0f, 5f, 1f);
            Assert.IsFalse(TrailerMath.Step(ref p, to, 1f, 0.5f));
            Assert.AreEqual(0.5f, p.z, 1e-5f);
            Assert.AreEqual(0f, p.y, 1e-5f, "la altura la pone el piso, no la caminata");
            Assert.IsTrue(TrailerMath.Step(ref p, to, 1f, 2f));
            Assert.AreEqual(1f, p.z, 1e-5f);
        }

        [Test]
        public void RumboYGiro()
        {
            Assert.AreEqual(90f, TrailerMath.YawOf(Vector3.right), 1e-4f);
            Assert.AreEqual(0f, TrailerMath.YawOf(Vector3.forward), 1e-4f);
            Assert.AreEqual(10f, TrailerMath.TurnTowards(0f, 90f, 10f), 1e-4f);
            Assert.AreEqual(-10f, TrailerMath.TurnTowards(0f, 270f, 10f), 1e-4f, "gira por el lado corto");
        }

        [Test]
        public void CamaraPasaPorLasClavesYSeQuedaEnLosExtremos()
        {
            var times = new List<float> { 0f, 2f, 4f };
            var pos = new List<Vector3> { Vector3.zero, new Vector3(2f, 0f, 0f), new Vector3(4f, 0f, 0f) };
            var rot = new List<Quaternion> { Quaternion.identity, Quaternion.Euler(0f, 90f, 0f), Quaternion.Euler(0f, 180f, 0f) };
            Assert.AreEqual(Vector3.zero, TrailerMath.CameraAt(times, pos, rot, -1f).position);
            Assert.That(Vector3.Distance(TrailerMath.CameraAt(times, pos, rot, 2f).position, pos[1]), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(TrailerMath.CameraAt(times, pos, rot, 1f).position, new Vector3(1f, 0f, 0f)), Is.LessThan(0.2f));
            Assert.That(Quaternion.Angle(TrailerMath.CameraAt(times, pos, rot, 9f).rotation, rot[2]), Is.LessThan(0.01f));
        }

        [Test]
        public void NombreSeguroParaCarpetas()
        {
            Assert.AreEqual("b87961ab", TrailerMath.SafeName("b87961ab"));
            Assert.AreEqual("a-b-c", TrailerMath.SafeName("a/b c"));
            Assert.AreEqual("sin-nombre", TrailerMath.SafeName(""));
        }

        [Test]
        public void TomasDeEjemploSeLeen()
        {
            string path = System.IO.Path.Combine(Application.dataPath, "_Project/Data/Trailer/shots.json");
            var list = JsonUtility.FromJson<TrailerShotList>(System.IO.File.ReadAllText(path));
            Assert.That(list.shots.Length, Is.GreaterThan(0));
            var ids = new HashSet<string>();
            foreach (var s in list.shots)
            {
                Assert.IsTrue(ids.Add(s.id), "id repetido: " + s.id);
                Assert.That(s.seconds, Is.GreaterThan(0f), s.id);
                Assert.That(new[] { "spectator", "path", "actor", "player", "vr", "orbit" }, Does.Contain(s.camera.mode), s.id);
                if (s.camera.mode == "orbit") Assert.That(s.camera.radius, Is.GreaterThan(0f), s.id);
                foreach (var a in s.actors)
                    foreach (var act in a.actions)
                        Assert.That(new[] { "walk", "face", "draw", "cast", "idle" }, Does.Contain(act.type), s.id + "/" + a.name);
            }
        }

        [Test]
        public void MontajeConcatenaConFundidosYMusica()
        {
            var clips = new List<(string, float, float)> { ("a.mp4", 0f, 4f), ("b.mp4", 1f, 3f) };
            var edit = new TrailerEdit { fade = 0.4f, width = 1280, musicVolume = 0.5f, gameVolume = 0.6f };
            string sin = TrailerMontage.BuildArgs(clips, null, edit, "out.mp4");
            StringAssert.Contains("[0:v]trim=0:4,", sin);
            StringAssert.Contains("[1:v]trim=1:3,", sin);
            StringAssert.Contains("scale=1280:720", sin);
            StringAssert.Contains("fade=t=out:st=3.6:d=0.4", sin);
            StringAssert.Contains("fade=t=out:st=1.6:d=0.4", sin, "el fundido usa el largo del corte");
            StringAssert.Contains("concat=n=2:v=1:a=1", sin);
            StringAssert.DoesNotContain("amix", sin);
            string con = TrailerMontage.BuildArgs(clips, "m.mp3", edit, "out.mp4");
            StringAssert.Contains("-stream_loop -1 -i \"m.mp3\"", con);
            StringAssert.Contains("[2:a]atrim=0:6,", con);
            StringAssert.Contains("afade=t=out:st=4.5:d=1.5", con);
            StringAssert.Contains("amix=inputs=2", con);
            StringAssert.EndsWith("\"out.mp4\"", con);
        }

        [Test]
        public void MontajeDeEjemploSeLee()
        {
            string path = System.IO.Path.Combine(Application.dataPath, "_Project/Data/Trailer/edit.json");
            var edit = JsonUtility.FromJson<TrailerEdit>(System.IO.File.ReadAllText(path));
            Assert.That(edit.clips.Length, Is.GreaterThan(0));
            Assert.That(edit.width, Is.GreaterThanOrEqualTo(1280));
        }
        [Test]
        public void FrameAtBuscaElCuadroYLaFraccion()
        {
            var times = new List<float> { 0f, 0.0139f, 0.0278f, 0.0417f };
            Assert.That(TrailerMath.FrameAt(times, -1f, out float u0), Is.EqualTo(0));
            Assert.That(u0, Is.EqualTo(0f));
            Assert.That(TrailerMath.FrameAt(times, 0.0208f, out float u1), Is.EqualTo(1));
            Assert.That(u1, Is.EqualTo(0.5f).Within(0.01f));
            Assert.That(TrailerMath.FrameAt(times, 5f, out float u2), Is.EqualTo(3));
            Assert.That(u2, Is.EqualTo(0f));
            Assert.That(TrailerMath.FrameAt(new List<float>(), 1f, out _), Is.EqualTo(0));
        }

        [Test]
        public void StabilizeSigueLaCabezaSinRolido()
        {
            var pose = new Pose(Vector3.zero, Quaternion.identity);
            Vector3 head = new Vector3(1f, 2f, 3f);
            Quaternion tilted = Quaternion.Euler(10f, 40f, 25f);
            for (int i = 0; i < 300; i++)
            {
                pose = TrailerMath.Stabilize(pose, head, tilted, 1f / 60f, TrailerStableCamera.PositionRate, TrailerStableCamera.RotationRate);
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(0f, pose.rotation.eulerAngles.z)), Is.LessThan(0.01f), "sin rolido en ningún cuadro");
            }
            Assert.That(Vector3.Distance(pose.position, head), Is.LessThan(0.001f));
            Vector3 want = tilted * Vector3.forward, got = pose.rotation * Vector3.forward;
            Assert.That(Vector3.Angle(want, got), Is.LessThan(0.5f), "mira hacia donde mira la cabeza");
            // un cuadro de temblor de la cabeza mueve la cámara mucho menos
            Pose shaken = TrailerMath.Stabilize(pose, head + Vector3.right * 0.05f, tilted, 1f / 60f, TrailerStableCamera.PositionRate, TrailerStableCamera.RotationRate);
            Assert.That(Vector3.Distance(shaken.position, pose.position), Is.LessThan(0.01f));
        }

        [Test]
        public void GrabacionVrIdaYVueltaPorJson()
        {
            var rec = new VrInputRecording();
            rec.frames.Add(new VrInputFrame
            {
                t = 0.5f, headPos = new Vector3(0f, 1.6f, 0f), headRot = Quaternion.Euler(0f, 30f, 0f), anyHand = true,
                left = new VrControllerFrame { stickY = 1f, buttons = 17 },
                rightHand = new VrHandFrame { tracked = true, joints = new[] { Vector3.one, Vector3.up } },
            });
            var back = JsonUtility.FromJson<VrInputRecording>(JsonUtility.ToJson(rec));
            Assert.That(back.frames.Count, Is.EqualTo(1));
            Assert.That(back.frames[0].t, Is.EqualTo(0.5f));
            Assert.That(back.frames[0].left.buttons, Is.EqualTo(17));
            Assert.That(back.frames[0].rightHand.joints.Length, Is.EqualTo(2));
            Assert.That(back.frames[0].headRot.eulerAngles.y, Is.EqualTo(30f).Within(0.01f));
        }
        [Test]
        public void OrbitaMiraAlCentroDesdeElAngulo()
        {
            Vector3 center = new Vector3(10f, 0f, -5f);
            Pose north = TrailerMath.Orbit(center, 20f, 8f, 0f, 2f);
            Assert.That(Vector3.Distance(north.position, center + new Vector3(0f, 8f, 20f)), Is.LessThan(1e-4f));
            Pose east = TrailerMath.Orbit(center, 20f, 8f, 90f, 2f);
            Assert.That(Vector3.Distance(east.position, center + new Vector3(20f, 8f, 0f)), Is.LessThan(1e-4f));
            Vector3 toCenter = (center + Vector3.up * 2f - east.position).normalized;
            Assert.That(Vector3.Angle(east.rotation * Vector3.forward, toCenter), Is.LessThan(0.01f));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(0f, east.rotation.eulerAngles.z)), Is.LessThan(0.01f), "sin rolido");
        }

        [Test]
        public void MiradaQuietaVariaYNoSeSaleDeRango()
        {
            float minYaw = 1f, maxYaw = -1f;
            for (float t = 0f; t < 30f; t += 0.1f)
            {
                TrailerMath.IdleLook(t, 2.39f, out float yaw, out float pitch);
                Assert.That(Mathf.Abs(yaw), Is.LessThanOrEqualTo(1f));
                Assert.That(Mathf.Abs(pitch), Is.LessThanOrEqualTo(1f));
                minYaw = Mathf.Min(minYaw, yaw); maxYaw = Mathf.Max(maxYaw, yaw);
            }
            Assert.That(maxYaw - minYaw, Is.GreaterThan(1f), "mira a los dos lados");
            TrailerMath.IdleLook(5f, 0f, out float a, out _);
            TrailerMath.IdleLook(5f, 2.39f, out float b, out _);
            Assert.That(a, Is.Not.EqualTo(b).Within(1e-3f), "cada actor a su ritmo");
        }

        [Test]
        public void Clearance_SoloLasCajasChicasSeMidenYUnaLamparaCercaToca()
        {
            Assert.IsTrue(TrailerClearance.IsSmallProp(new Vector3(0.8f, 1.2f, 0.8f)), "una lámpara colgante se mide por su caja");
            Assert.IsFalse(TrailerClearance.IsSmallProp(new Vector3(12f, 15f, 12f)), "la torre no: contiene a la cámara sin tocarla");
            var lamp = new Bounds(new Vector3(0f, 8f, 0f), new Vector3(0.8f, 1.2f, 0.8f));
            Assert.IsTrue(TrailerClearance.Touches(lamp, new Vector3(0f, 8f, 0f), TrailerClearance.Radius), "la cámara adentro de la pantalla");
            Assert.IsTrue(TrailerClearance.Touches(lamp, new Vector3(0.9f, 8f, 0f), TrailerClearance.Radius), "a 0,5 m del borde");
            Assert.IsFalse(TrailerClearance.Touches(lamp, new Vector3(1.2f, 8f, 0f), TrailerClearance.Radius), "a 0,8 m del borde");
        }
    }
}
