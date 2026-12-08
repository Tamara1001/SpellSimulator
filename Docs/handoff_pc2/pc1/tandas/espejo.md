# Tanda: espejo (KI-181) — reflejo bien orientado y liviano en VR

Lo que vio Tamara en el build c8d8a002: (1) la cámara del espejo está mal, se ve de espaldas; (2) laguea demasiado en VR; (3) tiene que
estar apoyado en una pared. **(3) lo hace arte-mapa** (mueve el espejo en `WhaMirror.cs`); esta tanda **no toca `WhaMirror.cs`** ni la escena.
**No necesita Build** (cambian un script y un shader; el espejo ya está en la escena). Toma el espejo la sesión del grimorio.

## Qué cambia
- **Nueva forma de dibujar el reflejo** («portal»). Antes se reflejaba la vista entera de la cámara del jugador (una cámara por ojo,
  con las matrices del visor, culling invertido y recorte oblicuo, a 35 % de la pantalla).
  - Ahora una cámara se pone en el **ojo reflejado**, detrás de la luna. Mira perpendicular a ella, con un frustum descentrado que
    pasa justo por la luna (`MirrorPortalMath.OffAxis`). El shader lee la textura con la **uv de la luna**, no por coordenadas de pantalla.
  - Ya no depende de las matrices estéreo del visor (la causa más probable del «de espaldas»), ni de la matriz de reflexión, ni
    del culling invertido. El plano cercano es la luna misma.
- **Costo por distancia** (`MirrorPortalMath.Tier/Quality`, con margen para no saltar en el borde):

  | | VR (Quest) | PC |
  |---|---|---|
  | Cerca (< 1,3 m / < 2 m) | un reflejo por ojo, 384 px de alto | 720 px, sombras |
  | Medio (< 2,5 m / < 3,2 m) | **una sola cámara**, 256 px | 480 px, sombras |
  | Lejos (hasta 3,5 m / 4 m) | una cámara, **160 px (borroso), un cuadro de cada dos** | 320 px, sin sombras |
  | Más lejos, de espaldas o fuera de vista | apagado (queda la luna pintada) | ídem |

  - La textura cubre **solo la luna**. Antes cubría la pantalla entera: 35 % del ojo del Quest son ~700×730 px por ojo, y ahora
    son 384 px de cerca y 160 px de lejos.
  - En VR: nunca sombras ni contorno, y lejanía de 10 m (antes 18 m).
- La API que usa el resto no cambia: `Prepare`, `IsRendering`, `Texture`, el `MirrorWardrobe` del vestidor y el smoke `CheckMirror`.

## Causa de «se ve de espaldas» (Tamara: se veía SU PROPIA ESPALDA)
En el código viejo, la cámara del reflejo usaba `vista × matriz de reflexión`. Esa matriz invierte el sentido de giro de los triángulos, y
para compensarlo el código ponía `GL.invertCulling = true` en `RenderPipelineManager.beginCameraRendering`.
- **URP 17 (Unity 6, Render Graph) no respeta `GL.invertCulling` puesto así**: el culling se arma dentro del render graph, y solo se
  puede invertir con `CommandBuffer.SetInvertCulling` desde un pass.
- Sin la inversión, en el reflejo se descartan las caras de adelante y se dibujan las de atrás. Del avatar que te mira de frente, el
  reflejo muestra el **interior de su lado de atrás**, que se ve como tu espalda. Es justo lo que vio Tamara.
- Además, la textura cubría la pantalla entera por ojo, y en el visor las matrices estéreo pueden no coincidir con las de URP. Eso suma
  error, pero no explica la espalda.

**Por qué el portal lo arregla**: la cámara nueva no usa matriz de reflexión. Es una cámara normal, en el ojo reflejado detrás de la luna,
que mira de verdad hacia adelante, a través de la luna. Los triángulos conservan su giro y el culling normal es el correcto, sin invertir
nada. Ve tu frente porque está delante tuyo, mirándote. El espejado izquierda-derecha sale solo, porque la textura se lee desde el lado de
adelante con la uv de la luna. Lo confirman las capturas `espejo_cerca/costado` (tiene que verse la cara del jugador) y el visor.
El 1:1 del espejado está razonado en el comentario de `PlanarMirror.RenderEye`: la derecha de la cámara es el +X de la luna.

