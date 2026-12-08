# Tanda: brushbuddy2 (reacciones del Brushbuddy, KI-160)

Pedido de Tamara: un set chico de reacciones que se lea bien y no cueste en Quest. **No necesita Build**: el Brushbuddy se arma por código al entrar en Play.

**Compilado fuera de Unity** con `node Logs/tanda/brushbuddy2_compilar.mjs <scratch>`: Runtime, Editor, Tests y el script de captura dan OK.

**Tests corridos fuera de Unity** (un runner por reflexión con el dll compilado): `BrushbuddyReactionsTests` (9, nuevos), `BrushbuddyMotionTests` (9) y `BrushbuddyBrainTests` (19). Dan **37 ok, 0 fallan**.

## El set

Las curvas puras están en `BrushbuddyMotion`. Todo es visual (huesos y alto del modelo), salvo el reculón y la marcha curiosa. No hay VFX, luces ni allocations por cuadro.

| Reacción | Cuándo | Qué hace |
|---|---|---|
| **Susto** | Aparece un hechizo (un `MagicField` de cualquiera) a menos de **1,5 m** en el plano. También al arrancar a huir del fuego. | Agacha cabeza y cuello 14°, tiembla, da un respingo de 5 cm y recula ~20 cm (impulso de 1,2 a 2,4 m/s que frena el control de marcha). Dura 1,1 s y corta el festejo. |
| **Festejo** | `SpellCaster.SpellCompiled` con un hechizo válido y activo (bien lanzado), el jugador a menos de **15 m** y él tranquilo (Idle o Follow). | Dos saltos (11 y 9 cm) y mueve la cola. Si el hechizo cae a menos de 1,5 m de él, gana el susto. |
| **Curiosidad** | El jugador lleva más de **3 s** quieto (raíz a menos de 0,2 m/s). | Se acerca a 0,45 m/s, frena en 0,9 m y ladea la cabeza ±16°. La marcha curiosa no cuenta como trabado: no lo hace reaparecer. |
| **Sacudida** | Mojado (el estado Shake de siempre). | Ola de perro mojado de la cabeza a la cola, con la cola moviéndose más. Arranca fuerte y se apaga en 1,3 s, con un rebote de 2,5 cm. Antes era un seno parejo de 28°. |
| **Huir del fuego** | Igual que antes (`BrushbuddyBrain`). | Igual que antes, más el susto al arrancar. |

- El lanzador se busca una vez con `FindFirstObjectByType<SpellCaster>`; si no hay, se reintenta cada 2 s. La suscripción se da de baja en `OnDisable`.
- La quietud se mide en los ticks de sentidos (8 Hz), sin cuadros extra.
- Para el harness y las capturas: `Brushbuddy.StartleAt(punto)`, `BrushbuddyRig.Celebrate()`, `BrushbuddyRig.Fright` y `Brushbuddy.PlayerStillTime`.

## Archivos (copiar; las `.meta` existentes no cambian)
- `Logs/tanda/brushbuddy2/BrushbuddyMotion.cs` → `Assets/_Project/Scripts/World/Companion/BrushbuddyMotion.cs` (reemplaza)
- `Logs/tanda/brushbuddy2/BrushbuddyRig.cs` → `Assets/_Project/Scripts/World/Companion/BrushbuddyRig.cs` (reemplaza)
- `Logs/tanda/brushbuddy2/Brushbuddy.cs` → `Assets/_Project/Scripts/World/Companion/Brushbuddy.cs` (reemplaza)
- `Logs/tanda/brushbuddy2/BrushbuddyReactionsTests.cs` → `Assets/_Project/Tests/EditMode/BrushbuddyReactionsTests.cs` (nuevo; la `.meta` la crea Unity)

Los tres de Companion estaban limpios (HEAD = 9129463d) cuando se copiaron. Si alguien los tocó después, comparar antes de pisar con `git diff 9129463d -- Assets/_Project/Scripts/World/Companion/`.

## Pasos
1. Copiar los 4 archivos.
2. Docs: `node Logs/tanda/brushbuddy2_stage.js`. Escribe CHANGELOG, WHA_MODELOS §2 y GAME_DESIGN (Brushbuddy) y stagea solo esas inserciones.
3. Compilación limpia. Tests EditMode: los de siempre más `BrushbuddyReactionsTests`.
4. **Chequeo puntual y capturas (una sola corrida, en Play en la Pradera):** `Unity_RunCommand` con `Logs/tanda/brushbuddy2/captura_chequeo.cs`, y a los ~2,5 s leer la consola.
   - Tiene que aparecer `[brushbuddy2] OK: festejo alegría … susto … reculó … m, escucha SpellCompiled True …`.
   - Guarda `Docs/Capturas/brushbuddy_festejo.png` (pico del primer salto) y `Docs/Capturas/brushbuddy_susto.png` (respingo con la cabeza gacha).
   - Son ~3 s de Play.
5. Smoke: no hace falta repetirlo; `CheckBrushbuddy` no cambia.

## Para probar en Quest (opcional, cuando se pruebe otra cosa)
- Quedarse quieta 4 s: se acerca y ladea la cabeza.
- Lanzar un sello: salta dos veces.
- Lanzar uno de agua encima: se asusta y se sacude.
- La quietud mide la raíz del jugador. Si en VR la raíz no se mueve al caminar por la habitación, puede acercarse aunque estés caminando en el lugar: avisarme.

## Commit (pathspec exacto)
```
node Logs/tanda/brushbuddy2_stage.js --stage-only
git add -- Assets/_Project/Scripts/World/Companion/BrushbuddyMotion.cs Assets/_Project/Scripts/World/Companion/BrushbuddyRig.cs Assets/_Project/Scripts/World/Companion/Brushbuddy.cs Assets/_Project/Tests/EditMode/BrushbuddyReactionsTests.cs Assets/_Project/Tests/EditMode/BrushbuddyReactionsTests.cs.meta Docs/Capturas/brushbuddy_festejo.png Docs/Capturas/brushbuddy_susto.png
git commit -m "Brushbuddy: se asusta, festeja tus sellos, se acerca curioso y se sacude mojado (KI-160)" -m "Curvas puras en BrushbuddyMotion (BrushbuddyReactionsTests). Un hechizo que aparece a menos de 1,5 m lo asusta y recula; un sello bien lanzado (SpellCompiled) lo hace saltar dos veces; con el jugador quieto 3 s se acerca despacio y ladea la cabeza; mojado se sacude como un perro. Sin allocations por cuadro, igual en PC y VR." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```
