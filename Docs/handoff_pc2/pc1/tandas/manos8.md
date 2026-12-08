# Tanda: manos8 (G9: sacudir la mano borra el trazo cercano o limpia la tinta del dedo)

**Va DESPUÉS de `manos7.md`** (pisa `VrHandInput.cs`, `HandGestureMath.cs` y `VrControlsPanel.cs` de manos7). Sin Build del mapa ni escenas.
**Compilada fuera de Unity:** `node Tools/pendiente/manos8/compilar_cadena.mjs <scratch>` (HEAD 080ddca1 + manos6 + manos7 + manos8) →
**Runtime OK, Editor OK, Tests.EditMode OK, ManosPalma OK, ManosPinza OK**. Los tests no los corrí.

## Qué quedó: la opción preferida de Tamara
Borrar un trazo puntual se puede:
- el lienzo guarda cada trazo por separado (`DrawingSession.Strokes`, con dueño e id);
- la red ya sincroniza que se quite cualquiera, no solo el último (`NetCanvasSync` compara por dueño e id y manda `OpRemove`).

Por eso no hizo falta el plan B («la sacudida deshace»).

Se sacude la mano **abierta** con tres cambios de sentido rápidos, moviéndola de costado a la palma:
- **Sobre la hoja** (palma entre 3 y 15 cm del lienzo y encima del papel): borra el trazo más cercano a la mano proyectada, si está a
  menos de 10 cm. Si no hay ninguno, avisa «Ningún trazo cerca de la mano».
- **Lejos de la hoja, con tinta de clase en ese dedo**: limpia la tinta (vuelve a la común). `VrFingerInk.Clean()` limpia los dos dedos.
- Lejos de la hoja y sin tinta de clase: nada.
- **Deshacer el último trazo** sigue en el dorso de la muñeca izquierda (manos4).

Para que no se dispare sin querer:
- **Histéresis:** cuenta un tramo a más de 0,9 m/s. Entre tramos no pueden pasar más de 0,4 s. Dispara una vez y se rearma con la mano casi
  quieta (< 0,35 m/s) durante 0,25 s.
- Exige mano abierta y no cuenta en estos casos:
  - con algo en la mano;
  - con el puño o señalando;
  - con un pellizco en uso;
  - con un menú abierto (`InputGate`).
- **Con G7 no se pisa:** el empujón y el tirón van hacia la palma y la sacudida de costado (`ShakeAcross` = 0,7).
- **Con los gestos B no choca:** ninguno es una sacudida.

Constantes en `HandGestureMath` (`ShakeSpeed`, `ShakeRearm`, `ShakeQuiet`, `ShakeTurns`, `ShakeWindow`, `ShakeReverse`, `ShakeAcross`),
`StrokePickMath.EraseRadius` y `VrHandShake.SheetMin` / `SheetMax` / `SheetEdge`.

Código:
- `HandGestureMath.StepShake` + `ShakeState` (puras).
- `StrokePickMath.NearestStroke` (pura, nueva): distancia a los tramos en metros, así un lienzo apaisado no estira el radio. Si hay empate,
  gana el trazo más nuevo.
- `VrHandShake` (nuevo):
  - busca el lienzo cerca de la palma, como `VrFingerInk`;
  - quita el trazo con `Strokes.RemoveAt` + `MarkChanged`, como `NetCanvasSync`;
  - llama a `Redraw` y `SpellCaster.OnSealEdited`;
  - da feedback de Deshacer, vibración y log.
- `VrHandInput`: lo agrega en `Init`.
- `VrControlsPanel`: un renglón en el cartel de manos, que pasa a 840 px.

## 1. Archivos (mover, no copiar)
- De `Tools/pendiente/manos8/` a `Assets/_Project/Scripts/Player/`:
  - reemplazan `VrHandInput.cs`, `HandGestureMath.cs` y `VrControlsPanel.cs` (base manos7);
  - son nuevos `VrHandShake.cs` y `StrokePickMath.cs`.
- `HandShakeTests.cs` → `Assets/_Project/Tests/EditMode/` (nuevo).

## 2. Chequeo (uno)
EditMode `HandShakeTests` (4):
- tres cambios disparan una vez y se rearma quieta;
- no disparan dos cambios, una sacudida lenta, la mano cerrada ni hacia la palma;
- tramos separados no suman;
- **trazo más cercano** en metros, con radio, punto suelto y lienzo vacío.

## 3. Commit
Pathspec:
```
Assets/_Project/Scripts/Player/VrHandInput.cs Assets/_Project/Scripts/Player/HandGestureMath.cs Assets/_Project/Scripts/Player/VrControlsPanel.cs Assets/_Project/Scripts/Player/VrHandShake.cs Assets/_Project/Scripts/Player/VrHandShake.cs.meta Assets/_Project/Scripts/Player/StrokePickMath.cs Assets/_Project/Scripts/Player/StrokePickMath.cs.meta Assets/_Project/Tests/EditMode/HandShakeTests.cs Assets/_Project/Tests/EditMode/HandShakeTests.cs.meta
```
```
VR manos: sacudir la mano sobre la hoja borra el trazo más cercano; lejos, limpia la tinta del dedo (G9)

Tres cambios de sentido rápidos con la mano abierta y de costado. Sobre el lienzo borra el trazo más cercano a la mano (hasta
10 cm); lejos de la hoja, con tinta de clase en el dedo, la limpia. Deshacer sigue en la muñeca. Dispara una vez y se rearma con la
mano quieta; no cuenta con algo en la mano, con el puño, con un pellizco ni con un menú abierto. El borrado se sincroniza en red.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## 4. Docs
`Docs/CHANGELOG.md`: «2026-12-08 — Manos (PC2): sacudir la mano abierta sobre la hoja borra el trazo más cercano; lejos de la hoja limpia la
tinta del dedo (G9).»
`Docs/MANOS_QUEST_PLAN.md` §8: G9 «hecho (manos8): borrar el trazo cercano + limpiar el dedo; falta probar en el visor».
Para GAME_DESIGN y GrimoireTexts (info-tutoriales): «Sacudir la mano abierta sobre la hoja borra el trazo más cercano; lejos de la hoja,
limpia la tinta del dedo».

## Qué probar en el visor (modo manos)
1. Dibujar dos trazos separados en un lienzo. Con la palma a unos 5–10 cm de uno, sacudir la mano de costado: se borra ese, no el otro.
2. Mojar el dedo en una tinta de clase y sacudir lejos de la hoja: vuelve a la común (cartel «Dedo limpio»).
3. Saludar despacio, o mover la mano una sola vez: no pasa nada.

Si se dispara solo, subir `ShakeSpeed` o `ShakeTurns`. Si cuesta, bajar `ShakeSpeed`.
