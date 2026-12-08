using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>hud-ui5: los carteles 3D de VR usan el pergamino y la fuente de la interfaz (cargados de Resources).</summary>
    public class VrPanelStyleTests
    {
        [Test]
        public void PlacaDePergaminoConBordeYNunito()
        {
            var host = new GameObject("VrPanelStyleTest");
            try
            {
                SpriteRenderer plate = VrPanelStyle.CreatePlate(host.transform, "Plate");
                Assert.IsNotNull(plate.sprite, "sin sprite");
                Assert.AreEqual("parchment", plate.sprite.texture.name, "no cargó Resources/UI/parchment");
                Assert.AreEqual(18f, plate.sprite.border.x, 0.01f, "el pergamino se estira en 9 partes con su borde de 18 px");
                VrPanelStyle.SetWarn(plate, true);
                Assert.AreEqual("parchment_warn", plate.sprite.texture.name, "no cargó Resources/UI/parchment_warn");
                VrPanelStyle.SetSize(plate, new Vector2(0.001f, 0.001f));
                Assert.GreaterOrEqual(plate.size.x, VrPanelStyle.MinSide, "nunca más chica que sus bordes");
                StringAssert.Contains("Nunito", VrPanelStyle.FontName ?? "(sin fuente)", "no está Resources/Fonts/Nunito SDF");
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
