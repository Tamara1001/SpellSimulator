# Tanda 9 `mapa-baseline`: sin overrides falsos con dos PCs (KI-216)

**Necesita Build en PC1: sí, uno.** Ese Build escribe la primera línea base versionada, que hay que commitear junto con la escena. Base: HEAD bc26fd12. Instalar con `git apply Logs/tanda/mapa-baseline/mapa-baseline.patch`; aplica limpio.

## Qué pasaba
`MapLayout.CaptureManualEdits` compara la escena abierta contra la línea base del último Build para detectar lo que Tamara movió a mano.
- Esa línea base era `Logs/MapBaseline.json`: local y fuera de git.
- En la PC que no hizo el último Build, la línea base era la de su propio Build viejo, y la escena era la del Build de la otra PC.
- Por eso todo lo que había movido la otra PC parecía «ajuste manual»: 199 entradas falsas en `MapOverrides.json`. Al reaplicarlas, el mapa vuelve a la versión vieja.

## Arreglo (el más simple de las tres opciones)
1. **La línea base se versiona junto con la escena:** `Assets/_Project/Data/MapBaseline.json`, al lado de `MapOverrides.json`.
   - Quien hace el Build la commitea con `Pradera.unity`, como ya se hace con la escena.
   - Así las dos PCs comparan contra la línea base del Build que generó la escena que tienen. Los ajustes a mano de verdad se siguen detectando y guardando igual.
   - Va **una entrada por línea**, ordenada por camino: JSON válido para `JsonUtility`, y cada commit muestra solo los objetos que cambiaron, no 600 kB en una línea.
   - Si no existe (el primer Build después de instalar), ese Build no detecta ajustes, avisa y al terminar la escribe.
   - El `Logs/MapBaseline.json` viejo deja de usarse; se puede borrar.
2. **Red:** si un Build encuentra **más de 40** objetos distintos de la línea base (`MapLayout.MaxManualEdits`), no los guarda en los overrides.
   - Es la señal de que la escena y la línea base no son del mismo Build, por ejemplo si se commiteó una sin la otra.
   - Escribe un error claro en la consola y los deja en `Logs/MapLayout_rechazados.json`, por si alguno era de verdad.
   - La primera captura real fueron 11 objetos.
- **Lo descartado:** guardar el hash de la escena o el commit de `Pradera.unity`. Los dos cambian también cuando Tamara guarda sus ajustes a mano, así que habría que distinguir esos casos; versionar la línea base no lo necesita.
- **Lo que no se pierde:** `MapOverrides.json` no cambia de formato ni de lugar. El de HEAD tiene 19 entradas, sin las 199 falsas.

## Archivos
`Logs/tanda/mapa-baseline/mapa-baseline.patch`:
- `Assets/_Project/Editor/Map/MapLayout.cs`: `BaselinePath` versionado, `SaveBaseline` con una entrada por línea, tope `MaxManualEdits` e `IsPlausibleManualEdit`.
- `Assets/_Project/Tests/EditMode/StructureSitesPinTests.cs`: solo el comentario que nombraba `Logs/MapBaseline.json`.
- `Assets/_Project/Tests/EditMode/MapLayoutTests.cs` (nuevo; Unity crea la .meta): la línea base está en `Data/`, y 11 o 40 cambios valen, 41 o 199 no.

Compilación offline contra HEAD bc26fd12 con el parche: **Runtime, Editor y Tests EditMode, 0 errores**.

## Instrucciones para la PC1 (en orden)
1. `git pull` y aplicar el parche.
2. Si Tamara movió algo a mano desde el último Build de la PC1 y lo quiere conservar: **antes** del Build, abrir `Pradera.unity` y comprobar que `Data/MapOverrides.json` tenga esas entradas. Si no, anotarlas. Este primer Build no las detecta porque todavía no hay línea base versionada.
3. `MapBuilder.Build` (el Build normal). En la consola tiene que salir el aviso «no hay linea base … al terminar la escribe». Al terminar existe `Assets/_Project/Data/MapBaseline.json`.
4. Tests EditMode: `MapLayoutTests` (2) en verde.
5. Commitear **juntos** `Pradera.unity`, `Assets/_Project/Data/MapBaseline.json` y su `.meta`, más lo del parche. Desde ahí, cada Build commitea siempre las dos cosas juntas.
6. Chequeo (uno solo): en la otra PC, `pull` y un Build. Tiene que dar «ajustes manuales detectados: 0» (o los pocos que se hayan movido a mano de verdad), nunca cientos.
- Captura: no hace falta.

## Commit (propuesto)
```
Mapa: la línea base del layout se versiona con la escena y un Build no guarda cientos de ajustes falsos (KI-216)

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Pathspec: `Assets/_Project/Editor/Map/MapLayout.cs Assets/_Project/Tests/EditMode/StructureSitesPinTests.cs Assets/_Project/Tests/EditMode/MapLayoutTests.cs Assets/_Project/Tests/EditMode/MapLayoutTests.cs.meta Assets/_Project/Data/MapBaseline.json Assets/_Project/Data/MapBaseline.json.meta` (más la escena del Build).

**Docs:**
- `KNOWN_ISSUES` KI-216: cerrado.
- `ONBOARDING.md` línea 62: «La línea base vive en `Assets/_Project/Data/MapBaseline.json` (versionada con la escena: commitear las dos juntas)».
- CHANGELOG: «Mapa: la línea base de `MapLayout` se versiona junto con `Pradera.unity` (antes era local y en la otra PC generaba overrides falsos, KI-216); si un Build encuentra más de 40 cambios, no los guarda y los deja en `Logs/MapLayout_rechazados.json`.»
