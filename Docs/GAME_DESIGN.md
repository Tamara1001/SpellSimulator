---
tags: [doc, diseño]
---
# Game Design Document

> Visión final del simulador. Lo que todavía no está decidido figura en *Preguntas abiertas* al final.
> Plan de implementación en [[ROADMAP]]; diseño técnico en [[SYSTEMS_DESIGN]]; reglas mágicas en [[MAGIC_SYSTEM]].

## Pilares
1. **La magia se dibuja.** Todo hechizo sale de un trazo físico. No hay botones de "lanzar fuego".
2. **El trazo importa.** Tamaño, prolijidad, posición y dirección de cada signo cambian el resultado (canon de WHA).
3. **El mundo responde.** Cada hechizo deja huella: quema, moja, rompe, empuja.
4. **Diegético.** Menús, inventario y aprendizaje viven en objetos (el libro, los papeles, los tinteros), no en HUD.
5. **PC y VR por igual.** Toda mecánica tiene que sentirse bien con mouse y teclado y con controles de VR.
6. **Estilo ilustración WHA.** Toon/acuarela, líneas de tinta, colores pastel y magia con trazo y brillo. Barato en Quest.

## Modos

### Modo Libre (prioridad para la evaluación)
Simulador sin fallar: se aprende, se experimenta y se rompe todo. Desde 2026-11-26 (D28/D33) **el jugador recibe daño** de los
hechizos, la quemadura y los golpes fuertes (caídas de más de ~5 m, piedras y escombros que vienen rápido; saltar, caminar o empujar
cosas no duele), se recupera solo tras 6 s sin daño y, si llega a 0, se desmaya (pantalla oscura, «Te desmayaste») y reaparece en el
Nexo con la vida llena. **Barra de vida** arriba al centro: aparece al recibir daño, marca en claro lo que sacó el último golpe, se pone
roja con poca vida y desaparece cuando se llena. La
**palanca «Sin daño» del laboratorio** apaga el daño (queda guardado entre partidas): bajala, sin daño; subila, con daño. Las palancas se agarran con el grip y se bajan hasta el tope (clic); en PC, E o clic y arrastrar (palancas17). Caerse del mundo también devuelve al Nexo.

- **Mapa** (muy chico, una sola escena):
  - **La torre**: varios pisos con bibliotecas, mesas de trabajo, atriles con papeles fijos, tinteros, estantes de
    herramientas y sellos, y una ventana o balcón.
  - **La pradera**: alrededor de la torre, con pasto, rocas, árboles y objetos de prueba (barriles, cajas, dummies).
  - **El lago**: agua interactiva. El pull la atrae, el fuego la evapora y el viento hace olas.
  - **Montañas**: borde natural del mapa (fondo, no transitable).
- **Progresión por descubrimiento**: arrancás con el anillo, un sigilo (fuego) y 1‑2 signos. Leer los libros de la
  biblioteca agrega glifos al libro-menú, con explicación y animación de trazo. Un glifo sin descubrir **igual
  funciona** si lo dibujás bien: al hacerlo se "descubre" y se agrega al libro.
  **Los libros** (15, data en `Data/Lore/glifos.json`) hablan con voz de maestra: cada glifo trae cómo se dibuja, parientes, una nota al margen cada tanto y los hechizos de ejemplo donde se usa; la última hoja es «Lo que aprendiste» (sin «Colofón») y cada libro tiene el emblema de su elemento.
- **Reinicio**: un objeto o acción del libro restaura el mundo (mesas, paredes, rocas).

### Modo Duelo (fase posterior)
Mismo sistema mágico, en una arena de combate.

- **Arena**: un escenario circular con coberturas destructibles, alturas y una fuente de agua.
- **Reglas**: contador de tiempo y vida. Los hechizos hacen daño según el elemento, la fuerza, el caudal y el impacto.
  Gana quien deja al otro en 0 o tiene más vida al terminar el tiempo.
- **Recursos**: la tinta (un tintero que se agota; recargar lleva tiempo y te expone) y los **sellos preparados con
  cargas limitadas**, armados antes del duelo como un mazo. Lo demás se dibuja en vivo.
- **Contrajuego**: el agua moja y rompe los sellos rivales, el fuego quema sus papeles, la tierra levanta muros y el
  viento desvía proyectiles.
- **Rival**: primero una **IA** que dibuja sellos a partir de las plantillas del diccionario (dificultad = velocidad +
  ruido en el trazo + táctica). El online viene después: la arquitectura se separa desde ya para no impedirlo.

## Objetos (catálogo)

| Objeto | Mano | Uso primario | Uso secundario | Notas |
|---|---|---|---|---|
| **Libro-menú (grimorio)** | Izq. | Abrir y hojear | Volver a la portada | Glifos descubiertos, opciones del juego, modo y reinicio. Las páginas son superficies: se pueden cargar sellos desde ellas. |
| **Papel** (chico, mediano, grande) | Izq. o fijo | Superficie de dibujo | — | El tamaño es el radio máximo del anillo ⇒ caudal (ley extensiva). Algunos están fijos en atriles o paredes; otros se agarran. |
| **Lápiz / pluma** | Der. | Dibujar (gasta tinta) | Deshacer el último trazo | Trazo fino y preciso. |
| **Pincel** | Der. | Dibujar trazo grueso | Deshacer | Más rápido para anillos grandes; gasta más tinta y es menos preciso. |
| **Piedra de rayar** | Der. | Grabar en piedra o madera | — | Sellos permanentes (contraptions de piedra). No gasta tinta, pero es lento. |
| **Goma** | Der. | Borrar trazos | — | Borra trazo a trazo. |
| **Trapo** | Der. | Borrar el lienzo entero | — | Pasarlo sobre la superficie la limpia. |
| **Tintero** | Cualquiera | Recargar la herramienta (mojar la punta) | — | Se lleva encima. En PC, `R` recarga desde el tintero cargado. Se puede tirar y romper. |
| **Estampa / sello vacío** (tamaños S, M y L) | Der. | Estampar en una superficie | Cargar: apretarla contra un glifo del libro | Un sello por estampa. El tamaño de la estampa es el tamaño del sello. |
| **Objetos lanzables** (piedra, papel plegado) | Der. | Lanzar | — | Si tienen un sello, se activan al impactar. |
| **Mesas, sillas, estantes, paredes** | — | — | — | Destructibles, inflamables y superficies inscribibles. Se dibuja en cualquier sólido (mesas, rocas, árboles, paredes, el espejo); el trazo sigue sobre la superficie. |

En PC el trazo del mouse se suaviza (filtro One Euro y curva entre puntos, nivel medio): se ve y se reconoce el mismo trazo, y termina donde se soltó el clic. En VR la mano no se suaviza así.

## Flujo de un hechizo (jugador)
1. Agarrar un papel (o acercarse a uno fijo) y una herramienta con tinta.
2. Dibujar el **sigilo** al centro y los **signos** alrededor (o estampar un sello del libro).
3. **Cerrar el anillo** ⇒ el hechizo se lanza en la dirección de la cara con tinta.
   Si el anillo queda abierto, el sello está **preparado**: brilla y espera a que lo cierres.
4. El mundo reacciona. Los diagnósticos (en el papel o en el libro) explican qué se reconoció.

## Mapa del modo Libre (recorrido actual, 2026-11-27)
El valle se recorre por etapas de aprendizaje (detalle y decisiones en [MAPA_FLUJO_PLAN](MAPA_FLUJO_PLAN.md)): **torre-tutorial** →
**Nexo** (reaparición, tablero del mapa y poste con flechas) → **entrenamiento** y **laboratorio** → **Archivo** (rotonda con los libros de
signos y el portal del Archivo) → **4 campos de elemento** con su libro de hechizos → **late game** unido por un **circuito exterior**
(santuario, círculo de piedras, atalaya, puesto, cabañas y cueva) que vuelve a la torre. Nada se bloquea: el tablero hace latir la etapa
sugerida, los faroles junto a cada libro y los estandartes de cada campo se prenden al leerlos, y los portales son atajos.

