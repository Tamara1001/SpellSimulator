# Tanda: ambiente 6 — papeles que el viento se lleva, y los del Archivo se agarran (sesión ambiente-vivo)

Tamara eligió las opciones 1 y 2 del plan:
- los 5 papeles responden al viento del hechizo;
- los 3 del Archivo, además, son objetos reales: flotan, se agarran y vuelven con el reinicio.

Los libros que orbitan la torre quedan como decorado puro.

**Orden: va DESPUÉS de ambiente 4 y de tutoriales-torre2.**
- ambiente 4: parcheo su `HarnessAmbientCheck`.
- tutoriales-torre2: uso su `World/StartsFloating`, que todavía no está commiteado.
- `instalar.sh` se para solo si falta alguno de los dos.

**No necesita Build del mapa:** los papeles del Archivo se crean en la escena con un script, y hay que guardar Pradera. Para verlo en el visor hace falta una build de Quest.

Compilado fuera de Unity con `node Logs/tanda/compilar_prueba.mjs <scratch> --head`: Runtime, Editor y Tests sin errores, más los 12 scripts de RunCommand.
- Es sobre lo commiteado, con ambiente 4/5, KI-207 y el `StartsFloating` del disco.
- Uso `--head` porque el árbol todavía tiene a medias el rework del grimorio (`GrimoireScreen.Pause`). Si eso sigue así, Unity no compila, y no por esta tanda.

## Qué cambia

1. **Papeles del bazar (2, siguen siendo decorado)** — `AmbientFloaters`.
   - Por cada hechizo de viento vivo (`MagicField.Active`) toman la exposición del hechizo en su lugar, con la misma geometría que la física (ráfaga, chorro, abanico, vórtice). Los corre a lo largo del viento, y un poco hacia afuera, hasta 2,5 m, y los sube un poco.
   - Llegan en ~0,5 s, giran y aletean más, y vuelven solos a su lugar en ~5 s.
   - El suavizado es de primer orden, así que nunca se pasan de largo. El tope es 3 m.
   - La brisa natural los corre 25 cm en vez de 12.
   - Sin física, sin allocations. Las cuentas están en `AmbientFloatMath` (puro, con test).
2. **Papeles del Archivo (3, ahora objetos reales)** — `MapArchivePapers` (Editor) y `WindUnpins` (nuevo).
   - Cada uno es `ArchivePaper_0..2` bajo `Struct_Archive`. Es una hoja de 24 × 32 cm con renglones de tinta:
     - Movable liviano: 20 g, perfil Papel, revoloteo `Flutter`, `Respawnable`;
     - arranca flotando fijo con `StartsFloating`, con el vaivén y el anillo de lo «dejado flotando».
   - Están en los mismos lugares que los de decorado, pero **más bajos (1,45-1,7 m en vez de 1,9-2,4)** para alcanzarlos con la mano.
   - **Agarrar:** como cualquier objeto flotando. Al agarrarlo se desfija; soltarlo lo deja caer (planea) y mantenerlo lo vuelve a dejar flotando.
   - **Viento del hechizo:** mientras flota está fijo (kinemático), así que la física no lo movía. `WindUnpins` lo desfija cuando un hechizo de viento lo alcanza (exposición ≥ 0,12) y le da un empujoncito de ~1,6 m/s a lo largo del viento. Desde ahí lo lleva la física de siempre y planea al caer.
   - **Reinicio del mundo:** vuelve a su lugar y a flotar (`Respawnable` + `StartsFloating`).
   - `MapBuilder.Build` los arma después de las estructuras, así el próximo Build los conserva.
3. **Smoke «ambiente vivo»:** espera 1-3 papeles de decorado (los del bazar) y chequea que los 3 del Archivo existan, se puedan agarrar (Movable y collider), estén flotando (PinnedBody), y tengan `Respawnable`, `StartsFloating` y `WindUnpins`.
4. **Tests `AmbientFloatMathTests`:**
   - empuje y dirección;
   - empuja rápido y vuelve despacio sin pasarse;
   - no depende de los FPS, y respeta el tope;
   - umbral para soltarse.

**Costo en Quest:**
- Papeles del bazar: como mucho ~2 × (hechizos de viento vivos) cálculos de exposición por frame, <0,01 ms.
- Papeles del Archivo: 3 Rigidbody kinemáticos mientras flotan (casi gratis). Cuando caen, la física de 3 hojas, ~0,01 ms cada una.
- No suma draw calls: son 3 objetos nuevos que reemplazan a 3 de decorado.

