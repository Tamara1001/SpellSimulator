using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Learning
{
    /// <summary>
    /// Sellos dibujados en las paginas de los libros (KI-208): pasa los trazos de <see cref="SpellStrokeBuilder"/> (unidades de
    /// anillo, centro 0,0, radio 1) al cuadrado [0,1] de las ilustraciones del lector, y reparte los signos de un portal sobre
    /// el anillo. Logica pura.
    /// </summary>
    public static class BookSealMath
    {
        /// <summary>Angulo (grados) del signo index de count: el primero abajo (270, como en las plantillas) y el resto parejo.</summary>
        public static float SignAngle(int index, int count) => count <= 0 ? 270f : Mathf.Repeat(270f + 360f * index / count, 360f);

        /// <summary>Copia los trazos llevando el circulo de radio 1 al cuadrado [0,1] (Y arriba). Null si no hay trazos.</summary>
        public static List<List<Vector2>> ToUnitSquare(List<List<Vector2>> ringStrokes)
        {
            if (ringStrokes == null || ringStrokes.Count == 0) return null;
            var result = new List<List<Vector2>>(ringStrokes.Count);
            for (int s = 0; s < ringStrokes.Count; s++)
            {
                List<Vector2> src = ringStrokes[s];
                var dst = new List<Vector2>(src.Count);
                for (int i = 0; i < src.Count; i++) dst.Add(src[i] * 0.5f + new Vector2(0.5f, 0.5f));
                result.Add(dst);
            }
            return result;
        }
    }
}
