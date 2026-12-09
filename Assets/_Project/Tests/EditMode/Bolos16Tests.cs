using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.Tests
{
    /// <summary>bolos16: el muro del ejercicio 2, su papel y los bolos B del lado −Z de la rampa (local del taller de piedra).</summary>
    public class Bolos16Tests
    {
        // Medidas del mapa que el test no puede leer (internas de MapToys o de otra estructura): pie de la rampa, linea de la roca,
        // caja del taller (centro y media medida) y lado del papel acostado.
        private const float ChuteFootX = 5.2f, ChuteZ = 4.4f, PaperHalf = 0.232f;
        private static readonly Vector2 WorkshopBox = new Vector2(3.40f, 5.60f), WorkshopHalf = new Vector2(0.65f, 0.69f);

        [Test]
        public void ElPapelYLaParadaEstanSobreLaNormalDelMuro()
        {
            Vector2 n = MapToys.WallNormal.normalized;
            Vector2 canvas = new Vector2(MapToys.DeflectCanvasAt.x, MapToys.DeflectCanvasAt.z);
            Vector2 stand = new Vector2(MapToys.DeflectStandAt.x, MapToys.DeflectStandAt.z);
            // El sello en el piso levanta el muro 0,9 m hacia el borde de arriba del dibujo, que mira lejos de quien dibuja.
            Assert.That(Vector2.Distance(canvas - n * MapToys.WallFromCanvas, MapToys.WallCenter), Is.LessThan(1e-4f));
            Assert.That(Vector2.Distance(stand - n * MapToys.StandFromCanvas, canvas), Is.LessThan(1e-4f));
        }

        [Test]
        public void ElMuroQuedaDelLadoSinLaCajaDelTaller()
        {
            Assert.Less(MapToys.WallNormal.y, 0f, "la normal tiene que mirar hacia −Z");
            Vector2 along = new Vector2(-MapToys.WallNormal.y, MapToys.WallNormal.x).normalized;
            foreach (float s in new[] { -0.8f, 0.8f })   // puntas del muro mas chico (1,6 m)
            {
                Vector2 end = MapToys.WallCenter + along * s;
                Vector2 gap = new Vector2(Mathf.Abs(end.x - WorkshopBox.x) - WorkshopHalf.x, Mathf.Abs(end.y - WorkshopBox.y) - WorkshopHalf.y);
                Assert.Greater(Mathf.Max(gap.x, gap.y), 0.4f, $"punta del muro {end} contra la caja del taller");
            }
        }

        [Test]
        public void ElPapelNoSeMeteBajoLaRampa()
        {
            Vector2 n = MapToys.WallNormal.normalized;
            // Esquina mas cercana a la rampa del papel cuadrado alineado con la normal. Ahi el borde del piso de la rampa sobresale 4 cm:
            // se tolera que la esquina lo toque (0,1 m), no que el papel quede debajo.
            float farX = MapToys.DeflectCanvasAt.x + PaperHalf * (Mathf.Abs(n.x) + Mathf.Abs(n.y));
            Assert.LessOrEqual(farX, ChuteFootX + 0.1f);
            Assert.Less(MapToys.DeflectStandAt.z, ChuteZ - 0.7f, "quien dibuja queda afuera de la rampa (baranda en z 3,7)");
        }

        [Test]
        public void LosBolosBEstanEnElCaminoDespuesDelMuroYLejosDeLaRecta()
        {
            Quaternion rot = Quaternion.LookRotation(new Vector3(MapToys.PinsBAlong.x, 0f, MapToys.PinsBAlong.y));
            for (int row = 0; row < 3; row++)
                for (int i = 0; i <= row; i++)
                {
                    Vector3 local = rot * new Vector3((i - row * 0.5f) * 0.26f, 0f, row * 0.26f);
                    Vector2 pin = MapToys.PinsBApex + new Vector2(local.x, local.z);
                    // La roca sin muro pasa por z ≈ 4,4 (radio 0,28): los B no la tocan (antes «B quietos» podia dar falso).
                    Assert.Less(pin.y, ChuteZ - 1.5f, $"bolo B {pin} muy cerca de la linea recta");
                    // Despues del muro la roca baja por x ≈ 4,3–4,6 (simulado): los B a lo ancho de ese camino.
                    Assert.That(pin.x, Is.InRange(4.1f, 4.8f), $"bolo B {pin} fuera del camino de la roca");
                }
            Assert.Less(MapToys.PinsBApex.y, MapToys.WallCenter.y, "los B, del lado −Z del muro");
        }
    }
}
