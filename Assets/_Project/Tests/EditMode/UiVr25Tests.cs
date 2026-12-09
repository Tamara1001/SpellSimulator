using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Lab;
using SpellSimulator.Learning;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>ui25-vr: funciones que andaban en un modo y no en otro (stick del grimorio, toque, giro, desmayo) y el HUD que sigue la mirada.</summary>
    public class UiVr25Tests
    {
        [Test]
        public void Grimorio_ElStickEsSuyoSoloSiSeLoMira()
        {
            Vector3 eye = Vector3.zero, fwd = Vector3.forward;
            Assert.IsTrue(GrimoireStickMath.InView(eye, fwd, new Vector3(0.1f, -0.2f, 0.7f), 35f, 2.5f), "adelante y cerca");
            Assert.IsFalse(GrimoireStickMath.InView(eye, fwd, new Vector3(0f, 0f, -0.7f), 35f, 2.5f), "atrás: el stick gira");
            Assert.IsFalse(GrimoireStickMath.InView(eye, fwd, new Vector3(0f, 0f, 4f), 35f, 2.5f), "flotando lejos: el stick gira");
            Assert.IsFalse(GrimoireStickMath.InView(eye, fwd, new Vector3(1f, 0f, 0.5f), 35f, 2.5f), "muy de costado");
        }

        [Test]
        public void BotonDelGrimorio_ToqueEntrandoPorLaCara()
        {
            const float depth = 0.005f;
            Vector2 half = new Vector2(0.05f, 0.015f);
            var s = new LabPokeState();
            // La cara mira hacia −Z local: la yema llega desde z negativo (delante) y se hunde hacia +z.
            Assert.IsFalse(LabPokeMath.Step(ref s, GrimoireButtonPokeMath.ToPokeSpace(new Vector3(0f, 0f, -0.04f), depth), half, 0f), "delante: arma");
            Assert.IsTrue(s.Armed);
            Assert.IsTrue(LabPokeMath.Step(ref s, GrimoireButtonPokeMath.ToPokeSpace(new Vector3(0f, 0f, 0.01f), depth), half, 1f), "se hunde: aprieta");
        }

        [Test]
        public void BotonDelGrimorio_DesdeAtrasNoAprieta()
        {
            const float depth = 0.005f;
            Vector2 half = new Vector2(0.05f, 0.015f);
            var s = new LabPokeState();
            // Desde atrás (la mano que sostiene el libro): nunca pasó por delante, no arma.
            Assert.IsFalse(LabPokeMath.Step(ref s, GrimoireButtonPokeMath.ToPokeSpace(new Vector3(0f, 0f, 0.03f), depth), half, 0f));
            Assert.IsFalse(LabPokeMath.Step(ref s, GrimoireButtonPokeMath.ToPokeSpace(new Vector3(0f, 0f, 0.02f), depth), half, 0.1f));
        }

        [Test]
        public void Hud_SigueLaInclinacionConZonaMuerta()
        {
            Assert.AreEqual(0f, VrHudFollowMath.Follow(0f, -10f, VrHudFollowMath.PitchDeadZone, 2.5f, 0.1f), "dentro de la zona muerta no se mueve");
            float p = VrHudFollowMath.Follow(0f, -40f, VrHudFollowMath.PitchDeadZone, 2.5f, 0.1f);
            Assert.Less(p, 0f, "mirando el lienzo de la mesa baja");
            Assert.Greater(p, -40f, "suave, no de golpe");
            Assert.AreEqual(-VrHudFollowMath.PitchDown, VrHudFollowMath.PitchOf(Vector3.down), 1e-3f, "no baja más del límite");
            Vector3 d = VrHudFollowMath.Direction(0f, -30f);
            Assert.Less(d.y, 0f);
            Assert.AreEqual(1f, d.magnitude, 1e-4f);
        }

        [Test]
        public void Desmayo_LlenoDespuesSeAclara()
        {
            Assert.AreEqual(0f, FaintFadeMath.Alpha(-0.1f, 0.5f, 1.4f));
            Assert.AreEqual(FaintFadeMath.VrMaxAlpha, FaintFadeMath.Alpha(0.2f, 0.5f, 1.4f, FaintFadeMath.VrMaxAlpha));
            float mid = FaintFadeMath.Alpha(1.2f, 0.5f, 1.4f);
            Assert.Greater(mid, 0f); Assert.Less(mid, 1f);
            Assert.AreEqual(0f, FaintFadeMath.Alpha(2f, 0.5f, 1.4f));
            Assert.IsFalse(FaintFadeMath.Active(2f, 0.5f, 1.4f));
            Assert.Less(FaintFadeMath.VrMaxAlpha, 1f, "en VR nunca negro total");
        }
    }
}
