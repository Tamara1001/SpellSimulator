using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>manos13: las manos VR toman la piel del vestidor (y un tono fuera de rango cae al de por defecto).</summary>
    public class VrHandLookTests
    {
        [Test]
        public void Piel_DelVestidor_YFueraDeRango_LaDePorDefecto()
        {
            Color chosen = VrFloatingHands.SkinTint(4);
            Assert.AreEqual(131f / 255f, chosen.r, 0.01f, "tono 4 del vestidor");
            Assert.AreEqual(1f, chosen.a);
            Color fallback = VrFloatingHands.SkinTint(99);
            Assert.AreEqual(VrFloatingHands.SkinTint(AvatarAppearance.DefaultSkin), fallback, "fuera de rango: el de por defecto");
            Assert.AreNotEqual(VrFloatingHands.SleeveTint(0), VrFloatingHands.SkinTint(AvatarAppearance.DefaultSkin), "piel y manga no se confunden");
        }
    }
}
