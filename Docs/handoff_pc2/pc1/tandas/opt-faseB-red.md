# Tanda 19 — `opt-faseB-red` (PC2): LOD de jugadores remotos + plan de red por UDP

Aprobada por Tamara (fases B y C de `Docs/handoff_pc2/OPTIMIZACION_2026-12-08.md`). Sale de los hallazgos H5 y H1 de
`Docs/handoff_pc2/auditoria/red.md`.

**Estado:**
- **Base:** origin/main `64e4ee8c`, que ya trae multiplayer6 (`BodyTurnMath`), espejo18 y opt-red. Ninguna tanda pendiente toca estos archivos.
- **Compila fuera de Unity:** Runtime, Editor y Tests.EditMode OK (`node Logs/tanda/opt-faseB-red_compilar.mjs <dirScratch>`). Compila sobre
  un `git archive` limpio de HEAD, así que no le molestan los archivos a medio hacer del árbol compartido.
- **Instalación:** copiar los 5 `.cs` de `Logs/tanda/opt-faseB-red/` sobre `Assets/_Project/` (misma ruta), o aplicar
  `git apply Logs/tanda/opt-faseB-red.patch` (el `--check` da OK sobre el árbol actual). Los 2 archivos nuevos crean su `.meta` al importar.
- No se corrió nada en Unity (ni tests, ni Play, ni build). Nada commiteado.
- No toqué la red: **no cambia ningún mensaje ni `NetworkVariable`**. Una build con esta tanda juega con una sin ella.
- No toqué `RemoteAvatarPose`, `BodyTurnMath`, `PlayerAvatar`, `PlanarMirror`, `MirrorAvatarCopy` ni `NetSession`.

---

## 1. LOD de jugadores remotos (fase B, codeado)

Cada máquina decide en cada cuadro el nivel de cada jugador remoto, según dos cosas: su distancia a la cámara local y si alguno de sus
renderers se ve. La lógica es pura (`Player/RemoteLodMath`, con test).

| Nivel | Cuándo | Cuerpo (IK, marcha, cadera, pecho) | Manos VR | Gusano | Sombras | Pielado |
|---|---|---|---|---|---|---|
| **Cerca** | ≤ 12 m (sale recién a 14 m) | cada cuadro | con dedos | cada cuadro, `updateWhenOffscreen` | como antes | el original |
| **Medio** | 12–30 m (vuelve a lejos recién a 32 m) | cada 2 cuadros | con dedos, cada 2 | cada 2, sin `updateWhenOffscreen` | **no** | hasta 2 huesos |
| **Lejos** | > 30 m | cada 4 cuadros | **sin dedos**, cada 4 | cada 4 | no | 1 hueso |
| **Oculto** | medio o lejos **y** fuera de vista | cada 8 cuadros | sin dedos | cada 8 | no | 1 hueso |

**Qué queda igual:**
- Lo barato sigue en cada cuadro: el suavizado de cabeza y esferas, el cartel del nombre y la raíz de red.
- Con el cuadro salteado, el tiempo se acumula: la marcha, el giro del cuerpo de multiplayer6 y los suavizados avanzan lo mismo, solo que
  en menos pasos.
- Cada remoto tiene un desfase propio (`OwnerClientId % 8`): dos remotos del mismo nivel no se posan en el mismo cuadro.
- Lo que no hace falta para verse no se apaga: ningún renderer se desactiva. Solo cambian la sombra, la calidad del pielado y la frecuencia.

**Espejo (espejo18):**
- Los clones del espejo comparten huesos con el cuerpo remoto. Si un remoto que se ve en el espejo dejara de posarse, su reflejo se
  congelaría.
- Por eso **«cerca» nunca pasa a «oculto»**, aunque el remoto esté a tu espalda.
- El espejo solo se prende con el que mira a ≤ 4 m de la luna y refleja cuerpos a ≤ 4 m delante y ≤ 3,5 m al costado. Un remoto reflejado
  queda siempre a menos de 12 m. Lo fija el test `MirrorReach_IsInsideNear`: si alguien agranda esos alcances, el test avisa.
- Los clones toman la calidad de pielado del original al armarse, y eso pasa solo cuando el remoto está cerca: el reflejo no pierde calidad.
- `MirrorAvatarCopy` prende el clon si el renderer original está prendido. El LOD nunca los apaga, así que no se cruza con eso.

**Sombra y pielado vuelven tal cual:** al armar el cuerpo (y cada vez que cambia de ropa) se anotan la sombra y la calidad originales de
cada renderer. Las del gusano se anotan al armar su copia. Volver a «cerca» restaura esos valores (por ejemplo, el casco de tinta sigue sin
sombra).

