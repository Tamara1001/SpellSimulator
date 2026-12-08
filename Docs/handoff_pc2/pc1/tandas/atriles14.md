# atriles14 — los hechizos no afectan al atril del que salen (tanda 14)

Pedido de Tamara: algunos hechizos le pegan al atril del que salen y lo tiran. Que ignoren su propio atril o lienzo de origen en la colisión,
el empuje, el viento, la explosión y el crush, también en los atriles de tutorial fijos, cinemáticos o anclados.

Compilado fuera de Unity contra HEAD e55afe19 (origin/pc2): Runtime, Editor, Tests EditMode y el script de diagnóstico OK. También compila con
follaje-reacciona instalada antes (`FOLLAJE=1`).
**Solo Runtime: no hace falta regenerar el mapa.** Hace falta un Build para probarlo.

## Causa
- Ya existía un arreglo (KI-183), pero solo reconocía dos cosas: el Rigidbody del lienzo y el atril con slot (`CanvasEasel`) donde estaba acoplado.
- **Caballete de tutorial** (`CanvasDesigns`, sin slot): el lienzo es hijo del caballete y tiene su propio Rigidbody cinemático.
  - Por eso «el cuerpo del lienzo» era el papel, y la madera no se reconocía.
  - El empuje de su propio hechizo (viento, chorro de agua, ráfaga y explosión, vórtice, succión) lo movía y lo volcaba.
- **Fuego y crush** (`MagicWorld`): solo se salteaba el objeto exacto del lienzo, ni el atril con slot ni el caballete.
  - Los atriles son de madera (reactivos).
  - El fuego del propio sello los prendía, y el crush y la explosión les sumaban impacto hasta romperlos. El viento soltaba sus piezas si eran prefracturadas.
- **Tierra:** la roca nace delante del papel y cae, y las estacas, el muro y el puente nacen alrededor del sello.
  - Una roca grande caía sobre las patas del atril, y una pieza que terminaba de crecer encimada lo empujaba al separarse.
- **Columna de viento** hacia arriba: levantaba el atril (no tenía ninguna excepción).
- **Cristal:** cristalizaba el caballete de tutorial de su propio sello.

## Arreglo
- **`SpellOrigin`** (nuevo, en `Output`): de dónde sale el hechizo. Reconoce tres cosas:
  - el cuerpo del lienzo;
  - el atril con slot donde está acoplado;
  - el **sostén**: el ancestro más cercano con Rigidbody, `CanvasEasel`, `EaselCollisionFilter` o `ElementReactive`. Puede ser dinámico, cinemático o fijo.

  `MagicField.Origin` lo arma una vez por hechizo, y `MagicField.IsFromOrigin(t)` es la consulta.
- **Resguardos del sostén:**
  - tiene que medir como un mueble: ningún lado mayor a 4 m, para no excluir nunca un edificio;
  - nunca es el jugador: un lienzo en la mano no tiene sostén, así el jugador sigue recibiendo su propio viento para planear o impulsarse.
- **Dónde se consulta:**

| Qué | Archivo | Antes | Ahora |
|---|---|---|---|
| Empuje (viento, agua, fuego, ráfaga y explosión, vórtice, succión, hold, levitar) | `MagicField.Gather` | papel + atril con slot | todo el origen |
| Fuego, crush, impacto, viento que suelta piezas | `MagicWorld.ExposeToSpells` | solo el papel | todo el origen |
| Columna de viento ascendente | `WindColumn` | nada | todo el origen |
| Viento que desfija lo que flota | `WindUnpins` | nada | todo el origen |
| Chorro de agua (dónde corta) | `WaterJetTube` | el papel | todo el origen |
| Cristal | `CrystalSpell` | el Rigidbody del papel | todo el origen |
| Roca, muro, puente y estacas (choque) | `RockSpell`, `EarthShapes` → `OriginCollisionGuard` (nuevo) | nada | no chocan con el origen mientras sigan encimados |

- **`OriginCollisionGuard`:** ignora los choques de la pieza con el papel y su atril cuando su collider se prende al terminar de formarse.
  - Cuando la pieza se separa 15 cm, los choques vuelven a la normal: una roca arrojada después contra el atril sí lo golpea.
  - Se revisa 4 veces por segundo, y solo mientras la pieza siga encimada.
