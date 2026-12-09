# Tanda `opt-red` (PC2): optimización de red, fase A (A4, A5, H9 y H11)

Aprobada por Tamara. Contexto: `Docs/handoff_pc2/OPTIMIZACION_2026-12-08.md` y `Docs/handoff_pc2/auditoria/red.md`.

**Estado:**
- **Base:** origin/main `dcd78441`, que ya trae multiplayer4 y multiplayer5. Los 7 archivos que toco estaban sin cambios locales.
- Compila fuera de Unity: Runtime, Editor y Tests.EditMode OK (`node Logs/tanda/compilar_opt_red.mjs <dir>`).
- **Instalación:** copiar los 8 `.cs` de `Logs/tanda/opt-red/` sobre `Assets/_Project/` (misma ruta). El test nuevo trae `.meta` al importar.
- No se corrió nada en Unity (ni tests, ni Play, ni build). Nada commiteado.
- El comportamiento visible no cambia. Lo único nuevo es que el log de dibujo queda apagado (ver A4).

## A4. Dibujo, reactivos y efectos: sin logs ni basura por tick

**`NetCanvasSync`:**
- Saqué los dos `Debug.Log` que salían por cada envío y cada recepción de trazos (cada 50 ms por lienzo, en todas las máquinas).
  - Quedan detrás de `NetCanvasSync.VerboseLog = true` (apagado), y solo en el Editor o en un Development Build (`[Conditional]`).
  - Con el flag apagado no se arma ni el texto.
  - Siguen el aviso de alargue ajeno (multiplayer5) y el error de huella distinta: salen una vez, por evento.
- Reutiliza todo lo que antes creaba en cada tick o mensaje:
  - las listas de quitados y de operaciones;
  - la copia del tramo que se manda (un `Stroke` fijo);
  - la lista de destinos del reenvío del anfitrión;
  - el arreglo donde el anfitrión lee el mensaje para reenviarlo;
  - el arreglo donde se lee cada trazo que llega.

  Lo que sigue alocando es solo lo inevitable: el `Stroke` nuevo que entra a la sesión, y el `byte[]` de `StrokeCodec.Encode` al mandar
  (está en `Core`, fuera de esta tanda).

**`NetReactiveSync` y `NetEffectsSync`:** no tenían logs por tick.
- Reutilizan la lista de cambios de objetos (4 Hz), el arreglo del pasto en llamas al recibir (2 Hz; `GrassFire.NetApplyState` no se lo guarda)
  y la lista de charcos (4 Hz). El `foreach` sobre la lista pasó a `for`.
- Sigue alocando `GrassFire.NetPackState` en el anfitrión (2 Hz mientras arde): es de `Reactions`, queda para H8.

## A5. Cuerpos seguidores quietos y un solo bucle

- **`NetBody`:** el seguidor (cliente) que llega a su pose se deja exacto ahí y **deja de llamar a `MovePosition`/`MoveRotation`** hasta el
  próximo `SetTarget`. Así PhysX lo puede dormir y no recalcula sus contactos.
  - Cuenta como llegado a < 0,5 mm y < 0,05°. Es menos que lo que el servidor cuenta como movimiento (3 mm / 0,25°): la diferencia no se ve.
  - Desde 3 mm llega en ~5 pasos.
  - El refresco rotativo del anfitrión (12 cuerpos cada 0,5 s) lo despierta un paso y se vuelve a quedar quieto.
  - Antes, los ~200 cuerpos de la Pradera seguían moviéndose 50 veces por segundo para siempre.
- **Un solo bucle:** `NetBody` ya no tiene `FixedUpdate`. `NetWorld.FixedUpdate` recorre la lista de cuerpos y llama `Step` a cada uno (los
  inactivos no se mueven, como antes): son ~200 llamadas menos del motor por paso de física.
  - Diferencia mínima: con huellas distintas (`mismatch`) los cuerpos ya no siguen avanzando hacia su último objetivo. En ese caso el mundo
    compartido igual queda apagado.
- `NetBody.Settled` dice si el cuerpo está quieto (para el Profiler o un bot). La regla está en `NetBodyMath.Arrived` y tiene test
  (`NetBodySettleTests`, 3 tests).

## Extras de la auditoría

