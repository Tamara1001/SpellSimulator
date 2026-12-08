# Tanda: manos6 (ajuste de G1–G6 con los reportes de Tamara, sin datos del visor)

**Va sobre HEAD 4c9a7c5a** (ya tiene manos2 a manos5). Sin Build del mapa ni escenas.
**Compilada fuera de Unity:** `node Tools/pendiente/manos6/compilar_cadena.mjs <scratch>` → **Runtime OK, Editor OK, Tests.EditMode OK,
ManosPalma OK, ManosPinza OK**. Los tests no los corrí.

## Qué cambia (todo en modo manos; los mandos no cambian)
Las reglas del plan se mantienen: histéresis en cada gesto, prioridad puño > pellizco medio > pellizco índice, y perder el rastreo nunca
suelta (en `Process`, sin rastreo no se toca `Grip`).

| Reporte | Cambio | Constante (`HandGestureMath`) |
|---|---|---|
| **Pellizco del lápiz** | Un pellizco índice-pulgar con un lápiz, una pluma o un pincel a menos de 4 cm de la pinza lo **agarra** (con el puño no se puede: la mano choca con la mesa). Vale para las dos manos y gana sobre caminar y sobre el gatillo. El puño sigue siendo el agarre de todo lo demás (KI-179) | `PenGrabRadius` = 0,04 |
| **Agarre de la mesa** | (1) La búsqueda del agarre cercano se corre 3,5 cm desde la palma hacia donde cierran los dedos y el radio pasa de 9 a 11 cm: agarrando desde arriba algo apoyado en la mesa, la palma queda alta y antes no lo encontraba. (2) Al lado de algo agarrable, el puño cuenta con los dedos a medio cerrar (sobre una caja o un libro no cierran del todo). Se suelta igual que siempre | `NearRadius` = 0,11, `NearReach` = 0,035, `CurlOnNear` = 1,42 (antes solo `CurlOn` = 1,3; se corta con `CurlOff` = 1,5) |
| **Agarre del cinturón** | En una ranura del cinturón (`VrInventoryBelt.CanGrab`), el pellizco también saca la herramienta, como el puño: abajo el visor rastrea peor y el puño cuesta | — |

Código:
- `VrHandInput`:
  - `PinchUse.Grab` y `TryPinchGrab`;
  - `Grip = puño || pellizco que agarra`;
  - búsqueda corrida (`probe`);
  - `Evaluate(..., hand.Near != null)`.
- `HandGestureMath`: constantes nuevas y `Evaluate` con `nearGrabbable`. El `Evaluate` de antes sigue y llama al nuevo con `false`.

## 1. Archivos (mover, no copiar)
- De `Tools/pendiente/manos6/` a `Assets/_Project/Scripts/Player/`, reemplazan: `VrHandInput.cs` y `HandGestureMath.cs` (base HEAD).
- `HandGraspTuningTests.cs` → `Assets/_Project/Tests/EditMode/` (nuevo).

## 2. Chequeo (uno)
EditMode `HandGraspTuningTests` (4): mano a medio cerrar agarra solo al lado de algo; se suelta igual; mano abierta no agarra; las
constantes son coherentes. El resto (lápiz, mesa, cinturón) depende del visor: ver «Qué probar».

## 3. Commit
Pathspec:
```
Assets/_Project/Scripts/Player/VrHandInput.cs Assets/_Project/Scripts/Player/HandGestureMath.cs Assets/_Project/Tests/EditMode/HandGraspTuningTests.cs Assets/_Project/Tests/EditMode/HandGraspTuningTests.cs.meta
```
```
VR manos: el lápiz se agarra con un pellizco, y agarrar de la mesa y del cinturón es más fácil

Ajuste de G1–G6 con los reportes de Tamara. Un pellizco junto a un lápiz, una pluma o un pincel los agarra; el agarre cercano busca
hacia donde cierran los dedos y, al lado de algo agarrable, el puño cuenta a medio cerrar; en el cinturón, el pellizco también saca la
herramienta. Umbrales como constantes en HandGestureMath.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## 4. Docs
`Docs/CHANGELOG.md`: «2026-12-08 — Manos (PC2): el lápiz, la pluma y el pincel se agarran con un pellizco; agarrar de la mesa y del
cinturón es más fácil.» `Docs/GAME_DESIGN.md`, párrafo de manos: «Agarrar = cerrar la mano; los lápices, plumas y pinceles también con un
pellizco; en el cinturón vale el pellizco.» (info-tutoriales, si lo suma en sus textos).

## Qué probar en el visor (modo manos)
1. Lápiz acostado en la mesa: pellizcarlo con el índice y el pulgar lo agarra. Después, el pellizco usa la herramienta como siempre.
2. Una caja o un libro en la mesa: bajar la mano encima y cerrarla a medias lo agarra. En el aire, la mano a medias no agarra nada.
3. Cinturón: llevar la mano a una ranura y pellizcar saca la herramienta.
4. Si algo se agarra solo o cuesta, se ajustan las constantes de la tabla.
