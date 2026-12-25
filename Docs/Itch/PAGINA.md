# La página de itch.io de Glyph Atelier

Todo lo que hay que cargar en la página que ya existe ([README](../../README.md)), en el orden del formulario (**Edit game**).
Los archivos del juego se suben aparte: [SUBIR.md](SUBIR.md).

> **Lo que hoy está desactualizado en la página publicada (vista el 2026-12-25):** la descripción ofrece un «duelo 1 contra 1», y el
> modo Duelo está apagado en el juego (`GameFeatures.DuelEnabled`). Además no tiene los controles ni cómo instalar en Quest. Las descripciones de abajo ya lo corrigen.

## Orden de carga

1. **Antes de tocar la página:** probar las dos builds en limpio (Windows en otra carpeta, APK en el visor). Ver la lista del final.
2. Subir los archivos con butler ([SUBIR.md](SUBIR.md)).
3. **Edit game**: título, frase corta, clasificación, tipo, estado y precio (tabla de abajo).
4. **Uploads**: revisar que `windows` tenga tildado Windows y `android`, Android. Si queda la versión web, que siga tildado «This file will be played in the browser».
5. **Description**: botón `<>` (HTML) y pegar el bloque en español; debajo, el bloque en inglés.
6. **Genre**, **Tags** y **AI disclosure**.
7. **Cover image** y **Screenshots**.
8. Pestaña **Metadata**: idiomas, entradas, multijugador, licencia.
9. **Save & view page → Edit theme**: colores, banner, fondo y Embed BG.
10. Mirarla en una ventana de incógnito y desde el celular; bajar cada archivo y abrirlo.

## Campos

| Campo | Qué poner |
| --- | --- |
| Title | **Glyph Atelier** (hoy dice «Glyph Atelier: SpellSimulator»; en el menú y el logo es solo «Glyph Atelier») |
| Short description | **La magia se dibuja: trazá un sello, cerrá el anillo y mirá cómo reacciona el mundo. PC y VR.** |
| Short description en inglés | Draw a seal, close the ring and watch the world react. A magic sandbox for PC and VR. |
| Classification | Games |
| Kind of project | **HTML** si se deja la versión web; **Downloadable** si van solo Windows y Quest. *(Decide Tamara, ver abajo)* |
| Release status | Hoy está en **Released**. El menú del juego dice «v0.6 · prototipo»: lo coherente es **In development** o **Prototype**. *(Decide Tamara)* |
| Pricing | **No payments** o **$0 or donate**. *(Decide Tamara; hoy es gratis)* |
| Platforms (en cada archivo) | `windows` → Windows · `android` → Android |
| Embed options (solo si queda la web) | Embed in page, 1280 × 720, con **Fullscreen button**. Sin Mobile friendly |
| Genre | Simulation |
| Adult content | No |
| Languages | Spanish (Latin America). **No** marcar inglés: el juego está solo en español |
| Inputs | Keyboard, Mouse, Gamepad, Oculus Quest |
| Multiplayer | En red, de 1 a 4 jugadores |
| Average session | About a half-hour (como está) |
| Made with | Unity, Blender |
| Code license | GNU GPL v3 (como está) |
| Community | Comments |

### Tags

Son hasta 10. No repetir el género ni «multiplayer» (itch pide que eso vaya en Metadata):

`magic` `drawing` `sandbox` `physics` `fantasy` `virtual-reality` `first-person` `3d` `low-poly` `open-source`

De repuesto: `exploration`, `wizards`. No usar el nombre de la obra que inspira el proyecto como tag: es marca de otros.

### Imágenes

| Dónde | Archivo |
| --- | --- |
| Cover image | `GlyphAtelier_Portada_Animada_630x500.gif` (2,7 MB). Fija: `portada_630x500.png` |
| Screenshots, en este orden | `capturas/` del 1 al 6 (itch recomienda de 3 a 5: si sobra una, sacar la 4) |
| Edit theme → Banner | `banner_960.png` |
| Edit theme → Background | `fondo_pagina.png`, **repetido** (repeat / tile) |
| Edit theme → Embed BG | `fondo_embed.png` (solo se ve si queda la versión web) |
| Devlog, prensa, tráiler | `hero_1920x1080.png` |
| Enlaces y redes | `social_1200x630.png` |
| Logo suelto | `logo.png`, transparente. Pensado para fondo oscuro; sobre claro lo sostiene un halo violeta |
| Favicon | `favicon_32/64/256.png`. itch no deja cambiar el de la página: sirven para una web propia o como ícono de la app |

