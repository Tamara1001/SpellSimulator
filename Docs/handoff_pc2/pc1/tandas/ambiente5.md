# Tanda: ambiente 5 — banderines que se despegan y cajas con caras negras (sesión ambiente-vivo)
> **2026-12-08:** el código entró en f0b5f08e; lo que faltaba (mallas, estandartes de la torre y cajas) sigue en **ambiente7.md**.

Bugs de Tamara en la build de Quest c8d8a002.

- **Banderines:** causa encontrada, arreglo listo. **No necesita Build del mapa:** un script corta las mallas de tela que ya están en la escena. Para verlo en el visor hace falta una build nueva de Quest.
- **Cajas:** la malla está sana (medido, abajo). Primero hay que medir con capturas qué parte del render las pinta de negro. Dejo listo el arreglo más probable, para aplicarlo solo si las capturas lo confirman.

Compilado fuera de Unity con `node Logs/tanda/compilar_prueba.mjs <scratch> --head`: Runtime, Editor y Tests sin errores, más los 4 scripts nuevos y los de ambiente 4 y KI-207.
- Uso `--head` porque **el árbol tiene a medias el rework del grimorio de otra sesión**: `Grimoire.cs` ya no tiene `GrimoireScreen.Pause` y `HarnessPlaySmoke.cs` lo sigue usando. Sin `--head`, el Editor no compila por eso, no por esta tanda.
- Con `--head`, los `.cs` que otras sesiones tienen modificados se toman de HEAD.
- **Ojo al instalar:** si el grimorio sigue a medias, Unity tampoco va a compilar.

No toca ningún archivo de ambiente 4: las dos tandas son independientes y van en cualquier orden.

## Banderines: tela y adornos a distinto ritmo

**Causa.** Cada tela (estandartes de la torre y del Archivo, de los campos y su Glow) es una caja de `LowPolyMesh` con vértices **solo en las esquinas**.
- El shader (`ApplyClothOS`) desplaza cada vértice con la onda. La tela entera se mueve como una plancha rígida entre sus 4 esquinas: no ondula.
- El emblema, las franjas doradas y la punta tienen vértices **en el medio** de la tela, y ahí sí siguen la onda de verdad.
- Resultado: se separan de la tela, la atraviesan y parecen flamear a otro ritmo.
- No es la fase: tela y adornos son la misma malla y el mismo objeto (y el Glow comparte el pivote), así que ya compartían reloj y fase.

**Arreglo** (sin variantes de shader nuevas: no agrega keywords ni passes).
1. `StylizedLit.shader`, `ApplyClothOS`: el desplazamiento depende solo de la altura y es **lineal por tramos entre filas de 10 cm** (`CLOTH_ROW` = `AmbientCloth.RowStep` = 0,1).
   - Sale la componente en x de la onda, así que todo el ancho de la tela se mueve junto.
   - Siguen igual la fase por objeto, la ráfaga, el empuje y la subida.
   - Son dos evaluaciones de la onda por vértice, solo en las telas (`UNITY_BRANCH` por `_ClothFlutter`).
2. **`ClothSlicer`** (Editor/Map, nuevo) corta cada triángulo de la tela en esas mismas filas e interpola todos los atributos, incluida la normal del contorno de tinta. Cada triángulo queda dentro de una fila, así que la superficie sigue la curva exacta, y lo que está pegado a la tela (adornos, Glow) se mueve con ella.
   - `MapCloth` corta las telas al armarlas (`Flush` y `Mark`), así el próximo Build ya las deja cortadas.
   - Las de la escena actual las corta `resegmentar-telas.cs`.
3. Tests `ClothSlicerTests`:
   - corta bien;
   - conserva área, vueltas y caras;
   - conserva el `tangent.w` de tinta;
   - cortar dos veces no cambia nada;
   - `CLOTH_ROW` del shader es igual a `RowStep`.

Costo: las telas pasan de ~12-40 triángulos a unos cientos cada una (son 14 telas). No cambia la cantidad de draw calls.

Queda igual, a propósito: la **sombra** de la tela no flamea (`UsePass` de URP Lit, como antes; son centímetros).

