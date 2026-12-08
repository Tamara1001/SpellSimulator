---
tags: [plan, ui, controles, vr]
---
# Plan (APROBADO por Tamara el 2026-12-07): aprender los controles al arrancar, sin llenar todo de carteles: 2026-12-07

Sesión `hud-ui` (PC2). Pedido de Tamara: al empezar tiene que quedar MUY claro qué hace cada botón (o tecla), pero sin popups ni hovers
por todos lados. Mockup: [R5_arranque.svg](Capturas/hud/R5_arranque.svg). Ya hecho, sin plan previo porque eran bugs: los avisos de
acción en VR (vibra + «[X] Deshacer» junto a la mano; si no se puede, vibración doble y «[X̶] Nada que deshacer» en gris), ver
`Logs/tanda/hud-ui.md`.

## La idea: una chuleta que se va borrando sola

**VR.** Las primeras veces, al levantar una mano a la vista aparece junto a la muñeca una **chuleta chica** (3 o 4 renglones) con los
botones de **esa** mano que todavía no usaste: «[X] Deshacer», «[Y] Grimorio · mantener: reiniciar», «[Stick] Caminar». La de la derecha:
«[Gatillo] Dibujar», «[Agarre] Agarrar», «[B] Otro objeto · mantener: arrojar». No hace falta ningún gesto: alcanza con mirar la mano.
- **Cada renglón se apaga solo** después de usar ese botón **2 veces con éxito** (lo cuenta el mismo aviso de acción de arriba): se
  tilda, se desvanece y no vuelve. Cuando la mano no tiene renglones pendientes, la chuleta deja de aparecer.
- **Solo lo que sirve ahora:** «[X] Deshacer» aparece después del primer trazo, «[B] Otro objeto» cuando llevás dos cosas,
  «Mojar la pluma en el frasco» cuando la pluma se queda sin tinta. Así, al principio, cada mano muestra 2 o 3 renglones.
- **Se puede volver a ver:** en *Controles y ayuda* (grimorio y menú) está la lista completa por dispositivo, con el botón «Volver a
  mostrar las ayudas», que pone los contadores en cero. La ayuda de la palma derecha (`VrHandHelp`) sigue como está.

**PC.** Mismo criterio con las teclas: las pistas del panel de contexto («Clic Dibujar · R Recargar · Rueda Grosor…») hoy están
siempre. Con este cambio, cada pista se apaga después de usar esa tecla 2 veces, y el panel queda con el nombre de la herramienta y la
tinta. Las pistas junto a la mira («E Agarrar») se quedan, porque dicen qué se puede hacer con lo que mirás. También vuelven con
«Volver a mostrar las ayudas».

## Cómo se arma

1. **`ControlHintProgress`** (lógica pura + test EditMode): cuenta los usos con éxito por acción y por dispositivo (PC / mandos / manos),
   umbral 2, y guarda en `PlayerPrefs`. Se alimenta de `ActionFeedback.Done` (ya existe) y de las acciones de PC.
2. **`VrControlCheatSheet`** (VR): una `VrCard` por mano junto a la muñeca, con la misma estética que la ayuda de la palma. Aparece si
   la mano está a la vista (como la barra de la muñeca, pero sin pedir el dorso) y quedan renglones pendientes. Si la barra de la
   muñeca está abierta, se esconde.
3. **HUD de PC:** `HudController` filtra las pistas ya aprendidas (dueña: vr-menu-ui).
4. **Textos e íconos** con los tokens de `ControlGlyphs` (`{deshacer}`, `{grimorio}`; dueña: info-tutoriales, E2) para no escribir
   botones a mano. La lista de qué renglón va en cada mano sale de `Data/Info/controles.json`.
5. **Botón «Volver a mostrar las ayudas»** en Controles y ayuda (menú: vr-menu-ui; grimorio: grimorio-rework).

**Verificación:** test EditMode del contador (umbral, por dispositivo, reinicio), un chequeo del smoke (con progreso en cero, la
chuleta tiene renglones; después de 2 usos simulados, uno menos), capturas en el Editor de la chuleta de cada mano, y la prueba de
Tamara en el Quest: ¿entiende cada botón sin explicación?
**Costo:** un día entre las tres sesiones. Necesita los tokens de E2 (o se arranca con los textos fijos y se cambian después).

## Decisiones (2026-12-07)

1. **2 usos con éxito** apagan un renglón (decidió el coordinador: Tamara no entendió la pregunta).
2. **La chuleta aparece al mirar la mano** (Tamara).
3. **PC: algunas pistas se apagan y otras no** (Tamara: «evaluar»). Criterio: se apaga lo obvio y frecuente; se queda lo raro o lo que importa
   en el momento justo.
   - **Se apagan** (2 usos): `Clic` (dibujar / borrar / limpiar), `Clic der.` (deshacer), `Rueda` (grosor / tamaño).
   - **Se quedan siempre**: `R` (tinta: hace falta justo cuando se acaba, y puede pasar media hora sin usarla), `V` (cambiar tinta,
     rara), `Q` (arrojar: rara, y si no sabés que existe no la descubrís), `Tab` (vista completa) y las pistas junto a la mira
     (`E Agarrar`: dicen qué se puede hacer con lo que mirás).
4. **Volver a mostrar:** en *Ajustes > Juego*, fila «Ayudas de controles» con el valor «Volver a mostrar» (pone los contadores en cero).
   Va en el menú porque ahí ya están las filas de ajustes; en el grimorio, cuando grimorio-rework lo sume.

## Cómo quedó armado (tanda hud-ui2)

- La chuleta va **en el mismo cartel de cada mano** que el de la herramienta (bug A de la build): la mano principal muestra la herramienta
  (nombre, tinta, grosor) y abajo los renglones pendientes; la otra mano, lo que sostiene (si hay) y sus renglones. Así hay un solo cartel
  por mano, siempre en el mismo lugar, y no se pisa con el aviso de botón (que sale arriba de la mano).
- Con las manos rastreadas no hay renglones de botones (los botones de la muñeca ya dicen qué hacen).
- Los usos se cuentan solos: los avisos de botón (`ActionFeedback.Done`) y `ControlHintTracker` (dibujar, agarrar, abrir el grimorio y,
  en PC, la rueda), sin tocar el input.