### Colores (Edit theme)

Salen del juego: tinta, rúbrica y violeta del grimorio sobre pergamino.

| Campo | Color | Contraste sobre BG2 |
| --- | --- | --- |
| BG | `#1b1230` (el mismo de `fondo_pagina.png`) | |
| BG2 (la hoja), alfa 100 % | `#f6ead0` | |
| Text | `#3b2112` | 12,5 : 1 |
| Headers | `#7a1f14` | 8,7 : 1 |
| Link | `#5b3285` | 7,9 : 1 |
| Button | `#5b3285`, letra blanca | 9,4 : 1 (con el blanco) |

Letras: **Lora** para títulos y **Nunito** para el texto, las mismas del juego (están en Google Fonts).

## Descripción en español

```html
<p><strong>La magia se dibuja.</strong> Agarrá una pluma, trazá un sigilo, rodealo de signos y cerrá el anillo: el hechizo sale de tu propio dibujo. No hay un botón de «lanzar fuego».</p>
<p>Glyph Atelier es un sandbox de hechicería en primera persona, para PC y para Meta Quest. Una red neuronal que corre en tu equipo, sin internet, reconoce lo que dibujaste, y el mundo responde con físicas: el fuego quema la madera y el pasto, el agua lo apaga, el viento arrastra lo que está suelto y la tierra levanta muros.</p>
<h2>Cómo es un sello</h2>
<ul>
<li><strong>El sigilo</strong>, al centro, elige el elemento: fuego, agua, tierra, viento, luz y otros por descubrir.</li>
<li><strong>Los signos</strong>, alrededor, le dan forma y rumbo: columna, dispersión, levitación, atracción...</li>
<li><strong>El anillo</strong> lo cierra todo y lo lanza. Cuanto más grande, más fuerte. Si lo dejás abierto, el sello queda listo y te espera.</li>
</ul>
<p>El trazo importa: el tamaño, la prolijidad y la posición cambian el resultado.</p>
<h2>Qué podés hacer</h2>
<ul>
<li>Aprender en la torre y después recorrer el valle: el lago, las zonas de cada elemento y los portales de anillos que giran.</li>
<li>Descubrir glifos leyendo libros, o dibujándolos bien antes de que nadie te los enseñe.</li>
<li>Dibujar en papeles, pizarras, piedras, el piso y las paredes.</li>
<li>Guardar tus propios hechizos y volver a usarlos con un sello.</li>
<li>Probar combinaciones en el laboratorio, con cajas, viento y fuego a medida.</li>
<li>Cambiar la ropa, el pelo y la cara de tu personaje frente al espejo.</li>
<li>Agarrar, apilar, tirar y romper casi todo. El mundo se puede reiniciar cuando quieras.</li>
</ul>
<h2>Multijugador</h2>
<p>Creá una sala desde el menú y compartí el código, o entrá a una sala abierta. Hasta 4 personas en el mismo mundo, desde PC o Quest: se ven los dibujos y los hechizos de todos. Necesita internet, y todos tienen que tener <strong>la misma versión</strong> del juego.</p>
<h2>Controles en PC</h2>
<ul>
<li><strong>WASD</strong> y mouse: moverte y mirar. <strong>Shift</strong>: correr. <strong>Espacio</strong>: saltar. <strong>C</strong>: agacharte</li>
<li><strong>E</strong>: agarrar o soltar. Mantenida: dejarlo flotando</li>
<li><strong>Clic izquierdo</strong>: dibujar o usar la herramienta. <strong>Ctrl+Z</strong> o <strong>G</strong>: deshacer</li>
<li><strong>Clic derecho + mouse</strong>: girar lo que llevás. <strong>Rueda</strong>: acercarlo o alejarlo. <strong>F</strong>: dar vuelta la hoja</li>
<li><strong>Tab</strong>: ver el lienzo de frente. <strong>Alt izquierdo</strong>: zoom</li>
<li><strong>R</strong>: recargar tinta. <strong>V</strong>: cambiar de tinta. <strong>1, 2, 3</strong>: tus herramientas. <strong>Q</strong>: arrojar (mantenida, más lejos)</li>
<li><strong>T</strong>: grimorio. <strong>Esc</strong>: menú y ajustes. <strong>Retroceso</strong>: reiniciar el mundo</li>
</ul>
<p>Las teclas se cambian en Ajustes → Teclas. También se juega con mando.</p>
<h2>Controles en Meta Quest</h2>
<ul>
<li><strong>Stick izquierdo</strong>: caminar; un toque mientras caminás, correr. <strong>Stick derecho</strong>: girar, saltar (arriba) y agacharte (abajo)</li>
<li><strong>Gatillo de abajo</strong> (dedo mayor): agarrar, de cerca o con el rayo</li>
<li><strong>Dibujar</strong>: apoyá la punta en el papel. De lejos, <strong>gatillo de arriba</strong> (índice), que también aprieta botones</li>
<li><strong>A</strong>: recargar tinta; mantenido, cambiarla. <strong>X</strong>: deshacer. <strong>B</strong> mantenido: dejar flotando lo que tenés</li>
<li><strong>Y</strong>: grimorio. <strong>Botón de menú</strong> (izquierdo): pausa</li>
<li><strong>Girá la muñeca</strong> como para mirar la hora: a la izquierda, tus objetos; a la derecha, las acciones</li>
</ul>
<p>También se puede jugar solo con las manos: dejá los mandos y aparece un cartel con los gestos.</p>
<h2>Cómo instalarlo</h2>
<p><strong>Windows (64 bits):</strong> descargá el zip, descomprimilo entero en una carpeta y abrí el .exe. Si Windows avisa que no conoce la aplicación, es porque el juego no tiene firma digital: «Más información» → «Ejecutar de todas formas».</p>
<p><strong>Meta Quest (APK):</strong></p>
<ol>
<li>Activá el modo de desarrollador del visor desde la app Meta Horizon del teléfono (hace falta una cuenta de desarrollador de Meta, que es gratis) y reinicialo.</li>
<li>Conectalo a la computadora por USB y, con el casco puesto, aceptá «Permitir depuración USB».</li>
<li>Instalá el APK con Meta Quest Developer Hub (arrastralo a la ventana del visor), con SideQuest o con <code>adb install -r</code> y el nombre del archivo.</li>
<li>En el casco: Biblioteca → filtro → «Orígenes desconocidos» → SpellSimulator. Ya podés desconectar el cable.</li>
</ol>
<h2>Antes de jugar</h2>
<ul>
<li>Es un <strong>prototipo</strong> en desarrollo: va a haber errores.</li>
<li>El juego está solo en español.</li>
<li>En Quest el rendimiento todavía se está mejorando. Si sentís mareo o tirones, bajá la calidad en Ajustes y descansá.</li>
<li>¿Va lento en PC? Ajustes → Rendimiento tiene niveles de calidad.</li>
</ul>
<p><strong>Contanos en los comentarios:</strong> ¿qué hechizo te salió primero y cuál no hubo forma de que saliera?</p>
<h2>Créditos</h2>
<p><strong>Tamara D'Angelo</strong>: producción, programación, físicas, VR y QA. <strong>Damián</strong>: 3D y postprocesado. <strong>Lucio</strong>: arte 2D, texturas, partículas, VFX, UI/UX y sonido. <strong>Alejo</strong>: testeo, libros, tutorial y mapa.</p>
<ul>
<li>Basado en <a href="https://github.com/cosykid/wha-spell-simulator">wha-spell-simulator</a>, de cosykid (Langkee Hong), GPL v3: de ahí vienen el modelo que reconoce los glifos, el diccionario y la lógica de los hechizos.</li>
<li>Modelo de brazos: mrgyarmati, <a href="https://creativecommons.org/licenses/by/4.0/">CC BY 4.0</a>, modificado.</li>
<li>Árboles: <a href="https://quaternius.com">Quaternius</a> (CC0). Texturas de base: <a href="https://polyhaven.com">Poly Haven</a> (CC0).</li>
<li>Sonidos: <a href="https://kenney.nl">Kenney</a> (CC0), sonidos del equipo y otros sintetizados para el juego. Música: del equipo.</li>
<li>Letras Lora y Nunito (SIL Open Font License). Íconos de manos adaptados de Tabler Icons (MIT, © Paweł Kuna).</li>
<li>Hecho con Unity 6 y Blender.</li>
</ul>
<p>Software libre bajo <strong>GPL v3</strong>: el <a href="https://github.com/Tamara1001/SpellSimulator">código fuente</a> está en GitHub.</p>
<p>Proyecto no oficial, hecho por fans e inspirado en la magia dibujada de <em>Witch Hat Atelier</em>. No está afiliado, respaldado ni patrocinado por sus creadores ni editores; sus nombres y marcas pertenecen a sus titulares.</p>
```

