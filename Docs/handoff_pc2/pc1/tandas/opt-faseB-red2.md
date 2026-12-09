# Tanda 20 — `opt-faseB-red2` (PC2): pose de cabeza cuantizada + búfer de interpolación de 100 ms

Aprobada por Tamara (resto de la fase B de red de `Docs/handoff_pc2/OPTIMIZACION_2026-12-08.md`; hallazgos H3 y H7 de
`Logs/auditoria/red.md`). El plan DTLS queda guardado en `Logs/tanda/opt-faseB-red.md` §2: **Tamara dijo que no por ahora**.

> ## ⚠️ TODAS LAS BUILDS DEL MISMO COMMIT
> Esta tanda **cambia los `NetworkVariable` de `NetPlayer`**: saca cuatro y agrega uno. Una build con la tanda y una sin ella **no
> pueden jugar juntas**: Netcode falla justo al conectar; es la misma causa que la caída de «WebGL se cae a los 2 s» (`Logs/auditoria/red.md` §5).
> **PC, Quest (APK), WebGL y el ejecutable de bots (`Builds/Bot`) tienen que salir del mismo commit.** Rearmar también el de bots
> antes de `HarnessBots`.

**Estado:**
- **Base:** origin/main `b7d3b6d4`, que ya trae el LOD de remotos (`opt-faseB-red`, ba1714d9). Ninguna tanda pendiente toca estos archivos.
- **Compila fuera de Unity:** Runtime, Editor y Tests.EditMode OK (`node Logs/tanda/opt-faseB-red2_compilar.mjs <dirScratch>`, sobre un
  `git archive` limpio de HEAD).
- **Instalación:** copiar los 5 `.cs` de `Logs/tanda/opt-faseB-red2/` sobre `Assets/_Project/` (misma ruta), o
  `git apply Logs/tanda/opt-faseB-red2.patch` (el `--check` da OK). Los 3 archivos nuevos crean su `.meta` al importar.
- No se corrió nada en Unity (ni tests, ni Play, ni build). Nada commiteado.
- No toqué `RemoteAvatarPose`, `BodyTurnMath`, `NetHandPose`, `NetBodyPose`, `NetBuddyPose`, `NetSession` ni el prefab.

---

## 1. Pose de cabeza cuantizada (`NetHeadPose`)

**Antes:**
- `headPos`, `headRot`, `mainHandPos` y `secondaryHandPos` iban en float: 52 B.
- Se escribían en cada cuadro y Netcode las mandaba a 30 Hz, aun en VR, donde las esferas sobran.

**Ahora:** un solo `NetworkVariable<NetHeadPose>`.

| Campo | Bytes | Notas |
|---|---|---|
| `Stamp` | 2 | Reloj del dueño en ms (da la vuelta a los 65,5 s). Lo usa el búfer |
| `Flags` | 1 | Válida; trae esferas |
| Cabeza: posición | 6 | mm en `short`, relativa a la raíz, como las manos |
| Cabeza: giro | 8 | 4×`short` (`NetBodyMath.PackRotation`), como el cuerpo |
| Esferas de las manos | 12 | **Solo si alguna mano de VR no tiene seguimiento** (en PC, siempre). Serialización condicional |

**Total:** 17 B en VR y 29 B en PC, contra 52 B de antes.

**Frecuencia:**
- Se manda a **20 Hz**, en el mismo cuadro que las manos de VR y la pose del cuerpo, que ya iban a 20 Hz. Las cuatro variables viajan en
  el mismo mensaje de Netcode, así que la marca de tiempo de la cabeza les sirve a todas.
- **Solo se manda si algo cambió** (cabeza, esferas, manos o cuerpo, medido ya cuantizado). Un jugador quieto no manda nada.

**Ahorro por avatar:**
- **Cabeza y esferas:** de ~1,6 KB/s a ~0,35 KB/s en VR (−78 %) y ~0,6 KB/s en PC.
- **Total con manos, cuerpo, raíz y gusano:** de ~4,7 KB/s a ~3,4 KB/s en VR caminando, y casi nada quieto.
- **Anfitrión con 4 jugadores:** su subida baja unos 12 KB/s solo por esto.

## 2. Búfer de interpolación de 100 ms (`PoseBufferMath`)

**Antes:** el remoto suavizaba exponencialmente (18/s) hacia el último valor recibido. Los paquetes que llegaban juntos se veían como un
tirón, y la cabeza iba ~55 ms atrás mientras la raíz (`NetworkTransform`) iba 100 ms atrás: no coincidían.

**Ahora:**
- **Cómo se arma el búfer:**
  - Cada muestra nueva (marca distinta) entra a un búfer de 8, junto con las manos y el cuerpo que vinieron con ella. Su tiempo es el del
    dueño: la marca, desenrollada.
  - Un reloj de reproducción corre 100 ms atrás de la muestra más nueva. Corrige la deriva de a poco (2/s) y salta si se quedó más de 0,3 s
    atrás, por ejemplo después de un tirón largo.
- **Qué se interpola:** entre las dos muestras que rodean ese momento. La cabeza, las esferas, la muñeca y los dedos de cada mano y la
  cadera, columna, pecho y giro del cuerpo se mezclan con `Lerp`/`Slerp`. Si una mano o la pose del cuerpo aparece o se va, se toma la que
  hay, sin mezclar con una que no existe.
- **Sin muestras nuevas:** se queda en la última (no extrapola, no vuelve atrás).
  - Como el dueño quieto no manda, al volver a moverse se repite la última muestra justo antes de la nueva y el reloj se reubica. Así el
    primer movimiento no sale en cámara lenta desde la pose vieja.
