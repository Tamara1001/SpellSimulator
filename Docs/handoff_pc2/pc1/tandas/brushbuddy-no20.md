# Tanda 20: brushbuddy-no20

Pedido de Tamara: el «no» del gusano pincel se ve raro porque la animación está anclada en la cola. Que gire solo la cabecita, o la mitad de arriba: de las dos patitas traseras para adelante. La cola y la parte de atrás se quedan quietas.

- **Base:** hice fetch; origin/main está en `2d9a2e7b`.
- **Sin Play ni Build.** Es solo código de runtime: no hay que regenerar el mapa. Hace falta una Build para verlo en el Quest.

## Qué pasaba

El «no» es la **sacudida de mojado** (estado `Shake`, 1,3 s, cuando le cae agua). `BrushbuddyMotion.ShakeYaw` le daba un giro a **los 8 huesos** de la columna, y el más fuerte era el de la cola (`Spine_0`, peso 1; la cabeza, 0,5). Como los huesos están encadenados de la cola a la cabeza, el giro de `Spine_0` arrastraba el cuerpo entero alrededor de la punta de la cola. Además los giros se iban sumando por la cadena.

## Qué cambia

- **Solo giran `Spine_6` y `Head`.** En el modelo (`Tools/Blender/wha_props.py`), cada hueso mide 12,5 cm.
  - Las patitas traseras están a y = −0,23 m y cuelgan de `Spine_5`.
  - El pivote de `Spine_6` está a y = −0,25 m, justo sobre ellas.
  - Así gira **de las patitas traseras para adelante**. Las patitas delanteras van con la cabeza, como bracitos.
  - La cola, el lomo y las patitas traseras no se mueven.
- **Amplitud:** 22° en el cuello y 17,6° en la cabeza, unos 40° en total para cada lado. La cabeza va un poco atrasada, como un látigo, así que se lee como un «no» con la cabecita.
- **No cambian:** la frecuencia (28 rad/s, unas 4,5 sacudidas por segundo), el arranque, la duración, ni el rebote del cuerpo (`ShakeBob`). Si en el Quest se ve muy nervioso, `ShakeSpeed` se puede bajar a ~20.
- **La copia de red** (`BrushbuddyPuppet`) usa el mismo rig, así que en multijugador se ve igual. No viaja nada nuevo.

## Archivos

| Archivo | Cambio |
|---|---|
| `Assets/_Project/Scripts/World/Companion/BrushbuddyMotion.cs` | `ShakeAngle` 30 → 22, nuevo `ShakeFirstBone = 6`, `ShakeYaw` devuelve 0 antes de ese hueso |
| `Assets/_Project/Tests/EditMode/BrushbuddyReactionsTests.cs` | el test de la sacudida (antes «la cola se mueve más») ahora pide la cola quieta, y que el cuello y la cabeza giren sin pasar de 2 × `ShakeAngle` |

Se aplica con `node Logs/tanda/brushbuddy-no20_apply.js`: hace reemplazos exactos y, si el código cambió, falla sin tocar nada.

## Verificación en la PC2

- `node Logs/tanda/brushbuddy-no20_compilar.mjs <scratch>`: copia limpia de `origin/main` (2d9a2e7b) más la tanda. Runtime, Editor y Tests EditMode: **OK**.
- **No probado:** los tests no corren fuera de Unity, y no se vio en el juego.

## Pasos (PC2)

```
node Logs/tanda/brushbuddy-no20_apply.js
node Logs/tanda/brushbuddy-no20_stage.js
git add -- Assets/_Project/Scripts/World/Companion/BrushbuddyMotion.cs Assets/_Project/Tests/EditMode/BrushbuddyReactionsTests.cs
git commit -m "Brushbuddy: el «no» gira solo de las patitas traseras para adelante" -m "Pedido de Tamara: la sacudida de mojado estaba anclada en la cola (giraban los 8 huesos y la cola era la que más). Ahora solo giran Spine_6 (pivote sobre las patitas traseras) y Head, con la cabeza un poco atrasada; cola y lomo quietos. ShakeFirstBone = 6, ShakeAngle 22. Test actualizado." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

El stage agrega la entrada del CHANGELOG y la deja en el índice; el `git add` suma los dos `.cs`.

## Para la PC1

1. Tests EditMode: `BrushbuddyReactionsTests` en verde, incluido `Shake_StartsFast_FadesBeforeTheStateEnds_OnlyTheFrontTurns`.
2. **A ojo** (avisando antes a Tamara para entrar en Play): mojar a Brushbuddy con un hechizo de agua, en PC y en Quest.
   - La cola y el lomo tienen que quedar quietos en el piso.
   - El cuello y la cabeza dicen que no.
   - Si el giro se ve chico o grande, se ajusta con `ShakeAngle`; si se ve nervioso, con `ShakeSpeed`.
