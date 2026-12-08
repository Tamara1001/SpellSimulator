# Tanda altura-ki216: dos fallos del smoke de KI-216 (torre 2 piso 2 y vidrio de la terraza)

**Entrega como parche:** `Logs/tanda/altura-ki216/altura-ki216.patch`, contra HEAD bc26fd12 (ya entró fisica-romper2). Cada archivo respeta su fin de línea en el árbol: `Health` y `HarnessPlaySmoke` CRLF, `ImpactBreakable` LF. Los avisos de «trailing whitespace» del test nuevo son los CR.
`git apply --check` da OK sobre el árbol actual, que tiene cambios sin commitear de otras sesiones en `HarnessPlaySmoke.cs`.
**No necesita Build:** son código de runtime, el harness y un test. La escena no cambia.

## 1. «torre 2, piso 2» (smoke `CheckTowerTutorial2`)
**Causa:** el chequeo exige `floaters.Length == 4` y cuenta **todos** los `StartsFloating` de la escena (`FindObjectsByType`). Desde *Ambiente 6* (a5e592a9, entró con bacef0ef), `MapArchivePapers` también les pone `StartsFloating` a los 3 papeles del Archivo. Ahora son 7 y el chequeo falla, aunque el piso 2 esté bien. Además, `floaters[0]` (el que se prueba en el cubo de la estación 1) podía ser un papel del Archivo.
**Arreglo** (solo el harness): cuenta los `StartsFloating` que son hijos de `TutorialProps`. El resto del chequeo no cambia.
No tengo la línea completa del smoke de la PC1. Si con esto sigue fallando, mandame la línea con los valores (pila, cajitas, diana) y lo miro.

## 2. Vidrio de la terraza: el que cae pierde vida (100 → 87)
**Causa:** `ImpactBreakable` protegía a los que estaban encima poniendo `Health.Invulnerable = true`. Pero `PlayerVitality.FixedUpdate` hace `health.Invulnerable = VitalityRules.Protected(...)` cada 0,25 s (palanca «sin daño»), así que lo volvía a `false` en plena caída. Caer 5 m tarda ~1 s: el jugador aterriza sin protección y `ImpactDamage` le saca 13. Además, al terminar la gracia, `ImpactBreakable` ponía `Invulnerable = false` y podía apagar la palanca «sin daño» si alguien la prendía en el medio.
**Arreglo:**
- `Combat/Health.cs`: protección temporal apilable, aparte de `Invulnerable` (`AddShield()`, `RemoveShield()`, `Shielded`). `Damage` no hace nada si hay alguna. `Invulnerable` sigue siendo solo de `PlayerVitality`.
- `Reactions/ImpactBreakable.cs`: a cada jugador que está encima le suma una protección y se la saca al terminar la gracia (o con el reinicio o al desactivarse, como antes). Ya no toca `Invulnerable`.
- `HarnessPlaySmoke`: el chequeo del vidrio además pide que después del reinicio no quede protegido (`!Shielded`).
- Test nuevo `Tests/EditMode/HealthShieldTests.cs`: la protección sobrevive a que se reescriba `Invulnerable`, se apila y no queda negativa.

## Compilación (sin Unity)
Se aplica el parche en copias y se compila contra el árbol actual con `node Logs/tanda/altura-ki216_compilar.mjs <scratch>`. El script lee las copias con el parche aplicado desde la carpeta scratch que figura en `KW`; para recompilar, volver a aplicar el parche en copias de esos 3 archivos y ajustar `KW`. Resultado: **Runtime, Editor y Tests OK**.

## Pruebas (PC1; un chequeo por cosa)
- EditMode, filtro `HealthShieldTests|VitalityRulesTests`.
- Play smoke, dos líneas: «torre 2, piso 2: flotantes 4/4 fijados…» y «vidrio de la terraza: … vida 100→100, vuelve True».

## Archivos y commit
`git apply Logs/tanda/altura-ki216/altura-ki216.patch`. Unity crea el .meta del test nuevo: commitearlo junto con el resto.
Pathspec: `Assets/_Project/Scripts/Combat/Health.cs Assets/_Project/Scripts/Reactions/ImpactBreakable.cs Assets/_Project/Editor/HarnessPlaySmoke.cs Assets/_Project/Tests/EditMode/HealthShieldTests.cs Assets/_Project/Tests/EditMode/HealthShieldTests.cs.meta` (de `HarnessPlaySmoke.cs`, solo mis 3 hunks si hay cambios de otros: staging parcial).
```
KI-216: el que cae por el vidrio roto no pierde vida y el chequeo del piso 2 cuenta solo sus flotantes

PlayerVitality reescribe Health.Invulnerable cada 0,25 s y borraba la protección de la caída;
ahora el vidrio usa una protección apilable aparte (Health.AddShield/RemoveShield).
El smoke de la torre 2 contaba también los papeles flotantes del Archivo (7 en vez de 4).

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
CHANGELOG: «KI-216 (PC2): el jugador que cae al romperse el vidrio de la terraza ya no pierde vida (la protección de la caída la borraba `PlayerVitality` cada 0,25 s; ahora es una protección apilable de `Health`). El chequeo “torre 2, piso 2” cuenta solo los flotantes del tutorial (los papeles del Archivo también flotan desde Ambiente 6).» En KNOWN_ISSUES, dentro de KI-216: esos dos puntos, arreglados en PC2 y sin probar en la PC1.
