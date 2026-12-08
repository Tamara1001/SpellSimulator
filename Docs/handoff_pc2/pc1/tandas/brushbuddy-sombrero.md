# Tanda 13: brushbuddy-sombrero

Pedido de la prueba de Tamara del 8/12 (`Docs/handoff_pc1/REPARTO_PRUEBA_2026-12-08.md`, PC2 punto 4): el Brushbuddy de cada jugador lleva un sombrerito igual al del jugador, con el color de su ropa.

**Base:** origin/pc2 `e55afe19`. **Necesita Build:** sí, para verlo en Quest. Compilado fuera de Unity; sin Build ni Play.

**Orden de instalación: manos13 → portales-objetos → multiplayer4 → esta tanda** (confirmado con multiplayer4 el 8/12).
- **manos13** reemplaza `PlayerAvatar.cs` entero. Mi única línea (`ModelAsset`) es un parche exacto que se aplica ENCIMA de su archivo: probé `patch()` sobre `Tools/pendiente/manos13/PlayerAvatar.cs` y entra. No reemplazo su archivo.
- multiplayer4 confirmó que `Spawned` sale dentro de `BrushbuddySpawner.Build`, justo después de `rig.Bind`, con la raíz en el origen sin girar, y que `ResetStatics` limpia el evento en SubsystemRegistration. En la copia, NetPlayer llama `ApplyLook` al armarla y en cada cambio de aspecto del dueño (`BrushbuddyPuppet` busca `IBuddyLook` en los hijos; el mío está en la raíz).

**Depende de la tanda de multiplayer4: aplicarla DESPUÉS.**
- multiplayer4 agrega `IBuddyLook` (interfaz nueva) y `BrushbuddySpawner.Spawned(raíz, puppet)` con `Spawn(bool puppet)`.
- `brushbuddy-sombrero_apply.js` se niega a aplicar si eso todavía no está.
- Contrato acordado con esa sesión el 8/12: no toco `BrushbuddySpawner.cs` ni `Brushbuddy*.cs`.

## Qué hace
- **Sombrero copiado del avatar.**
  - El modelo del vestidor (`GenericAvatar.fbx`) trae el sombrero como malla rígida (`Hat · Masculine`, hijo del hueso Head).
  - El gusano usa esa misma malla y esos materiales: «igual al del jugador» sin modelar nada nuevo.
- **Tamaño y lugar.**
  - Ala de 0,2 m. La cabeza del gusano mide 0,16 m de ancho, medida en Blender con los vértices del hueso Head, casco de tinta incluido.
  - La base del sombrero apoya en la coronilla (7,9 cm sobre el hueso y 6,5 cm adelante) y se hunde 2 cm para no flotar.
  - Conserva el giro que tiene en el avatar.
  - Cuelga del hueso `Head`: acompaña el andar, la cabeza curiosa, los saltos y el susto.
- **Color.**
  - Lo tiñe el mismo `AvatarAppearance` que al jugador: copa y forro con el color de la **capa** (es la regla del sombrero del jugador), la cinta sin cambios.
  - Cambia en vivo cuando el jugador toca el vestidor (`AvatarAppearance.Changed`).
