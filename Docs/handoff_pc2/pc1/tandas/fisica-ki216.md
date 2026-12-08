# fisica-ki216 — bolos (KI-203) y molino (KI-204) del smoke de bacef0ef

Compilado fuera de Unity contra HEAD 8d017362 (origin/pc2): Runtime, Editor y Tests EditMode OK. **Necesita regenerar el mapa y Build**,
porque se mueven el murito y su atril. El smoke no cambia.

## KI-203 bolos: «voltea 3/6 y los B se mueven» (también con el sello de verdad)
**Causa: el juguete no.** El murito de crush de info8 (`Tut_Earth_CrushWall`, b6777b47, entró en bacef0ef) quedó en (2,7; 4,2) del taller.
Esa posición está arriba de los bolos y de la línea de la roca:
- el murito ocupa x 2,1–3,3 y z 4,05–4,35;
- los bolos A ocupan x 3,13–3,65 y z 4,14–4,66, así que **un bolo A (3,13; 4,14) nace adentro del murito** y otro queda pegado;
- la roca de la rampa baja por z = 4,4 ± 0,28, así que **pega en la esquina del murito**.

Al cargar, el bolo metido adentro sale despedido y cuenta como caído. La roca rebota en el murito: voltea solo una parte de los A y desvía piezas hacia los B, por eso `B quietos` da False. Con el sello de verdad pasa lo mismo, porque la roca sigue el mismo camino.

**Arreglo:** el murito pasa a (2,7; 3,4). Su papel queda en (2,7; 1,3; 2,0) y quien dibuja en (2,7; 0; 1,2): siguen a 1,4 m, igual que antes.
- **Distancias nuevas:** hay 0,5 m de margen con los bolos A y con la roca, 1,6 m con el muro del fondo y 0,5 m con la caja C. Todo lo de `EarthCrushLessonTests` se sigue cumpliendo.
- **Test nuevo** `BowlingLaneClearTests`: el murito tiene que quedar fuera de la línea de los bolos.
- **Para info-tutoriales:** se movieron su blanco y su atril de `earth.crush`. El chequeo del murito en HarnessTutorials lee las posiciones del catálogo, así que no hay que tocarlo.
- **Riesgo que queda:** la roca de pulverizar (`Tut_Earth_CrushRock`, en −2,5; 4,0) también está sobre la línea z 4,4, pero 6 m más allá de los bolos. El smoke espera solo hasta que caen los bolos, así que no debería influir. Si la PC1 ve la roca de los bolos rodar hasta ahí, conviene correrla a z ≤ 3,6.

## KI-204 molino: «sube el balde pero el reinicio no lo baja»
**Causa: el juguete.** `Windmill.Stop` frenaba el giro y ponía el balde en 0, pero dejaba el rotor corrido sobre su eje por el último empuje del viento del smoke.
- En los pasos de física siguientes, ese corrimiento vuelve a dar par. Desde t3fix2 el par es 4000 N·m/m, diez veces más que antes.
- El rotor arranca de nuevo antes del `LateUpdate`, y en un cuadro con el tiempo acelerado el balde ya pasa los 0,05 m que mira el chequeo.
- En el juego pasa lo mismo: después de un reinicio con viento, el molino puede volver a girar solo.

**Arreglo:** `Stop` ahora frena el rotor (giro y velocidad), lo devuelve a su lugar de reposo sobre el eje y baja el balde en el momento.
El chequeo está bien, no se toca.

## Archivos (origen → destino)
| Origen (`Logs/tanda/fisica-ki216/`) | Destino (`Assets/_Project/`) |
|---|---|
| `Scripts/World/Windmill.cs` | `Scripts/World/Windmill.cs` |
| `Scripts/World/Map/TutorialChallenges.cs` | `Scripts/World/Map/TutorialChallenges.cs` (solo `EarthCrushWallAt` y el atril de `earth.crush`) |
| `Tests/EditMode/BowlingLaneClearTests.cs` (nuevo) | `Tests/EditMode/BowlingLaneClearTests.cs` |

Instalar desde la raíz: `node Logs/tanda/fisica-ki216/instalar.cjs`. Verifica que esos archivos no hayan cambiado desde 8d017362. **Después:** regenerar el mapa (MapBuilder.Build) y Build.

Nota para la PC2: en el árbol hay una instalación de fisica-romper2 en staging (`TowerShellTests.cs` y otros) que no hice yo y que no toqué. El `compilar.mjs` de esta tanda deja afuera los archivos agregados que no están en HEAD.

## Mensaje de commit
```
Física: bolos y molino del smoke (KI-216): el murito de crush sale de la línea de los bolos y el reinicio deja el rotor en su lugar

El murito de earth.crush pisaba los bolos A y la línea de la roca (un bolo nacía adentro): pasa a z 3,4 con su atril.
Windmill.Stop devuelve el rotor a su reposo sobre el eje: el corrimiento del último empuje lo volvía a hacer girar y
subía el balde después del reinicio. Test BowlingLaneClearTests.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## Chequeos para la PC1
1. Compila; tests EditMode verdes (`BowlingLaneClearTests` y `EarthCrushLessonTests`).
2. Después de regenerar el mapa, en `HarnessPlaySmoke`:
   - los 3 chequeos KI-203: bolos, sello de verdad y atriles;
   - «KI-204: el molino… el reinicio lo baja».
3. `HarnessTutorials`: `earth.crush` sigue rompiendo el murito desde su atril nuevo.
4. A mano: mirar que el murito y su atril no queden encima de otra cosa del taller.
