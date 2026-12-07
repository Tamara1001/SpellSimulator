# Build para Meta Quest 3 (APK, sin PC)

Guía corta para generar, instalar y depurar SpellSimulator en un Quest 3 standalone.

## 1. Generar el APK

El APK se arma con `QuestBuild` (`Assets/_Project/Editor/Quest/QuestBuild.cs`). Solo toca ajustes del grupo **Android**:
PC (Standalone) y WebGL quedan como estaban.

**Opción A — sin tocar el editor abierto (recomendada).** Con el proyecto cerrado en ese checkout (o desde otro worktree),
en PowerShell, desde la raíz del proyecto:

```powershell
& "D:\Programas\Unity\Hub\Editor\6000.3.14f1\Editor\Unity.exe" -batchmode -quit -projectPath . -buildTarget Android -executeMethod SpellSimulator.EditorTools.Quest.QuestBuild.BuildBatch -logFile Logs\quest-build.log
```

La primera vez reimporta todo para Android (largo: 30-60 min). Agregá `-questDevelopment` para un Development Build
(logs completos y profiler).

**Opción B — desde el editor:** `File > Build Profiles` → Android → *Switch Platform* (reimporta), y después el menú
`SpellSimulator > Build > Quest (APK)`. Ojo: deja el editor en Android; volvé a Windows al terminar.

Por MCP con el editor abierto: `EditorUserBuildSettings.selectedBuildTargetGroup = BuildTargetGroup.Android`, `SwitchActiveBuildTarget(Android)`, `QuestBuild.BuildMenu()` y después `publicar-quest.ps1 -SkipBuild`.

Resultado: `Builds/Quest/SpellSimulator.apk` (ignorado por git) y un resumen en `Logs/build-quest.txt` (`PASS`/`FAIL`).

**Ojo con LFS en worktrees/clones nuevos:** 340 binarios (audio, fuentes `.ttf`, samples de XRI) están commiteados como *punteros*
de Git LFS pero el `.gitattributes` no los marca como LFS, así que un checkout nuevo trae el texto del puntero y el build sale
**sin sonido** (`FSBTool ERROR: Failed decoding audio clip`, `FreeType error`). En el checkout principal están bien. En otro
checkout, reconstruirlos desde la caché local antes de abrir Unity (ver KI-154).

Lo que configura (idempotente): IL2CPP + ARM64, **Vulkan**, Linear, ASTC, minSdk 32, id `com.spellsimulator.quest`,
permiso de Internet (duelo online), XR Management con **OpenXR** en Android, OpenXR en **Single Pass Instanced** (multiview)
con *Meta Quest Support*, *Oculus Touch Controller Profile* y *Hand Tracking*. El reconocimiento ONNX corre en CPU en Android.
Calidad: perfil **Media** por defecto en Android (`GraphicsQuality.DefaultFor`) y, al detectar VR, el presupuesto de partículas
VR (0,5x / 2000) y post-proceso apagado (`PostProcessPolicy`).

**Firma y versión (para la Meta Horizon Store).** `QuestBuild` firma con la clave propia si encuentra
`D:\Programas\Unity\SpellSimulator-firma\firma.properties` (fuera del repo; también se puede indicar con la variable `SPELLSIM_SIGNING`).
Si no la encuentra, firma con la clave de depuración: sirve para `adb install`, pero la Store la rechaza. **Esa carpeta no va a git y no
se puede perder** (sin ella no se pueden subir actualizaciones de la app): hacer copia. El `versionCode` son los minutos desde 2026-01-01,
así que sube solo en cada build. Para la Store: panel de la app → *Distribution* → *Release Channels* → *Alpha* → subir el APK y agregar
testers por mail (aparece en la Biblioteca como una app normal).

## 2. Activar el modo desarrollador del Quest (una sola vez)

1. Creá (o usá) una cuenta en <https://developer.oculus.com> y creá una **organización** (cualquier nombre). Puede pedir verificar
   la cuenta con un teléfono o tarjeta.