## Descripción en inglés

```html
<hr>
<p><strong>Magic is drawn.</strong> Pick up a pen, trace a sigil, surround it with signs and close the ring: the spell comes out of your own drawing. There is no "cast fire" button.</p>
<p>Glyph Atelier is a first-person magic sandbox for PC and Meta Quest. A neural network running on your own device, with no internet needed, recognizes what you drew, and the world answers with physics: fire burns wood and grass, water puts it out, wind drags anything loose and earth raises walls.</p>
<p><strong>Please note: the game itself is only in Spanish for now.</strong></p>
<h2>What a seal is made of</h2>
<ul>
<li><strong>The sigil</strong>, in the center, picks the element: fire, water, earth, wind, light and others to discover.</li>
<li><strong>The signs</strong>, around it, give it shape and direction: column, dispersion, levitation, pull...</li>
<li><strong>The ring</strong> closes it all and casts it. The bigger the ring, the stronger the spell. Leave it open and the seal stays ready, waiting for you.</li>
</ul>
<p>Your strokes matter: size, neatness and position change the result.</p>
<h2>What you can do</h2>
<ul>
<li>Learn in the tower, then explore the valley: the lake, an area for each element and portals with spinning rings.</li>
<li>Discover glyphs by reading books, or by drawing them right before anyone teaches you.</li>
<li>Draw on paper, boards, stones, floors and walls.</li>
<li>Save your own spells and use them again with a stamp.</li>
<li>Try combinations in the laboratory, with crates, wind and fire set up your way.</li>
<li>Change your character's clothes, hair and face at the mirror.</li>
<li>Grab, stack, throw and break almost everything. You can reset the world at any time.</li>
</ul>
<h2>Multiplayer</h2>
<p>Create a room from the menu and share the code, or join an open room. Up to 4 people in the same world, on PC or Quest, seeing each other's drawings and spells. It needs an internet connection, and everyone must have <strong>the same version</strong> of the game.</p>
<h2>PC controls</h2>
<ul>
<li><strong>WASD</strong> and mouse: move and look. <strong>Shift</strong>: run. <strong>Space</strong>: jump. <strong>C</strong>: crouch</li>
<li><strong>E</strong>: grab or drop. Hold it to leave the object floating</li>
<li><strong>Left click</strong>: draw or use the tool. <strong>Ctrl+Z</strong> or <strong>G</strong>: undo</li>
<li><strong>Right click + mouse</strong>: rotate what you hold. <strong>Wheel</strong>: bring it closer or push it away. <strong>F</strong>: flip the sheet</li>
<li><strong>Tab</strong>: face the canvas. <strong>Left Alt</strong>: zoom</li>
<li><strong>R</strong>: refill ink. <strong>V</strong>: change ink. <strong>1, 2, 3</strong>: your tools. <strong>Q</strong>: throw (hold to throw farther)</li>
<li><strong>T</strong>: grimoire. <strong>Esc</strong>: menu and settings. <strong>Backspace</strong>: reset the world</li>
</ul>
<p>Keys can be changed in Ajustes → Teclas (Settings → Keys). Gamepads work too.</p>
<h2>Meta Quest controls</h2>
<ul>
<li><strong>Left stick</strong>: walk; click it while walking to run. <strong>Right stick</strong>: turn, jump (up) and crouch (down)</li>
<li><strong>Grip</strong>: grab, up close or with the ray</li>
<li><strong>Draw</strong>: touch the paper with the tip. From afar, use the <strong>trigger</strong>, which also presses buttons</li>
<li><strong>A</strong>: refill ink; hold to change it. <strong>X</strong>: undo. Hold <strong>B</strong>: leave what you hold floating</li>
<li><strong>Y</strong>: grimoire. <strong>Menu button</strong> (left): pause</li>
<li><strong>Turn your wrist</strong> as if checking the time: items on the left one, actions on the right one</li>
</ul>
<p>You can also play with just your hands: put the controllers down and a card with the gestures shows up.</p>
<h2>How to install</h2>
<p><strong>Windows (64-bit):</strong> download the zip, extract all of it to a folder and open the .exe. If Windows says it does not recognize the app, that is because the game has no digital signature: "More info" → "Run anyway".</p>
<p><strong>Meta Quest (APK):</strong></p>
<ol>
<li>Turn on developer mode for your headset in the Meta Horizon phone app (it needs a free Meta developer account) and restart it.</li>
<li>Connect it to your computer over USB and, wearing the headset, accept "Allow USB debugging".</li>
<li>Install the APK with Meta Quest Developer Hub (drag it onto the device window), SideQuest, or <code>adb install -r</code> plus the file name.</li>
<li>In the headset: Library → filter → "Unknown sources" → SpellSimulator. You can unplug the cable now.</li>
</ol>
<h2>Before you play</h2>
<ul>
<li>This is a <strong>prototype</strong> in development: expect bugs.</li>
<li>Performance on Quest is still being worked on. If you feel dizzy or notice stutter, lower the quality in Ajustes (Settings) and take a break.</li>
<li>Slow on PC? Ajustes → Rendimiento (Settings → Performance) has quality levels.</li>
</ul>
<h2>Credits</h2>
<p><strong>Tamara D'Angelo</strong>: production, programming, physics, VR and QA. <strong>Damián</strong>: 3D and post-processing. <strong>Lucio</strong>: 2D art, textures, particles, VFX, UI/UX and sound. <strong>Alejo</strong>: testing, books, tutorial and map.</p>
<ul>
<li>Based on <a href="https://github.com/cosykid/wha-spell-simulator">wha-spell-simulator</a> by cosykid (Langkee Hong), GPL v3, the source of the glyph recognition model, the dictionary and the spell logic.</li>
<li>Arms model: mrgyarmati, <a href="https://creativecommons.org/licenses/by/4.0/">CC BY 4.0</a>, modified.</li>
<li>Trees: <a href="https://quaternius.com">Quaternius</a> (CC0). Base textures: <a href="https://polyhaven.com">Poly Haven</a> (CC0).</li>
<li>Sounds: <a href="https://kenney.nl">Kenney</a> (CC0), sounds by the team and others synthesized for the game. Music: by the team.</li>
<li>Lora and Nunito typefaces (SIL Open Font License). Hand icons adapted from Tabler Icons (MIT, © Paweł Kuna).</li>
<li>Made with Unity 6 and Blender.</li>
</ul>
<p>Free software under <strong>GPL v3</strong>: the <a href="https://github.com/Tamara1001/SpellSimulator">source code</a> is on GitHub.</p>
<p>Unofficial fan project inspired by the drawn magic of <em>Witch Hat Atelier</em>. Not affiliated with, endorsed or sponsored by its creators or publishers; names and trademarks belong to their owners.</p>
```