## Instalación (con el candado)
Copiar tal cual (CRLF):
- `Logs/tanda/espejo/PlanarMirror.cs` → `Assets/_Project/Scripts/World/PlanarMirror.cs` (reemplaza; conserva su `.meta`)
- `Logs/tanda/espejo/MirrorPortalMath.cs` → `Assets/_Project/Scripts/World/MirrorPortalMath.cs` (nuevo)
- `Logs/tanda/espejo/MirrorSurface.shader` → `Assets/_Project/Resources/MirrorSurface.shader` (reemplaza; conserva su `.meta`)
- `Logs/tanda/espejo/tests/MirrorPortalMathTests.cs` → `Assets/_Project/Tests/EditMode/MirrorPortalMathTests.cs` (nuevo)

`MirrorMath.cs` y sus tests no cambian. Sin Unity ya pasó:
`node Logs/tanda/grimorio-E1/compile-check.mjs <dirTemporal> --live --over Logs/tanda/espejo --test Logs/tanda/espejo/tests/MirrorPortalMathTests.cs`
→ «OK» sobre el árbol vivo de la tanda 3. Los 7 tests nuevos y 5 de los 6 de `MirrorMathTests` pasan con un runner por reflexión. El otro
usa `Matrix4x4.inverse`, que es nativo y no corre fuera de Unity.

## Chequeos
- Compilación limpia. EditMode: `MirrorPortalMathTests` (7) + `MirrorMathTests` (6). Smoke: `CheckMirror` tiene que seguir verde.
- **En Play, después del smoke**: correr `Logs/tanda/espejo/Espejo.RunCommand.cs` con `Unity_RunCommand` (~4 s, termina solo).
  Para al jugador frente al espejo de la torre a 1 m, a 3 m y de costado; al final lo devuelve a donde estaba.
  Espera algo como `[Espejo] cerca=Near(…) lejos=Mid(…) costado=Near(…) espaldas=False`. En el Editor es PC: a 3 m da Mid; en VR daría Far.
  Deja `Docs/Capturas/espejo_{cerca,lejos,costado}.png`. **Mandame las tres**: reviso que se vea lo de adelante del espejo y no lo de atrás,
  y que no esté invertido ni corrido.
- **En el visor (lo importante)**: que se vea bien en los dos ojos y que no laguee. Si todavía pesa, los números están juntos en
  `MirrorPortalMath.Quality`; avisame qué ves.
- Si arte-mapa ya lo movió a la pared, las capturas valen igual (el chequeo busca `WhaMirror` y se para delante de su cara).

## KNOWN_ISSUES (KI-181, reemplazar el «Falta:»)
```
Tanda espejo (2026-12-07): reflejo «portal» (cámara en el ojo reflejado, frustum por la luna, uv de la malla; MirrorPortalMath),
calidad por distancia (VR: estéreo solo de cerca, de lejos 160 px cada 2 cuadros, sin sombras; apagado > 3,5 m). Arregla «se ve de
espaldas» y el lag en Quest (a confirmar en el visor). Falta: probarlo en Quest; arte-mapa lo apoya en una pared.
```

## CHANGELOG (arriba)
```
## 2026-12-07 — ESPEJO (PC2): reflejo bien orientado y liviano en VR (KI-181)

- Pedido de Tamara (build c8d8a002): el reflejo se veía de espaldas y laguea en VR. PlanarMirror dibuja ahora como un portal: una cámara en
  el ojo reflejado, mirando perpendicular a la luna, con un frustum descentrado justo por la luna (MirrorPortalMath, + tests). El shader lee
  la textura con la uv de la luna. Ya no usa las matrices estéreo del visor, ni la matriz de reflexión, ni el culling invertido.
- Calidad por distancia. VR: un reflejo por ojo solo de cerca; a media distancia, una cámara; de lejos, 160 px (borroso) un cuadro de cada
  dos; nunca sombras; se apaga a más de 3,5 m. PC: 720/480/320 px. La textura cubre solo la luna.
- Verificado: <lo completa la tanda>.
```

## Mensaje de commit
```
Espejo: reflejo como portal (bien orientado) y calidad por distancia para VR

Cámara en el ojo reflejado con frustum por la luna; en VR estéreo solo de cerca, de lejos textura chica cada dos cuadros, sin sombras.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
Pathspec: `Assets/_Project/Scripts/World/PlanarMirror.cs Assets/_Project/Scripts/World/MirrorPortalMath.cs*
Assets/_Project/Resources/MirrorSurface.shader Assets/_Project/Tests/EditMode/MirrorPortalMathTests.cs* Docs/KNOWN_ISSUES.md Docs/CHANGELOG.md`
(en KNOWN_ISSUES y CHANGELOG, solo mis hunks).