2. En la app **Meta Horizon** del teléfono: *Dispositivos* → tu Quest → *Configuración del visor* → **Modo de desarrollador** → activar.
3. Reiniciá el Quest. Conectalo a la PC por USB-C y, **dentro del casco**, aceptá «Permitir depuración USB» (tildá «Permitir siempre»).

## 2b. Publicar en la Meta Horizon Store (automático)

App «Glyph Atelier» (ID `1560841267113443`), canal **ALPHA**. Los testers se agregan en el panel (*Distribution → Release Channels → Alpha → Users*)
y la app les aparece en la Biblioteca como cualquier otra, con actualizaciones automáticas.
Una sola vez: `ovr-platform-util.exe` en `D:\Programas\Meta\ovr-platform-util\`, la clave de firma (`firma.properties`) y el App Secret
guardado con `.\Tools\Quest\guardar-secreto-meta.ps1` (queda cifrado con DPAPI: solo tu usuario de Windows en esta PC lo descifra; los agentes
no lo leen). Después, desde la raíz de un checkout **cerrado en Unity**:

```powershell
.\Tools\Quest\publicar-quest.ps1
```

Hace el build (`QuestBuild.BuildBatch`), lo sube a ALPHA con el último commit como nota y deja el resumen en `Logs\publicar-quest.txt`.
Opciones: `-SkipBuild` (sube el APK que ya está), `-ValidateOnly` (solo valida contra la Store), `-Channel BETA`, `-Notes "..."`.
Requisitos del validador ya resueltos en `QuestBuild`: firma propia, `targetSdk` 34, `installLocation=auto`, `versionCode` creciente.

## 3. Instalar el APK

**Meta Quest Developer Hub (MQDH, más fácil):** instalalo desde la web de Meta, conectá el Quest, y arrastrá
`SpellSimulator.apk` a la ventana del dispositivo (o *Apps* → *Install APK*).

**adb (viene con Unity):**

```powershell
& "D:\Programas\Unity\Hub\Editor\6000.3.14f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" devices
```

```powershell
& "D:\Programas\Unity\Hub\Editor\6000.3.14f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" install -r Builds\Quest\SpellSimulator.apk
```

`devices` tiene que listar el Quest como `device` (si dice `unauthorized`, aceptá el aviso dentro del casco).
`-r` reinstala conservando los datos (sellos, ajustes).

## 4. Dónde aparece en el casco

**Biblioteca → arriba a la derecha, filtro → «Orígenes desconocidos» (Unknown Sources)** → *SpellSimulator*.
Para la entrega se puede jugar sin cable: después de instalar, desconectá el USB.

## 5. Sacar el log

Con el Quest conectado por USB y el juego abierto:

```powershell
& "D:\Programas\Unity\Hub\Editor\6000.3.14f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" logcat -s Unity
```

Para guardarlo en un archivo: agregá `> Logs\quest-logcat.txt` al final. Buscar `[PlatformDetector] Modo: VR` (tiene que decir VR),
`[Reconocimiento]` y cualquier `Exception`. Con un Development Build también se puede conectar el Profiler de Unity por USB.

## 6. Qué probar primero en el casco

1. Arranca, no queda en negro y se ve en estéreo (los dos ojos alineados, sin objetos «dobles»).
2. Los controladores se mueven y el rayo/agarre responde; el lápiz dibuja en un lienzo.
3. Un glifo dibujado se reconoce y lanza el hechizo (ONNX en CPU).
4. FPS: abrir el menú de rendimiento de MQDH (*Performance Overlay*) y caminar por el Archivo (≈20 lienzos, KI-141) y la pradera
   con fuego/agua. Si cae por debajo de 72 fps, ver «Rendimiento» en `KNOWN_ISSUES.md` (KI-049, KI-085, KI-141, KI-153).
5. Sin wifi: el modo Libre tiene que andar igual (la red solo se inicia al entrar a un duelo).