## Requisitos

- **Windows de 64 bits**, con mouse y teclado o mando. No hay una medición en equipos modestos: no publicar un mínimo hasta probarlo.
- **Meta Quest:** el APK pide Android 12L (API 32) y ARM64. El manifiesto incluye Quest 3, 3S, Pro y 2. En Quest 3 se midió por debajo de
  72 cuadros (KI-253) y las mejoras del 17/12 están sin medir; en Quest 2 **no se probó**. Por eso la página dice «se está mejorando».
- **Internet:** solo para jugar en sala.

## Decisiones de Tamara

### Uso de IA (AI disclosure)

itch lo pregunta y etiqueta la página. Hoy está declarada IA en código, gráficos y sonidos. Los hechos, según el repositorio:

| Categoría de itch | Qué hay |
| --- | --- |
| Code | El proyecto se desarrolló con asistencia de Claude Code (lo dice el README) |
| Graphics | Con ayuda de Claude: scripts de texturas de detalle, modelos hechos con scripts de Blender, íconos y estas imágenes. El arte 2D, las texturas del suelo y la torre y el follaje son de Lucio; en los créditos del menú, Damián figura en 3D |
| Sounds | Parte de los efectos sale de un script de síntesis (`Tools/Audio`), sin IA generativa de audio. La música es del equipo: confirmar con quien la hizo |
| Text & Dialog | Hubo ayuda en carteles, libros y en los textos de esta página. **Hoy no está declarada**: conviene sumarla |

