# Tanda 18 — dibujo-vr18 (PC2)

Origen: la prueba de Tamara en VR con mandos.
- **Base:** origin/pc2 **4853a7fa** + **menu-manos17** + **agarre17**. Hay que instalarlo después de agarre17, porque los dos tocan `PhysicalTool.cs` (agarre17 cambia los hints).
- **Compilación:** fuera de Unity, contra una copia limpia de origin/pc2 con la cadena entera encima. Runtime, Editor y Tests EditMode: OK.
- **Sin Play ni Build.** Los tests EditMode compilan pero no se corrieron (en la PC2 no se corren). Simulé la lógica a mano con los mismos números del test y pasa.
- `PlayerInputReader` no se toca.

## 1. Cuesta dejar de dibujar

**Causa.** Una vez apoyada la punta, el trazo seguía hasta que pasaba `KeepHeight` (3,5 cm del papel) y, encima, `Grace` (0,15 s) más. Al levantar la pluma a una velocidad normal (unos 25 cm/s) son unos 7 cm de tinta de más al final de cada sigilo o columna.

**Qué elegí.** Combiné tres de las ideas y la vibración ya existía al apoyar:

1. **Corte por velocidad de alejamiento normal al papel.** Si la punta está a más de 1 cm (`LiftHeight`) y se aleja a más de 12 cm/s (`LiftSpeed`, suavizada con 50 ms para que el temblor no cuente), el trazo se corta. Eso es «levantar la pluma».
2. **El margen de 3,5 cm queda para alejarse despacio.** En un círculo largo la mano se va yendo de a poco, a 1 o 2 cm/s: eso no llega a la velocidad de corte y el círculo no se corta mientras no pase los 3,5 cm.
3. **Tolerancia a cuadros sueltos en lugar de los 0,15 s.** Hacen falta 2 cuadros seguidos fuera (y al menos 15 ms) para cortar. Un salto del seguimiento o la punta que pasa por el borde no cortan el trazo. Aplica también cuando la punta se sale del papel.
4. **Vibración al levantar** (corta, más suave que la de apoyar), para sentir que el trazo terminó.

Por qué esto y no solo achicar el margen: con un margen chico los círculos se volvían a cortar, que es justo lo que el margen grande había arreglado. La velocidad distingue los dos casos: el círculo se aleja despacio y el final de trazo rápido. Apretar la mano contra el papel y volver tampoco corta, porque debajo de 1 cm nunca se corta por velocidad.

La marca visual de «tocando» ya existía: el disco bajo la punta se pone verde al apoyar. Al cortar el trazo vuelve a blanco y se agranda según la distancia.

| Caso (prueba de lógica) | Antes | Ahora |
|---|---|---|
| Levantar la pluma a 25 cm/s | cortaba a ~7 cm | corta a ~1,7 cm, en ~67 ms |
| Levantar despacio, a 5 cm/s | 3,5 cm + 0,15 s | apenas pasados los 3,5 cm |
| Círculo de 1,5 s alejándose a 2 cm/s, con temblor | no cortaba | no corta |
| Hundir 4 cm y volver rápido | no cortaba | no corta |
| Un cuadro fuera o sin papel | no cortaba (Grace) | no corta; 3 seguidos sí |

Para volver a apoyar después de un corte, la punta tiene que bajar a 6 mm, igual que antes.

**Código**
- `Scripts/Core/TipContactMath.cs`: constantes `LiftHeight`, `LiftSpeed`, `LiftSpeedTau`, `ExitFrames`, `ExitSeconds`, `LiftAmplitude/LiftSeconds` y la clase `StrokeExit` (`Begin`, `Keep`, `KeepLost`). No asigna memoria por cuadro. `Touches`, `KeepHeight` y `Grace` no cambian, porque los usa también `VrFingerInk` (dedo con manos rastreadas, que queda como estaba).
- `Scripts/World/PhysicalTool.cs`: `TouchCanvas` pasa el contacto del mismo papel por `strokeExit.Keep`; `LateUpdate` usa `KeepLost` en lugar de `Grace` y vibra al cortar.
- `Tests/EditMode/StrokeExitTests.cs` (nuevo): 5 tests con los casos de la tabla.

## 2. Punterito al apuntar a un lienzo