**Además, dos estandartes fuera de lugar.** En la escena del Build de la tanda 2A (ddb2c472, la de la build c8d8a002), `TowerBanner_0` y `_1` (los de la puerta de la torre) son hijos de `Struct_Archive` (en z = −46), pero tienen las coordenadas locales de la torre.
- Flotan a 5,7 m de alto, unos 6 m al sur del Archivo, y **la puerta de la torre quedó sin tela**. Sus mallas se llaman `Cloth_Struct_Archive_TowerBanner_*`.
- El código de hoy los cuelga de la torre (`TowerBuilder.Build` hace `MapCloth.Flush(root…)` después del muro). Ese Build los juntó con los del Archivo, probablemente con el `TowerBuilder` todavía compilado sin esa línea.
- `reubicar-estandartes-torre.cs` los pasa a hijos de `Tower` conservando la pose local. Un Build nuevo ya los deja bien. Si un Build nuevo los vuelve a poner en el Archivo, avisame.

## Cajas: caras negras en Quest

**Medido sin Unity**, parseando las mallas `Prop_SmallBox` y `Prop_BigBox` (las de todas las cajas de la escena, del FBX `SM_Caja_40`/`80` horneado a StylizedLit):
- 536 y 632 triángulos, sin degenerados;
- las normales coinciden con la vuelta de cada triángulo (0 invertidos);
- la normal del contorno de tinta nunca apunta para atrás de su cara (0 vértices);
- ningún color de vértice oscuro.

O sea: **no es la malla, ni normales invertidas, ni el color**. Material: `Stylized.mat`, el mismo de todo el mapa. Diferencias de las cajas con el resto:
- **Sombra:** son tablas de 2 cm con huecos de 5 mm, y el Quest usa la sombra del `Mobile_RPAsset`: dura, mapa de 1024 en 50 m (texel de ~5-10 cm), una sola cascada, sesgos de profundidad y normal 1/1 (PC: 2048, 4 cascadas, suave, 0,1/0,5). Una tabla entera puede caer en sombra de golpe y cambiar al moverse. Con la madera oscura de la caja × la sombra (SH × `_ShadowTint`), queda casi negra. Es lo más probable.
- **Contorno de tinta:** cada tabla tiene su casco invertido. En los huecos entre tablas se ve tinta. En el visor el ancho es ~2,5 px.

**Paso de medición:** `capturas-cajas.cs` reproduce el Quest en el PC poniendo el `Mobile_RPAsset` solo para las fotos, a 1440 px y 90°.

| Si en las capturas… | Causa | Arreglo |
|---|---|---|
| `b_quest` tiene las caras negras y `d_…sin_sombra_recib` o `e_…sin_sombra_sol` no | la sombra dura del Quest sobre tablas finas | **listo:** las cajas no reciben sombra (`parche_movables_cajas.txt` + `aplicar-cajas.cs`). Siguen proyectando sombra al piso; su luz sale de las bandas toon. No toca el RP asset del Quest, que es de la PC1. |
| `c_quest_sin_tinta` las arregla | el casco de tinta | lo escribo después de ver las capturas (mandámelas) |
| `a_pc` ya las tiene | otra cosa | mandame las capturas y el log |
| ninguna variante las muestra | algo del visor (MSAA, foveated, de la PC1) | se lo paso a la PC1 |

## Pasos

1. **Play en PC, antes de instalar** (~3 min, sin guardar nada). Esperar ~8 s y correr:
   - `Logs/tanda/ambiente5/capturas-cajas.cs` → `Logs/ambiente5/cajas/`. Son 3 cajas (`WindField_Crate_A`, `EarthCrate_A`, `TutorialCrate_A`) × lado del sol y lado de la sombra × 5 variantes. Vuelve todo como estaba: RP asset, tinta, sombras.
   - `Logs/tanda/ambiente5/capturas-telas.cs` → `Logs/ambiente5/telas/antes_*`. Son `TowerBanner_0`, `ArchiveBanner_2` y `FieldBanner_WindField`, de frente y de costado, con el reloj del viento fijo en 3 momentos.
   - Salir de Play. Si `git status` muestra `Assets/Settings/*_RPAsset.asset` o `QualitySettings.asset` modificados, `git checkout --` esos archivos (es ruido).
   - Mandame los dos logs y mostrale a Tamara las cajas.
