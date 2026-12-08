using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Player;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>manos8, G9: sacudida (tres cambios de sentido, una vez hasta quedarse quieta) y trazo más cercano para borrar.</summary>
    public class HandShakeTests
    {
        private static readonly Vector3 Palm = Vector3.forward; // la palma mira al lienzo; la sacudida va de costado (x)
        private const float Dt = 0.1f;

        /// <summary>Tramos rápidos alternados a izquierda y derecha; devuelve en qué tramo disparó (-1 si no).</summary>
        private static int Shake(ref HandGestureMath.ShakeState s, int strokes, float speed = 1.5f, float start = 0f, bool open = true)
        {
            for (int i = 0; i < strokes; i++)
                if (HandGestureMath.StepShake(ref s, new Vector3(i % 2 == 0 ? speed : -speed, 0f, 0f), Palm, open, start + i * Dt)) return i;
            return -1;
        }

        [Test]
        public void Sacudida_TresCambiosDeSentido_DisparaUnaVez()
        {
            var s = HandGestureMath.ShakeState.Initial;
            Assert.AreEqual(3, Shake(ref s, 4), "ida, vuelta, ida, vuelta = tres cambios");
            Assert.AreEqual(-1, Shake(ref s, 6, start: 0.4f), "sin quedarse quieta no repite");
            for (int i = 0; i < 5; i++) HandGestureMath.StepShake(ref s, Vector3.zero, Palm, true, 1f + i * Dt);
            Assert.AreEqual(3, Shake(ref s, 4, start: 2f), "quieta un rato: se rearmó");
        }

        [Test]
        public void DosCambios_Lenta_ODeFrente_NoDisparan()
        {
            var s = HandGestureMath.ShakeState.Initial;
            Assert.AreEqual(-1, Shake(ref s, 3), "dos cambios");
            s = HandGestureMath.ShakeState.Initial;
            Assert.AreEqual(-1, Shake(ref s, 8, speed: 0.6f), "lenta");
            s = HandGestureMath.ShakeState.Initial;
            Assert.AreEqual(-1, Shake(ref s, 8, open: false), "mano no abierta");
            s = HandGestureMath.ShakeState.Initial;
            for (int i = 0; i < 8; i++)
                Assert.IsFalse(HandGestureMath.StepShake(ref s, new Vector3(0f, 0f, i % 2 == 0 ? 1.5f : -1.5f), Palm, true, i * Dt),
                    "hacia la palma y atrás es el empujón (G7), no la sacudida");
        }

        [Test]
        public void TramosSeparados_NoSumanCambios()
        {
            var s = HandGestureMath.ShakeState.Initial;
            for (int i = 0; i < 6; i++)
                Assert.IsFalse(HandGestureMath.StepShake(ref s, new Vector3(i % 2 == 0 ? 1.5f : -1.5f, 0f, 0f), Palm, true, i * 0.6f),
                    "más de " + HandGestureMath.ShakeWindow + " s entre tramos: son movimientos sueltos");
        }

        [Test]
        public void TrazoMasCercano_EnMetros_YConRadio()
        {
            var strokes = new List<Stroke>
            {
                new Stroke(new List<Vector2> { new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.1f) }), // abajo, horizontal
                new Stroke(new List<Vector2> { new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.9f) }), // arriba, vertical
                new Stroke(new List<Vector2> { new Vector2(0.2f, 0.5f) }),                          // un punto
            };
            Vector2 size = new Vector2(0.6f, 0.4f); // lienzo apaisado: 0,1 de UV en y = 4 cm
            Assert.AreEqual(0, StrokePickMath.NearestStroke(strokes, new Vector2(0.5f, 0.2f), size, StrokePickMath.EraseRadius), "4 cm del de abajo");
            Assert.AreEqual(1, StrokePickMath.NearestStroke(strokes, new Vector2(0.55f, 0.7f), size, StrokePickMath.EraseRadius), "a 3 cm del vertical");
            Assert.AreEqual(2, StrokePickMath.NearestStroke(strokes, new Vector2(0.25f, 0.5f), size, StrokePickMath.EraseRadius), "el punto suelto");
            Assert.AreEqual(-1, StrokePickMath.NearestStroke(strokes, new Vector2(0.9f, 0.5f), size, StrokePickMath.EraseRadius), "nada a menos de 10 cm");
            Assert.AreEqual(-1, StrokePickMath.NearestStroke(new List<Stroke>(), Vector2.one * 0.5f, size, 1f), "lienzo vacío");
        }
    }
}