## Pasos

1. **Antes de instalar, Play en PC** (~8 s después de entrar): correr `Logs/tanda/ambiente6/capturas-viento-papeles.cs` **tres veces** (paso 1, ~0,5 s, paso 2, ~4 s, paso 3).
   - Mueve dos lienzos de la escena frente a un papel del Archivo y uno del bazar, y lanza viento («wind-directs-air» con dos columnas).
   - Fotos `Logs/ambiente6/papeles/antes_{archivo,bazar}_{1_quieto,2_viento,3_despues}.png`. Hoy no se tienen que mover.
   - Salir de Play. Todo lo que movió era de Play.
2. `bash Logs/tanda/ambiente6/instalar.sh`. Debe terminar en `INSTALADO ambiente6`.
3. Esperar la compilación limpia. EditMode: `AmbientFloatMathTests` verde.
4. **Fuera de Play**, con Pradera abierta, correr `Logs/tanda/ambiente6/crear-papeles-archivo.cs`.
   - El log debe decir `creados: 3/3`, con sus posiciones bajo `Struct_Archive`.
   - **Guardar Pradera.** En `git diff` de la escena deben aparecer solo esos 3 objetos nuevos y la lista de hijos de `Struct_Archive`.
5. **Play:**
   - `HarnessPlaySmoke` verde. En el resumen, «papeles 2 + 3 del Archivo».
   - Después `capturas-viento-papeles.cs` otra vez, tres veces → `despues_*`:
     - el del bazar se corre en `2_viento` y vuelve en `3_despues`;
     - el del Archivo se suelta en `2_viento`: el log dice «(suelto, v …)».
   - A mano (rápido): agarrar un papel del Archivo, soltarlo (cae), reiniciar el mundo (vuelve a flotar en su lugar).
6. Docs y commit.

### CHANGELOG (entrada nueva arriba)

```
## 2026-12-07 — Ambiente 6: el viento se lleva los papeles que flotan, y los del Archivo se agarran
- Papeles del bazar (decorado): un hechizo de viento los corre hasta 2,5 m a lo largo del viento, los hace girar y vuelven solos en ~5 s (sin física: `AmbientFloatMath`); la brisa los mueve un poco más.
- Papeles del Archivo: ahora son hojas reales (`ArchivePaper_*`, `MapArchivePapers`) que arrancan flotando (`StartsFloating`), más bajas para alcanzarlas: se agarran, el viento del hechizo las suelta y se las lleva (`WindUnpins`) y vuelven a flotar con el reinicio del mundo.
- Los libros que orbitan la torre siguen siendo decorado.
- Smoke «ambiente vivo» chequea los papeles del Archivo; test `AmbientFloatMathTests`. No necesita Build (los papeles se crearon con un script).
```

### Commit (pathspec)

```
git add Assets/_Project/Scripts/World/Ambient/AmbientFloaters.cs Assets/_Project/Scripts/World/Ambient/AmbientFloatMath.cs Assets/_Project/Scripts/World/Ambient/AmbientFloatMath.cs.meta Assets/_Project/Scripts/World/WindUnpins.cs Assets/_Project/Scripts/World/WindUnpins.cs.meta Assets/_Project/Editor/Map/MapArchivePapers.cs Assets/_Project/Editor/Map/MapArchivePapers.cs.meta Assets/_Project/Editor/Map/MapBuilder.cs Assets/_Project/Editor/HarnessAmbientCheck.cs Assets/_Project/Tests/EditMode/AmbientFloatMathTests.cs Assets/_Project/Tests/EditMode/AmbientFloatMathTests.cs.meta Assets/_Project/Art/Generated/Prop_ArchivePaper.asset Assets/_Project/Art/Generated/Prop_ArchivePaper.asset.meta Assets/_Project/Scenes/Pradera.unity Docs/CHANGELOG.md
git commit -m "Ambiente 6: el viento se lleva los papeles que flotan, y los del Archivo se agarran" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

`MapBuilder.cs`, `HarnessAmbientCheck.cs`, la escena y el CHANGELOG pueden tener cambios de otras tandas sin commitear. Si es así, entran solo mis hunks.
