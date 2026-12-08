# Tanda: manos2 (bugs de manos de la prueba de Tamara en c8d8a002)

**Va DESPUÉS de `hud-ui2.md`** (usa `VrWorldHud.WristOpen`). Escrita sin Unity. **Compilada fuera de Unity** con
`node Tools/pendiente/manos2/manos2_compilar.mjs <scratch>` (árbol actual + hud-ui2 + manos2): **Runtime OK, Tests.EditMode OK,
`ManosPalma.RunCommand` OK.** El Editor da 2 errores ajenos, los mismos que reportó hud-ui2: `HarnessPlaySmoke.cs:1283/1382` usa
`GrimoireScreen.Pause`, que ya no existe en el `Grimoire.cs` sin commitear de otra sesión. Los tests no los corrí. Base = pc2 `7abaed86` (ya trae manitos c3e7645a, red 6fe54e3d y feedback fa63f9a0). Sin Build del mapa
ni escenas. **Para que Tamara lo vea hace falta build de Quest.** Los 9 archivos de `Player/` estaban limpios en el working tree al escribir esto.

## Qué arregla cada punto

### Bug 1: manos VR giradas 90°, cada una hacia un lado (mandos)
- **Manitos (c3e7645a) NO lo arregla**: solo recorta la malla del brazo; la orientación de la muñeca no cambió.
- **Causa medida en el código** (no supuesta): `VrArmsRig.Arm.FollowController` ponía la palma hacia `controller.forward` en LAS DOS
  manos (`LookRotation(-controller.up, controller.forward)`). El mando usa la pose *grip* de OpenXR (TrackedPoseDriver clásico
  `RightPose`/`LeftPose` en `Player.prefab`): +Z = eje del mango (del meñique al pulgar), -Y = adelante. Lo confirma el rayo, que Tamara ya
  probó en el visor: sale a 90° de cabeceo de +Z (`vrRayPitchOffset`), o sea por -Y. Y +X = la derecha en las dos manos. La palma real
  mira al cuerpo (+X en la izquierda, -X en la derecha), así que el modelo quedaba girado 90° sobre el antebrazo, a la izquierda en una
  mano y a la derecha en la otra: justo lo que vio Tamara. Ojo: la matriz de grip no lo podía ver, porque pone los mandos con
  `LookRotation(flat, up)` (forward horizontal), que no es la pose del Quest.
- **Arreglo:** `VrArmMath.ControllerPalm` (pura, con test): palma = +X o -X según la mano, nudillos = de la muñeca al centro del puño
  (`-ControllerToWrist`, la misma muñeca que ya estaba ajustada). Con manos rastreadas no cambia nada: ahí la mano copia las juntas reales.
- **Medición:** `VrControllerPalmTests` (la cuenta vieja da 90° en cada mano y la nueva menos de 1°) y `ManosPalma.RunCommand.cs`, que
  mide sobre los HUESOS del modelo real ya instalado (palma y nudillos contra la mano real) y saca 2 capturas. Ver chequeos.

### Bug 2: la barra de la muñeca aparece al girarla hacia afuera
- La condición ya es **palma hacia la cara**: `+X` del mando izquierdo hacia los ojos, igual que la ayuda de la mano (`VrHandHelp`) y lo
  que dice GAME_DESIGN. Con manos rastreadas también (`GripRotation`: palma izquierda = +X).
- **Por qué Tamara la vio «hacia afuera»: el bug 1.** La palma VISIBLE apuntaba al pulgar, no a la palma real. Con la palma real hacia
  la cara y los dedos para arriba, el pulgar izquierdo apunta afuera, así que la mano dibujada mostraba el canto o el dorso. Arreglado el 1,
  la mano que se ve y la real coinciden. `ManosPalma` lo mide: en la pose «palma a la cara», barra = SÍ.
  **No invertí la condición**: si la invierto, se rompe con la mano bien dibujada. Si Tamara la sigue viendo al revés en la build nueva,
  es una línea (signo en `VrWristHotbar`, `VrHandButtons` y `VrHandHelp`) y lo hago.
- **Solape en modo MANOS:** la barra se anclaba a la muñeca corrida por el +Z del mando y por la cabeza. Mis botones se anclaban 9,5 cm abajo
  de la muñeca, con otra distancia a los ojos y el «arriba» del mundo. Con la mano de costado, la barra bajaba 7 cm y tapaba los botones.
  Ahora `VrHandButtons` se dibuja **colgado del cuadro de la barra** (mismo plano, misma rotación, 2 cm debajo de su borde) y solo
  cuando la barra está visible. No se pueden pisar. Para eso hace falta un gancho de una línea en `VrWristHotbar`
  (`public static VrCard ShownPanel`). **Ese archivo no es mío**: es solo esa propiedad, sin otro cambio. Si su dueña tiene cambios
  sin commitear, que la agregue ella.

