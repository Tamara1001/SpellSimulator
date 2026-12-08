# Tanda ambiente11: el script de ambiente6 no encontraba el papel del bazar (y scripts PC1 sin rutas absolutas ni reflexión)

## Causa

`BazaarSpot` estaba bien: el papel que vio la PC1 en (−2,51; 2,45; −62,49) es `ArchiveCenter (0; −46) + (−2,5; −16,5)`, a 1 cm del
punto buscado. El mapa no tiene nada que arreglar.

El problema era que el papel estaba **inactivo** cuando corrió el script:
- El jugador arranca en `ValleyShape.Spawn (0; −6)`, a 40 m del Archivo, y `AmbientFloaters` oculta los papeles del bazar con
  `SetActive(false)` cuando el jugador está a 40 m o más (`PaperRange`).
- El script prendía `ForceVisible`, pero eso recién los activa en el próximo `Update`, y en el mismo cuadro los buscaba con
  `FindObjectsByType<Transform>(FindObjectsSortMode.None)`, que **no incluye inactivos**. Los papeles del Archivo
  (`ArchivePaper_*`) son objetos fijos de la escena y siempre están activos: por eso «archivo True, bazar False».

## Arreglo (solo scripts de la PC1; nada en `Assets/`)

- `Docs/handoff_pc2/pc1/scripts/ambiente6__capturas-viento-papeles.cs`:
  - `Find` busca con `FindObjectsInactive.Include`.
  - Si el papel del bazar está inactivo, lo prende (`SetActive(true)`) para la foto de ese paso; desde el cuadro siguiente lo maneja
    `AmbientFloaters` con `ForceVisible`. En la foto `1_quieto` el papel puede salir sin el anillo de «flotando» (lo agrega el `Update`).
  - Sin reflexión: lee `floaters.LargestOffset` directo (la propiedad ya está en HEAD desde ambiente6).
  - Ruta relativa `Logs/ambiente6/papeles/`.
- Rutas `C:/Tamara/...` → relativas (`Logs/...`, relativas a la carpeta del proyecto, que es el directorio de trabajo del Editor) en:
  `ambiente5__capturas-cajas.cs`, `ambiente5__capturas-telas.cs`, `ambiente7__capturas.cs`.
- Copia sincronizada en `Logs/tanda/ambiente6/capturas-viento-papeles.cs` (fuente de la tanda; no se commitea si `Logs/` no se versiona).
- `Logs/tanda/compilar_prueba.mjs`: saqué el parche de ambiente8 (ya está en HEAD, 33cf2b26) y agregué los cuatro scripts de ambiente
  a la lista de scripts que compila.

Ninguno de los cuatro scripts usa `System.Reflection` ni `GetType().GetProperty/GetMethod/GetField` (lo verifiqué con grep).

## Compilación

`node Logs/tanda/compilar_prueba.mjs <scratch> --head` contra HEAD **cb5f607d** (con el parche pendiente de KI-207): Runtime, Editor y
Tests OK; los cuatro scripts de ambiente (5 cajas, 5 telas, 6 papeles, 7) OK como RunCommand.

## Qué tiene que correr la PC1

El script de ambiente6 tal como dice su encabezado: en Play (PC), ~8 s después de entrar, tres veces seguidas (~0,5 s entre la 1ª y la 2ª,
~4 s entre la 2ª y la 3ª). Capturas en `Logs/ambiente6/papeles/`. No hace falta acercarse al Archivo.

## Commit (pathspec)

```
git add Docs/handoff_pc2/pc1/scripts/ambiente5__capturas-cajas.cs Docs/handoff_pc2/pc1/scripts/ambiente5__capturas-telas.cs Docs/handoff_pc2/pc1/scripts/ambiente6__capturas-viento-papeles.cs Docs/handoff_pc2/pc1/scripts/ambiente7__capturas.cs
git commit -m "Handoff PC2: el script de ambiente6 encuentra los papeles del bazar ocultos; scripts de ambiente sin rutas absolutas ni reflexión" -m "Desde el spawn (40 m del Archivo) AmbientFloaters tiene apagados los papeles del bazar y FindObjectsByType no veía inactivos: ahora los incluye y prende el papel para la foto. BazaarSpot y el mapa estaban bien. LargestOffset se lee directo (sin reflexión) y las rutas de ambiente5/6/7 son relativas (Logs/...)." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

## Fuera de esta tanda (no son míos)

La PC1 también marcó rutas absolutas en `fisica-suelo1__capturas-play.cs` y en los `arte-mapa4/4b/5/6`, y `System.Reflection` en
`manos2`, `manos5` y `brushbuddy2`. No los toqué.
