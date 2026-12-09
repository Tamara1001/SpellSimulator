using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>
    /// flotar-fisico + flotar20: lo que flota (PinnedBody) vuelve a su lugar con resortes blandos y algo de inercia (se pasa un poco una vez, sin
    /// vaiven), de costado vuelve de un empujon de la mano pero un golpe fuerte lo deja cerca de donde quedo, y el giro vuelve.
    /// </summary>
    public class FloatSpringMathTests
    {
        private const float Dt = 0.02f;   // Fixed Timestep del proyecto

        /// <summary>Integra como PhysX (Euler semi-implicito) con la correa, como PinnedBody. Devuelve los pasos hasta quedar quieto (o -1).</summary>
        private static int Simulate(Vector3 start, Vector3 v, int maxSteps, out Vector3 end, out float minY, out float maxSide, out int crossings)
        {
            Vector3 p = start, anchor = Vector3.zero;
            minY = 0f; maxSide = 0f; crossings = 0;
            float lastSign = Mathf.Sign(start.y);
            int calm = 0;
            for (int i = 0; i < maxSteps; i++)
            {
                anchor = FloatSpringMath.DragAnchor(anchor, p);
                Vector3 a = FloatSpringMath.Acceleration(anchor - p, v);
                v += a * Dt;
                p += v * Dt;
                minY = Mathf.Min(minY, p.y);
                maxSide = Mathf.Max(maxSide, new Vector2(p.x, p.z).magnitude);
                float sign = Mathf.Sign(p.y - anchor.y);
                if (Mathf.Abs(p.y - anchor.y) > 0.01f && sign != lastSign) { crossings++; lastSign = sign; }
                if (FloatSpringMath.Settled(anchor - p, Vector3.zero, v, Vector3.zero)) { if (++calm >= FloatSpringMath.SettleSteps) { end = p; return i; } }
                else calm = 0;
            }
            end = p;
            return -1;
        }

        [Test]
        public void Subido1m_VuelveConAlgoDeInercia_SinVaiven()
        {
            int steps = Simulate(new Vector3(0f, 1f, 0f), Vector3.zero, 500, out _, out float minY, out _, out int crossings);
            Assert.That(steps, Is.GreaterThan(0), "se aquieta");
            Assert.That(steps * Dt, Is.LessThan(5f), "en menos de 5 s");
            Assert.That(minY, Is.LessThan(-0.05f), "se pasa un poco (inercia, ya no tieso)");
            Assert.That(minY, Is.GreaterThan(-0.25f), "pero poco");
            Assert.That(crossings, Is.LessThanOrEqualTo(2), "sin vaiven: a lo sumo una pasada y vuelta");
        }

        [Test]
        public void ToqueSuave_SeCorreYVuelveASuLugar()
        {
            int steps = Simulate(Vector3.zero, new Vector3(1.5f, 0f, 0f), 600, out Vector3 end, out _, out float maxSide, out _);
            Assert.That(steps, Is.GreaterThan(0), "se aquieta");
            Assert.That(maxSide, Is.InRange(0.3f, FloatSpringMath.Leash), "se corre unos centimetros");
            Assert.That(new Vector2(end.x, end.z).magnitude, Is.LessThan(0.05f), "y vuelve a su lugar");
        }

        [Test]
        public void EmpujonDeLaMano_SeVaYVuelveCasiTodo_GolpeFuerte_QuedaCercaDeDondeLoDejo()
        {
            Simulate(Vector3.zero, new Vector3(6f, 0.5f, 0f), 800, out Vector3 end, out _, out float maxSide, out _);
            Assert.That(maxSide, Is.GreaterThan(1.2f), "el empujon de la palma (6 m/s) lo lleva lejos");
            Assert.That(end.x, Is.LessThan(maxSide * 0.5f), "y vuelve hacia su lugar");

            int steps = Simulate(Vector3.zero, new Vector3(15f, 0f, 0f), 1000, out end, out _, out maxSide, out _);
            Assert.That(steps, Is.GreaterThan(0), "frena y se aquieta");
            Assert.That(end.x, Is.GreaterThan(1f), "un golpe fuerte lo deja lejos de su lugar (la correa se arrastra)");
            Assert.That(maxSide - end.x, Is.LessThanOrEqualTo(FloatSpringMath.Leash + 0.05f), "vuelve a lo sumo la correa");
        }

        [Test]
        public void Giro_VuelveASuOrientacion_YLaCorreaLimita()
        {
            Quaternion anchor = Quaternion.identity, rot = Quaternion.identity;
            Vector3 w = new Vector3(0f, 0f, 1.5f);   // golpe que lo inclina (~22°)
            float maxDeg = 0f;
            int calm = 0, steps = -1;
            for (int i = 0; i < 600; i++)
            {
                anchor = FloatSpringMath.DragAnchorRotation(anchor, rot);
                Vector3 turn = FloatSpringMath.TurnOffset(anchor, rot);
                w += FloatSpringMath.SpinAcceleration(turn, w) * Dt;
                rot = Quaternion.AngleAxis(w.magnitude * Mathf.Rad2Deg * Dt, w.sqrMagnitude > 0f ? w.normalized : Vector3.up) * rot;
                maxDeg = Mathf.Max(maxDeg, Quaternion.Angle(Quaternion.identity, rot));
                if (FloatSpringMath.Settled(Vector3.zero, FloatSpringMath.TurnOffset(anchor, rot), Vector3.zero, w)) { if (++calm >= FloatSpringMath.SettleSteps) { steps = i; break; } }
                else calm = 0;
            }
            Assert.That(steps, Is.GreaterThan(0), "se aquieta");
            Assert.That(maxDeg, Is.InRange(10f, FloatSpringMath.TurnLeash + 1f), "gira un poco");
            Assert.That(Quaternion.Angle(Quaternion.identity, rot), Is.LessThan(2f), "y vuelve derecho");

            Quaternion far = Quaternion.AngleAxis(90f, Vector3.right);
            Assert.That(Quaternion.Angle(FloatSpringMath.DragAnchorRotation(Quaternion.identity, far), far), Is.EqualTo(FloatSpringMath.TurnLeash).Within(0.1f), "dado vuelta: queda girado");
            Assert.That(FloatSpringMath.TurnOffset(Quaternion.identity, Quaternion.identity).magnitude, Is.LessThan(1e-5f));
        }

        [Test]
        public void Topes_YEmpujonQueInclina()
        {
            Assert.That(FloatSpringMath.Acceleration(new Vector3(0f, 10f, 0f), Vector3.zero).magnitude, Is.EqualTo(FloatSpringMath.MaxAcceleration).Within(1e-4f));
            Assert.That(FloatSpringMath.Acceleration(Vector3.zero, Vector3.zero), Is.EqualTo(Vector3.zero), "en su lugar y quieto no empuja");
            Assert.That(FloatSpringMath.SpinAcceleration(new Vector3(3f, 0f, 0f), Vector3.zero).magnitude, Is.LessThanOrEqualTo(FloatSpringMath.MaxSpinAcceleration + 1e-4f));
            Assert.That(FloatSpringMath.PushTumble(Vector3.forward).magnitude, Is.EqualTo(FloatSpringMath.PushSpin).Within(1e-4f));
            Assert.That(FloatSpringMath.PushTumble(Vector3.up), Is.EqualTo(Vector3.zero), "empujado hacia arriba no se inclina");
            Assert.That(FloatSpringMath.DragAnchor(new Vector3(0f, 2f, 0f), new Vector3(5f, 0f, 0f)), Is.EqualTo(new Vector3(5f - FloatSpringMath.Leash, 2f, 0f)), "la correa no cambia la altura");
        }
    }
}