### Bug 3: agilizar la movilidad en modo MANOS
Cambios en mis archivos, sin tocar `PlayerMovement`:

| Qué | Antes | Ahora |
|---|---|---|
| Recorrido del joystick de aire (caminar / girar) | 9 cm, zona muerta 2 cm | 7 cm, zona muerta 1,5 cm |
| Correr | no había | arrastrar más de 11 cm en horizontal = correr (`IsRunning`, como Shift) |
| Pellizco que tiembla al arrastrar | cortaba la caminata | 0,2 s de margen (no cruza una pérdida de rastreo) |
| Golpe para girar, saltar o agacharse (pellizco del mayor) | 75 % del recorrido (6,8 cm) | 55 % (~4,5 cm); vuelve a armarse al 30 % |
| Empezar un pellizco | 1,8 cm entre yemas | 2,0 cm |
| Señalar (teletransporte) | los otros 3 dedos bien doblados (1,3) e índice 1,6 | 3 dedos a medio doblar (1,42) e índice 1,5 |
| Toque del pulgar que confirma | 3 cm | 3,5 cm |
| Alcance del arco | ~5 m (7 m/s) | ~8 m (9 m/s) |
| Espera entre teletransportes | 0,6 s | 0,3 s |
| Toque con el arco temblando a un lugar inválido | no pasaba nada | usa el último destino válido de los 0,25 s anteriores |

Textos: el cartel «Controles con las manos» y el aviso al entrar a manos dicen «(más lejos: correr)».

## 1. Archivos (mover, no copiar)

De `Tools/pendiente/manos2/` a `Assets/_Project/Scripts/Player/` (todos reemplazan):
`VrArmsRig.cs`, `VrArmMath.cs`, `VrHandButtons.cs`, `VrWristHotbar.cs` (ver abajo), `HandGestureMath.cs`, `VrHandInput.cs`,
`VrHandTeleport.cs`, `PlayerInputReader.Hands.cs`, `VrControlsPanel.cs`.

`VrWristHotbar.cs` no tiene dueña activa (lo confirmaste vos). Tiene 3 cambios: `ShownPanel`; `GetComponentInParent<IHudInfo>(true)` en los 2
lugares, para que la barra muestre el nombre en español y no el de Unity en inglés (lo guardado está desactivado; bug B de hud-ui2);
y `VrWorldHud.WristOpen` asignado en `Init`, para que la chuleta de la mano izquierda de hud-ui2 se esconda con la barra abierta.

**Parche** (par `rep`, se aplica sobre el archivo tal como esté): `parche_belt.txt` → `Assets/_Project/Scripts/Player/VrInventoryBelt.cs`
(el mismo `(true)` en la línea ~276). Ese archivo tiene cambios sin commitear de vr-cinturon: commitear solo ese hunk (`git add -p`) o
que entre en su commit. Ya le avisé.

A `Assets/_Project/Tests/EditMode/` (nuevos): `VrControllerPalmTests.cs`, `HandMobilityTests.cs`.

`ManosPalma.RunCommand.cs` NO se mueve: se pega como Code de `Unity_RunCommand`.

Si da `error CS`: devolver todo a `Tools/pendiente/manos2/`, `git checkout HEAD -- <esos 9 archivos>`, revertir la línea del cinturón y pasarme el error.

## 2. Chequeos

- EditMode, filtro `VrControllerPalmTests|HandMobilityTests|HandGestureTests|VrInventoryMathTests|VrFloatingHandsTests|NetHandsTests`.
- Smoke: `HarnessVrHands` (manos simuladas: caminar, girar, señalar, toque, arco) sin FAIL nuevo. Revisé sus casos con los valores
  nuevos: 6 cm de arrastre da 0,82 (pide ≥ 0,4), el arco sigue cayendo en su piso y la pared lo sigue cortando.
- **Medición del bug 1 y el 2:** pegar `Tools/pendiente/manos2/ManosPalma.RunCommand.cs` en edición (no Play), después de compilar.
  Esperado: `[de frente]` palma < 10° y nudillos < 20° en las dos manos; `[palma a la cara]` barra = **SÍ**. Deja
  `Docs/Capturas/manos/manos2_mandos_de_frente.png` y `manos2_palma_a_la_cara.png`: pasámelas y te digo si se ven bien.
- Ver en la muñeca y en el cinturón que los objetos guardados tengan el nombre en español.
- Matriz de grip (opcional): `vr-mandos` y `vr-manos` sin cambios (no toqué el agarre ni el rayo).

## 3. Commit

