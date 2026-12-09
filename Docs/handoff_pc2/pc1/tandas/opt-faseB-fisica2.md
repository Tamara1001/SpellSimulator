# opt-faseB-fisica2: el jugador atraviesa los escombros

Pedido de Tamara a través del coordinador. **Patch sin commitear:** `Logs/tanda/opt-faseB-fisica2.patch` (10 archivos, +93 −8). **Aparte de atravesar los escombros, no cambia nada visible.**

- Aplica con `git apply --check` sobre `375f13c3` (HEAD) y sobre el árbol compartido actual.
- Compila fuera de Unity (Runtime, Editor y Tests.EditMode) sobre un export de HEAD con el patch aplicado.
- Sin Play y sin tests corridos.

## Qué hace

| Archivo | Cambio |
|---|---|
| `Player/PlayerLayer.cs` (nuevo, más `.meta`) | `Apply(root)` pasa a la capa «Player» la raíz y cada objeto del cuerpo con un collider sólido que esté en Default. No toca triggers ni lo que ya tiene capa propia (avatar visual en LocalAvatar, brazos, contactos en Ignore Raycast) |
| `Player/PlayerMovement.cs` | Llama a `PlayerLayer.Apply(gameObject)` en `Awake`. Hoy mueve la raíz `Player` (cápsula y Rigidbody) y `Model` (cápsula) del prefab |
| `Reactions/DebrisLayer.cs` | Suma «Player» a las capas que un escombro ignora. La ejecución lo asegura la primera vez que se usa la capa Debris |
| `Editor/PhysicsSettingsSetup.cs` | Solo el texto del log. La matriz la escribe la misma llamada a `DebrisLayer.ApplyMatrix`, que ahora incluye Player |
| `Net/NetPlayerContact.cs` | En el anfitrión, la cápsula de contacto de un avatar remoto ignora los escombros: no le pegan a la copia de alguien a quien en su máquina atraviesan |
| `Output/ElementVfx.cs` y `Reactions/WaterPuddleManager.cs` | Se les quita «Player» de la máscara que la excluía (ver abajo): las partículas de los hechizos y las de agua siguen rebotando en el jugador, y los charcos y rayos de agua lo siguen viendo, igual que cuando estaba en Default |
| `Tests/EditMode/OptFisicaTests.cs` | `PlayerLayer_MovesBodyCollidersButNotTriggersOrOwnLayers` y `WaterGroundMask_StillHitsThePlayer` |
| `Editor/HarnessPlaySmoke.cs` | Nuevo chequeo en el bloque de escombros: «el jugador esta en la capa Player (…) y atraviesa los escombros (True)» |

**No hay capa nueva:** «Player» existe en el TagManager en el lugar 3 desde siempre, pero nadie la usaba porque el jugador estaba en Default. En la matriz choca con todo, igual que Default. Lo único nuevo es el par Player↔Debris apagado.

**ProjectSettings:** hay que correr *SpellSimulator/Optimización/Aplicar ajustes de física* una vez, para que el par Player↔Debris quede guardado en `DynamicsManager.asset`. Lo commitea quien lo corra. Aunque no se corra, la ejecución lo aplica igual.

## Qué revisé que asumía Default

