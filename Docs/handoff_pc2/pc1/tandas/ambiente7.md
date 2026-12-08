# Tanda: ambiente 7 — cajas sin caras negras y estandartes en fase (sesión ambiente-vivo)

Tamara volvió a reportar los dos bugs en la build. Las causas salen de leer el código, los `.mat` y las mallas, sin corridas nuevas.

- Reemplaza a lo que quedaba de ambiente 5.
- No pisa a ambiente 6: ambiente 4, 5 y 6 ya están en HEAD (0683d4d1, f0b5f08e, a5e592a9).

**Compilado fuera de Unity** (`node Logs/tanda/compilar_prueba.mjs <scratch> --head`). Runtime, Editor y Tests compilan sin errores, y los 4 scripts nuevos también, más los de KI-207.

> **Ojo, HEAD solo no compila.** 1ae6e5d4 («mira de Lucio») commiteó un `MainMenu.cs` que usa `BindFx`, `ShowFx`, `InkCovering`, etc. Esos están en `MainMenu.Fx.cs`, `MenuFxMath.cs` e `InkWipe.cs`, que siguen sin commitear (el menú de otra sesión, con sus `MainMenu.*.cs` modificados).
> - En el disco compila.
> - Un clon limpio de pc2, no.
>
> Para compilar, sumé esos archivos del disco.

**Un chequeo por arreglo, sin repetir:**
- **Cajas:** test `PieceOverlapTests` (uno solo).
- **Estandartes:** el `ClothSlicerTests` que ya está en HEAD, y una línea del log de las capturas: el padre de `TowerBanner_0` tiene que ser `Tower`.
- **Fotos:** 3 antes y 3 después (2 cajas y 1 estandarte), con un solo script fuera de Play.

## 1. Estandartes desfasados de sus adornos

**Por qué sigue en la build: el arreglo de ambiente 5 está en el código (f0b5f08e), pero no en las mallas.**
- Las telas de la escena son las de ddb2c472 y nunca se cortaron (por ejemplo, `Cloth_Struct_Archive_ArchiveBanner_2` sigue con 38 triángulos).
- La onda nueva del shader necesita la malla cortada en filas de 10 cm. Sin eso, la tela sigue siendo una plancha de 4 esquinas, y el rombo y las franjas siguen la onda por su cuenta.
- Las cortan:
  - el próximo Build (`MapCloth.Flush` y `Mark` ya cortan),
  - o, sin Build, `resegmentar-telas.cs`.
- Fase y frecuencia ya eran compartidas:
  - la tela, el emblema y las franjas son la misma malla y el mismo objeto;
  - el Glow comparte pivote y material;
  - los cordones y el asta son fijos, y la tela está clavada arriba (`w = 0` en el pivote).

**Bug nuevo encontrado leyendo `TowerBuilder.Build`: por qué los estandartes de la torre caen siempre en el Archivo.**
- `Banner(...)` (los de la puerta) se encola dentro de `TrimMesh()`, en la línea 122. Pero el `MapCloth.Flush(root)` de la torre está en la línea 116, **antes**.
- Así quedan en la cola, y los cuelga el Flush siguiente, que es el del Archivo. De ahí salen `TowerBanner_0/1` bajo `Struct_Archive`, con mallas `Cloth_Struct_Archive_TowerBanner_*`.
- Pasó en el Build de la 2A **y en el de la tanda 4**: la escena de be33f1b2 los tiene ahí.
- El CHANGELOG de ambiente 5 dice «el Build de la tanda 5 los regenera en la torre», pero **sin este parche el Build de la tanda 5 los vuelve a poner en el Archivo**.
- Arreglo: `parche_towerbuilder.txt` mueve el Flush justo después de `TrimMesh`.

## 2. Cajas con caras negras

**Causa: piezas del FBX encimadas en el mismo plano.** Lo medí parseando `Prop_SmallBox`/`Prop_BigBox`, que son las mallas de todas las cajas.

| | `SM_Caja_40` (chica) | `SM_Caja_80` (grande) |
|---|---|---|
| Pares de triángulos de piezas distintas, en el mismo plano, mirando al mismo lado y encimados | 16 | 32 |
| Área de caras metidas adentro de otra pieza | 16 % | — |

- **Qué piezas son:** la diagonal al ras de las tablas de los costados, las tablas del fondo al ras de los esquineros oscuros, y en la grande los zunchos de hierro al ras de las tapas de los esquineros.
- **Qué se ve:** dos colores en el mismo plano se pelean la profundidad (z-fighting). En el visor cada ojo ve ganar a uno distinto, a parches que cambian al mover la cabeza. Los esquineros (madera muy oscura: 93,60,36) y el hierro asoman como manchas casi negras.
- **Por qué casi no se nota en PC:** tiene profundidad float. En el Quest, la profundidad es de menos bits, con MSAA y foveated.
- **Antecedente:** es el mismo bug que KI-187 («caras compartidas de dos colores» en escalones y barandas), pero adentro del FBX: los arreglos del mapa no lo tocaban.

**Descartado leyendo:**
- **Normales:** 0 invertidas.
- **Color de vértice:** ninguno oscuro, más allá de los esquineros.
- **UV2 de veta:** todas válidas, z = 1, xy ≤ 0,92.
- **Detalle:** id 1 (madera) y 5 (hierro); las texturas son iguales en Android, con wrap repeat.
- **Culling y variantes:** un solo material (`Stylized.mat`), sin keywords propias. El triplanar móvil no se usa, porque hay UV2.
- **Sombra:** no la cambio. El `receiveShadows = false` de ambiente 5 no entra, porque no es lo que muestran las mallas.