## Mapa del modo Libre (M5, blockout; histórico)
Valle de ~140 m cerrado por montañas (se recorre en menos de un minuto caminando). En el centro, la **torre** sobre una
loma: planta baja **biblioteca** (estantes, mesas, escritorio con un papel apoyado que emite hacia arriba), primer piso
**estudio**, segundo piso y **terraza** almenada bajo el techo cónico violeta; los pisos se unen con rampas en espiral.
Al oeste, el **lago** con orilla de arena; al este, el **campo de práctica** (atril con papel, mesa de herramientas,
blancos y muñecos). Caminos de tierra unen el spawn (al sur de la torre) con todo. Bosque de pinos hacia las montañas.
Al oeste, una **cascada** cae de la montaña y sigue en arroyo hasta el lago. **Papeles**: atril del campo (1 m), pared
exterior de la torre mirando al campo (emite hacia afuera), escritorio de la biblioteca (emite hacia arriba) y dos
agarrables chico y mediano en la mesa de lectura.

## Aprendizaje (M6)
Se empieza conociendo **Fuego, Columna y Levitación**. Los libros de la torre enseñan el resto: *Los cuatro elementos*
(atril de la entrada), *Variantes y parientes* (escritorio), *Signos del movimiento* y *Dar forma a la magia* (mesa
del estudio) y *Signos raros* (pedestal en la terraza, premio por subir). Dibujar bien un glifo desconocido también lo
descubre. El grimorio muestra cada glifo dibujándose solo, con su explicación. El progreso se guarda.

## Mover objetos a gusto (M6)
**E** agarra en la mano (herramientas, lienzos, estampas: quedan delante de la vista y las herramientas se ven sostenidas).
**E** sobre algo grande (cajas, atriles, lienzos con la rueda hacia adelante) lo sujeta a distancia como en Garry's Mod; la rueda lo acerca o aleja, **clic
derecho + mouse** lo gira (la vista se congela), **Shift + rueda** lo inclina y **E** otra vez lo suelta y mantenerla 0,4 s lo deja flotando donde está (**T** abre el grimorio). Sirve para
juntar las mitades de un sello partido o apilar cajas con precisión. **Alt izquierdo** (mantenido) hace zoom para ver de cerca; Para sellos chicos o enormes se
agarra otro **pincel** (el grosor ya no se elige con teclas ni con la rueda: ver «Pinceles» abajo).

## Portales: anillos que giran (Windowway, 2026-12-06)
Cada portal es solo un círculo, sin marco: **3 anillos concéntricos** de colores (azul, terracota, salvia) que giran: el de afuera lleva los sigilos y los dos de
adentro los signos de todos los portales. La **aguja dorada** del aro fijo exterior marca el símbolo elegido de cada anillo. En reposo
muestran el código del propio portal. Si se giran hasta el código de **otro** portal (el orden de los signos no importa),
se abren los dos durante **30 s** y el destino muestra el código del origen. Al cerrarse, o tras 20 s en un código que no
lleva a ningún lado, vuelven solos a su código. Apoya en un pie bajo y se cruza por dos escalones, adelante y atrás. Reemplaza a la placa en atril.
En multijugador (2026-12-08) cualquier jugador abre rutas con los anillos (lo valida el anfitrión) y los objetos sueltos también viajan.

## Brushbuddy (mascota, 2026-12-06)
En la Pradera aparece un **Brushbuddy**, un gusanito pincel como los de *Witch Hat Atelier*. Sigue al jugador y se queda
cerca (entre 1,6 y 4 m). Quieto, levanta la cabeza y lo mira. Reacciona a la magia: **huye del fuego** (pasto en llamas,
objetos que arden, hechizos de fuego), **sale volando con el viento** y aterriza solo, y **se sacude** si lo mojan. Si queda
trabado o muy lejos, reaparece detrás del jugador cuando nadie lo mira. En multijugador (2026-12-08, multiplayer4) cada jugador tiene el suyo
y los demás ven una copia que lo sigue a él, con los mismos gestos, sustos y festejos.
Además (2026-12-08): **se asusta** y recula si aparece un hechizo muy cerca de él, **festeja** con dos saltos cuando lanzás bien un
sello y, si te quedás quieta unos segundos, **se acerca curioso** ladeando la cabeza.
**Se agarra** como los objetos grandes y cuelga de la cabeza. Agarrado **se gira** (2026-12-10) con los mismos controles que lo demás:
en PC clic derecho + mouse de costado o Shift + rueda, en VR girando la muñeca. Como cuelga, gira solo sobre la vertical. Al soltarlo
cae y rueda **recto y estirado**, sin que la cola atraviese el piso.

## Multijugador: contacto entre jugadores (2026-12-08)
En VR, un **manotazo** (la mano a 1,6 m/s o más) a otro jugador lo empuja hacia donde iba la mano y, en Libre, le saca un poco de vida.
En PC, mirándolo a menos de 2,1 m, **clic** lo empuja (corriendo, más fuerte). **Tirarle objetos** también lo empuja y lo lastima con las reglas de siempre:
un libro lo hace trastabillar, una roca lo hace volar. El viento y el agua fuertes se lo llevan. Mientras tambalea o vuela pierde el control un momento (hasta ~1 s); en VR los topes son más bajos.
**Agarrar del brazo** (fisica31): en VR, Gatillo de abajo con la mano vacía sobre el brazo o la mano del otro, mientras se mantiene; en PC, **E** mirándolo de cerca y otra E lo suelta.
El brazo va a donde lo llevan (lo ven todos) y, si tiran más allá de su largo, arrastra el cuerpo. **Saltar** zafa. En Duelo no se puede agarrar. Lo decide el anfitrión una sola vez por golpe; «Sin daño» se respeta
y en el Duelo el daño va a la vida del duelo, solo durante la ronda.

## Mundo inflamable (M6)
Los **pinos** y el **mobiliario de la torre** (mesas, sillas, estantes, libros, caballetes) son de madera: arden, contagian a
lo que tienen cerca y se rompen o quedan carbonizados. El **pasto** arde en una grilla de 2 m: el fuego se propaga pero **se debilita
con cada generación** (un fuego básico quema unos 200 m² y se apaga solo; uno alimentado, más), deja el suelo negro y puede encender
árboles; el agua lo apaga. La piedra de la torre no arde. Reiniciar el mundo
(Backspace o el menú del grimorio) lo devuelve todo.

## Lienzos y dibujo cómodo (M6)
Un lienzo que se suelta (toque de E) **cae con física** y se acuesta solo con la cara hacia arriba (una mesa lo recibe). Manteniendo **E** 0,4 s (o con el clic de la rueda)
queda **flotando** en el aire con un vaivén suave. Con **Q** se arroja. **F** da vuelta la hoja: el hechizo sale por la **cara con tinta** (la que miraba al jugador cuando
empezó a dibujar), así que girarla cambia hacia dónde apunta. **V** fija el lienzo delante de la cámara y el mouse pasa
a ser un puntero (se congela la vista; V o E para volver). Hay cuadernos (S), lienzos grandes con marco, pergaminos
flotantes, pizarra de pared, caballetes (torre y campo) y una mesa de dibujo inclinada.

## Dibujar en el entorno (M6)
Con la pluma se puede dibujar sobre el **piso, la torre y las cajas/pesas**: al empezar el trazo se pega una calcomanía de
tinta (lienzo transparente de 1,2–1,3 m, o del tamaño del objeto) y el hechizo sale hacia afuera de esa superficie. La
calcomanía sigue al objeto si se mueve y desaparece si se rompe o al reiniciar. Un **cráter, una quemadura o un charco**
encima del sello lo rompen (menos los de su propio hechizo), igual que mojar o prender fuego el objeto.

## Lo que cuelga de una joint se agarra del punto tocado (colgantes30, 2026-12-10)

