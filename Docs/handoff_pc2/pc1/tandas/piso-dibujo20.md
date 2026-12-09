# piso-dibujo20: el piso de dibujo de la torre (piso 1), rearmado

Sesión «altura», 2026-12-09. Diseño de Tamara aprobado. **Sin Build ni Play en la PC2**: compilación offline OK (Runtime, Editor y Tests.EditMode).

- **Parche:** `Logs/tanda/piso-dibujo20/piso-dibujo20.patch` (18 archivos, LF). `git apply --check` da OK sobre `origin/main` 44c63f42 y sobre el árbol de trabajo. Ninguno de los 18 archivos cambió entre 2d9a2e7b y 44c63f42.
- **Copias sueltas:** `Logs/tanda/piso-dibujo20/src/`.
- **Compilar:** `node Logs/tanda/piso-dibujo20_compilar.mjs <carpeta de salida>`.

## Qué cambia en el juego

Al llegar por la escalera (por el este), el recorrido va en sentido horario hasta la puerta (195°). Todo está en `TutorialLecternRules`.

| # | Dónde | Qué |
|---|---|---|
| 1 | 345°, mesa larga de 2,4 × 0,8 m (`SM_Mesa_240x80`) | Va de punta desde el muro, justo frente a la llegada, y **tapa el paso a propósito**: hay que rodearla por adentro. Lleva dos plumas, un lápiz y el tintero fijo de RECARGAR (con la pluma fantasma). También tiene el **libro básico nuevo «Sigilo, símbolo y círculo»**, el Tomo II, el cinturón, el farolito y un cartel de madera parado en la punta del muro. |
| 2 | 322° | Atril de calco: **el sigilo**, que es Tierra. |
| 3 | 300° | Atril de calco: **los símbolos**, que son Columna. |
| 4 | 278° | Atril de calco: **el círculo** y cómo funciona. |
| 5 | 256° | **Borrar**: rayas de más sobre el sigilo. Al lado (246°) hay un pedestal con **goma y trapo**. El cartel explica la goma (trazo a trazo), **clic der. con la pluma** para deshacer ([X] en VR) y el trapo (todo el lienzo). |
| 6 | 230° | **Atril de la tierra** (`Easel_Earth`), que hace la piedra. Ya no cae entre las patas: el atril tiene un solo poste del lado de quien dibuja. La piedra nace abajo y detrás del papel (AwayFromViewer) y cae en un **pedestal bajo con borde** (`Easel_Earth_Catch`). |

- **Atriles a 45°**, con papel fijo inclinado; la cara con tinta mira arriba, hacia quien dibuja. Cada uno tiene detrás un **cartel de madera** con el estilo de tutorial17 (helper `Note`, Lora, estático) que muestra el número y la explicación. Los números ahora van del 1 al 6 en todos.
- **Puerta del piso 1 TRABADA:**
  - Se ve un traversaño de luz azul con grapas y un candado de latón en las dos caras (hijo `Lock` de `TutorialCloth`).
  - Si se la empuja o se la agarra, **cede ±4°** y vuelve con el resorte: se nota que es física.
  - El viento, el desplazamiento y la rapidez ya no la abren. **Solo la abre un golpe** de impulso ≥ `OpenImpulse` (6), es decir, la piedra tirada. Al abrirse se apaga la traba.
- **Carteles de pared:** Ink pasa a «Seguí los atriles 1 a 6», Book a «Leé los libros de la mesa» y Cloth a «La puerta está trabada / Tirale la piedra (Q)».
- **Planta baja:** no encontré ningún texto que dijera «empujá» la puerta. La `TowerDoor` está trabada hasta que el viento mueve el sensor, así que no se puede empujar. Por eso **corregí el cartel** `Note_Tutorial_Door`: «La puerta está trabada: no se empuja / Dibujá viento en el lienzo y apuntá a la puerta». Si el texto que vio Tamara estaba en otro lado, pásenmelo.
- **Se van:** los pedestales 1 a 5 viejos del arco norte (22°-142°), las placas de pedestal, las mini pizarras de gestos del piso 1, la mesa chica de cuadernos (`NotebookTable`), sus hojas `Study_Sheet_A/B`, la silla del estudio y el caballete FBX `SM_Caballete_Torre` del atril de la tierra (no es de 45°).

## Archivos (pathspecs para el commit)

