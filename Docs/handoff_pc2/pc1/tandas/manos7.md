# Tanda: manos7 (G7: empujón y tirón con la palma abierta para lo que flota)

**Va DESPUÉS de `manos6.md`** (pisa `VrHandInput.cs` y `HandGestureMath.cs` de manos6). Sin Build del mapa ni escenas.
**Compilada fuera de Unity:** `node Tools/pendiente/manos7/compilar_cadena.mjs <scratch>` (HEAD + manos6 + manos7) → **Runtime OK, Editor OK,
Tests.EditMode OK, ManosPalma OK, ManosPinza OK**. Los tests no los corrí.

## Qué hace
Con la mano **vacía y abierta** (los cuatro dedos estirados):
- **Empujón** hacia donde mira la palma, a más de 1,2 m/s: lo que flota adelante sale lanzado (6 m/s).
- **Tirón** hacia atrás, con la palma mirando a lo que flota: viene hacia la mano (4 m/s), para atajarlo con el puño.

«Lo que flota» es lo que tiene el efecto de flotando o está fijado en el aire. Puede ser lo soltado con «soltar un ave» o los papeles del
ambiente. Se busca con un cilindro de 30 cm de radio y 4 m delante de la palma.

Dispara una vez y se rearma cuando la mano casi se frena (histéresis: dispara > 1,2 m/s, se rearma < 0,4 m/s). No cuenta en estos casos:
- con algo en esa mano;
- con un pellizco en uso;
- con el puño o señalando;
- durante 1 s después de juntar las palmas (abrir el grimorio separa las manos contra la palma y no tiene que traer nada).

No choca con los gestos B. «Abrir moviendo = lanzar» es soltar lo que se tiene en la mano, y G7 solo cuenta con la mano vacía.

Código:
- `HandGestureMath.PalmPush` e `IsOpenHand` (puras, constantes `PushOpen`, `PushSpeed`, `PushRearm`, `PushAlign`).
- `VrHandPush` (nuevo): busca, desfija (`PinnedBody.Unpin`), saca el efecto (`FloatVisual.Detach`) y da la velocidad, como `LaunchBody`
  de agarre.
- `VrHandInput`: lo agrega en `Init`; suma `PalmsBusy` y `Pinching`.
- `VrControlsPanel`: un renglón en el cartel de manos, que pasa a 800 px.

**Red:** va por el mismo camino que agarrar y arrojar (`PlayerInteractor.TryGrab` / `Throw`), sin tocar archivos de vr-agarre:
1. `NetWorld.AllowLocalGrab`: lo que sostiene otro jugador no se toca, y en el cliente el cuerpo pasa a simularse acá.
2. `Holdable.Mark(cuerpo, jugador local)` avisa el agarre.
3. Se lanza.
4. `Holdable.Mark(cuerpo, NoOwner)` lo suelta en el mismo cuadro. `NetWorld.LateUpdate` manda la soltada con la velocidad final al
   anfitrión, igual que un tiro.

Compila, pero no lo probé con otro jugador.

## 1. Archivos (mover, no copiar)
- De `Tools/pendiente/manos7/` a `Assets/_Project/Scripts/Player/`:
  - reemplazan `VrHandInput.cs` y `HandGestureMath.cs` (base manos6) y `VrControlsPanel.cs` (base HEAD);
  - `VrHandPush.cs` es nuevo.
- `HandPushTests.cs` → `Assets/_Project/Tests/EditMode/` (nuevo).

## 2. Chequeo (uno)
EditMode `HandPushTests` (5): empujón, tirón, una sola vez hasta frenar, lento / de costado / mano cerrada no disparan, mano abierta.

## 3. Commit
Pathspec:
```
Assets/_Project/Scripts/Player/VrHandInput.cs Assets/_Project/Scripts/Player/HandGestureMath.cs Assets/_Project/Scripts/Player/VrControlsPanel.cs Assets/_Project/Scripts/Player/VrHandPush.cs Assets/_Project/Scripts/Player/VrHandPush.cs.meta Assets/_Project/Tests/EditMode/HandPushTests.cs Assets/_Project/Tests/EditMode/HandPushTests.cs.meta
```
```
VR manos: empujar con la palma abierta lanza lo que flota y tirar hacia uno lo trae (G7)

Con la mano vacía y abierta, un empujón hacia donde mira la palma lanza lo que flota adelante y un tirón hacia atrás lo trae.
Dispara una vez y se rearma al frenar; no cuenta con algo en la mano, con un pellizco, con el puño ni al separar las palmas.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## 4. Docs
`Docs/CHANGELOG.md`: «2026-12-08 — Manos (PC2): empujar con la palma abierta lanza lo que flota; tirar hacia uno lo trae (G7).»
`Docs/MANOS_QUEST_PLAN.md` §8: G7 «hecho (manos7), falta probar en el visor»; G8 «hecho (manos4)». En el orden de después del 9:
«brazos con dedos reales» ya estaba en 41c71021.

## Qué probar en el visor (modo manos)
1. Agarrar algo, soltarlo flotando (palma arriba, abrir subiendo). Con la mano vacía y abierta, empujarlo: sale lanzado.
2. Dejarlo flotando de nuevo, palma hacia él y tirar la mano hacia uno: viene; atajarlo con el puño.
3. Saludar o mover la mano de costado: no pasa nada. Abrir el grimorio con las palmas: no trae nada.