Puertas, dummies, banderines, molinetes, veletas, mangas, ropa, aro, molino y carillón de los tutoriales externos son cuerpos con **joint** (bisagra o resorte con límites) anclados a su base: no se llevan enteros. Con **E** (PC) o el grip (VR) se los **toma del punto exacto que tocás** y se tira de ahí: el dummy se inclina y vuelve, el banderín gira y se mece, la puerta se abre; soltarlos los deja volver solos. No se dejan flotando (clic de la rueda / B) ni van a la mano, y una caja tirada, el viento o el empuje de un hechizo los mueven igual. La rueda (o el stick) acerca o aleja el punto agarrado. Detalle técnico: `ObjectMover.IsSwing` / `SwingPull`; lista de objetos en `MapSwingGrab`.

## Objetos movibles (M6)
Cajas, bloques, pesas y baúles son `Movable`: E los lleva con un resorte (chocan con el mundo y no empujan al jugador),
la rueda los acerca o aleja y Q los arroja. Se levantan hasta 600 kg y los grandes se llevan más lejos. La torre tiene mesas de trabajo con
plumas, pinceles, gomas, trapos y tinteros, cajas y baúles.

## Grimorio como menú (M6)
> **Rework del grimorio, E2 (2026-12-07, Tamara):** el grimorio queda solo con lo aprendido y lo que falta aprender. Opciones, Pausa y
> Controles pasaron al menú principal: botón **Ajustes** (Juego: reiniciar el mundo y olvidar lo aprendido, ambos con doble toque, lo roto
> se rehace solo y mano principal; Control; Video; VR; Sonido) y **Controles y ayuda** (antes «Información»). En el juego, **Esc** abre ese
> menú como pausa («Volver al juego», sin salir de la sala de red); con el grimorio abierto, Esc lo cierra. Lo de abajo es histórico.
> **Volver al inicio del tutorial (2026-12-10, menus28):** Ajustes → Juego tiene el botón «Volver al inicio del tutorial»: lleva al
> jugador a la terraza de la torre con el tutorial rearmado (barrera, faroles, trabas y palanca de saltear), igual que «Hacer el tutorial».
> En una sala multijugador queda deshabilitado («No disponible en una sala multijugador»). Lo mismo hace la palanca de la salida de la
> torre (`TutorialRestart.Restart()`). Las páginas largas de Ajustes y «Crear sala» se desplazan (rueda, barra, o al moverse con flechas,
> cruceta o stick).
> **Menú (2026-12-09, menu19):** en VR, **B** del mando derecho es «volver» en todo el menú (en la pausa vuelve al juego, como Esc). La pregunta del Modo Sandbox tiene «Volver» y se cierra con Esc, B o un clic afuera. **PC: Ajustes → Video → «Campo de visión»** de 60 a 100° de a 5 (65 por defecto); en VR no aparece porque lo fija el visor.
> **Ajustes → Video (2026-12-08, Tamara):** Sonido pasa a la columna izquierda, debajo de Juego. En Video, la **Calidad** (Baja/Media/Alta)
> pone los valores por defecto y debajo hay 5 filas sueltas que se guardan: **Resolución 3D** (PC 50–100 %, visor 70–115 %, WebGL tope de
> 720p/1080p/1440p/Nativa), **Sombras** (No/Cerca/Media/Lejos), **Brillo** (bloom, No/Sí), **Contornos** (No/Finos/Completos) y
> **Partículas** (Pocas/Normales/Muchas). Elegir otra Calidad descarta los ajustes sueltos. En WebGL la Calidad por defecto es Media, un
> perfil liviano (tope 1080p, sin HDR, bloom ni MSAA, sombras a 20 m, contorno fino); en PC y en el visor los valores por defecto no cambian.
> **Vestidor (2026-12-07, Tamara):** la apariencia del personaje (pelo, cara, colores; una sola para todos los modos) se cambia solo en
> el **espejo** de la planta baja de la torre: **E** (PC) o el **gatillo de arriba** apuntándolo (VR) abre el grimorio en la página Personalizar,
> al costado, para verse en el reflejo. Lo cierran «Listo», **E** (o el gatillo de arriba) otra vez sobre el espejo, **Esc**, **B** (VR) o
> alejarse del espejo (espejo20). Mientras está abierto, B cierra el vestidor y no suelta lo que tenés en la mano.
Tab lo abre; no se cierra al alejarte. La portada es un menú: **Glifos** (índice de lo descubierto, con detalle de cada uno,
anterior/siguiente), **Controles**, **Sellos y estampas** y **Opciones**. Se aprieta apuntando + E. **V** lo fija a la cámara a
pantalla casi completa (clic con el mouse). El borde de abajo se agarra con E para llevarlo. Empezás conociendo los 8
sigilos y los signos columna, levitación, dispersión y atracción (para copiarlos con estampas).

Desde **Pausa → Personalizar personaje** se cambia el peinado, la cara y los colores del pelo, la ropa y la piel. Las flechas recorren las variantes y las muestras de color se eligen como los demás botones del libro. El retrato y el cuerpo cambian al elegir. La barra superior del visor permite girar el modelo 360° con el puntero. **+** acerca la cara y **−** vuelve al cuerpo entero. **Volver** devuelve a Pausa y la apariencia queda guardada en el perfil local.

## Sellos partidos (M6)
Junto a las piedras de impacto hay dos **mitades de sello** de piedra. Dibujá cada parte del sello en una mitad (por ejemplo,
medio anillo y el sigilo en una, el resto en la otra) y juntalas **lado a lado**, con la tinta hacia el mismo lado: tras 0,4 s los
trazos se unen en un solo sello y se lanza. Las mitades se borran al lanzar. Una mitad sola nunca lanza.

## Sellos en objetos (M6)
Un objeto con `SealTrigger` no lanza el sello al cerrar el anillo: lo deja **armado** (el papel pulsa igual que uno
preparado) y se lanza cuando algo lo activa. En el campo de práctica, junto a la mesa de estampas: dos **piedras de
impacto** (se arrojan; el golpe fuerte, desde 3 m/s, lanza el sello) y una **placa de presión** con una **pesa** (lo pesado
apoyado más de 0,25 s la activa; también el jugador). Tras lanzarse, el sello queda gastado: se borra y se vuelve a dibujar. La placa es **permanente**: se re-arma sola a los
3 s y aguanta 5 usos (con la pesa encima dispara las 5 veces seguidas).

## Estampas (M6)
Tres tamaños en la mesa del campo de práctica (S 8 cm, M 20 cm, L 34 cm) y una M en el escritorio de la biblioteca. Se
cargan desde la página de un glifo del grimorio (5 usos por carga). Un **sigilo** se estampa con su anillo **abierto**:
el sello queda preparado y se lanza al cerrarlo con la pluma (el tamaño de la estampa es el tamaño del sello y su
potencia). Un **signo** se estampa del tamaño del anillo que ya hay en el papel, apuntando a su centro.

**Hechizos propios (ADR-034, M6b).** Se guardan desde el grimorio, sección **Hechizos** → **«Guardar el último dibujo»**: toma los trazos del
último lienzo lanzado con el anillo cerrado y válido (no hay botón junto al lienzo; hasta 30). El nombre por defecto es el resumen
(«Fuego · proyectil», con número si se repite). En la página del hechizo propio: **Renombrar** (PC con teclado: se escribe, Enter acepta y Esc cancela;
VR o PC sin teclado: **teclado virtual** flotante que se toca con el puntero: letras, Esp, Borrar, Aceptar, Cancelar y «Sugerir» para elegir de una lista)
y **Borrar hechizo** (pide tocar de nuevo para confirmar). Los prearmados y los de libros son de solo lectura. **«Cargar en el sello»** los vuelve a lanzar
por el camino de siempre (`Stamp.LoadSpell` y cierre del anillo a mano). Máx. 24 caracteres de nombre. Se guardan en `hechizos.json`.