**Gusano a media distancia o más:** pierde `updateWhenOffscreen` (KI-160). Para que no se apague de golpe al levantar la cabeza, su caja de
recorte se agranda 0,6 m. Cerca sigue como antes.

**El local no cambia:** `BrushbuddyRig` y `VrRemoteHands` arrancan en «cada cuadro»; solo `NetPlayer` les baja la frecuencia, y solo a las
copias remotas.

### Archivos (rutas bajo `Assets/_Project/`)

| Archivo | Cambio |
|---|---|
| `Scripts/Player/RemoteLodMath.cs` (nuevo) | Niveles con histéresis, intervalo, desfase, sombras, dedos y calidad de pielado |
| `Scripts/Net/NetPlayer.cs` | `UpdateLod` en cada cuadro del remoto; cuerpo con el tiempo acumulado; anota los renderers del cuerpo y del gusano; `Lod` público para pruebas |
| `Scripts/Player/VrRemoteHands.cs` | `SetLod(intervalo, dedos, desfase)`; tiempo acumulado; sin dedos lejos |
| `Scripts/World/Companion/BrushbuddyRig.cs` | `SetLod(intervalo, desfase)`; tiempo acumulado (el local queda en 1) |
| `Tests/EditMode/RemoteLodMathTests.cs` (nuevo) | 5 tests: distancias e histéresis, oculto solo si no está cerca, reparto de cuadros, detalle por nivel y alcance del espejo |

### Riesgos

- `Renderer.isVisible` también cuenta el dibujado de la sombra. Por eso «oculto» se mide solo a media distancia o más, donde la sombra ya
  está apagada.
- En el Editor, la vista de escena hace visible todo: ahí casi nunca va a pasar a «oculto». En la build sí.
- El pielado de 1 hueso a más de 30 m puede marcar codos y rodillas. Si se nota, subir `Far` a 2 en `RemoteLodMath.Quality`.
- Un remoto lejos mueve las manos a ~22 Hz en vez de 90 (a 30 m casi no se ve). Los dedos quedan en la última pose.

### Chequeos para la PC1

0. Instalar e importar: compilación limpia y `RemoteLodMathTests` en verde (más el resto de EditMode).
1. **Smoke de red:** `HarnessNetSmoke` y `Run Bots (local)` como siempre: no tiene que cambiar ningún resultado.
2. **Con dos equipos (A anfitrión, B cliente; mejor B en Quest):**
   - B camina alejándose de A: hasta 12 m se ve igual que antes. Entre 14 y 30 m la sombra del cuerpo y la del gusano desaparecen, y el
     cuerpo sigue caminando parejo, sin trabarse.
   - Más allá de 32 m las manos de VR dejan de mover los dedos. B vuelve: todo vuelve a cerca, sin saltos, y la sombra reaparece.
   - B se para justo a 12–14 m: no parpadea la sombra (histéresis).
   - A gira la cabeza para no ver a B (a 20 m) y vuelve a mirarlo: B aparece en su pose actual a los pocos cuadros, no congelado.
   - **Espejo:** A frente al espejo de la planta baja y B detrás de A, cerca. B se ve en el espejo caminando y moviendo los brazos, aunque
     A no lo mire.
   - B cambia de ropa en el vestidor estando lejos y después se acerca: ropa nueva y sombra correcta.
3. **Profiler (Quest de A, B y un bot a 5 m y a 40 m):** `NetPlayer.LateUpdate`, `VrRemoteHands.LateUpdate`, `BrushbuddyRig.LateUpdate`,
   el pielado y las llamadas de sombra. Lejos tiene que bajar a ~¼.

### Lo que falta de la fase B de red (no entró en esta tanda)

La lista de la fase B también pide una **pose de cabeza cuantizada** y un **búfer de interpolación de ~100 ms**. Los dejé afuera a
propósito:
- La pose cuantizada cambia los `NetworkVariable` de `NetPlayer`: todas las builds tendrían que salir del mismo commit (es la causa n.º 1 de
  la caída de WebGL).
- El búfer cambia cómo se ven todos los remotos.

Son ~1 h de código cada uno. Si querés, los hago en una tanda `opt-faseB-red2` (ver la pregunta al final).

---

## 2. Plan: red por UDP (DTLS) — fase C, **no codeado, espera el sí**

**Problema (H1):** hoy todos se conectan a Relay por WebSocket seguro (WSS), que va sobre TCP. Una pérdida en el wifi frena todo
200–400 ms y después llega junto. Es la causa más probable de los tirones en partidas reales.

