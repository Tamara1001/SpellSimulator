# Qué probar en la próxima build de Quest (PC2 → PC1)

Lista juntada por el coordinador de la PC2 con lo que mandó cada sesión. Cada bloque dice en qué commit entró.
Si algo falla, anotá el número del paso y qué pasó.

## Cinturón de herramientas (KI-178, `67f0e067`)

1. Mirar hacia abajo: las 3 ranuras de adelante, los frascos de la cadera derecha y el grimorio de la izquierda se ven con color (tela o cuero), nada magenta.
2. Con mando: Agarre junto a una ranura con herramienta la pasa a la mano; con la herramienta en la mano, Agarre junto a la cintura la guarda.
3. Con mando: tomar un frasco de la cadera derecha y mojar la punta de la pluma (recarga); sacar el grimorio de la cadera izquierda.
4. Con hand tracking: cerrar el puño junto a una ranura para sacar y guardar (desde KI-179 el pellizco ya no agarra).

Si falla algo de 2 a 4: ¿la ranura se agranda y vibra al acercar la mano? Eso distingue «no detecta la mano» de «la detecta pero no hace nada».

## Agarre cercano y soltar (KI-176 `84dd6d90`, soltar con E `3af38f06`)

1. Agarrar una hoja o un cuaderno: queda en la mano, con el borde de abajo en la mano y la cara hacia vos.
2. Hoja en una mano y pluma en la otra: dibujar en el aire acercando la hoja al pecho y a la otra mano, sin que nada salga volando.
3. Pasar la hoja por cajas u otras hojas: no las empuja. Soltarla contra el pecho: cae sin dispararse.
4. Abrir el Agarre con la mano quieta: el objeto cae (ya no flota).
5. Toque corto de Agarre (queda pegado): otro toque suelta; mantener 0,4 s lo deja flotando, con anillo, motas y vibración.
6. Volver a agarrar lo que flota y reiniciar el mundo: el efecto desaparece.
7. Los lienzos grandes de atril y el grimorio se siguen agarrando a distancia.
8. En PC: un toque de E suelta; mantener E carga el anillo y deja el objeto flotando.

## Manos VR y gestos (KI-172, KI-174, KI-177, KI-179, `41c71021`)

1. Con mandos: las manos se ven espejadas y los dedos cierran al agarrar. **Fijate cuál mano se ve torcida, si alguna**: la sesión midió que la que quedaba mal era la DERECHA, no la izquierda.
2. Al dejar los mandos se abre el cartel de manos y se ven los brazos del juego con dedos reales.
3. Palma junto a un objeto (se resalta) + cerrar la mano = agarra; abrir = cae; abrir rápido = arroja.
4. Índice apoyado en un lienzo = pinta con tinta común; mojado en un tintero de clase toma ese color.
5. Mano izquierda: pellizco en el aire + arrastrar = caminar; señalar + pulgar al costado del mayor = teletransporte.
6. Mano derecha: pellizco del mayor + golpe al costado = girar.
7. Palma izquierda hacia la cara + tocar una celda con el índice derecho = cambiar de herramienta.

## Tutorialcitos y tinta guía (KI-169, KI-175 `c60c3d78`; KI-184 `0dbb3a5c`)

1. En el Archivo, calcar un sello: tu tinta queda encima y la guía, más fina, se lee debajo.
2. Lanzar el sello pedido: se prende la linterna de Coco y suena (necesita la regeneración del mapa).
3. En las zonas: fallar 2 veces hace aparecer la guía.
4. Los puntitos de los signos quedan chicos con la guía fina: ¿se ven en el visor? Si no, se les da un tamaño mínimo propio.
5. Perillas del laboratorio (KI-175, en pausa por el rework): si probás una, se gira con la muñeca.

## Altura y torre (KI-171, KI-168, KI-170, `d0856370`)

1. Empezar el tutorial desde el menú parada A UN COSTADO del área de juego (a ~1 m del centro): aparecés de pie en la terraza, con la vista a altura normal, y caminás con el stick por el balcón sin caer.
2. Agacharte de verdad frente a un atril o un lienzo del piso: la vista baja. Al pararte, vuelve a la altura de siempre.
3. Empezar sentada: arranca a 1,75 m; si después te parás, la vista sube (es lo pedido). Mantener el clic del stick izquierdo 2,5 s vuelve a fijar la altura.
4. (Necesita la regeneración del mapa.) Dibujar de pie en dispersar, aplastar y región (Archivo) y ráfaga (viento) sin agacharte, y que el hechizo pegue en el blanco.

## Espejo (`62a7ba96`, `baefc933`; necesita la regeneración del mapa)

1. En la planta baja de la torre, junto a la puerta: el espejo refleja de frente y se apaga de espaldas. Fijate que se vea bien en el visor y cuánto baja el rendimiento cerca de él.

## Bajo el agua y cascada (`3dcf8daf`, `d952bada`)

1. Meterse al lago: niebla azul, la superficie vista desde abajo, burbujas y el sonido apagado. Al salir, todo vuelve a la normalidad.
2. La cascada cae dentro del agua, sin una cinta seca al pie.
3. (Solo PC) Cáusticas sobre lo sumergido.

## Reconocimiento: medir la segunda opinión en el visor (Tamara, ~15 min)

Pasos en [QUEST_RECONOCIMIENTO.md](../QUEST_RECONOCIMIENTO.md): dos rondas de los mismos 10 sellos (sin y con segunda opinión), con `adb logcat`.
Pasale los dos logs y tus anotaciones al coordinador. Si la lectura queda por debajo de ~150 ms y lee mejor los sellos torpes, se enciende en VR.