Pathspec:
```
Assets/_Project/Scripts/Player/VrArmsRig.cs Assets/_Project/Scripts/Player/VrArmMath.cs Assets/_Project/Scripts/Player/VrHandButtons.cs Assets/_Project/Scripts/Player/VrWristHotbar.cs Assets/_Project/Scripts/Player/HandGestureMath.cs Assets/_Project/Scripts/Player/VrHandInput.cs Assets/_Project/Scripts/Player/VrHandTeleport.cs Assets/_Project/Scripts/Player/PlayerInputReader.Hands.cs Assets/_Project/Scripts/Player/VrControlsPanel.cs Assets/_Project/Tests/EditMode/VrControllerPalmTests.cs Assets/_Project/Tests/EditMode/VrControllerPalmTests.cs.meta Assets/_Project/Tests/EditMode/HandMobilityTests.cs Assets/_Project/Tests/EditMode/HandMobilityTests.cs.meta Docs/Capturas/manos/manos2_mandos_de_frente.png Docs/Capturas/manos/manos2_palma_a_la_cara.png
```
Más el hunk de `VrInventoryBelt.cs` (`git add -p`, solo la línea del `(true)`).
```
Manos VR: la mano con mandos ya no queda girada 90°, botones de la muñeca debajo de la barra y moverse con las manos más ágil

La palma del modelo seguía al eje del mango del mando en las dos manos: cada mano quedaba girada 90° hacia un lado distinto, y por eso la
barra de la muñeca parecía salir al girarla hacia afuera. Ahora la palma mira al cuerpo (+X / -X del mando, pose grip de OpenXR) y los
nudillos van de la muñeca al puño (VrArmMath.ControllerPalm, con tests y medición en los huesos).
Modo manos: los botones de la muñeca cuelgan del cuadro de la barra (antes se pisaban); joystick de aire de 7 cm, correr arrastrando más,
margen al pellizco que tiembla, golpe más corto para girar, señalar más tolerante y teletransporte de ~8 m con espera de 0,3 s.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## 4. Docs (para tu cierre; son compartidos, los commiteás vos)

- `Docs/KNOWN_ISSUES.md`: abrir KI con número tuyo, `arreglado 2026-12-07, falta probar en el visor`: «Manos con mandos giradas 90° (cada una
  hacia un lado): la palma seguía al eje del mango en las dos manos. Ahora mira al cuerpo (+X / -X de la pose grip). La barra de la muñeca
  "hacia afuera" era el mismo bug (la palma dibujada no era la real). En modo manos los botones de la muñeca ya no quedan debajo de la barra.»
  Y otro para la movilidad con manos (tabla de arriba resumida).
- `Docs/GAME_DESIGN.md`, párrafo «Manos sin mandos» (~264): después de «= joystick de caminar (se ve el ancla y la perilla)» agregar
  «; arrastrar más lejos = correr».
- `Docs/CHANGELOG.md`: «2026-12-07 — Manos (PC2): con mandos la mano ya no queda girada 90°; en modo manos, botones de la muñeca debajo de la
  barra, correr arrastrando más, giro y teletransporte más rápidos.»

## Qué probar en el visor

1. Con mandos, mirar las manos de frente: las palmas se miran entre sí, como las reales. Girar la muñeca: la mano gira igual.
2. Palma izquierda hacia la cara: aparece la barra y se ve la palma dibujada. Dorso hacia la cara: no aparece.
3. Manos sin mandos: palma izquierda hacia la cara, barra arriba y botones abajo, sin taparse.
4. Caminar con el pellizco: 7 cm ya es a fondo; estirando más, corre. Girar con el mayor: golpe corto. Señalar con los dedos medio
   doblados ya saca el arco; toque del pulgar y salta lejos; dos seguidos sin esperar.

---

## Bug 4: saltar con el stick derecho hacia ARRIBA y usos de los botones — PLAN v2 (no está codeado)

**Decidido por Tamara:** stick derecho arriba = SALTAR, con los mismos bloqueos que el giro. La A NO es para el grosor («el grosor
depende del lápiz»).

### Qué pasa con el ajuste de grosor del stick

- Los lápices, plumas y pinceles **ya tienen un solo grosor cada uno** (`PhysicalTool.WidthCount` = 0 si no es goma). El golpe arriba
  del stick **solo cambiaba el tamaño de la GOMA**.
- **Propuesta:** sacarlo del stick y que la goma de VR quede con su tamaño, como los lápices. La goma borra trazo a trazo, así que el
  tamaño solo cambia cuánto hay que acertarle. Si Tamara quiere otros tamaños, se ponen gomas de otro tamaño en el mundo.
  En PC la rueda sigue igual. En modo manos, el botón «Goma» de la muñeca (hacía lo mismo) pasa a «Recargar» (ver abajo).

### Tabla de los mandos HOY (código: `PlayerInputReader.ReadVr` y los que leen sus salidas)

| Control | Toque | Mantener | Notas |
|---|---|---|---|
| **Stick izq.** (direcciones) | caminar | — | |
| **Clic stick izq.** | **nada** | 0,8 s: cartel de controles; 2,5 s: recalibrar altura | el toque queda libre |
| **X** (izq.) | deshacer el último trazo | — | con un libro abierto en la mano izq., la usa el libro |
| **Y** (izq.) | abrir / cerrar el grimorio | 1,5 s: reiniciar el mundo | |
| **Menú** (izq., ≡) | abrir / cerrar el grimorio | — | **repite el toque de Y** |
| **Gatillo izq.** | usar la herramienta si está en la izq.; si no: apuntar / elegir con el rayo, clic en menús, hojas del libro en la mano | arrastrar en menús (avatar) | |
| **Agarre izq.** | agarrar / soltar, sacar o guardar en el cinturón | sostener | |
| **Stick der.** a los costados | girar (a saltos o suave); con algo con páginas: pasar página; apuntando una perilla: ajuste fino | — | |
| **Stick der.** abajo | agacharse / levantarse | — | arrastrando algo: lo acerca |
| **Stick der.** arriba | levantarse si está agachado; si no, **tamaño de la goma** | — | arrastrando algo: lo aleja |
| **Clic stick der.** | **nada (sin asignar)** | **nada** | libre |
| **A** (der.) | saltar (agachado: levantarse) | — | con un libro abierto en la mano der., la usa el libro |
| **B** (der.) | siguiente slot de herramienta; con el grimorio abierto: alternar modo fijo | 0,6 s: arrojar la herramienta | |
| **Gatillo der.** | usar la herramienta (dibujar, borrar); clic en menús y en la muñeca | | |
| **Agarre der.** | agarrar / soltar, cinturón | sostener | |

Lo que hoy NO tiene botón en VR (sí en PC): **recargar tinta (R)**, **cambiar la tinta activa (V)** (en VR solo se hace en la muñeca
o mojando en un frasco o tintero), clavar, dar vuelta la hoja (F), hoja delante de la cara (Tab; en VR se acerca con la mano) y pausa
(el grimorio hace de pausa).

### Con el salto en el stick, quedan libres

1. **A toque** y **A mantener**.
2. **Clic del stick derecho**, toque y mantener (nunca se usó).
3. **Toque del clic del stick izquierdo** (el mantener sigue con controles y altura).
4. (Opcional) **Menú** repite el toque de Y.

### Propuesta (recomendada)

| Control | Uso nuevo | Por qué |
|---|---|---|
| **A toque** | **Recargar tinta** (lo de Tamara): un cartucho de la tinta activa a la herramienta de la mano principal; sin cartuchos: «Sin cartuchos de X» | es la R de PC, y hoy en VR hay que ir a la muñeca o al cinturón |
| **A mantener (0,6 s)** | **Cambiar la tinta activa** a la siguiente clase con cartuchos (la V de PC); el cartelito dice cuál | va de la mano con recargar, mismo botón |
| **Clic stick der.** | **Vista de frente del lienzo apuntado**: lo trae delante de la cara para dibujar cómodo; otro clic lo devuelve | es la Tab de PC; en VR sirve con lienzos grandes o del piso |
| **Toque clic stick izq.** | **libre** (recomiendo no usarlo: se aprieta sin querer al caminar) | |
| **Menú** | queda como grimorio (es el botón que cualquiera aprieta para «pausa») | |

- **Cambiar de herramienta** ya tiene B (toque = siguiente slot), la muñeca y el cinturón. **El grimorio**: Y o Menú. **Pausa**: el
  grimorio. No hace falta otro botón para ninguno.
- Si Tamara prefiere algo más simple: solo A = recargar (toque) y el clic del stick derecho libre.
- **Modo manos:** el salto ya es pellizco del mayor + golpe arriba. El botón «Goma» de la muñeca pasa a «Recargar».

### Archivos al codear (cuando Tamara apruebe)
- `PlayerInputReader.cs` / `.Hands.cs` (míos): stick arriba = `IsJumping`; A = `IsReloading` / `IsCyclingInk`; clic der. = nueva acción.
- `PlayerInteractor.HandleWheel` (agarre): sacar el grosor de VR. Vista de frente en VR: nuevo, a hablar con agarre (`SurfaceFocus` es solo PC).
- Textos: `GAME_DESIGN.md` (filas Saltar, goma, recargar, tinta), `GrimoireTexts.cs`, `ControlScheme.cs`, `VrControlsPanel` (texto de mandos),
  `VrHandHelp`, botón de la muñeca (`VrHandButtons`), y el cartel del tutorial `Note_Tutorial_Jump` → «[Stick der.] arriba · Saltar»
  (lo cambia altura en `VrTutorialTexts`; ya está avisada).