## Laboratorio y lentes de tinta
Consola frontal (Laboratorio v6) en la pradera sureste, con una pista de pasto enfrente (estacas de distancia con la cifra
grande, cada 2 m) y una fogata decorativa al costado, lejos; a la entrada, un cartel de madera de cara a la torre explica
qué es y cómo se usa en 4 pasos. El jugador se para en el centro mirando a la pista, con **dos alas grandes** a los
costados (~0,96 × 1 m, casi verticales, de 0,94 a 1,85 m, giradas hacia adentro, a ~0,9 m) y el atril en el medio.
**Centro** (de arriba hacia abajo): el atril de dibujo, un lienzo normal — se dibuja con la **lapicera equipada de siempre**
(mismos controles, trazo, deshacer y goma; gasta tinta como cualquier lienzo) y **Tab** abre su vista completa en PC; nunca
se lanza solo. Mientras no se dibuje a mano, el atril y el papel del campo muestran en vivo la **vista previa** del sello de
los controles; el primer trazo a mano la reemplaza. Debajo: «Borrar dibujo» (vuelve a la vista previa), **LANZAR** (lanza
el dibujo a mano o, si no hay, el sello de los controles, desde el papel del campo) y «Reiniciar sello». Abajo de todo, la
pantalla **«Vas a lanzar»**: el hechizo grande y 4 datos (sigilo, signos, tinta, de dónde sale).
**Ala izquierda**: el sello entero, sin páginas — grillas de sigilos y de signos y tres grupos: Hechizo y signo (receta,
cantidad, ángulo, largo, distancia), Forma y tamaño (tamaño, llenado, hueco, asimetría, temblor) y Tinta y disparo (tinta,
pluma, disparo, sentido). **Ala derecha**: el campo y el entorno, sin páginas — casillas P = papel y 1–4 = cajas, «+ Caja»
(hasta 4), «+ Viento», «+ Fuego», «Borrar elegido», «Borrar todo», «Reiniciar entorno»; Objeto elegido (lado, distancia, giro,
altura, inclinación; las cajas solo lado, distancia y giro), Atajo y papel, Viento y cajas (dirección, velocidad, masa) y
Fuego (semilla, merma, generaciones); un aro luminoso marca el elegido. Perillas, deslizadores y selectores se manejan con clic/gatillo de arriba (y arrastre; rueda:
un paso; doble clic: valor inicial). En VR, perillas y selectores se agarran (Gatillo de arriba o Gatillo de abajo) y se giran con la muñeca, como una perilla real: la pieza
gira hacia el mismo lado que la mano (unos 150° de muñeca recorren todo el rango, KI-175); el Stick derecho ajusta fino apuntando o agarrando. Apuntar cualquier pieza muestra su ayuda arriba del panel. Las **lentes de tinta**
(soporte en la repisa, E / gatillo de arriba) muestran los datos: etiquetas en el mundo y, de cerca y mirándolos, el resultado del
último lanzamiento (válido, elemento, calidad, estado previsto), la lectura del atril y las mediciones. Cada cambio queda
en un **registro CSV** de la sesión. Con las lentes puestas, cada lienzo leído muestra al costado qué se detectó y qué hechizo sale, y el objeto que mirás muestra su masa y si arde, está mojado o se puede escribir. Siguen puestas fuera del laboratorio hasta reiniciar el mundo. El reinicio del mundo borra lo materializado. Solo en modo Libre.
**Laboratorio 30 (lab30):** el escritorio del sello ya no tiene el selector «Receta». En su lugar, el atril del grimorio (a la izquierda) tiene una **copia propia y fija del grimorio**, siempre abierta en **Hechizos**, que lista **todos** los hechizos (también los que todavía no conocés, y los tuyos); cada fila tiene **Cargar**, y la página de cada hechizo, «Cargar en el laboratorio»: lo pasa al banco de sellos (no lo lanza; LANZAR sigue siendo el único camino a `SpellCaster.Cast`). No se cierra ni se lleva; tu grimorio es otro y sigue igual. Los hechizos propios no tienen receta en el banco: avisa y se dibujan en el atril. La **pizarra de hechizos recientes** (izquierda, más grande) anota los últimos 4 lanzamientos con hora, elemento, estado, forma, potencia, alcance, duración, foco, dispersión, calidad y glifos usados. A la derecha, una **mesita con plumas, lápices, goma, trapo y un tintero** (las mismas herramientas del campo, que se agarran y se reponen).
Controles del juego: no cambian (el atril usa la lapicera y Tab como cualquier lienzo).

## Audio (M5)
Música ambiental suave (pads + campanitas), viento y pájaros de fondo, cascada que se oye al acercarse. Cada acción
suena: pluma/pincel al dibujar, goma, trapo, tintero, campanita de sello **preparado**, lanzamiento distinto por
elemento, chisporroteo si el sello falla, fuego que arde, vapor al apagarse, salpicaduras, roturas de madera y piedra,
rocas que emergen, pasos según el piso (pasto, madera, piedra). Créditos: sonidos de Kenney (kenney.nl), CC0.

## Signos y sus efectos

Cada signo dibujado en el anillo hace algo propio (canon: wiki de Witch Hat Atelier, «Signs Explained»). Valen para todos los elementos salvo donde se aclara. Más tinta (largo del signo) = más efecto.

| Signo | Efecto general | Con Tierra |
|---|---|---|
| **Columna** | Chorro recto (largo, dirección y fuerza). Con **agua** el chorro cae en arco según el ángulo: hacia arriba es corto y se abre en corona que llueve; de costado recorre mucho, cae y salpica (espuma y charco); hacia abajo pega cerca con niebla. Empuja, moja y apaga a lo largo del arco y donde pega. | Muro (en el piso) o puente (en una pared). |
| **Dispersión** | Abanico o fuga lenta. | Estacas de piedra alrededor. |
| **Levitación / Flotar** | Sostiene la magia a una altura (orbe). | La roca queda flotando. |
| **Atracción (pull)** | Atrae materia del mismo elemento. | Atrae piedras. |
| **Convergencia** | Lente: chorro más fino y fuerte. | Compacta: la forma queda **fija** hasta reiniciar. |
| **Crush** | Rompe lo frágil y +50 % de daño a seres vivos. Dibujado **hacia afuera** (invertido) no rompe ni daña. | **Wall Breaker**: abre un hueco en paredes y estructuras (no en libros ni portales). **Invertido** re-forma lo roto mientras dura el hechizo; al soltar se vuelve a romper. Con tierra y el sello en el piso, además hunde el suelo; la re-forma levanta un montículo. |
| **Región** | Apunta la magia. | La roca sale **lanzada**. |
| **Weave** | Trenza: suma giro (chorro helicoidal). | Rocas en remolino. |
| **Collection** | Junta lo suelto alrededor en un punto. | — |
| **Billowing** | Nube: lo suelto casi no pesa un rato. | — |
| **Repetition** | Rebobina: los objetos vuelven a su lugar y se desquema el fuego/agua. | — |
| **Orbe** | Esfera sobre el sello que junta lo suelto y liviano (hasta 60 kg) y lo deja asentarse adentro (vasija). | **Pelota de piedra**: la roca sale redonda, del tamaño justo, y rueda (ejercicio 1 de los bolos). |

Los muros, puentes y estacas se hunden solos a los 60 s (salvo con convergencia; máximo 48 temporales y 24 fijos). Tutoriales: **Taller de piedra** (tierra; romper: una roca que se pulveriza, un murito que se perfora y, acostado en el pasto, el suelo que se hunde, con tierra + crush) y **Laboratorio del lago** (agua con columnas y un caballete orientable que arranca **invertido**: dispara por detrás, hacia el lago) en el mapa, además de las estaciones de la torre. El laboratorio del lago está pegado a la orilla: con farolito, el chorro lleva los barquitos; juguetes de agua: Aguacero y Ola. En el campo de viento: Viento que agarra (con farolito), y juguetes Remolino, Aliento de viento y Muro de viento.

## Controles

Esquema (ADR-032/033). Se repasa en el grimorio (Tab → Controles).

**Configurar teclas (PC, 2026-12-10):** Ajustes → pestaña **Teclas** (no existe en VR) deja reasignar las teclas de PC de la tabla de abajo:
tocar la fila y apretar la nueva (Esc cancela; si otra acción ya usaba esa tecla se intercambian) y «Restaurar teclas» vuelve a las de
fábrica. Se guarda en `PlayerPrefs` (`SpellSim.KeyBindings`). Las teclas de fábrica están en `Core/KeyBindingTable` y los textos del grimorio y de
«Controles y ayuda» las muestran vigentes (marcas `{k:id}` en `GrimoireTexts`). **No se reasignan:** Ctrl (agacharse mantenido), Ctrl+Z / G (deshacer), Esc,
las flechas, J, el mouse, el mando y VR. Los controles de fábrica siguen siendo los de la tabla.

