# Tanda: manos4 (gestos de dos manos, opción B elegida por Tamara el 2026-12-07)

**Va DESPUÉS de `manos3.md`** (pisa 2 archivos de manos2 y 2 de manos3 con su versión final). Sin Build del mapa ni escenas.
**Compilada fuera de Unity:** `node Tools/pendiente/manos4/manos4_compilar.mjs <scratch>` (árbol + hud-ui2 + manos2 + manos3 + manos4) →
**Runtime OK, Editor OK, Tests.EditMode OK, ManosPalma OK** (con manos3 como parche sobre el árbol de hoy). **Los tests nuevos no los corrí** (11, en `HandTwoGestureTests`).

## Qué hace

Los gestos repiten **los botones del mando en la misma mano**: la muñeca es el botón de abajo (A/X) y el dorso de la mano, el de
arriba (B). Se toca con la **yema del índice estirado de la otra mano**, del lado del **dorso**. Del lado de la palma no cuenta, porque
ahí están la barra y los botones de la muñeca. Toque y mantener funcionan igual que en el mando.

| Acción | Mando | Gesto con las manos |
|---|---|---|
| Deshacer | X | **Tocar el dorso de la muñeca izquierda** con el índice derecho (al tocar) |
| Siguiente herramienta | B toque | **Tocar el dorso de la mano derecha** con el índice izquierdo (soltar antes de 0,4 s) |
| Modo fijo del grimorio | B con el grimorio abierto | El mismo toque en el dorso de la mano derecha, con el grimorio abierto |
| Arrojar la herramienta | B mantener | **Mantener 0,6 s** el toque en el dorso de la mano derecha |
| Recargar | A toque | **Tocar el dorso de la muñeca derecha** con el índice izquierdo (soltar antes de 0,6 s) |
| Cambiar la tinta activa | A mantener | **Mantener 0,6 s** el toque en el dorso de la muñeca derecha |
| Grimorio | Y toque | **Juntar las palmas** (al menos 0,1 s) **y separarlas** más de 18 cm en menos de 0,8 s («abrir un libro») |
| Vista de frente | clic del stick der. | **Marco**: la yema del índice de cada mano contra la del pulgar de la otra (índices estirados, palmas separadas). Otro marco lo devuelve (espera 0,5 s entre marcos) |
| Reiniciar el mundo | Y mantener 1,5 s | **Queda en la muñeca** (botón «Reiniciar», mantener). No hay un gesto B claro, y está bien que cueste porque es destructivo |
| Menú del juego | Menú ≡ | Igual que hoy: palma izquierda hacia la cara + pellizco |

- La herramienta puede estar en la mano derecha (cerrada) y el dorso igual cuenta.
- Mientras hay marco o palmas juntas no cuentan los toques.
- Si se pierde el rastreo de una mano, se cancela todo sin disparar.
- Los botones de la muñeca siguen como respaldo.

Código:
- `HandGestureMath`: lógica pura, `BackTouch`, `PalmsJoined`, `IsFrame` y `StepTwoHands` con tipos `BackZone`, `HandEvent` y `TwoHandState`.
- `VrHandInput`: la llama una vez por cuadro, después de las dos manos (`ConsumeEvents`).
- `PlayerInputReader.Hands`: traduce cada gesto a las mismas entradas que el botón del mando (`ReadTwoHandGestures`).
- La vista de frente usa `IsTogglingFocus`, igual que el clic del stick (lo que hace, de agarre).
- `VrControlsPanel`: el cartel de manos explica los atajos y es más alto (760 px).

**Riesgos a mirar en el visor:**
1. Con una mano encima de la otra, el Quest rastrea peor. Si los toques fallan o se disparan solos, se ajustan las constantes de
   `HandGestureMath` (alturas, distancias y tiempos, todas con nombre).
2. Para tocar con el índice izquierdo, la mano queda «señalando» y puede aparecer el arco del teletransporte. Solo teletransporta
   si además el pulgar toca el costado del mayor. Si molesta, se apaga el arco mientras hay toque.
3. Aplaudir abre el grimorio (es el mismo gesto).

## 1. Archivos (mover, no copiar)

De `Tools/pendiente/manos4/`:
- A `Assets/_Project/Scripts/Player/`, reemplazan: `HandGestureMath.cs`, `VrHandInput.cs` (base manos2), `PlayerInputReader.Hands.cs` y
  `VrControlsPanel.cs` (base manos3; contienen lo de manos2 y manos3).
- A `Assets/_Project/Tests/EditMode/`, nuevo: `HandTwoGestureTests.cs` (Unity le crea el `.meta` al importar).

Si da `error CS`: volver los 4 a la versión de manos3 o manos2, sacar el test y pasarme el error.

## 2. Chequeos
- EditMode completo, en especial `HandTwoGestureTests` (11) y `HandMobilityTests`.
- Smoke sin FAIL nuevo. `CheckVrHands` alimenta las manos una por una con `Feed`; los gestos de dos manos corren solo en `Update`, así
  que no lo cambian.
- En el visor: ver «Qué probar».

## 3. Commit

Pathspec:
```
Assets/_Project/Scripts/Player/HandGestureMath.cs Assets/_Project/Scripts/Player/VrHandInput.cs Assets/_Project/Scripts/Player/PlayerInputReader.Hands.cs Assets/_Project/Scripts/Player/VrControlsPanel.cs Assets/_Project/Tests/EditMode/HandTwoGestureTests.cs Assets/_Project/Tests/EditMode/HandTwoGestureTests.cs.meta
```
```
VR manos: atajos tocando el dorso, palmas para el grimorio y marco para la vista de frente

Opción B elegida por Tamara. Con el índice de la otra mano: el dorso de la muñeca izquierda deshace, el dorso de la mano
derecha pasa a la siguiente herramienta o al modo fijo del grimorio (mantener: arroja) y el dorso de la muñeca derecha recarga
(mantener: cambia la tinta), igual que X, B y A en los mandos. Juntar y separar las palmas abre el grimorio y el marco con
pulgares e índices pide la vista de frente. Reiniciar queda en la muñeca. Lógica pura en HandGestureMath con tests.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## 4. Docs (compartidos: los commiteás vos)

`Docs/GAME_DESIGN.md` y `GrimoireTexts` («Con las manos»): **los trae la tanda `info6.md` de info-tutoriales** (va después de info5 y
de manos4); no duplicar. `Docs/CHANGELOG.md`: «2026-12-07 — Manos (PC2): atajos
tocando el dorso con el índice de la otra mano (como X, B y A), palmas juntas y separadas = grimorio, marco = vista de frente.»
Ya avisé a info-tutoriales (textos) y a hud-ui (chuleta del modo manos).

## Qué probar en el visor (modo manos)
1. Índice derecho en el dorso de la muñeca izquierda: deshace una vez. Seguir tocando no repite; volver a tocar, sí.
2. Índice izquierdo en el dorso de la mano derecha: toque corto = otra herramienta; con el grimorio abierto = modo fijo; mantener = arroja.
3. Índice izquierdo en el dorso de la muñeca derecha: toque = recarga; mantener = «Tinta: …».
4. Palmas juntas y separarlas: abre o cierra el grimorio. Juntas y quietas, o rozarlas: nada.
5. Marco apuntando a un lienzo: vista de frente (cuando entre lo de agarre). Otro marco lo devuelve.
6. Tocar la barra de la muñeca (lado de la palma) sigue igual y no dispara atajos.
