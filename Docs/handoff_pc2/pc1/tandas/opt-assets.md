# Tanda opt-assets (fase A: A9a, A9b, H7, H8)

**Base:** `origin/main` dcd78441. **Patch:** `Logs/tanda/opt-assets.patch`, sin commitear (`git apply --check` pasa sobre el árbol de hoy).
**Compilado fuera de Unity** con `compilar_exp7.mjs`: Runtime, Editor y Tests.EditMode OK. `SpellSimulator.Editor.Quest`, que ese script no
cubre, compila OK con una copia adaptada (`scratchpad/compilar_quest.mjs`). No se abrió Unity. Los tests nuevos están compilados pero **no se corrieron**.

## Qué trae el patch

| Archivo | Cambio |
|---|---|
| `Editor/AudioImportRules.cs` | **A9a.** `preloadAudioData = true` en efectos y loops; la música, sin precarga y en Streaming. Ahora cuenta como música todo lo que tiene «music» en el nombre o está en `Audio/Music/` (los `ost_*.mp3` antes entraban como Decompress On Load). La música conserva el estéreo y carga en segundo plano. Lógica pura en `KindOf`. Menú nuevo: **SpellSimulator/Optimizacion/Reimportar audio**. |
| `Editor/FontBuilder.cs` | **A9b (TMP).** Menú nuevo **SpellSimulator/Fuentes/Completar glifos (sin regenerar)**: agrega `≥ ≤ ‹ › •` a los tres SDF *en el mismo asset* (los pasa un momento a dinámico y los vuelve a estático, así conservan el GUID). Crea `Resources/Fonts/Symbols SDF.asset` (estático, Liberation Sans) con `→ ← ↑ ↓ ≡` y lo pone **primero** entre los fallbacks de los tres. «Generar tipografías» también lo usa. |
| `Editor/UiToolkitFonts.cs` (nuevo) | **A9b (UI Toolkit).** Menú **SpellSimulator/Fuentes/UI Toolkit: fuentes pre-pobladas**: crea `UI/Fonts/Nunito UITK.asset`, `Lora UITK.asset` y `Symbols UITK.asset` (TextCore, 90 pt, padding 9, SDFAA), los puebla con `FontBuilder.Characters` y fija `m_ClearDynamicDataOnBuild = 0`. Después cambia en `MainMenu.uss`, `SpellUI.uss` y `Resources/UI/MainMenuSettings.uss` los `url(...ttf)` por el `.asset`. Quedan dinámicos a propósito: un carácter imprevisto, como un nombre de sala, se agrega en vez de salir como cuadrado. |
| `Editor/Quest/QuestWeightTrim.cs` | **H8.** `RuleFor` deja **sin tocar** `UI/Sprites/` y los logos de `Resources/UI/`, y mantiene `vfx_magic_circle` en 1024. El override de audio de Android también precarga los efectos cortos, y la comparación de idempotencia incluye la precarga. |
| `Resources/UI/logo_circle_mask.png` → `ArtSource/UI/` | **H7.** Ningún `.cs`, `.uss`, `.uxml`, escena, prefab ni material lo nombra, ni por ruta ni por GUID. El código carga `logo_circle` y `logo_circle_mask2`. Se borra su `.meta`. |
| `Tests/EditMode/OptAssetsRulesTests.cs` (nuevo) | `KindOf` (efecto, loop o música por nombre y carpeta) y `RewriteFontUrls` (solo cambia las fuentes y es idempotente). |

**Corrección a mi auditoría (H4):** los SDF de TMP **ya tenían** `… — – −`. Faltaban `→ ← ↑ ↓ ≡ ≥ ≤ ‹ ›`. `◀ ▶` no está en ninguna fuente del
proyecto, y hoy solo aparece en comentarios, así que no se agregó: si algún día se usa en un texto, saldría del fallback dinámico de Liberation
o como cuadrado. Las tres tipografías no tienen flechas ni `≡`, por eso van al SDF de símbolos.

