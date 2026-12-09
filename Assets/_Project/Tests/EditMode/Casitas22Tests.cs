using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.Tests
{
    /// <summary>casitas22: la cabaña con torrecita (propuesta B) no mete la torrecita en el cuarto y asoma sobre el techo.</summary>
    public class Casitas22Tests
    {
        [Test]
        public void Torrecita_NoSeMeteEnElCuarto()
        {
            float d = Vector2.Distance(MapStructures.CabinTowerCenter, MapStructures.CabinInnerCorner);
            // El aro mas ancho (alero de madera) mide radio + 0,1 m.
            Assert.Greater(d, MapStructures.CabinTowerRadius + 0.1f, "la torrecita (o su alero) entraria en la esquina del cuarto");
            Assert.Less(MapStructures.CabinTowerCenter.x, -2.5f, "la torrecita va por fuera de la pared izquierda");
            Assert.Greater(MapStructures.CabinTowerCenter.y, 2.0f, "la torrecita va por fuera de la pared del frente");
        }

        [Test]
        public void Torrecita_TocaLaCasaYNoTapaLaPuerta()
        {
            // Pegada al esquinero del frente izquierdo (x -2,55, z 2,05): si no, quedaria suelta.
            Assert.Less(Vector2.Distance(MapStructures.CabinTowerCenter, new Vector2(-2.55f, 2.05f)), MapStructures.CabinTowerRadius);
            // Lejos del vano de la puerta (x en [-0,65; 0,65]) y de la escalera del frente.
            Assert.Less(MapStructures.CabinTowerCenter.x + MapStructures.CabinTowerRadius + 0.1f, -0.65f - 0.5f);
        }

        [Test]
        public void Torrecita_AsomaSobreElTecho()
        {
            // Alto del techo sobre la solera en el punto de la torrecita mas cercano a la cumbrera (z = centro - radio).
            float z = MapStructures.CabinTowerCenter.y - MapStructures.CabinTowerRadius;
            float roofAbove = MapStructures.CabinRoofRise * (1f - Mathf.Clamp01(z / 2.1f));
            Assert.Greater(MapStructures.CabinTowerAbove, roofAbove + 0.6f, "el cuerpo de la torrecita tiene que verse arriba del techo");
        }

        [Test]
        public void PuertaEnArco_DejaElPasoLibre()
        {
            // En el centro el arco llega al cabezal; a 30 cm del centro todavia hay mas de 1,9 m.
            float spring = MapStructures.CabinArchTop - MapStructures.CabinDoorHalf;
            float at30 = spring + Mathf.Sqrt(MapStructures.CabinDoorHalf * MapStructures.CabinDoorHalf - 0.09f);
            Assert.Greater(at30, 1.9f);
            Assert.LessOrEqual(MapStructures.CabinArchTop, 2.07f + 1e-4f, "el arco no se mete en el cabezal");
        }
    }
}