**Arreglo.**
- `PieceOverlap` (Editor/Map, nuevo) agranda 1,5 mm el bloque más chico de cada par, hacia afuera de su centro y por eje.
  - Trabaja por **bloque** (triángulos unidos por aristas), no por objeto del FBX: cada costado `P_Lado_*` es un solo objeto con sus tablas **y** la diagonal, así que separar por objeto no alcanzaba.
  - Los vértices del bloque agrandado se duplican, así no arrastra a otro bloque.
  - La diagonal queda apenas sobre las tablas, el zuncho sobre la madera, y lo que estaba metido sigue metido.
  - Hace hasta 3 pasadas.
- Simulado sobre las mallas: la chica queda en 0 pares en 1 pasada (5 bloques) y la grande en 0 en 2 pasadas (13 + 4).
- `MovablesSetup.Prop` hornea `SmallBox`/`BigBox` con `PieceOverlap.PiecesMesh`. El resto de los muebles no cambia.
- Los fragmentos de rotura (`Frac_Prop_*`) quedan como están.

## Pasos

1. **Antes de instalar, fuera de Play**, con Pradera abierta: correr `Logs/tanda/ambiente7/capturas.cs`.
   - Saca `Logs/ambiente7/antes_{caja_grande,caja_chica,estandarte}.png`.
   - El estandarte sale con viento fuerte fijo (flameo ×3, solo para la foto).
   - El log dice de quién cuelga `TowerBanner_0`: hoy, `Struct_Archive`.
   - No guardar la escena por esto.
2. `bash Logs/tanda/ambiente7/instalar.sh`. Debe terminar en `INSTALADO ambiente7`.
3. Esperar la compilación limpia. EditMode: **solo** `PieceOverlapTests`, que tiene que dar verde.
   - En la consola: `SM_Caja_40: N pares encimados -> 0 …` y lo mismo para la de 80. N salió 16 y 32 en mi medición sobre la malla horneada; puede variar un poco, porque Unity agrupa por pieza del FBX. Lo que importa es el 0.
4. **Mallas y escena** (elegir una opción):
   - **a) Si va el Build de la tanda 5:** correrlo **después** de instalar esto. Corta las telas, cuelga los estandartes de la torre y hornea las cajas nuevas.
   - **b) Sin Build, fuera de Play:**
     - `regenerar-cajas.cs`. El log debe decir `encimadas N -> 0` para las dos. Reescribe solo `Prop_SmallBox`/`Prop_BigBox`.
     - `resegmentar-telas.cs`. Debe decir `Telas: N, recortadas N`, sin `SIGUE SIN CORTAR`.
     - `reubicar-estandartes-torre.cs`. Debe decir `movidos a la torre: 2`.
     - **Guardar Pradera.** En el diff solo cambian el `m_Father` de los dos estandartes y las listas de hijos.
5. `capturas.cs` otra vez → `despues_*`. Mirar tres cosas:
   - **Cajas:** sin parches oscuros. La diagonal y los zunchos se ven enteros.
   - **Estandarte:** de costado, el emblema y las franjas pegados a la curva de la tela.
   - **Log:** `Tower/TowerBanner_0`.
6. Docs y commit. Para el visor hace falta una build de Quest.

### CHANGELOG (entrada nueva arriba)

```
## 2026-12-08 — Ambiente 7: cajas sin caras negras y estandartes de la torre en su lugar
- Cajas (`SM_Caja_40`/`80`): la diagonal, el fondo y los zunchos estaban al ras de otras piezas en el mismo plano (16 y 32 pares de triángulos): z-fighting que en el Quest se veía como caras negras a parches. `PieceOverlap` agranda 1,5 mm la pieza más chica de cada par al hornear (`MovablesSetup.Prop`). Test `PieceOverlapTests`.
- Estandartes de la puerta de la torre: `TowerBuilder` vaciaba la cola de telas antes de armar el adorno (`TrimMesh`) que los encola, y los colgaba el Archivo; ahora el Flush va después. Las telas de la escena quedaron cortadas en filas (el arreglo de ambiente 5 necesitaba mallas nuevas): tela, emblema y franjas flamean juntos.
```

### KNOWN_ISSUES

Las cajas con caras negras pasan a `arreglado 2026-12-08 (PC2, ambiente 7), falta probar en el visor`, con la causa de arriba.

### Commit (pathspec)

```
git add Assets/_Project/Editor/Map/PieceOverlap.cs Assets/_Project/Editor/Map/PieceOverlap.cs.meta Assets/_Project/Editor/Map/TowerBuilder.cs Assets/_Project/Editor/MovablesSetup.cs Assets/_Project/Tests/EditMode/PieceOverlapTests.cs Assets/_Project/Tests/EditMode/PieceOverlapTests.cs.meta Docs/CHANGELOG.md Docs/KNOWN_ISSUES.md
git commit -m "Ambiente 7: cajas sin piezas encimadas (caras negras en Quest) y estandartes de la torre colgados de la torre" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

Las mallas y la escena van aparte:
- **Con la opción 4a,** van con el commit del Build.
- **Con la 4b,** en otro commit:
  - `Prop_SmallBox.asset`, `Prop_BigBox.asset`;
  - los `Cloth_*.asset`, `FieldBanner_*_Cloth.asset` y `FieldBanner_*_Glow.asset` de `Art/Generated`;
  - `Pradera.unity`, solo mis hunks.

## Pendiente, no entra acá

- `TowerProps.Crate` de modelos4 (las cajas de la torre, `SM_Caja_Unidad`) probablemente trae las mismas piezas encimadas. Cuando entre modelos4, `UnitCrateMesh` puede hornear con `PieceOverlap` igual que acá.
- La sombra de las telas no flamea (`UsePass` de URP Lit). Son centímetros; no lo toco.