- **Sin cambios:**
  - el daño a seres vivos;
  - el lavado de la tinta, que ya salteaba al sello;
  - el fuego que se contagia desde otro objeto que arde: si el papel se prende por otro lado, el atril puede arder;
  - el crush de tierra contra estructuras (`MeshBreaker`), que no corta atriles.

## Archivos
Nuevos (origen `Logs/tanda/atriles14/` → destino `Assets/_Project/`):
| Origen | Destino |
|---|---|
| `Scripts/Output/SpellOrigin.cs` (`SpellOrigin` + `SpellOriginMath`) | `Scripts/Output/SpellOrigin.cs` |
| `Scripts/Output/Bodies/OriginCollisionGuard.cs` | `Scripts/Output/Bodies/OriginCollisionGuard.cs` |
| `Tests/EditMode/SpellOriginMathTests.cs` (2 tests) | `Tests/EditMode/SpellOriginMathTests.cs` |

Parcheados con reemplazos de texto exacto (`parches.cjs`), en `Scripts/`:
- `Output/MagicField.cs`
- `Reactions/MagicWorld.cs` (una línea; también lo toca follaje-reacciona, por eso va parcheado y se instala en cualquier orden)
- `Output/Bodies/WaterJetTube.cs`
- `World/WindUnpins.cs`
- `Output/Bodies/WindSpell.cs`
- `Output/Bodies/WindColumn.cs`
- `Output/Bodies/CrystalSpell.cs`
- `Output/Bodies/RockSpell.cs`
- `Output/Bodies/EarthShapes.cs`

Instalar desde la raíz: `node Logs/tanda/atriles14/instalar.cjs`.
- Primero prueba todos los parches: si alguno no aplica, no toca nada.
- Se niega si alguno de esos archivos tiene cambios sin commitear.

## Script RunCommand (opcional, sin reflexión ni rutas absolutas)
`Logs/tanda/atriles14/diagnostico-atriles.cs`, después de instalar. Funciona en Edit, pero mejor en Play, con los lienzos acoplados.
- Para cada lienzo lista su origen: cuerpo, sostén (dinámico, cinemático o fijo) y atril acoplado.
- Se espera que cada caballete de tutorial y cada atril aparezcan junto a su lienzo, y que ningún sostén sea un edificio.

## Mensaje de commit
```
Física: los hechizos no empujan, ni prenden, ni rompen el atril del que salen

SpellOrigin reúne el lienzo emisor, el atril donde está acoplado y su sostén (el caballete de tutorial, con el lienzo
anidado y cinemático, no se reconocía). Lo consultan el empuje de MagicField, el fuego/crush/impacto de MagicWorld, la
columna de viento, WindUnpins, el chorro de agua y el cristal; la roca y las piezas de tierra no chocan con el atril
mientras sigan encimadas (OriginCollisionGuard). Test SpellOriginMathTests.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## Chequeos para la PC1
1. Compila; tests EditMode verdes: `SpellOriginMathTests` (2).
2. `HarnessPlaySmoke` como siempre. «KI-183: un chorro de agua desde el atril del campo no lo mueve» tiene que seguir en verde.
3. A mano en el Build, desde un **caballete de tutorial** y desde un **atril con slot**:
   - viento (cono, ráfaga y hacia arriba): el atril no se mueve, y lo que está delante sí;
   - agua (chorro): el atril no se mueve, y el chorro no corta en la madera;
   - fuego, y fuego con crush: el atril no se prende ni se rompe, y lo de enfrente sí;
   - tierra (roca, estacas, muro): la roca cae delante sin volcarlo, y una estaca encimada no lo empuja; después, tirarle la roca con la mano sí lo golpea;
   - cristal: el atril no queda cristalizado.
4. Con un lienzo **en la mano**: el propio viento hacia abajo sigue impulsando al jugador, como antes.
5. Opcional: `diagnostico-atriles.cs`.

## Riesgos
- Si un lienzo está colgado de un mueble reactivo chico (≤ 4 m), ese mueble tampoco recibe el hechizo de su propio lienzo. Es lo buscado para atriles y
  caballetes; no encontré otros casos en el mapa, pero el diagnóstico los lista.
- En red, `MagicWorld` solo corre en el anfitrión (como antes). El resto es local en cada máquina y usa el mismo origen.
