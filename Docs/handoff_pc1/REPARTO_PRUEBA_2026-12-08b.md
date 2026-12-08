---
tags: [handoff, coordinacion]
---
# Reparto de la prueba del 8/12, segunda lista (Tamara)

Complementa [REPARTO_PRUEBA_2026-12-08.md](REPARTO_PRUEBA_2026-12-08.md), con la misma tabla de dueños y las mismas reglas.

## Damián (se suma a lo suyo)

1. **Controles VR: agarre con gatillo.** Reemplaza el punto 3 de la primera lista donde choquen. Lo de sprint y grimorio sigue igual.
   - Al agarrar algo con el gatillo, queda en la mano mientras el gatillo siga apretado.
   - Al soltar el gatillo, las herramientas vuelven al cinturón y los objetos caen al piso.
   - El botón que antes pasaba de herramienta ahora deja el objeto flotando, con la misma lógica de «dejar flotando» que en PC.
   - Actualizá `Docs/GAME_DESIGN.md` (Controles), `Learning/GrimoireTexts.cs` y la chuleta de controles de VR.
   - La PC2 (agarre13) dejó un texto propuesto para la sección Controles: integralo con esto.
   - Coordinación con la PC2: la lógica del agarre (`Holdable` y el punto de anclaje) la cambió la PC2 en agarre13. Vos tocás el input y el
     mapeo de botones. Si necesitás un cambio en el agarre, anotalo acá.
2. **Sombras que dependen de hacia dónde se mira.** Mirando hacia un lado se ven, mirando hacia el otro no. Parece que se calculan
   según el ojo, y mal. Sospechas:
   - el ajuste de las cascadas a la cámara («stable fit» o «close fit»);
   - la distancia de sombras chica junto con el frustum de VR;
   - el culling de proyectores de sombra;
   - el bias.
   
   Va junto con el punto 2 de la primera lista (rango de iluminación de las montañas). Revisalo en PC, WEB y Quest.

## Entrega de Damián a PC1 y PC2

**PC2.** La conexión del gatillo y B toca las entradas de PlayerInteractor y el lector de libros en mano. El sprint agrega una velocidad tope de 3,9 m/s en PlayerMovement. Se reutilizan el punto de agarre y la liberación de Holdable. El agarre por gatillo confirma la identidad del objeto antes de soltarlo. Si las dos manos llevan algo, B actúa sobre la derecha. La chuleta, el grimorio y GAME_DESIGN reflejan el nuevo mapeo, el agarre a distancia hasta ~30 cm y la lista de jugadores.

**Verificado en Unity 6.3 / Windows (DX11).** Compila, EditMode 1499/1499 y StylizedLit sin errores de compilación. Con el Input System y mandos virtuales pasaron cinco comprobaciones: gatillo recoge el lápiz, soltar lo guarda, B mantenido lo deja flotando, un clic corto de L3 activa el sprint y centrar el stick lo desactiva.

**Play Smoke.** En main (dce50f32) fallaron seis chequeos de la escena y la primera corrida de damian repitió esos seis. En la corrida final siguen cinco (caja flotante de piso 2, bolos, campana, jardín de viento y vidrio de la terraza). El molino pasó. Aparecieron dos fallos que habían pasado antes: el rayo cercano al elegir Easel_Lake0_A_Canvas y los bolos con el sello. El chequeo del rayo usa VrNearGrab directamente, sin ejecutar el nuevo mapeo del mando. Resultados locales en Logs/damian-playsmoke-main.txt y Logs/harness-playsmoke.txt.

**PC1.** Los ajustes de VR consumen el perfil de VrPostProcess mediante la calidad elegida en Ajustes → Video. Bloom sigue siendo una opción independiente y el Quest conserva el postproceso apagado en Automático hasta validar el costo. Viñeta y motion blur siguen desactivados en el visor.