2. **Instalar banderines:** `bash Logs/tanda/ambiente5/instalar.sh`. Debe terminar en `INSTALADO ambiente5`. Se para solo si `MapCloth.cs` o `AmbientCloth.cs` tienen cambios ajenos.
3. Esperar la compilación limpia. Correr EditMode: `ClothSlicerTests` verde, y que el shader compile sin errores en la consola.
4. **Fuera de Play**, con Pradera abierta, correr `Logs/tanda/ambiente5/resegmentar-telas.cs`.
   - El log debe decir `Telas: 14, recortadas 14` (4 del Archivo, 2 de la torre, y 4 telas + 4 Glow de los campos) y ninguna `SIGUE SIN CORTAR`.
   - Reescribe solo assets de `Art/Generated`. La escena no cambia por esto.
   - Después, también fuera de Play, `Logs/tanda/ambiente5/reubicar-estandartes-torre.cs`. El log debe decir `movidos a la torre: 2`, con la posición nueva al lado de la puerta (z ≈ 10, y ≈ 9,7). **Guardar Pradera.** En `git diff` de la escena solo debe cambiar el `m_Father` de esos dos y las listas de hijos de `Tower` y `Struct_Archive`.
5. **Play:** `HarnessPlaySmoke` verde (el «ambiente vivo» cuenta las telas). Después `capturas-telas.cs` otra vez → `Logs/ambiente5/telas/despues_*`. De costado, el emblema y las franjas tienen que ir pegados a la tela en los 3 momentos.
6. **Cajas, solo si la tabla dice sombra y Tamara da el OK:**
   - `node Logs/tanda/ambiente/apply_pairs.mjs Logs/tanda/ambiente5/parche_movables_cajas.txt Assets/_Project/Editor/MovablesSetup.cs`. Debe decir `ok 1 reemplazos`.
   - Esperar la compilación. Fuera de Play, correr `Logs/tanda/ambiente5/aplicar-cajas.cs` (dice cuántas cajas tocó) y guardar Pradera.
   - En `git diff` de la escena solo debe cambiar `m_ReceiveShadows: 1 → 0` de esas cajas. Repetir `capturas-cajas.cs` como «después».
7. Docs y commit.

### CHANGELOG (entrada nueva arriba)

```
## 2026-12-07 — Ambiente 5: los banderines flamean enteros (y cajas sin caras negras en Quest)
- Estandartes y banderines: la tela se movía como una plancha (solo tenía vértices en las esquinas) mientras el emblema y las franjas seguían la onda: parecían flamear a otro ritmo. Ahora la onda es lineal por tramos en filas de 10 cm (`StylizedLit`, `CLOTH_ROW`) y las mallas de tela vienen cortadas en esas filas (`ClothSlicer`, desde `MapCloth`): tela, adornos y Glow se mueven juntos. Sin variantes de shader nuevas.
- Los dos estandartes de la puerta de la torre habían quedado colgados del Archivo (flotando al sur); vuelven a la torre.
- Test `ClothSlicerTests`. No necesita Build (las telas de la escena se cortaron y movieron con scripts).
```

Si entra el arreglo de las cajas, sumar:

```
- Cajas (`MovablesSetup` SmallBox/BigBox): ya no reciben sombra; con la sombra dura del Quest sus tablas de 2 cm quedaban con caras negras. Siguen proyectando sombra.
```

### Commit (pathspec)

```
git add Assets/_Project/Materials/StylizedLit.shader Assets/_Project/Scripts/World/Ambient/AmbientCloth.cs Assets/_Project/Editor/Map/MapCloth.cs Assets/_Project/Editor/Map/ClothSlicer.cs Assets/_Project/Editor/Map/ClothSlicer.cs.meta Assets/_Project/Tests/EditMode/ClothSlicerTests.cs Assets/_Project/Tests/EditMode/ClothSlicerTests.cs.meta "Assets/_Project/Art/Generated/Cloth_*.asset" "Assets/_Project/Art/Generated/FieldBanner_*_Cloth.asset" "Assets/_Project/Art/Generated/FieldBanner_*_Glow.asset" Assets/_Project/Scenes/Pradera.unity Docs/CHANGELOG.md
git commit -m "Ambiente 5: los banderines flamean enteros (tela cortada en filas y onda lineal por tramos) y los de la torre vuelven a la puerta" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

Antes de commitear, mirar que `git status Assets/_Project/Art/Generated` muestre solo esas telas.

Con el arreglo de las cajas, sumar al mismo commit `Assets/_Project/Editor/MovablesSetup.cs`. De la escena entran solo mis hunks: el rework del grimorio u otros pueden tener cambios sin commitear ahí.