- **Multijugador** (contrato con [Multiplayer](#local_7b258fd8-4550-43b9-bd45-1e4e92712917), multiplayer4).
  - No viaja nada nuevo por red: el color sale del `avatarLook` que `NetPlayer` ya sincroniza (NetAvatarLook).
  - `BrushbuddyHat` se suscribe a `BrushbuddySpawner.Spawned` y le pone el sombrero a cada gusano, propio o puppet.
  - Implementa `IBuddyLook`: al puppet, multiplayer4 le llama `ApplyLook(lookDelDueño)`. Hasta que llega, el puppet muestra el color de fábrica.
  - El gusano propio sigue al vestidor local.
  - No toqué `Net*`.
  - Le pedí a multiplayer4 que `Spawned` salga después de `rig.Bind` y antes de mover la raíz: la coronilla se mide en la pose de reposo.
- **Si falta algo** (el avatar del jugador, su nodo Hat o el hueso Head del gusano), el gusano sale sin sombrero y deja un aviso `[Brushbuddy] Sin sombrero: …`. No rompe nada.

## Archivos (fuente → destino)
| Fuente | Destino |
|---|---|
| `Logs/tanda/brushbuddy-sombrero/BrushbuddyHat.cs` | `Assets/_Project/Scripts/World/Companion/BrushbuddyHat.cs` (nuevo) |
| `Logs/tanda/brushbuddy-sombrero/BrushbuddyHatMath.cs` | `Assets/_Project/Scripts/World/Companion/BrushbuddyHatMath.cs` (nuevo, lógica pura) |
| `Logs/tanda/brushbuddy-sombrero/BrushbuddyHatMathTests.cs` | `Assets/_Project/Tests/EditMode/BrushbuddyHatMathTests.cs` (nuevo, 6 tests) |
| parche | `Assets/_Project/Scripts/Player/PlayerAvatar.cs`: `internal GameObject ModelAsset => modelAsset;` |
| `Logs/tanda/brushbuddy-sombrero/chequeo.cs` | (no se copia) RunCommand para la PC1 |

**Compilación fuera de Unity:** `node Logs/tanda/brushbuddy-sombrero_compilar.mjs <scratch>`.
- Aplica todo sobre HEAD en copias y compila Runtime, Editor, Tests y `chequeo.cs`.
- Usa un stub de `Spawned` y `IBuddyLook` mientras no esté la tanda de multiplayer4.
- Los cuatro dan **OK**.
- Los tests no se pudieron correr fuera de Unity porque `Quaternion` usa llamadas internas del motor. Los casos están verificados a mano.

## Pasos (PC2)
0. Primero, la tanda de multiplayer4.
1. `node Logs/tanda/brushbuddy-sombrero_apply.js`. Es un reemplazo exacto: si el código cambió o falta lo de multiplayer4, falla sin tocar nada. Después conviene recompilar con lo real.
2. `node Logs/tanda/brushbuddy-sombrero_stage.js`, para la entrada del CHANGELOG.
3. Commit:
```
node Logs/tanda/brushbuddy-sombrero_stage.js --stage-only
git add -- Assets/_Project/Scripts/Player/PlayerAvatar.cs Assets/_Project/Scripts/World/Companion/BrushbuddyHat.cs Assets/_Project/Scripts/World/Companion/BrushbuddyHatMath.cs Assets/_Project/Tests/EditMode/BrushbuddyHatMathTests.cs
git commit -m "Brushbuddy: sombrerito igual al del jugador, con el color de su ropa" -m "Copia chica del sombrero del avatar (nodo Hat del vestidor) en la cabeza del gusano, colgada del hueso Head y teñida por AvatarAppearance (color de la capa, en vivo con el vestidor). BrushbuddyHat se arma con BrushbuddySpawner.Spawned e implementa IBuddyLook (contrato con multiplayer4): el puppet de otro jugador recibe el avatarLook que ya viaja por red. BrushbuddyHatMath con 6 tests." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```
Las `.meta` de los 3 `.cs` nuevos las crea Unity al compilar. Van en el commit siguiente al de abrir el proyecto.

## Para la PC1
1. Tests EditMode: `BrushbuddyHatMathTests`, 6 en verde.
2. Play en Pradera con el Brushbuddy encendido. Avisar a Tamara antes de entrar en Play.
3. Correr `Logs/tanda/brushbuddy-sombrero/chequeo.cs` con Unity_RunCommand.
   - Tiene que salir `[brushbuddy-sombrero] OK`: sombrero en la cabeza, mismo color que el sombrero del jugador y ancho entre 0,1 y 0,4 m.
   - Deja la captura `Docs/Capturas/brushbuddy_sombrero.png`.
4. Mirar la captura:
   - si el sombrero está torcido o hundido, ajustar `HeadTopUp`, `HeadCenterForward`, `Sink` o `HatWidth` en `BrushbuddyHatMath`;
   - si sale de costado o al revés, avisar a la PC2: sería el frente del avatar (Head → HeadAnchor).
5. Cambiar el color de la capa en el espejo o vestidor: el sombrero del gusano tiene que cambiar al instante.
