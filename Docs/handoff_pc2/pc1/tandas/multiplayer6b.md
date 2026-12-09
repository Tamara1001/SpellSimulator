# Tanda `multiplayer6b` (PC2): arreglo del test de BodyTurnMath

**Qué falla:** en main 45ff2f04, `BodyTurnMathTests.SmallHeadTurn_BodyStaysUntilDwell` esperaba que el cuerpo pasara de 25° y dio 22,45°.

**Por qué:** el código está bien. Después de mirar 2 s hacia un lado, el cuerpo se gira hacia la cabeza y se frena cuando queda a menos de
`BodyTurnMath.DeadZone` (8°) de ella, como dice `multiplayer6.md`. Con la cabeza en 30°, el cuerpo termina cerca de 22°. Al escribir el test
calculé el giro sin la zona muerta.

**Arreglo (solo el test):** ahora pide dos cosas:
- que el cuerpo se haya girado hacia donde mira (más de 15°);
- que haya quedado dentro de la zona muerta de la cabeza (a 8,5° o menos).

El resto de los tests ya contemplaban la zona muerta: caminando no se aplica, y el del cruce de ±180° pide 8°.

- Base: origin/main `45ff2f04`, con el archivo sin cambios locales.
- Archivo: `Logs/tanda/multiplayer6b/Tests/EditMode/BodyTurnMathTests.cs` (copiarlo sobre `Assets/_Project/Tests/EditMode/`).
- Patch: `Logs/tanda/multiplayer6b.patch` (`git apply --check` OK). Compila fuera de Unity: Runtime, Editor y Tests.EditMode OK.
- No se corrió en Unity. Chequeo para la PC1: `BodyTurnMathTests` en verde (6 tests).

```diff
@@ -20,7 +20,10 @@ namespace SpellSimulator.Tests
             var s = new BodyTurnMath.State();
             BodyTurnMath.Step(ref s, 0f, 0f, 0.02f);
             Assert.AreEqual(0f, Run(ref s, 30f, 1.5f), 0.01f, "antes de 2 s el cuerpo no se mueve");
-            Assert.Greater(Run(ref s, 30f, 2f), 25f, "mirando 2 s o más al mismo lado, el cuerpo se gira hacia ahí");
+            // Mirando 2 s o más al mismo lado, el cuerpo se gira hacia ahí y frena a DeadZone (8°) de la cabeza: termina cerca de 22°.
+            float yaw = Run(ref s, 30f, 2f);
+            Assert.Greater(yaw, 15f, "el cuerpo se giró hacia donde mira");
+            Assert.LessOrEqual(Mathf.DeltaAngle(yaw, 30f), BodyTurnMath.DeadZone + 0.5f, "queda a la zona muerta de la cabeza");
         }
```
