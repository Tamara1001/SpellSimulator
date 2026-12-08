# «Trazá este hechizo» unificado: plan para Tamara (sesión información, 2026-12-07)

Mockup: [Capturas/informacion/traza-unificada-mockup.png](Capturas/informacion/traza-unificada-mockup.png) (fuente SVG al lado). No hay nada codeado todavía.

## Inventario de hoy

| Dónde | Cómo muestra el trazado | Color hoy | Problema |
|---|---|---|---|
| Torre piso 0: caballete de la puerta (viento) | En la hoja (debajo de la tinta) | Azul | Es el mismo azul que el agua, y queda cerca de la tinta normal (azul oscuro) |
| Torre piso 1: tres calcos (tierra, columna, anillo) y caballete de tierra | En la hoja, con un cartel de texto parado al lado | Marrón | El marrón casi no se distingue de la tinta oscura. El anillo y la columna también salen en marrón |
| Archivo (6 atriles guiados) | En la hoja desde el principio | Uno por sigilo, pero viento y agua comparten azul, y el cristal es turquesa | El turquesa choca con la tinta resistente |
| Zonas (tierra, fuego, viento) | Una plaquita con el sello en tinta NEGRA arriba del caballete, sin nada que la sostenga. El trazado aparece en la hoja recién después de 2 fallos | Negro en la plaquita, color en la hoja | Es lo que «flota sin sentido». Son dos estilos distintos para el mismo sello |
| Cristal y runas (tanda info2, sin aplicar) | En la hoja | Cristal turquesa, runas marrón | Heredan los mismos problemas |

## Regla única

1. **Color = el sigilo del hechizo que se enseña**, siempre el mismo en todo el mundo:
   - tierra ocre;
   - fuego bermellón;
   - agua celeste;
   - viento verde hoja;
   - luz dorado;
   - cristal lila.

   Los glifos sueltos de la torre (columna y anillo) son parte de la lección de tierra, así que van en ocre. Una sola tabla en código (`TraceGuidePalette`) con un test que compruebe tres cosas:
   - cada color es más oscuro que el papel y más claro que cualquier tinta del jugador (normal azul oscuro, poderosa carmesí, resistente turquesa);
   - ningún color se parece a una de esas tintas;
   - los colores se distinguen entre sí.
2. **Grosor:** el de KI-184, que es más fino que el lápiz y escala con el papel. Los puntitos de los signos llevan un mínimo propio.
3. **Capa:** pintado en la textura de la hoja, debajo de la tinta (KI-169). La tinta del jugador siempre queda arriba y nunca se tapa.
4. **Soporte:**
   - **Torre:** solo líneas en la hoja. El texto pasa del cartel parado al costado a una placa en el pedestal o en la repisa del caballete.
   - **Archivo:** en la hoja desde el principio, como hoy. Solo cambia el color.
   - **Zonas:** se saca la plaquita flotante. Hay dos opciones; recomiendo la (a):
     - **(a)** una hojita de papel clavada al parante izquierdo del caballete, dibujada con la misma tinta de color y el mismo grosor. Pasados 2 fallos, el trazado aparece también en la hoja.
     - **(b)** el trazado en la hoja desde el principio, igual que en el Archivo. Es más fácil y se pierde el desafío.

## Cómo se haría (después del sí)

- `TraceGuidePalette` (estática, con test EditMode). `TutorialPaperGuide` toma el color de la paleta según el sigilo de la página o del glifo, en lugar del `ghostColor` que asigna cada constructor.
- `SealPlaque` pasa a ser la hojita: misma paleta y mismo grosor, colgada del parante.
- En `MapTutorial` y `MapTutorialStations`, las placas reemplazan a los carteles parados de los calcos.
- Un chequeo nuevo en el smoke: los 14 lienzos usan el color de su sigilo.
- **Necesita Build**, porque cambian la escena, los carteles y la hojita.
- Lo coordino con vr-tutoriales-perillas, que hizo KI-169 y KI-184, y con la sesión de la torre, dueña de los calcos y notas del piso 1.

## Estado

**Aprobado por Tamara el 2026-12-07:** paleta por sigilo y, en las zonas, la opción (a) (la hojita clavada al caballete). Se implementa en la tanda `Logs/tanda/info4.md`, que necesita Build.

- Agua y cristal se oscurecieron un poco en el azul (`#408CC7` y `#9470C7`) para que queden por debajo del papel en los tres canales. El resto queda igual que en el mockup.
- La torre (piso 0, la puerta, y piso 1, los calcos y el caballete) toma el color sola: `TutorialPaperGuide.GuideSigil` lo saca de la receta o del glifo. `MapTutorial` no cambia.
- Los puntitos de los signos se dibujan con un mínimo de 12 mm (`TutorialTraceRules.WithVisibleDots`), en el lienzo y en la hojita.
- Los calcos del piso 1 pasan del cartel flotante a una placa de una línea al frente del pedestal: «2 · Calcá el sigilo de tierra», «3 · Calcá la columna» y «4 · Cerrá el círculo». Va en la tanda tutoriales-torre2, de vr-tutoriales-perillas.

## Formato de la hojita (para cualquier ejercicio nuevo)

Si un ejercicio enseña un sello, lo enseña así y no con otro cartel:

1. **El lienzo del ejercicio** lleva `TutorialPaperGuide`:
   - con `pages` (sigilo, signo, cantidad y ángulo; los mismos trazos que mide `HarnessTutorials`), o con `glyphId` o `recipeId`;
   - con `sigil` = el id del sigilo del hechizo (por ejemplo `earth`), que decide el color. Si queda vacío, se deduce;
   - con `hiddenUntilFailures = 2` si es un desafío (como las zonas) o `0` si es guiado (como el Archivo).
2. **La hojita** se arma con `MapTutorialStations.TutorialSheet(root, material, rootName, guide, localDelLienzo, rotLocalDelLienzo, acostado)`:
   - parado, cuelga del parante izquierdo del caballete, a la altura del centro del lienzo;
   - acostado, va sobre una estaca baja delante del lienzo.

   La hojita (`SealPlaque`) dibuja la página actual con el color y el grosor de la guía del lienzo, y cambia sola al pasar de página.
   - Medidas: lado `SheetSize` = 0,30 m, dibujo de 0,26 m, girada `SheetTilt` = -4°.
   - Lleva un clavo arriba al centro. Si va colgada del caballete, también una grapa de madera hasta el parante.
3. **No usar** plaquitas flotantes, tinta negra, colores propios ni carteles con dibujos al costado. El texto (una línea) va en el cartel del sitio, como siempre.
4. **Atriles fuera del catálogo** (ejercicios de otras sesiones): `MapTutorialStations.BuildCustom(material, estacion, paginas, doneExternally)` arma el atril completo (lienzo, guía, hojita, farolito y botón) a partir de `TutorialChallenge` armados en el código de quien lo use. Si el objetivo no es lanzar el sello sino lo que pasa después (por ejemplo, tirar bolos), `doneExternally = true`, y el ejercicio llama a `guide.MarkDone(true)`.
5. Si el ejercicio no tiene caballete (por ejemplo, una rampa), usar la variante acostada, que es la estaca baja. Si eso no sirve, pedirle a la sesión información otra variante, en lugar de inventar un soporte.