| Grupo | Acción | PC | VR |
|---|---|---|---|
| Moverse | Caminar / mirar | WASD + mouse | Stick izquierdo + cabeza |
| | Correr / agacharse (terraza18: ya no hay tumbarse) | Shift (un toque o mantenida: sigue corriendo hasta que te quedás quieto) / C alterna (un toque agacha, otro toque o Espacio te para; en el mando, clic del stick derecho) o Ctrl mantenido. Bajo un techo no te parás: sale un aviso y te parás solo al salir de abajo | Toque del stick izquierdo mientras caminás (sigue corriendo hasta que te quedás quieto, aunque centres el stick; otro toque vuelve a caminar) / stick derecho abajo (alterna; arriba: levantarse). Clic del stick izquierdo mantenido 0,8 s = cartel de controles; 2,5 s = recalibrar altura |
| | Saltar (~1 m de alto, KI-192) / zoom (mantener) | Espacio / Alt izquierdo | Stick derecho arriba (agachado: primero se levanta; manos3, 2026-12-07) / — |
| **Mano principal** (barra de 3 slots) | Elegir slot | 1, 2, 3 | Muñeca izquierda girada hacia la cara: tocar la celda con el otro control, o apuntarla + Gatillo de arriba. Cintura: Gatillo de abajo junto a la ranura (el objeto va a esa mano, que pasa a ser la principal, y queda ahí sin mantener nada: controles22) |
| | Guardar lo de la mano principal en su slot / soltarla | Elegir un slot vacío / Q | Un toque del Gatillo de abajo con la herramienta junto a la cintura (vuelve a su funda), o tocar su celda en la muñeca. Lejos de la cintura, el toque la suelta: cae despacio (3 s), deja un rastro de motas y, quieta, su contorno late 6 s con un brillo que se ve a través de lo que la tape (controles22) |
| | Equipar una herramienta o estampa del mundo | E (va al primer slot libre) | Gatillo de abajo de la mano libre (de cerca o con el rayo): queda en la mano y en su ranura sin mantener el Gatillo de abajo |
| | Usar / deshacer | Clic izquierdo / **Ctrl+Z** o **G** (controles21: el clic derecho solo gira; el clic de la rueda ya deja flotando). Ctrl+Z no agacha ni pasa de página | Apoyar la punta en el papel; a distancia, **Gatillo de arriba**. Deshacer: X, o un toque de B si la mano principal es la izquierda (el botón de la mano que no dibuja) |
| | Cambiar el tamaño de la goma | Rueda del mouse (sin nada agarrado) | — (cada herramienta tiene su tamaño) |
| | Recargar tinta / cambiar la tinta activa (cinturón) / arrojar | R / V / Q | **A** (toque): un cartucho de la tinta activa, o la del tintero fijo que apuntás; también mojar la punta en un tintero fijo, o en un frasco del cinturón (gatillo de abajo en la cadera derecha: un frasco por clase con cartuchos; gasta un uso), o tocar la tinta en la muñeca / **A mantenida 0,6 s**, tocar la tinta en la muñeca o tomar su frasco / Abrí la mano en movimiento con seguimiento de manos |
| **Mano secundaria** (con E: hojas y libretas van en la mano libre; lo grande se arrastra) | Agarrar / soltar / dejar flotando | E / E otra vez (toque: cae) / mantener E 0,4 s (el anillo se llena) o clic de la rueda | **Gatillo de abajo** (dedo mayor) de la mano libre (controles21). **De cerca** (la mano a menos de 15 cm; contorno celeste, sin rayo): queda pegado a la mano con la pose que tenía aunque se suelte el Gatillo de abajo; otro toque lo suelta y mantenerlo 0,4 s lo deja flotando. **De lejos** (con el rayo): se sostiene mientras se mantiene el Gatillo de abajo, el stick lo acerca o aleja y al soltarlo sale con la velocidad de la mano. Herramientas y lienzos soltados sin envión caen lento ~3 s (controles22). B mantenido 0,4 s deja flotando; B ya no suelta. Con seguimiento de manos, cerrá la mano para agarrar y abrila para soltar; palma arriba al abrirla deja flotando |
| | Acercar o alejar (cuaderno: pasar de página). Una hoja o libreta en la mano sale a distancia y, acercada del todo, vuelve a la mano (lienzos20) | Rueda (hacia adelante saca de la mano la hoja; hacia atrás, en la distancia mínima, la devuelve) | Stick derecho vertical para acercar o alejar; con una hoja en la mano, hacia adelante la saca a distancia, tomada de donde la tenía la mano, y hacia atrás hasta el mínimo la devuelve. Mientras tanto el stick no agacha ni salta. A distancia se suelta con el Gatillo de abajo, y B mantenido la deja flotando ahí (cuaderno: stick a los lados, o **hojear**: con la otra mano agarrar el borde o una esquina de la hoja — **Gatillo de arriba** con mandos (libros24; el Gatillo de abajo agarra el cuaderno o el libro, nunca la hoja, y la mano con una herramienta dibuja con su gatillo en vez de hojear), pellizco con las manos (cerrar la mano agarra) — y arrastrarla al otro lado; se ve la hoja doblándose, pasa si cruza la mitad y vibra, si no vuelve sola. Borde derecho: la siguiente; borde del espiral: la anterior). **Pestañas de colores** con el número de hoja sobresalen del borde de arriba del cuaderno, escalonadas como los separadores de una carpeta acordeón; la de la hoja actual sobresale más. Tocar una o apuntarla + gatillo de arriba (pellizco con las manos) salta a esa hoja; en PC, clic sobre la pestaña. Al agarrar un cuaderno o abrir el libro en la mano aparece unos segundos la pista «Gatillo de arriba en el borde y arrastrá, o barré la página» (manos: «Pellizcá el borde y arrastrá, o barré la página»; PC: «Z / X o flechas») hasta que se pasa una página |
| | Rotar / inclinar (mas sensible) | Clic derecho + mouse (con una hoja en la mano, primero la saca a distancia) / Shift + rueda | Girar la mano |
| | Dar vuelta la hoja (sale de la vista completa) / dibujar en lo sostenido: delante de la cara mientras se mantiene, al soltar vuelve a la mano | F / mantener Tab | — / — |
| | Menú principal y pausa (Ajustes, Controles y ayuda; en VR, interfaz de PC en un panel flotante, rayo + gatillo de arriba) | Esc | Botón Menú (≡) del control izquierdo (manos3, 2026-12-07; antes, clic del stick derecho). Con manos: palma izquierda a la cara + pellizco |
| | Vista de frente del lienzo apuntado | Tab (vista completa) | Clic del stick derecho |
| | Arrojar (tiro26: tiro cargado) | Q: un toque tira suave y cerca; mantenela para cargar (llena en 1 s, la carga se ve bajo la mira) y al soltar sale más lejos y más fuerte. Lo pesado sale más lento | Con seguimiento de manos, abrir la mano en movimiento |
| Moverse (VR) | Girar la vista | Mouse | Stick derecho a los costados: giro a saltos de 45° (por defecto) o suave (grimorio → Opciones → Giro) |
| Menú | Grimorio en la mano (T: si quedó lejos, vuelve a tu vista; Esc lo cierra) | T | Y (toque): se abre flotando delante. O Gatillo de abajo en la cadera izquierda: se abre en la mano mientras se lo mantiene; soltado lejos queda flotando, junto a la cintura se cierra |
| | Fijar el grimorio a la vista (pantalla completa) | B | — |
| | Pasar páginas del grimorio | Z / X, flechas, cruceta | Apuntá a los botones de página y apretá el gatillo de arriba o tocalos con la mano |
| | Leer un libro de la biblioteca | E (lector a pantalla). Los libros de los atriles se ven **abiertos** en su primera doble página | Los libros de los atriles están **abiertos** en su primera doble página y se hojean ahí mismo con cualquier mano: **barrer** la página sin agarrar (mano abierta, el índice o el mando a menos de ~8 cm de la hoja; de derecha a izquierda = la siguiente, al revés = la anterior; tiene que ser un recorrido de 10 cm o más, rápido y horizontal, para que no se dispare sin querer) o agarrar el borde con el **Gatillo de arriba** (pellizco con las manos) y arrastrarlo; «Aprender» en la última hoja se toca. **Gatillo de abajo** (o cerrar la mano) sobre el libro, también sobre el borde de la hoja: lo levanta y se abre **en la mano** como libro 3D, y vuelve al atril al soltar (libros24: cada botón agarra una sola cosa, así pasar la hoja no levanta el libro sin querer). Pie del libro: «Gatillo de arriba: la hoja · de abajo: el libro» (manos: «Pellizco: la hoja · cerrar la mano: el libro»). Pasar hoja: **barrer** la página con la otra mano, stick derecho (o el de la mano que lo sostiene) a los lados, tocar con el dedo de la otra mano la esquina de abajo y retirarlo, o **hojear**: agarrar el borde o una esquina de la hoja con la otra mano (**Gatillo de arriba** con mandos, pellizco con las manos; el libro se sostiene con el Gatillo de abajo o la mano cerrada) y arrastrarla al otro lado; la hoja se dobla siguiendo la mano, pasa si cruza la mitad (vibra) y si no vuelve sola. «Aprender» en la última hoja: tocarlo o apuntar + Gatillo de arriba. A / X de esa mano o el botón «Ver en panel»: el lector de siempre en el panel. Grimorio → Opciones → Libros: «En la mano» (por defecto) o «En panel» |
| | Botones del grimorio | Apuntar + clic izquierdo | Apuntar + gatillo de arriba |
| | Lista de jugadores en multijugador | J | Grimorio → Jugadores |
| | Panel de depuración / reiniciar el mundo | F3 / Retroceso | — / Y mantenido 1,5 s |
| Portales | Girar un anillo | Apuntarlo + rueda (un símbolo por muesca), clic (avanza uno) o clic sostenido y arrastrar | Gatillo de arriba (o Gatillo de abajo) sobre el anillo y arrastrar la mano alrededor del centro, como una calesita (el stick derecho ayuda) |

