using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>Agarre VR de la prueba del 2026-12-08: ancla en el punto apuntado, distancia minima cerca del cuerpo y rayo suavizado.</summary>
    public class GrabAnchorMathTests
    {
        [Test]
        public void Vr_UnaCajaSePuedeTraerCercaDelCuerpo()
        {
            // Caja de ~0,4 m de radio: antes quedaba a 0,4 * 1,5 + 0,7 = 1,3 m como minimo.
            Assert.AreEqual(GrabAnchorMath.VrMinHoldDistance, GrabAnchorMath.MinHoldDistance(true, 0.4f, false), 1e-5f);
            Assert.Less(GrabAnchorMath.MinHoldDistance(true, 1.2f, false), 0.5f, "una roca tambien");
        }

        [Test]
        public void Pc_DistanciaMinimaSinCambios()
        {
            Assert.AreEqual(0.4f * 1.5f + 0.7f, GrabAnchorMath.MinHoldDistance(false, 0.4f, false), 1e-5f);
            Assert.AreEqual(0.8f, GrabAnchorMath.MinHoldDistance(false, 0.05f, false), 1e-5f);
            Assert.AreEqual(0.6f, GrabAnchorMath.MinHoldDistance(false, 0.3f, true), 1e-5f, "grimorio");
        }

        [Test]
        public void TomadoDeUnaEsquina_LaEsquinaSigueAlRayo_AunqueGire()
        {
            Vector3 body = new Vector3(1f, 1f, 3f);
            Quaternion rotation = Quaternion.Euler(0f, 30f, 0f);
            Vector3 corner = body + rotation * new Vector3(0.2f, 0.15f, -0.05f);
            Vector3 offset = GrabAnchorMath.BodyOffset(body, rotation, corner);

            Quaternion turned = Quaternion.Euler(10f, -70f, 20f);
            Vector3 rayTip = new Vector3(0f, 1.4f, 0.6f);
            Vector3 target = GrabAnchorMath.BodyTarget(rayTip, turned, offset);
            Assert.Less(Vector3.Distance(target + turned * offset, rayTip), 1e-4f, "la esquina queda en la punta del rayo");
            Assert.Greater(Vector3.Distance(target, rayTip), 0.2f, "el centro no salta a la punta del rayo");
        }

        [Test]
        public void Ancla_SoloSiElPuntoEstaSobreElObjeto()
        {
            Assert.IsTrue(GrabAnchorMath.IsUsableAnchor(Vector3.zero, 0.3f, new Vector3(0.2f, 0.2f, 0f)));
            Assert.IsFalse(GrabAnchorMath.IsUsableAnchor(Vector3.zero, 0.3f, new Vector3(2f, 0f, 0f)), "golpe de otra cosa");
        }

        [Test]
        public void AnchorAt_LlevaElPuntoLocalALaMano_SinRotar()
        {
            var go = new GameObject("hoja");
            try
            {
                Transform t = go.transform;
                t.SetPositionAndRotation(new Vector3(3f, 0f, 1f), Quaternion.Euler(0f, 45f, 90f));
                t.localScale = new Vector3(0.3f, 0.4f, 1f);
                Quaternion before = t.rotation;
                Vector3 corner = new Vector3(0.5f, -0.5f, 0f);
                Vector3 hand = new Vector3(0f, 1.2f, 0.4f);
                HeldPoseMath.AnchorAt(t, corner, hand);
                Assert.Less(Vector3.Distance(t.TransformPoint(corner), hand), 1e-4f);
                Assert.Less(Quaternion.Angle(before, t.rotation), 1e-3f);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Filtro_ConLaManoQuieta_SuavizaElTemblor()
        {
            var filter = new VrRayFilter();
            const float dt = 1f / 72f;
            filter.Filter(Vector3.forward, dt);
            float worst = 0f;
            for (int i = 0; i < 144; i++)
            {
                // Temblor de ±0,5 grados a 9 Hz.
                float jitter = 0.5f * Mathf.Sin(i * dt * 2f * Mathf.PI * 9f);
                Vector3 raw = Quaternion.Euler(jitter, jitter, 0f) * Vector3.forward;
                worst = Mathf.Max(worst, Vector3.Angle(Vector3.forward, filter.Filter(raw, dt)));
            }
            Assert.Less(worst, 0.35f, "el punto tiembla menos de la mitad");
        }

        [Test]
        public void Filtro_AlGirarRapido_CasiNoSeAtrasa()
        {
            var filter = new VrRayFilter();
            const float dt = 1f / 72f;
            filter.Filter(Vector3.forward, dt);
            Vector3 raw = Vector3.forward, outDir = raw;
            // Giro de 180 grados/s durante medio segundo.
            for (int i = 1; i <= 36; i++)
            {
                raw = Quaternion.Euler(0f, 180f * dt * i, 0f) * Vector3.forward;
                outDir = filter.Filter(raw, dt);
            }
            Assert.Less(Vector3.Angle(raw, outDir), 6f);
        }

        [Test]
        public void Filtro_SaltoDeTiempo_Reinicia()
        {
            var filter = new VrRayFilter();
            filter.Filter(Vector3.forward, 0.01f);
            Vector3 d = filter.Filter(Vector3.right, 1f);
            Assert.Less(Vector3.Angle(Vector3.right, d), 1e-3f);
        }
    }
}