| Postproceso VR | Exposición | Saturación | Contraste | Bloom umbral / intensidad | Iteraciones |
|---|---:|---:|---:|---:|---:|
| Bajo | 0,10 | 8 | 8 | 1,30 / 0,18 | 3 |
| Medio | 0,17 | 12 | 12 | 1,30 / 0,30 | 3 |
| Alto | 0,24 | 16 | 16 | 1,15 / 0,42 | 4 |

- **Quest 3, GPU.** Mismo APK, escala de render, distancia de sombras, frecuencia y posición de cámara. Medir 30 s de GPU App Time con OVR Metrics o Profiler en exterior y planta baja de la torre, primero con post y bloom apagados, luego cada calidad con bloom apagado y encendido. Registrar mediana y p95 en ms, FPS y si el brillo dificulta ver tinta, manos o menú. No hay datos de GPU del visor para estos cambios todavía.
- **Sombras.** Desde la salida de la torre y el mirador del lago, fijar posición y girar la vista con el borde de sombra visible. Comparar en PC, WebGL y Quest con el mismo alcance de sombras por toma. Mirar ambos ojos en Quest y registrar la distancia y orientación donde una sombra todavía desaparece de golpe. La ladera suaviza la luz por distancia, sin subir resolución ni cascadas.
- **Mandos.** Agarrar una herramienta y una caja con gatillos separados. Soltar cada gatillo y comprobar que la herramienta vuelve al cinturón y la caja cae. Repetir sosteniendo B durante 0,4 s para ver el anillo y confirmar que se puede volver a agarrar. Probar clic corto de L3 en marcha, L3 mantenido, salto con el grimorio abierto y cambio de página con el puntero. Probar apertura de un libro de biblioteca al sostener el gatillo y cierre al soltarlo.

## PC1 (ajuste a ojo en Play, después de regenerar con la tanda 14)

La PC2 no puede entrar en Play, así que estos valores quedaron estimados. Ajustalos mirando en Play y en el visor, y anotá en `RESULTADOS_PC1.md`
qué valores dejaste y en qué archivo están. Si es un número del Build, decilo, así la PC2 lo fija en el código y no se pierde al regenerar.

1. **Piedras** (piedras-flores14):
   - **Tono y textura:** que el marrón y el mapa de normales se lean bien de cerca y de lejos.
   - **Brillo:** que ya no se vean brillantes. Era el borde de luz del shader toon; bajalo o subilo hasta que quede mate.
   - **Suavizado:** que se vea suave y que no aparezcan costuras raras.
   - **Plataformas:** PC, WEB y Quest.
2. **Barreras mágicas** (barreras14):
   - **Intensidad y velocidad:** de las runas, las ondas, las chispas y el fresnel.
   - **Comparación:** que se vean mágicas sin tapar lo que hay detrás. Compará en PC, WebGL sin HDR y Quest.
   - **Capturas:** sacalas con `capturas.cs`.
3. **Flores nuevas:**
   - que las de la torre y las cabañas no queden ni muy grandes ni muy chicas;
   - que el quemado con el pasto se vea bien.
4. **Bolos:** que se apoyen bien sobre la base y que no queden huecos.

## PC2 (tanda 14, en curso)

- **Piedras:** la textura de piedra con mapa de normales, en marrón, con normales suaves y menos brillo. También mejora la forma.
- **Flores:** pasan a las de Lucio las viejas de la torre y de las casitas, y las flores nuevas se prenden fuego.
- **Bolos de la zona de tierra:** se agrega la cara de abajo que les falta.
- **Tutorial de flotar:** la caja arranca apoyada y es el jugador el que la deja flotando.
- **Barreras mágicas:** dejan de parecer cilindros violetas y se ven más mágicas.
- **Multijugador:**
  - se puede morir y reaparecer;
  - lista de jugadores dentro del juego (la hoja del menú es de la PC1);
  - si dos jugadores dibujan en el mismo lienzo, cada uno tiene su propio trazo y ya no se unen.
- **Tooltips:** dependen de la herramienta que tenés en la mano. Por ejemplo, con un lápiz apuntando a un lienzo ya no sale «agarrar».
- **Hechizos que tiran su propio atril:** ahora lo ignoran.