La red que reconoce los glifos clasifica dibujos, no genera contenido.

### Otras

- **¿Sigue la versión web?** Si no se rehace junto con Windows y Quest, queda vieja y no puede entrar a las mismas salas. Opciones: rehacerla o esconderla y pasar a Downloadable.
- **Estado y precio:** ver la tabla de campos.
- **Origen de los sonidos de `Audio/Equipo` y de los 3 temas de `Audio/Music`:** el repositorio dice «del equipo» (los sonidos los pasó Lucio), pero no anota de dónde salió cada archivo ni su licencia. Confirmarlo antes de publicar.
- **Enlace al modelo de brazos:** CC BY pide enlazar la obra si se puede, y el repositorio no guarda la dirección original. Si alguien la tiene, va en la descripción y en `NOTICE.md`.
- **Mascota:** la descripción no la nombra porque el nombre que usa el proyecto viene de la obra original.

## Licencias que viajan con el juego

La GPL v3 y la MIT piden que el texto acompañe a la descarga: poner `LICENSE` y `NOTICE.md` junto al .exe (paso incluido en [SUBIR.md](SUBIR.md)).
La descripción enlaza el código fuente: el repositorio tiene que estar público y con el commit de esa build subido.

## Capturas

Las seis son del juego, sin retoque, a 1280 × 720. Muestran lugares, no magia: falta lo más importante. Dos (4 y 5) son de unas horas antes
del cambio de árboles del 8/12; se nota solo por las ventanas y sobre las almenas.