**Qué cambia:**
- En `NetSession`, el protocolo de Relay pasa a depender de la plataforma: **DTLS (UDP cifrado) en PC y Quest, y WSS solo en WebGL**.
  Hoy cada uno ya pide su propio endpoint con `WithNetworkOptions(...)`, así que es elegir `RelayProtocol.DTLS` o `.WSS` y poner
  `UseWebSockets` a juego.
- Si un PC o Quest no logra conectar por DTLS en ~8 s (redes que bloquean UDP: escuela, oficina), reintenta solo por WSS y lo dice en el
  cartel.
- Se loguea el protocolo de cada uno (`[Net] conectado por DTLS/WSS`).
- `HarnessBots` (Relay) suma un bot por WSS para probar la mezcla.
- Son unas 60 líneas en `NetSession` más el harness. No cambia ningún mensaje del juego.

**¿Funciona con WebGL?** Sí, según la documentación de Relay: cada uno elige su protocolo contra el mismo Relay. Un anfitrión por DTLS
acepta clientes por WSS y por UDP, y todos se ven entre sí. Lo confirmé también en el código del paquete:
- La asignación de Relay trae endpoints `udp`, `dtls` y `wss` (`AllocationUtils`).
- Netcode arma los **mismos pipelines** con y sin WebSocket (`UnityTransport.GetDefaultPipelineConfigurations`), así que un extremo DTLS y
  uno WSS hablan el mismo formato.

El navegador sigue por TCP (no puede usar UDP). El jugador de WebGL va a seguir notando tirones si su wifi pierde paquetes, pero ya no se
los contagia a los demás: hoy, si el anfitrión es PC o Quest, sus pérdidas frenan a toda la sala.

**Costo:** ~½ día de código + prueba (~1 h en la PC1 con dos equipos y un WebGL). Riesgo de regresión bajo: si falla, el respaldo es el WSS
de hoy.

**Riesgos:**
1. Mezclar DTLS y WSS está documentado, pero en un foro hay un caso de timeout en el handshake sin resolver. **Se mide primero:**
   anfitrión PC por DTLS + Quest por DTLS + WebGL por WSS.
2. Redes que bloquean UDP: lo cubre el reintento por WSS (tarda unos segundos más en entrar).
3. `NetSession.WebGlPacketQueue` y el resto no cambian.
4. Las builds tienen que salir del mismo commit, como siempre.

**Alternativas, si la mezcla no anda:**
- **(a)** Casilla «Sala con navegador» al crear la sala: marcada, todos por WSS (como hoy); sin marcar, todos por DTLS. El cliente lee la
  marca de las propiedades de la sala antes de unirse (el buscador ya trae la info de la sala; por código, se consulta antes de entrar).
- **(b)** Dejar WSS y solo ablandar el síntoma: búfer de interpolación de ~100 ms (el de la fase B). Tapa el jitter chico pero no las
  frenadas de 300 ms.
- **(c)** UDP sin cifrar: igual que DTLS pero sin el costo del cifrado. No lo recomiendo, porque Quest y PC tienen CPU de sobra para DTLS.

**Recomendación:** DTLS en PC y Quest, WSS en WebGL, con reintento por WSS; si la prueba de la mezcla falla, la alternativa (a).

---

## Commit sugerido (coordinador)

Pathspec: los 5 `.cs` de la tanda (en `Assets/_Project/`) más los `.meta` de `Scripts/Player/RemoteLodMath.cs` y
`Tests/EditMode/RemoteLodMathTests.cs`.

```
opt-faseB-red: LOD de jugadores remotos

- Cada máquina anima a los remotos según la distancia y si se ven: cerca todo igual; a media distancia cada 2 cuadros, sin sombras y con
  pielado de 2 huesos; lejos cada 4 cuadros, sin dedos y con 1 hueso; fuera de vista cada 8 (RemoteLodMath, con histéresis y desfase por
  jugador).
- Cerca nunca se apaga por estar fuera de vista: el espejo falso clona a los remotos cercanos con sus huesos.
- Manos de VR y Brushbuddy remotos con frecuencia ajustable; el tiempo se acumula entre cuadros. Sin cambios de red.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

**Docs, al commitear:** en `CHANGELOG`, lo de arriba. En `KNOWN_ISSUES`, «LOD de remotos sin probar con dos equipos ni en Quest» y el
plan DTLS pendiente del sí.

Fuentes del plan DTLS: [Relay networking (docs de Unity)](https://docs.unity.com/relay/networking),
[Unity Transport: WebSockets](https://docs.unity3d.com/Packages/com.unity.transport@2.5/manual/websockets.html),
[Transport cross-play](https://mp-docs.dl.it.unity3d.com/transport/2.0.0/cross-play/),
[foro: Relay con Multiplay Hosting](https://discussions.unity.com/t/unity-relay-with-multiplay-hosting/1571847).