**Mando (gamepad21, 2026-12-09):** mapa completo y coherente con PC; se repite en el grimorio y en Ayuda → «Mando» (`GrimoireTexts`, `ControlScheme`, `PlayerInputReader.Gamepad`). Un mismo botón con toque y mantenido funciona como la A y la Y de VR: el toque cuenta al soltar.

| Acción (tecla de PC) | Mando |
|---|---|
| Caminar / mirar (WASD + mouse) | Stick izquierdo / stick derecho |
| Correr (Shift) / agacharse (C) | Clic del stick izquierdo / clic del stick derecho (alterna) |
| Saltar (Espacio) | A |
| Agarrar (E) / usar (clic izq.) | RT / LT |
| Deshacer (Ctrl+Z o G) | B (toque) |
| Girar lo sostenido (clic der. + mouse) | B mantenido + stick derecho |
| Recargar (R) / cambiar de tinta (V) | X / X mantenida 0,6 s |
| Grimorio (T) | Y |
| Arrojar (Q; mantenido carga el tiro) | LB |
| Dar vuelta la hoja (F) / zoom (Alt izq.) | RB / RB mantenido |
| Acercar o alejar lo sostenido, tamaño de la goma (rueda) | Cruceta arriba / abajo (un paso por toque) |
| Páginas (Z / X) / objeto de la barra (1-2-3) | Cruceta izquierda / derecha: con páginas a mano (cuaderno, libro, grimorio) pasa la hoja; si no, objeto anterior / siguiente |
| Vista completa (Tab) / fijar el grimorio (B) | Select (con el grimorio abierto lo fija; si no, vista completa) |
| Reiniciar el mundo (Retroceso) | Select mantenido 1,5 s (antes Select reiniciaba y fijaba el grimorio a la vez) |
| Pausa / volver (Esc) | Start (en el menú y en el lector de libros, también B) |
| Lista de jugadores en red (J) | Grimorio → «Jugadores», como en VR |
| Depuración F3 | — |

**Nombres en VR:** *Gatillo de abajo* (dedo mayor; antes «grip» y «Agarre»: agarra y sostiene todo; controles21, convención del Quest), *Gatillo de arriba* (índice; antes «Gatillo»: usa la herramienta — dibujar o borrar a distancia — y aprieta botones, pestañas y «Aprender»), A/B/X/Y y *Stick*. La HUD y los carteles muestran los controles del dispositivo en uso (PC, VR o gamepad, `ControlScheme`); la tarjeta chica de pergamino con lo disponible en ese momento (`VrHandHelp`) la abre «Ayuda» de la muñeca derecha. **Muñecas (munecas21):** girá la muñeca como para mirar la hora (dorso a los ojos), con mandos o con manos. En la izquierda, la barra de objetos (slots, tintas con cartuchos y grimorio). En la derecha, Deshacer, Dejar flotando, Recargar, Fijar grimorio, Ayuda, Menú y Cinturón aquí; con manos además Limpiar dedo, Altura y Reiniciar (mantener). Se abre una por vez. Se elige tocando con la otra mano o apuntando con su rayo + Gatillo de arriba. En VR la barra de la HUD no se muestra: el inventario vive en el cuerpo, en el **cinturón** (`VrInventoryBelt`, cinturon21: correa de cuero con hebilla, 3 fundas adelante con la miniatura de su objeto, frascos de vidrio con el nivel de tinta en la cadera derecha y el grimorio colgado de un aro en la izquierda; con manos, además, una notita de gestos que se abre con el puño. Sigue al cuerpo, no al cabeceo; al acercar la mano se enciende un aro, crece y vibra; soltar la herramienta junto a una funda libre (a menos de ~24 cm de la mano o de la herramienta) la guarda ahí: con un toque del gatillo de abajo o soltándolo después de haberla traído desde lejos; antes de soltar, la funda se enciende y aparece un fantasma dorado de la herramienta (cinturon24); con el cinturón del mundo equipado, las fundas son de cuero). **Altura:** Ajustes → Controles → «Cinturón» (De pie / Sentada / A medida) o «Cinturón aquí» en la muñeca: una mano en la cintura real y agarrar.
En VR se ven siempre los dos rayos; interactúa el de la última mano que apretó el gatillo de arriba. El rayo de la mano libre sale del frente del mando, a la altura del índice, con la pose de apuntado del mando («aim pose» de OpenXR, la misma que usan Meta y el XR Interaction Toolkit). **Agarrar de cerca:** con el mando junto a algo agarrable (a menos de 15 cm), el rayo de esa mano se esconde, el objeto lleva un contorno celeste frío y el Gatillo de abajo lo toma; sin nada cerca, el rayo permite agarrar a distancia. Si el rayo de lejos roza algo chico apoyado (una hoja, una pluma o un frasco sobre la mesa) y pega en la mesa, apunta a ese objeto. Lo que se apunta y se puede agarrar o usar lleva un **contorno crema que late suave** (también en PC, con la retícula); el dorado queda para lo que sigue en el tutorial. Con la pluma en la mano, la pluma va inclinada como una lapicera y el rayo sale por su punta. **Vista de frente** (como la Tab de PC): clic del stick derecho apuntando a un lienzo (también el de un atril, un poste, el piso o un tutorial) lo trae a flotar delante de los ojos, de frente y al alcance de la pluma (45 a 65 cm; la cámara no se mueve). Se dibuja ahí como siempre, con la pluma o con la mano. Otro clic lo devuelve exacto a su lugar, y vuelve solo al lanzarse el sello (el hechizo sale desde su lugar), si el jugador se aleja o si lo agarra. La altura de los ojos se fija una vez al empezar a jugar (1,75 m, sentado o parado; KI-171): después el movimiento real de la cabeza cuenta entero (agacharse de verdad sirve para dibujar en un atril bajo) y el botón de agacharse baja la altura del personaje (~1,05 m). Mantener el clic del stick izquierdo 2,5 s la vuelve a fijar. Girar con el stick gira en el lugar, sin mover el cuerpo (KI-189). En la terraza del tutorial, la viga y el muro bajo tienen un hueco en el medio que da por hecho agacharse/saltar. Se ven los brazos y las manos. Las hojas y cuadernos se llevan en la mano como una tabla de dibujo (tomados del punto que apuntó el rayo, la cara de la tinta hacia la cabeza) para dibujar en el aire con la pluma en la otra mano; lo pegado a la mano no empuja nada. Los lienzos grandes de atril, las cajas, las rocas y el grimorio se sostienen a distancia del punto apuntado. El stick derecho vertical los puede traer hasta ~30 cm de la mano; el grimorio y los lienzos giran para quedar de frente. Lo que se deja flotando queda quieto en el aire, con un anillo de luz tenue debajo y motas doradas que suben, hasta que se lo vuelve a agarrar o se reinicia el mundo. Al sostener un objeto cercano, cada dedo se cierra según el contacto con el objeto. Si el objeto se mueve a distancia, la mano adopta una pose de agarre. Al soltar, los dedos vuelven a abrirse cuando se libera el agarre.
| | Mapa de la torre a pantalla completa (apuntándolo, como cualquier superficie) / cerrarlo; con el cursor se tocan sus marcadores | Tab / Tab, V o Esc | — (en VR se lee apuntando con el rayo) |