Con mandos y una herramienta (pluma o borrador) en la mano, si la punta está lejos del papel aparece un **punto blanco chico** donde caería el trazo. Usa el mismo rayo suavizado (`Stabilize`) y el mismo alcance con que se dibuja a distancia, así que el punto es exactamente donde va a caer la tinta.
- El tamaño es un ángulo fijo visto desde la punta: 3,5 mm por metro, entre 2,5 mm y 15 mm. Se ve igual de chico de cerca y de lejos.
- Cerca del papel (a menos de 6 cm) lo reemplaza la marca de la punta que ya existía, así que no hay dos marcas a la vez.
- No sale con manos rastreadas (`PlatformDetector.HandsActive`) ni con el trapo.
- Se esconde al soltar la herramienta y al desactivarla. Se crea una sola vez con el material del cuerpo, igual que la marca de la punta (sin `Shader.Find`).

## Entrega

- **`dibujo-vr18/dibujo-vr18-codigo.patch`:** 3 archivos, +241 −3. Va sobre origin/pc2 + menu-manos17 + agarre17, verificado con `git apply --check`. Nuevo: `Tests/EditMode/StrokeExitTests.cs`; la `.meta` la genera Unity.
- **`dibujo-vr18/archivos/`:** espejo completo de los `.cs` tocados por menu-manos17, agarre17 y dibujo-vr18, para `node Logs/tanda/compilar_dibujo18.mjs` (si la copia de trabajo tiene cambios ajenos: `SRC_ROOT=<copia limpia de origin/pc2>`).
- **`dibujo-vr18/dibujo-vr18-docs.patch`:** entrada del CHANGELOG, sobre agarre17-docs.
- Sin cambios de controles: GAME_DESIGN, GrimoireTexts y VrControlsPanel no se tocan.

## Instalar (después de agarre17, ya commiteado)

```powershell
git apply Logs/tanda/dibujo-vr18/dibujo-vr18-codigo.patch
git apply Logs/tanda/dibujo-vr18/dibujo-vr18-docs.patch
```

Abrir Unity para que genere la `.meta`, correr los tests EditMode (`StrokeExitTests`, `TipContactTests`) y después:

```powershell
git add Assets/_Project/Scripts/Core/TipContactMath.cs Assets/_Project/Scripts/World/PhysicalTool.cs Assets/_Project/Tests/EditMode/StrokeExitTests.cs Assets/_Project/Tests/EditMode/StrokeExitTests.cs.meta Docs/CHANGELOG.md
```

Mensaje sugerido:

```
Dibujo VR: el trazo por contacto corta al levantar la pluma y punterito sobre el lienzo

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## Pruebas en el Quest (mandos)

1. **Columna:** apoyar la pluma, hacer una raya vertical y levantar la pluma de golpe. La tinta termina donde se levantó; a lo sumo se pasa 1 o 2 cm. Vibra al apoyar y, más suave, al levantar.
2. **Círculo largo:** hacer un círculo grande y lento apoyando la pluma, dejando que la mano se aleje un poco del papel. El círculo no se corta.
3. **Sigilo con varios trazos:** levantar y volver a apoyar varias veces. Cada trazo empieza al apoyar (6 mm) y termina al levantar.
4. **Apretar de más:** hundir la mano detrás del papel y volver. El trazo sigue sin cortarse.
5. **Borde del papel:** pasar la punta por el borde un instante. El trazo no se corta por un cuadro suelto.
6. **Punterito:** con la pluma en la mano, apuntar a un lienzo a 1, 3 y 6 m. Aparece un punto blanco chico donde cae el rayo, también cuando el rayo visible se desvanece. Al dibujar con el grip a distancia, la tinta cae sobre el punto.
7. **Punterito y marca:** acercar la pluma al papel. Cerca del papel el punto desaparece y aparece la marca de la punta (disco blanco que se pone verde al apoyar). Nunca se ven las dos.
8. **Sin punterito:** con el trapo, al soltar la pluma o con manos rastreadas, no aparece ningún punto.
9. **Borrador:** igual que 1 y 6 con el borrador.

## Para afinar después de la prueba

Si al probar todavía se pasa, bajar `LiftSpeed` (0,12 m/s) o `LiftHeight` (1 cm). Si se cortan los círculos rápidos, subir `LiftSpeed`. Son constantes en `TipContactMath`.