- **Mismo retraso que la raíz:** 100 ms, igual que la interpolación de `NetworkTransform`. Cabeza, manos y cuerpo quedan alineados con el
  desplazamiento.
- **Manos de VR remotas:** `VrRemoteHands.SetSmoothing(false)`. Ya llegan interpoladas, así que la muñeca va directo al objetivo; sin eso
  irían otros ~55 ms atrás. Los dedos mantienen su tope de velocidad. El LOD (cada 2, 4 u 8 cuadros) sigue igual.
- **Se fue `SmoothBody`:** el cuerpo sale del búfer.
- **Cero allocations por cuadro:** arreglos fijos.

**Lo que no pasa por el búfer:**
- El **gusano** (`buddyPose`, 10 Hz) sigue con su suavizado propio.
- `RemoteAvatarPose` todavía suaviza los objetivos de las muñecas del cuerpo (18/s). Es de multiplayer; si se nota que el brazo del modelo
  va un poco atrás de la manito de VR, se le saca ese suavizado ahí.

### Archivos (rutas bajo `Assets/_Project/`)

| Archivo | Cambio |
|---|---|
| `Scripts/Net/NetHeadPose.cs` (nuevo) | Struct de red: marca, flags, cabeza y esferas condicionales |
| `Scripts/Net/PoseBufferMath.cs` (nuevo) | Desenrollar la marca, reloj con retraso y salto, búsqueda de vecinas, repetición tras silencio |
| `Scripts/Net/NetPlayer.cs` | `headPose` en lugar de los 4 `NetworkVariable`; `SendPose` a 20 Hz solo si cambió; `ReceivePose`/`PlayPose`/`BlendHand` en el remoto |
| `Scripts/Player/VrRemoteHands.cs` | `SetSmoothing(bool)` |
| `Tests/EditMode/PoseBufferTests.cs` (nuevo) | 6 tests: ida y vuelta (≤ 1 mm, ≤ 0,5°), tamaño 17/29 B, marca con vuelta, vecinas, reloj (converge, salta, se queda quieto) y repetición |

### Riesgos

- **Builds de distintos commits:** el riesgo grande, ver el recuadro de arriba.
- **Latencia visual:** cabeza y manos remotas se ven ~45 ms más tarde que antes (100 ms contra ~55 ms del suavizado viejo), a cambio de
  verse parejas y alineadas con la raíz. Si molesta en los manotazos, `PoseBufferMath.Delay` se puede bajar a 0,07.
- **El contacto no debería cambiar:** los manotazos los detecta el atacante con sus manos locales; 45 ms más de retraso visual del rival no
  cambia esa detección (verificarlo igual en el chequeo 2).
- **Cuantización:** 1 mm y ~0,02°, igual que las manos y el cuerpo, que ya viajaban así.

## Chequeos para la PC1

0. **Todas las builds del mismo commit** (PC, APK, WebGL y `Builds/Bot`). Instalar e importar: compilación limpia y `PoseBufferTests` en
   verde (más el resto de EditMode).
1. **Harness:** `HarnessNetSmoke` y `Run Bots (local)`. Ojo: hay que rearmar el ejecutable de bots con esta tanda. Tiene que dar lo mismo
   que antes (el chequeo que mira la cabeza de Bot2 sigue andando, con 100 ms de retraso).
2. **Con dos equipos (A anfitrión, B cliente en Quest):**
   - B mueve la cabeza y las manos: en A se ve fluido, sin escalones. Cabeza, manos y cuerpo van juntos con el desplazamiento al caminar.
   - B se queda quieto 5 s y de golpe mueve la cabeza: en A arranca enseguida, sin cámara lenta.
   - B con una sola mano seguida (la otra fuera de vista): en A esa mano vuelve a la esfera, sin saltos raros.
   - B en PC: la cabeza y las esferas se ven como siempre.
   - Con `NetSession.SimulatedLatencyMs` = 100 en un build de desarrollo, más jitter (clumsy, 30 ms): se ve parejo, como mucho un salto
     chico si hay un tirón largo.
   - Manotazo de B a A: sigue empujando igual.
3. **Network Stats Monitor en el anfitrión con B en VR caminando:** los bytes por segundo de `NetPlayer` bajan ~25–30 %. Con B quieto, casi
   cero.

## Commit sugerido (coordinador)

Pathspec: los 5 `.cs` (en `Assets/_Project/`) más los `.meta` de `Scripts/Net/NetHeadPose.cs`, `Scripts/Net/PoseBufferMath.cs` y
`Tests/EditMode/PoseBufferTests.cs`.

```
opt-faseB-red2: cabeza cuantizada y búfer de interpolación de los remotos

- NetHeadPose: cabeza y esferas en un solo NetworkVariable cuantizado (17 B en VR, 29 B en PC, antes 52 B), a 20 Hz con las manos y el
  cuerpo y solo si algo cambió; las esferas no viajan si las dos manos de VR tienen seguimiento.
- Búfer de 100 ms (PoseBufferMath) con la marca de tiempo del dueño: cabeza, manos de VR y cuerpo remotos se interpolan entre muestras,
  alineados con la raíz; sin saltos por paquetes amontonados.
- Cambia los NetworkVariable de NetPlayer: todas las builds (PC, Quest, WebGL, bots) tienen que salir del mismo commit.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

**Docs, al commitear:**
- `CHANGELOG`: lo de arriba.
- `KNOWN_ISSUES`: «búfer de remotos sin probar con dos equipos» y, bien visible, **«builds del mismo commit: NetPlayer cambió sus
  NetworkVariable (opt-faseB-red2)»**.
- `PC1_PENDIENTE`: el recuadro de builds del mismo commit, arriba de todo.
