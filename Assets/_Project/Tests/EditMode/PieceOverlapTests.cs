using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>Ambiente 7: cajas sin piezas encimadas en el mismo plano (las caras negras del Quest).</summary>
    public class PieceOverlapTests
    {
        /// <summary>
        /// SM_Caja_40 y SM_Caja_80 traen piezas de distinto color en el mismo plano (z-fighting: las caras negras del Quest);
        /// separadas, ninguna (contando cada bloque: la diagonal y las tablas de un costado son un solo objeto del FBX), y lo que se
        /// movio fue como mucho unos milimetros.
        /// </summary>
        [Test]
        public void Cajas_SinPiezasEncimadasEnElMismoPlano()
        {
            foreach (string model in new[] { "SM_Caja_40", "SM_Caja_80" })
            {
                string path = $"{WhaProps.Folder}/{WhaProps.Furniture}{model}.fbx";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) Assert.Ignore("falta " + path);
                var raw = WhaProps.LoadPieces(WhaProps.Furniture + model);
                int before = PieceOverlap.CountOverlaps(raw);
                Assert.Greater(before, 0, model + ": el FBX trae piezas encimadas (si da 0, el modelo se arreglo en Blender)");
                var fixedParts = WhaProps.LoadPieces(WhaProps.Furniture + model);
                int moved = PieceOverlap.Separate(fixedParts);
                Assert.AreEqual(0, PieceOverlap.CountOverlaps(fixedParts), model + $": quedan piezas encimadas (antes {before}, agrando {moved})");
                // Mismos triangulos en el mismo orden: cada esquina se movio como mucho 3 pasadas de Gap por eje.
                float maxMove = 0f;
                for (int i = 0; i < raw.Count; i++)
                {
                    Assert.AreEqual(raw[i].Triangles.Length, fixedParts[i].Triangles.Length, model + ": cambio la cantidad de triangulos");
                    for (int k = 0; k < raw[i].Triangles.Length; k++)
                        maxMove = Mathf.Max(maxMove, (raw[i].Vertices[raw[i].Triangles[k]] - fixedParts[i].Vertices[fixedParts[i].Triangles[k]]).magnitude);
                }
                Assert.LessOrEqual(maxMove, PieceOverlap.Gap * 3f * Mathf.Sqrt(3f) + 1e-5f, model + ": se movio de mas");
                Debug.Log($"[PieceOverlapTests] {model}: {before} pares encimados -> 0, {moved} bloques agrandados, maximo {maxMove * 1000f:0.0} mm");
            }
        }
    }
}