| Qué | Resultado |
|---|---|
| **Rayos de piso, escalón y techo del jugador** | `groundLayer` serializado = 123 (capas 0, 1, 3, 4, 5 y 6): ya incluía la 3, así que se comportan igual. No se ve a sí mismo porque los rayos salen de adentro de la cápsula, como antes |
| **Agarre y pistas** | `interactLayer` = 192 (Canvas e Interactable): no ve ni Default ni Player. Sin cambio |
| **Rayos con `~0` o `DefaultRaycastLayers`** (hechizos, `MagicField`, `MagicWorld`, cristal, fogata, `SoftGround`, `RingCounter`, VR) | La capa 3 está en todas esas máscaras: siguen viendo al jugador igual que en Default |
| **Máscaras que excluían «Player»** | Solo dos, y no excluían a nadie porque la capa estaba vacía: `ElementVfx.CollisionMask` (colisión de las partículas de todos los hechizos) y `WaterPuddleManager.GroundMask` (piso de los charcos, rayos de `WaterSpell` y colisión de sus partículas). A las dos se les quitó «Player»: quedan sin UI, TransparentFX ni Ignore Raycast, y el jugador choca como antes |
| **Viento, empuje de hechizos, agua y daño** | `WindColumn`, `WaterJetTube`, `WaterOrb`, `VrArmsRig` y el resto usan `~0` o `DefaultRaycastLayers`, que incluyen la capa 3; `MagicField`/`WindCatcher` y los triggers de daño deciden por componente. Ninguna otra máscara (ni las `cullingMask` de cámaras) excluye Player, así que nada quedó distinto |
| **Triggers de tutoriales, agua, inundaciones, portales, fogata y daño** | Deciden por componente (`GetComponentInParent<PlayerMovement>`, `IPlayerContext`, `attachedRigidbody`), no por capa. `ImpactDamage` ya no recibe golpes de escombros, que es coherente con atravesarlos |
| **NetBody y red** | `NetWorld` registra los cuerpos por `Respawnable` y excluye al jugador. Los avatares remotos (`NetPlayer.prefab`) no tienen colliders; en el anfitrión llevan el trigger «Contacto» en Ignore Raycast, que no cambia. Ese contacto ignora los escombros por el chequeo nuevo |
| **espejo18** | Clona desde `MirrorSubjects` (los modelos del avatar, en LocalAvatar) y pone los clones en la capa del espejo. No depende de la capa del cuerpo |
| **Cámaras** | Ninguna excluye la capa 3. `Model` tiene `MeshRenderer` y se sigue viendo igual que antes. `PlayerAvatar` solo saca LocalAvatar de las cámaras propias |
| **Harness** | Ningún harness busca al jugador por capa: lo encuentran por nombre o por componente |

## Riesgos

- Un escombro grande no frena ni empuja al jugador: se atraviesa, como pidió Tamara.
- Las rocas de hechizo (`RockSpell`) **no** van a la capa Debris: se siguen pudiendo pisar, empujar y agarrar. Las piedras de muros, puentes y abanicos de tierra (`EarthShapes`) tampoco: siguen siendo sólidas para caminar.
- Si algún objeto del prefab Player se agrega más adelante con un collider sólido en Default, también pasa a la capa Player. Eso es lo esperable para el cuerpo; para una herramienta que nazca como hija, no.

## PC1: qué probar

1. Aplicar el patch, abrir el Editor y correr *Aplicar ajustes de física*. En la consola tiene que salir «Capa «Debris»: sin choques con … ni el jugador». Commitear `DynamicsManager.asset`.
2. EditMode: `OptFisicaTests` (8).
3. Smoke:
   - el chequeo «el jugador esta en la capa Player (Player) y atraviesa los escombros (True)»;
   - los chequeos de piso, escalones, agacharse y terraza siguen como antes (`groundLayer` ya incluía la capa 3).
4. A mano en PC y en VR:
   - romper una mesa y caminar a través de las piezas: no traban ni empujan;
   - caminar, saltar, subir la escalera de la torre y entrar al agua: igual que antes;
   - agarrar herramientas, papeles y libros: igual que antes;
   - frente al espejo: el reflejo del cuerpo sigue apareciendo;
   - tirar fuego y agua contra el propio cuerpo o ponerse bajo la lluvia: las chispas y gotas rebotan en el jugador como antes.
5. En red, con dos PC: los escombros de un crush atraviesan al cliente, y el anfitrión no le saca vida por escombros.

## Para el CHANGELOG (lo pega el coordinador)

```
## 2026-12-09 — El jugador atraviesa los escombros (opt-faseB-fisica2)

- Pedido de Tamara. El cuerpo del jugador pasa a la capa «Player» (`PlayerLayer`, al despertar `PlayerMovement`), que ya existía y no se
  usaba, y esa capa no choca con Debris (`DebrisLayer`). En el anfitrión, el contacto de los avatares remotos ignora los escombros. Para lo
  demás la capa se comporta como Default (piso, agarre, rayos de hechizos y triggers sin cambio). Las máscaras de partículas
  de `ElementVfx` y `WaterPuddleManager` ya no excluyen Player, así que nada visible cambia. Tests `PlayerLayer_MovesBodyCollidersButNotTriggersOrOwnLayers`
  y `WaterGroundMask_StillHitsThePlayer`, y chequeo de smoke. Hay que correr «Aplicar ajustes de física» para guardar la matriz.
```
