# Tanda 8 «lab-smoke8» (KI-214): los 3 chequeos del laboratorio que fallan en la PC1

## Diagnóstico
Los 3 fallos («laboratorio v6: 14 + 13 controles», «laboratorio v2: 21/21 controles enlazados», «perilla con la muñeca») salen de **main 3dd01bd6**.
Ese merge tiene la escena del laboratorio v7 (be33f1b2) pero **no** el código ni el smoke de E3, que entraron después en 1327e34d.
En ese estado, el smoke viejo busca las alas v6 (`LabPanel_Seal/Field`, que ya no existen) y exige ≥ 24 controles (el v7 tiene 21). También busca una perilla que el v7 no tiene.

En pc2 (HEAD 130273d6, que contiene 6a7e951e, E3 y B8) los 3 ya están adaptados al v7 (commit 1327e34d):
- «laboratorio v7» verifica:
  - escritorios, atril alto, vista previa y paneles con 10 + 11 controles;
  - ≥ 40 botones por toque;
  - que ▶ por toque suba el viento.
- «laboratorio v2»: ≥ 21 controles enlazados.
- La llamada a «perilla con la muñeca» ya no está.

Comprobé contra la escena commiteada (`Pradera.unity` en HEAD):
- están `LabDesk_Seal`, `LabDesk_Field`, `LabEasel`, `LabPreview`, `LabPanel_Advanced`, `LabPanel_Environment` y `LabCtl_Env_WindSpeed_Plus`;
- hay 21 `LabControlBinding` y 79 `LabPokeButton`;
- no está `LabPanel_Seal`.

**Bug real que encontré: la escena quedó vieja respecto de B8.**
- La escena (be33f1b2) se generó **antes** de B8 (12b40e6a), así que todavía tiene el objeto `LabOverlay`, con un componente que ahora es una clase estática (script faltante).
- Por eso el chequeo de B8 «laboratorio (B8): sin el overlay v5 en la escena» va a fallar hasta que se regenere el mapa.
- No es un cambio de código: lo arregla un **Build**. Además, a6cd52f3 (hojita del caballete, `TutorialPaperGuide`, `SealPlaque`) también es posterior a la escena.

## Archivos
- `Assets/_Project/Editor/HarnessPlaySmoke.cs`: se borra el método muerto `CheckKnobWristTwist` (KI-175, ya nadie lo llama: el v7 no tiene perillas).
  Así el texto «perilla con la muñeca» desaparece del todo. Parche: `Logs/tanda/lab-smoke8/smoke_sin_perilla.patch` (solo borra 43 líneas).
- Compila fuera de Unity contra HEAD 130273d6: `node Logs/tanda/lab-smoke8/compilar.mjs <scratch> --head` → Runtime, Editor y Tests **OK**.

Instalar:
```bash
git apply Logs/tanda/lab-smoke8/smoke_sin_perilla.patch
```
Si `HarnessPlaySmoke.cs` tiene cambios de otra sesión y el apply falla, avisame y lo regenero.

## ¿Build?
**Sí** (en la PC1): `MapBuilder.Build()` con el procedimiento de siempre, para que la escena tenga lo de B8 (sin `LabOverlay`) y lo de a6cd52f3.
La escena y `MapOverrides.json` van en el commit del Build, como siempre (no en este).

## Chequeos que corre la PC1 (un smoke, una vez, después del Build)
Esperado en `HarnessPlaySmoke`:
- `laboratorio v7: … True, N botones por toque y ▶ por toque sube el viento (True)`, con N ≥ 40 (hoy la escena tiene 79);
- `laboratorio v2: 21/21 controles enlazados`;
- `laboratorio (B8): sin el overlay v5 en la escena …` en verde;
- **no** aparece ninguna línea «laboratorio v6» ni «perilla con la muñeca».

Si «laboratorio v6» o «perilla» siguen apareciendo, la PC1 está corriendo un commit sin 1327e34d: que haga pull de pc2 (o del main que lo contenga).

## Commit
Pathspec:
```
Assets/_Project/Editor/HarnessPlaySmoke.cs
```
Si el archivo tiene además cambios de otra sesión, en lugar de pathspec: `git apply --cached Logs/tanda/lab-smoke8/smoke_sin_perilla.patch` y commit del índice.

Mensaje:
```
Smoke: afuera el chequeo muerto de la perilla del laboratorio (KI-214)

El laboratorio v7 no tiene perillas (flechas ◀ ▶ por toque) y la llamada a
CheckKnobWristTwist ya se había sacado en 1327e34d; se borra el método. Los
fallos «laboratorio v6», «v2 21/21» y «perilla» de la PC1 venían de main
3dd01bd6, que tiene la escena v7 sin el código de E3. La escena se regenera
para incluir B8 (sin el objeto LabOverlay).

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Sin push (lo hace el coordinador).