En VR el rayo sale de la última mano que apretó el gatillo de arriba. En VR se ven las manos (con un puño de manga); en PC (manos31), cada mano se ve solo mientras agarra algo, arrastra, empuja o la tienen agarrada, también cortada en la muñeca y con manga. Al sostener un objeto cercano, cada dedo se cierra según el contacto con el objeto. Si el objeto se mueve a distancia, la mano adopta una pose de agarre. Al soltar, los dedos vuelven a abrirse cuando se suelta el Gatillo de abajo. Con mandos y la mano vacía, cada gatillo cierra sus dedos de forma analógica (controles21): el Gatillo de abajo, pulgar, mayor, anular y meñique; el Gatillo de arriba, el índice. En multijugador los demás ven el mismo puño.

**Manos sin mandos (Quest).** Se activa solo al dejar los mandos. El cartel «Controles con las manos» se abre solo en el tutorial, unos 3 s después de aparecer; se agarra cerrando la mano y se deja donde uno quiera, y se vuelve a abrir con «Ayuda» del reloj derecho (segundo toque) o con la nota de gestos del cinturón (manos21). Se ven los mismos brazos y manos que con mandos, con cada dedo siguiendo al real (KI-172). **Agarrar = cerrar la mano** (KI-179): llevar la mano al objeto (la palma atrae el rayo, se resalta y aparece «cerrá la mano») y cerrarla; de lejos, apuntar con la mano y cerrarla; también el cinturón. Abrir la mano quieta = soltar: cae casi quieto (las herramientas y los lienzos bajan lento); **arrojar pide un gesto claro de tirar** (manos21: abrir los dedos ya no lo lanza); **soltar un ave** = girar la palma hacia arriba y abrir la mano subiéndola suave: queda flotando con el efecto (respaldo: botón «Dejar flotando» del reloj derecho; con manos, mantener el dorso no deja flotando). El pellizco ya no agarra, salvo las herramientas de dibujo: **los lápices, plumas y pinceles también se agarran con un pellizco**, y en el cinturón vale el pellizco (manos6). **Pintar con el dedo** (KI-177): el índice tiene siempre tinta común y pinta al apoyarlo en un lienzo; las tintas de clase se cargan mojándolo en un tintero o frasco o tocando la tinta en la muñeca, y al gastarse vuelve la común. **Cambiar de herramienta:** mirar la hora con la muñeca izquierda (dorso a los ojos) = barra de objetos; tocar una celda con el índice derecho la pone en la mano y tocar la que está en la mano la guarda (mano libre para pintar); o cerrar la mano en el cinturón. Pellizco índice-pulgar de la mano principal = gatillo de arriba (usar la herramienta, botones). **Hojear (libros24):** como el gatillo de arriba con mandos, el pellizco de cualquier mano sobre el borde de una hoja la agarra y la arrastra; cerrar la mano agarra el libro o el cuaderno. **Moverse (KI-174):** mano libre (la que no es la principal, por defecto la izquierda) — pellizco índice-pulgar en el aire y arrastrar = joystick de caminar (se ve el ancla y la perilla); la velocidad sigue al arrastre con una curva suave, así que **arrastrar poco = paso fino**, y cerca de un lienzo va más despacio (manos21); señalar (índice estirado, los otros tres doblados) muestra un arco al piso y tocar el costado del dedo mayor con el pulgar teletransporta ahí (solo a piso caminable y con lugar para pararse). Mano principal: pulgar arriba (puño con el pulgar estirado) y golpe al costado = girar; golpe arriba = saltar, abajo = agacharse (manos18). Mirar la hora con la muñeca izquierda: barra de objetos; con la derecha: botones (deshacer, dejar flotando, recargar, fijar grimorio, ayuda, menú, cinturón aquí, altura, limpiar dedo, reiniciar manteniendo). Palma izquierda + pellizco = menú; adentro, para retroceder se pellizca «Volver» (B no tiene gesto). «Ayuda»: el primer toque muestra la tarjeta del momento y el segundo el cartel de controles. Las plumas se agarran (cerrando la mano o con un pellizco) para otros grosores; con una pluma en la mano, el rayo sale de su punta, igual que el trazo a distancia. **Hoja en la mano a distancia (manos21):** pellizcar la hoja o libreta con la otra mano y arrastrar hacia adelante la saca a distancia y la aleja; hacia uno la acerca y, traída del todo, vuelve a la mano. Lo sostenido a distancia se aleja o acerca con el mismo gesto (pellizco de la otra mano y arrastrar); el gesto de girar / saltar ya no mueve la distancia. **Lo que flota** (un ave soltada, algo levitado) se empuja con la palma abierta para lanzarlo, o se tira hacia uno para traerlo (manos7). **Sacudir la mano abierta** sobre la hoja borra el trazo más cercano; lejos de la hoja, limpia la tinta del dedo (manos8). Deshacer sigue en el dorso de la muñeca izquierda. **Gestos de tocar (manos4, 2026-12-07, Tamara):** con el índice estirado de la otra mano, del lado del dorso — dorso de la muñeca izquierda = deshacer; dorso de la mano derecha = soltar / siguiente herramienta, mantenerlo = arrojar (fijar el grimorio va en el botón «Fijar grimorio» del reloj derecho); dorso de la muñeca derecha = recargar, mantenerlo = cambiar de tinta. Juntar las palmas y separarlas («abrir un libro») = grimorio; un marco con pulgares e índices de las dos manos = vista de frente del lienzo (otro marco la devuelve). Con un reloj abierto, los toques en el dorso no cuentan (el índice pasa por ahí al apretar botones). Reiniciar sigue en el reloj derecho (botón, mantener) y el menú, palma izquierda a la cara + pellizco. Regla: muñeca = botón de abajo (A/X), dorso de la mano = botón de arriba (B), como en el mando de esa mano.

**Inventario:** la mano principal (derecha por defecto; se cambia en Opciones) tiene 3 slots (lápiz, goma, estampas, tinta...) y la
secundaria uno solo: lo que se agarra con E (lienzo, caja, el grimorio) y se arrastra por el mundo, siempre visible en la barra.
Con un lienzo agarrado se puede rotar, dar vuelta, dibujar sobre él y fijarlo a la pantalla (V).