## Qué tiene que hacer la PC1 (en orden)

1. `git apply Logs/tanda/opt-assets.patch` y esperar la compilación. Unity genera los `.meta` de `UiToolkitFonts.cs` y
   `OptAssetsRulesTests.cs`: commitearlos con el resto.
2. **SpellSimulator/Optimizacion/Reimportar audio.** En consola, `[opt-assets] audio reimportado: N clips, M precargados, K en streaming`.
   Lo esperable es K = 4 (`music_pad` y los 3 `ost_*`) y M = N − K.
3. **SpellSimulator/Fuentes/Completar glifos (sin regenerar).** Una línea `[opt-assets]` por fuente: «agregados 5 glifos (≥≤‹›•)», atlas 1 o 2,
   y «creado …/Symbols SDF.asset».
4. **SpellSimulator/Fuentes/UI Toolkit: fuentes pre-pobladas.** Al final, «3 hojas USS apuntan ahora al .asset». Abrir el menú principal y el HUD
   y mirar que el texto, las negritas y las itálicas se vean igual que antes.
5. Tests EditMode (deben pasar los de `OptAssetsRulesTests`) y `HarnessPlaySmoke`.
6. Commit: `.cs` y `.meta` nuevos, los `.meta` de audio reimportados, los tres SDF de TMP modificados, `Symbols SDF.asset`, `UI/Fonts/*.asset`,
   los tres `.uss` y el logo movido. Si después se aplica `QuestWeightTrim`, ya excluye la UI y los logos.

## Cómo medirlo

- **Audio (tirones):** en un build de desarrollo, o en el Editor con el Profiler en *Deep Profile* apagado, entrar a Pradera y castear un hechizo de
  cada elemento por primera vez. Antes se veía un pico en `AudioClip.LoadAudioData` / `AudioManager` en el hilo principal en el primer `Play()` de
  cada clip. Después ese costo pasa a la carga de la escena y el primer cast no muestra pico de audio. Para comparar, en el Profiler filtrar el
  marcador `Loading.ReadObject` / `AudioClip`.
- **Audio (memoria):** Memory Profiler, captura en Pradera recién cargada → *All Of Memory* → *AudioClip*. Ahora aparecen cargados desde el
  arranque los efectos usados: ~12 MB de PCM, unos 3,5 MB de Synth y ~8,6 MB de Kenney, estimado. Antes subían a medida que sonaban. Los `ost_*` y
  `music_pad` deben verse en Streaming (pocos KB).
- **Fuentes (tirones):** Profiler en la primera apertura del menú principal, del HUD, de los paneles VR (`≡`) y del laboratorio (`→`, `≥`).
  Antes había picos de `FontEngine.TryAddGlyphToTexture` / `TextCore` en el hilo principal. Después no debería aparecer ninguno con los
  caracteres del set.
  Para comprobarlo en el Editor: con la escena en Play, el atlas de `LiberationSans SDF - Fallback` debe seguir vacío (`characterTable.Count == 0`).
- **H7:** en el Build Report (o `Editor.log` después del build), `logo_circle_mask.png` ya no figura entre los assets de `Resources`.

## Riesgos

- **UI Toolkit:** si `Nunito UITK` o `Lora UITK` no se crean, el menú sale sin cambiar ningún USS, así que nada se rompe. Si algún texto se viera
  distinto, por grosor o por la negrita sintética, se revierte devolviendo los tres `.uss` a la versión anterior y queda todo como antes.
- **TMP:** si un atlas de 1024 se llena, el atlas múltiple crea una segunda textura (+1 MB) y el script la guarda como sub-asset. La consola
  informa cuántos atlas quedaron.
- **Audio:** la escena tarda un poco más en cargar (decodifica unos 12 MB de PCM al entrar) y ocupa esa memoria desde el principio, en vez de
  pagarla durante el juego.