**Para sacar en la PC1**, a 1920 × 1080, calidad Ultra, sin mira, HUD ni carteles de depuración, después del Build del mapa:

1. **Dibujando un sello** en primera persona: la mano con la pluma, el anillo casi cerrado y la tinta visible. Es la que más hace falta; va primera.
2. **Fuego** lanzado sobre el pasto o unas cajas, con la torre atrás.
3. **Agua**: el chorro en arco sobre el lago o apagando un fuego, con vapor.
4. **Tierra o viento**: un muro que sale del piso, o cajas en el aire.
5. **Multijugador**: dos o tres personajes con ropa distinta, dibujando o lanzando.
6. **VR**: vista desde el visor con las dos manos, el grimorio abierto y un papel.
7. **El portal** abierto, con los anillos y el destino del otro lado.
8. **El valle desde arriba**, con los árboles nuevos y el lago. Reemplaza además la foto de base de hero, banner, social y embed.

Con las nuevas: cambiar la lista `CAPTURAS` (y `FOTO`, `TORRE`, `LUCES`, `LAGO`) en `Tools/Promo/armar_itch.cjs` y volver a correrlo.

## Antes de publicar

1. En una PC sin el proyecto: bajar el zip, abrir, dibujar un sello y lanzarlo.
2. Instalar el APK bajado de itch en el visor; mirar que arranque en VR y que se pueda dibujar.
3. Con las dos builds, entrar a la misma sala desde PC y Quest.
4. Escribir en «Novedades» solo lo probado.