**Lienzos (2026-11-18, Docs/LIENZOS_PLAN.md):** solo hay dos objetos, el **Lienzo** (1 hoja) y la **Libreta** (hasta 8 hojas), con las mismas reglas
(agarrar con E, dejar flotando con E mantenida o clic de la rueda, arrojar con Q, dar vuelta con F, mantener Tab para dibujar). Tamaños S/M/L (`CanvasRules`): hojas cuadradas 0,35/0,55/1 m y
rectangulares 0,3×0,4 / 0,5×0,7 / 1×1,4 m; libretas S de bolsillo circular (Ø 0,18 m), M la de siempre (0,24×0,32) y L (0,36×0,48).
**Pinceles (Bloque B):** lápiz, pluma y pincel son el mismo objeto con otro grosor, punta y forma (`BrushSpec`, catálogo en `BrushRules`: pluma fina 4 mm,
lápiz 8 mm, pincel 2 cm, pincel plano 4 cm, brocha 8 cm). No hay deslizador de grosor; el trazo grueso **no cambia el hechizo** (el reconocimiento rasteriza siempre
con 2 px, probado en `BrushRulesTests`) y gasta algo más de tinta. Solo la goma conserva su rueda de tamaño.
**Plumas (plumas19, 2026-12-09, Tamara):** los cinco grosores se ven como cinco plumas de mojar (Pluma fina, media, gruesa, de cincel y de cartel): se distinguen por el plumín, la laca, el esmalte y, en las tres gruesas, una pluma de ave cada vez más grande. Cada una tiene un tubito de vidrio con la tinta que baja a medida que se gasta y vuelve a subir al recargar, con el color de la tinta cargada. Punta, collider, agarre y cinturón no cambian.

**Puestos del Archivo (2026-11-19):** a la entrada del Archivo hay cuatro puestos de bazar. Todo lo exhibido es un objeto real: se agarra con E (plumas, pinceles, lienzos, libretas, sellos) o se guarda con E (frascos de tinta → cartucho de 5 usos) y el hueco repone otro solo; no hay botones. Plumas: cinco lapiceros, uno por tamaño del catálogo, con modelo propio (pluma fina, lápiz, pincel, pincel plano, brocha). Libretas: siempre 8 hojas; la S es circular y sus hojas también. Tintas: normal, poderosa (×2,5 de potencia) y resistente (sirve bajo el agua). Sellos: S, M y L vacíos (se cargan con un glifo desde el grimorio). Ver [Archivo/ARCHIVO_PLAN](Archivo/ARCHIVO_PLAN.md#estado-real-2026-11-19).
**Dirección de disparo (sin marcos):** todo lienzo dispara por el lado que mira, la cara donde se escribe. Los lienzos y libretas sueltos se dan vuelta con **F**
al dibujar. Los atriles tienen un botón con dos flechas circulares al pie del frente (apuntar + clic, gatillo de arriba en VR) que invierte el **sentido del atril** (con E al apuntarlo), o sea de
cualquier lienzo que tenga puesto; al sacar el lienzo del atril vuelve a disparar normal.
**Atriles:** hay UN solo modelo de caballete en todo el mundo (variantes solo de tamaño): un A con dos patas delante y dos atrás. Son caballetes en A (sin base, sin lápices ni herramientas: solo el lugar del lienzo y el botón de invertir), objetos físicos pesados (como las cajas): se agarran, se empujan, caen y los afecta el mundo; el lienzo puesto los sigue. El slot recibe el lienzo
que se suelta (E) o se deja flotando (E mantenida) a menos de 0,85 m; si ya había otro, se cambian. Los caballetes del tutorial tienen el mismo cuerpo y también se mueven (su lienzo va fijo y apunta a su blanco).

### Modo espectador (PC, para grabar el multijugador) — 2026-12-09

Para el video de entrega: un cliente de PC (o el Editor) entra a la sala, aprieta **F8** y pasa a ser una cámara que mira desde afuera.
No tiene avatar visible: la red lo estaciona lejos y bajo tierra. También se esconden el HUD y su cuerpo, y la entrada del juego queda cerrada.
No cambia nada de lo que viaja por la red, así que funciona con las builds ya publicadas. Sigue ocupando un lugar en la lista de jugadores.
Con `-spectator` al abrir el ejecutable entra solo. En VR no existe.

| Tecla | Acción |
|---|---|
| F8 / Esc | Entrar / salir del modo espectador |
| Tab / Shift+Tab | Siguiente / anterior toma: vuelo libre, tercera persona, primera persona, grupo, aérea, punto guardado |
| 1–9 | Seguir al jugador N, en tercera persona (o en primera, si ya estabas en primera). 0 = grupo |
| G | Director automático: cambia de toma y de jugador solo, cada 6–10 s; prioriza a quien se mueve o acaba de lanzar un hechizo y no repite enseguida |
| WASD + mouse, Q/E, Shift | Vuelo libre con inercia (bajar/subir, rápido). La rueda cambia la velocidad |
| Mouse / rueda en tomas de seguimiento | Orbitar alrededor del jugador o del grupo / acercar y alejar |
| P / Shift+P / Ctrl+P | Ir al siguiente punto guardado / guardar la vista actual (hasta 9; se guardan entre sesiones) / borrarlos |
| [ / ] | Transición más rápida / más lenta (0,2–4 s; por defecto 1,2 s) |
| H | Ocultar o mostrar el cartelito del espectador (para grabar limpio) |

Las transiciones entre tomas usan una curva suave. En primera persona, la rotación de la cabeza va suavizada para que no maree, sobre todo con jugadores en Quest.
Para grabar: Unity Recorder (en el Editor) u OBS, a 1080p60. Si faltan personas, se suman bots (ver HARNESS).

## Decisiones (2026-10-07)
1. **Auto-activación**: el hechizo se lanza solo al **cerrar el anillo**. El secundario de las herramientas es deshacer.
   Consecuencia de diseño (canon): *el anillo se cierra al final*. Si el anillo ya estaba cerrado y el sello era
   inválido, cada trazo nuevo vuelve a intentar el lanzamiento. Un sello lanzado queda **gastado** hasta que se borre
   o se vuelva a abrir el anillo.
2. **Hechizos activos simultáneos**: se define midiendo rendimiento en Quest (tarea de M3/M7). Valor provisorio: 6.
3. **El personaje recibe efectos** en el modo Libre: empujones, viento y salpicaduras. ~~No recibe daño.~~ Desde 2026-11-26
   sí recibe daño (ver Modo Libre; se apaga con la palanca del laboratorio). Los **muñecos de práctica** siguen para probar
   el daño sin arriesgarse (tela, arden; vuelven a aparecer a los 4 s).
4. **Sellos grabados en piedra** (definido):
   - Son permanentes y se reactivan tocándolos (secundario sobre el sello) o con su trigger.
   - Cooldown = `max(5 s, 2 × duración del hechizo)`.
   - **Durabilidad de 5 usos**: cada uso agrieta la piedra (visual) y al quinto se parte.
   - Un golpe de tierra o una explosión fuerte también la rompe.
   - Grabar es lento (≈ 3× el tiempo de dibujar) pero no gasta tinta.
5. **Duelo** (valores iniciales, todo en un SO de balance):
   - Vida 100 por jugador; ronda de **3 minutos**; al mejor de 3 rondas.
   - Tinta: depósito de 100 por herramienta y regeneración pasiva de 2/s. Dos tinteros en la arena recargan
     completo en 1.5 s, pero te dejan expuesto.
   - Mazo: **3 sellos preparados, 1 carga cada uno**, elegidos antes de la partida. Estamparlos es casi instantáneo.
   - Daño de referencia:
     - Impacto directo: 8–30, según `force × caudal × quality`.
     - Quemadura: 4/s mientras dura.
     - Aplastamiento con tierra o fragmentos: hasta 25.
     - Agua y viento: casi no dañan, pero empujan, derriban y rompen sellos rivales.
   - Arena circular simétrica de ~24 m de diámetro, con 4 coberturas destructibles y una fuente central.
6. **Audio**: música (ambiental en Libre, más tensa en Duelo) + SFX diegéticos (pluma, tinta, fuego, agua, viento, roturas).
7. **Tutorial**: sí, pero más adelante (después de M6).

## Preguntas abiertas
- Ninguna bloqueante. Los números del Duelo se ajustan jugando (D1).