```
Assets/_Project/Editor/Map/MapTutorial.cs
Assets/_Project/Editor/Map/TowerProps.cs
Assets/_Project/Editor/Map/TowerBuilder.cs
Assets/_Project/Editor/Map/MapDetails.cs
Assets/_Project/Editor/Map/MapBelt.cs
Assets/_Project/Editor/HarnessPlaySmoke.cs
Assets/_Project/Editor/HarnessTutorials.cs
Assets/_Project/Scripts/World/TutorialCloth.cs
Assets/_Project/Scripts/World/InteractHintRules.cs
Assets/_Project/Scripts/World/VrTutorialTexts.cs
Assets/_Project/Scripts/World/Map/ClothRules.cs
Assets/_Project/Scripts/World/Map/TutorialLecternRules.cs        (nuevo; Unity crea su .meta)
Assets/_Project/Scripts/Learning/GlyphLore.cs
Assets/_Project/Scripts/Learning/LibraryBook.cs
Assets/_Project/Data/Lore/glifos.json
Assets/_Project/Tests/EditMode/InteractHintRulesTests.cs
Assets/_Project/Tests/EditMode/ClothRulesTests.cs
Assets/_Project/Tests/EditMode/TutorialLecternRulesTests.cs      (nuevo; Unity crea su .meta)
```

- **`HarnessPlaySmoke.cs` en el árbol** tiene cambios sin commitear de otra sesión. El parche aplica igual (`--check` OK), pero conviene aplicarlo antes o después de esos cambios, no a mano.
- **No toqué** `GrimoireTexts.cs` (tiene cambios de otra sesión) ni `PlayerInputReader`, y no cambié controles.

## Detalle técnico

- **`TutorialLecternRules`** (lógica pura, `Scripts/World/Map`):
  - Inclinación, alto del papel (1,05 m), poste bajo el borde de abajo y pedestal de atrás.
  - Ángulos del recorrido y `AlongPath` (paso horario desde la llegada).
  - Test que prueba que la piedra (radio 0,15-0,4) nace sin tocar el poste y encima del pedestal, para papeles de 0,45-0,6 m, y que el recorrido sigue el camino.
- **`ClothRules`:** suma `LockedSwing` (4°), `SwingLimit` y `ShouldOpenLocked` (con su test).
- **`TutorialCloth`:** campo `locked` (`SetLocked`, `Locked`). Mientras está trabada, el tope de la bisagra es ±4°, el jugador ya no la congela (la empuja hasta el tope) y solo abre con impulso. `Open` y `Rearm` restauran el tope y la traba.
- **`InteractHintRules`:** el piso 1 queda pluma/tintero → RECARGAR → **libro** → calcos → borrar → atril. Antes el libro iba después de borrar. Tests actualizados.
- **Libros:** `glifos.json` admite `"pages"` (título, cuerpo y glifo opcional que solo ilustra). `GlyphLore.BookInfo.Pages` y `LibraryBook.BuildPages` las muestran, con su colofón. El libro nuevo `basics` no enseña glifos ni cambia la etapa de `LearningFlow`.
- **Nombres conservados** para el harness, InteractHint y VR: `Tutorial_Refill`, `Trace_Earth`/`Column`/`Ring` (+ `_Paper`), `Tutorial_Erase` (+ `_Paper`), `Easel_Earth`, `Easel_Earth_Canvas`, `TutorialCloth` y `Note_Tutorial_*`. Hay un cartel nuevo, `Note_Tutorial_Final`, con su texto de VR.
- **Harness:**
  - `HarnessPlaySmoke` ahora comprueba el orden del camino, los 5 papeles a 45° y fijos, los 6 carteles, la pluma fantasma, el atril de la tierra (1,05 m, con pedestal) y la puerta trabada con candado.
  - En `HarnessTutorials` saqué el escenario «viento abre la puerta» (ya no corresponde).
  - El chequeo de `HarnessSpellTest` («puerta+tierra») queda igual: con la traba, `earth_spike` y `stone_wall` pueden dejar de abrirla (solo cuenta el golpe), mientras que `thrown_rock` debería seguir abriéndola.

## Para regenerar (coordinador, PC2)

1. Aplicar el parche, dejar que Unity compile y **correr `MapBuilder.Build()`** (la mesa, los atriles, los carteles y la puerta salen del generador).
2. Al regenerar se borran solos los restos anteriores: `NotebookTable`, `Study_Sheet_A/B`, `Easel_Wind*` y las herramientas clonadas viejas.
3. **`MapOverrides.json`:** no tiene nada del piso 1 (las herramientas `*_484_*` que figuran son de afuera). No hace falta tocarlo.
4. **Decoración:** la alfombra redonda de `TowerDecor` sigue en (0,6; 0,4), donde estaba la mesa vieja; ahora queda libre en el centro. No molesta, pero se puede mover después.

## Para probar en la PC1 (no probado: sin Play)

- Los atriles a 45° tienen que leerse bien desde 1,6 m, y los carteles detrás no deben tapar el papel.
- Hay que confirmar que la piedra del atril 6 cae dentro del pedestal con borde. Con tinta poderosa la roca es más grande; el test cubre hasta 0,4 m.
- **Tirar la piedra con Q** contra la puerta tiene que superar el impulso 6: pesa `RockMath.Mass` y se tira a la velocidad de lanzamiento. Si no alcanza, bajar `ClothRules.OpenImpulse` solo para la traba.
- Empujar la puerta: tiene que moverse un poco y volver.
- VR: los textos nuevos de los carteles 1, 5 y 6.
