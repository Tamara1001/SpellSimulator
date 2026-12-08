# Tanda «info3»: el resplandor de E7 sigue la torre nueva (tutoriales-torre2) · **no necesita Build**

Ajusta el resplandor dorado de E7 (`InteractHint`, ya commiteado en `a68d355c`) a lo que cambia la tanda **tutoriales-torre2**, según lo que pasó la sesión vr-tutoriales-perillas el 2026-12-07.

Sirve tanto con la torre de hoy como con la nueva: si un objeto no está, su paso se saltea. Por eso puede entrar antes o después de tutoriales-torre2.

Compila fuera de Unity con `node Tools/pendiente/info3/compilar_info3.mjs <scratch>`:
- **Runtime y Tests: OK.**
- **Editor: 2 errores ajenos.** `HarnessPlaySmoke` llama a `GrimoireScreen.Pause`, que en este momento no existe en el árbol porque grimorio-rework lo está cambiando. Ninguno de esos dos errores es de esta tanda.

## Qué cambia

- **Piso 1, orden nuevo** («Seguí los pedestales 1 a 5»):
  1. pluma y tinta: brillan el tintero de `Tutorial_Refill` y la pluma;
  2. a 4. los tres calcos, con el tipo nuevo `HintKind.Trace`, hasta que estén todos;
  5. borrar.

  Después vienen el Tomo II y el caballete de la tierra. Si en la torre vieja hay tinteros sueltos, el paso que los muestra va primero.
- **Piso 2:**
  - Un ejercicio sin `_Paper` (`Exercise_Pin`) hace brillar su malla `Exercise_Pin_Frame`. Si tampoco existe, se saltea y no le pone contorno a un objeto vacío.
  - `Throw_Box_A`, `Throw_Box_B` y `Throw_Box_C` cuentan como cajas, aunque no estén dentro de `TutorialProps`.
  - `TutorialCrate_C`, `TutorialBarrel` y `Practice_*` ya no están, y no hace falta tocar nada por eso.
- Los nombres van en `TowerTutorialNames`: `PaperSuffix`, `FrameSuffix`, `ThrowBoxPrefix` y `ThrowBoxes`.

## Archivos (copiar encima; las .meta ya existen)

- `Tools/pendiente/info3/InteractHint.cs` → `Assets/_Project/Scripts/World/InteractHint.cs`
- `Tools/pendiente/info3/InteractHintRules.cs` → `Assets/_Project/Scripts/World/InteractHintRules.cs`
- `Tools/pendiente/info3/InteractHintRulesTests.cs` → `Assets/_Project/Tests/EditMode/InteractHintRulesTests.cs`

## Chequeos

1. EditMode con el filtro `InteractHintRulesTests`: 9 tests.
   - Nuevos: `Piso1_TorreNueva_SigueLosPedestales1a5` y `CajasDeTiroYDeLaPila_SonCajas`.
   - Reescritos: el de la torre vieja y el del paso salteado.
2. Smoke de E7 (`ShownCount > 0` en los pisos 1 y 0): tiene que seguir pasando.
3. Si tutoriales-torre2 ya entró, probar en Play (PC) en el piso 1:
   - al principio brillan el tintero y la pluma del pedestal 1;
   - al cargar la pluma, brillan los 3 papeles de calco;
   - al terminarlos, brilla el papel de borrar.

   En el piso 2 tienen que brillar `Exercise_Pin_Frame` y las tres `Throw_Box_*`.

## Pathspec

`Assets/_Project/Scripts/World/InteractHint.cs Assets/_Project/Scripts/World/InteractHintRules.cs Assets/_Project/Tests/EditMode/InteractHintRulesTests.cs`

## Mensaje

```
Información: el resplandor de la torre-tutorial sigue los pedestales nuevos (E7)

Piso 1 en el orden de tutoriales-torre2: pluma y tinta, los tres calcos (paso propio), borrar,
el Tomo II y el caballete. Piso 2: el ejercicio sin papel brilla en su malla _Frame (Exercise_Pin)
y las cajas de tiro (Throw_Box_*) cuentan como cajas. Sirve también con la torre vieja.
Tests EditMode.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