- **H11:** al aplicar operaciones remotas, si lo local ya estaba todo mandado, se toman de nuevo las marcas del lienzo. Antes, el tick
  siguiente corría el diff entero sin nada que mandar, cada 50 ms en cada máquina mientras otro dibujaba. Si había cambios locales sin mandar,
  no se tocan: los encuentra el diff como siempre.
- **H9:** lo que llega por red se pinta con un solo cambio de RenderTexture por operación, en vez de uno por punto. Es el nuevo
  `DrawingCanvas.DrawRange(puntos, desde, ancho)`, y cada tramo sigue saliendo del punto anterior del mismo trazo (multiplayer5). Casi
  siempre un mensaje trae una sola operación, así que es un `BeginDraw` por mensaje.

## Archivos (8; rutas bajo `Assets/_Project/`)

| Archivo | Cambio |
|---|---|
| `Scripts/Net/World/NetCanvasSync.cs` | Sin logs (flag + `[Conditional]`), búferes reutilizados, H11, `DrawRange` |
| `Scripts/Canvas/DrawingCanvas.cs` | `DrawRange` (H9) |
| `Scripts/Net/World/NetReactiveSync.cs` | Lista de cambios y arreglo del pasto reutilizados |
| `Scripts/Net/World/NetEffectsSync.cs` | Lista de charcos reutilizada |
| `Scripts/Net/World/NetBody.cs` | Quieto al llegar; `Step` en vez de `FixedUpdate`; `Settled` |
| `Scripts/Net/World/NetBodyMath.cs` | `Arrived`, `SettleDistance`, `SettleAngle` |
| `Scripts/Net/World/NetWorld.cs` | `StepBodies`: un solo bucle |
| `Tests/EditMode/NetBodySettleTests.cs` (nuevo) | 3 tests |

## Pruebas para la PC1

0. Instalar y abrir Unity: compilación limpia; `NetBodySettleTests` y `NetBodyMathTests` en verde. Correr `HarnessPlaySmoke`.
1. **Dibujo — `SpellSimulator/Harness/Run Bots Draw (local)`**, y además vos dibujando en el mismo atril que el bot:
   - el bot pasa igual que antes;
   - la consola **no** muestra `[NetCanvas] envio …` ni `[NetCanvas] llegan …`;
   - los trazos se ven completos y separados en las dos máquinas (como multiplayer5);
   - **Profiler en el anfitrión** (Deep Profile apagado): `NetWorld.FixedUpdate` → `NetCanvasSync.Tick` con **GC Alloc 0 B** en los cuadros sin
     dibujo nuevo. Al dibujar, solo unos pocos bytes (el `Encode` del tramo). Comparar con `main` sin la tanda: antes había KB por segundo y
     `Debug.Log` en la línea de tiempo.
   - Para depurar se puede prender `NetCanvasSync.VerboseLog = true` (Editor o Development Build).
2. **Mundo — `SpellSimulator/Harness/Run Bots World (local)`:**
   - el bot pasa igual que antes (poses, agarre, soltar, reinicio);
   - **Profiler en el cliente**: en `FixedUpdate.PhysicsFixedUpdate` ya no aparecen ~200 `NetBody.FixedUpdate`. `NetWorld.FixedUpdate`
     incluye el bucle, y su tiempo con todo quieto tiene que ser bastante menor que la suma de antes.
   - En **Physics** (Profiler), con la escena quieta, los cuerpos activos o despiertos del cliente bajan mucho respecto de `main`.
   - A ojo en el cliente: un objeto empujado por el anfitrión llega a su lugar sin vibrar ni quedarse corrido. Uno que reposa sobre otro no
     tiembla. Lo agarrado y soltado sigue igual (fantasma de 0,35 s y vuelta a seguir).
3. `Run Bots Effects (local)` y `Run Bots Grab (local)` siguen pasando (fuego, charcos y agarre no deberían cambiar).
4. Si hay Quest a mano: un cliente Quest en la Pradera quieta, con el Profiler conectado. Menos ms de física por paso que en `main`.

## Lo que no entra en esta tanda

- `StrokeCodec.Encode` y `GrassFire.NetPackState` siguen alocando un `byte[]` por envío (fuera de `Net`; H8 cambia el pasto entero).
- Tramo perdido de un trazo sin resincronizar (H11, primer punto): solo importa si se pasa a UDP (H1).
