# Tanda apuntado17 — señalizar lo apuntado y arreglar el contorno «de líneas raras»

Origen: prueba de Tamara de la build 15.
1. Falta señalizar qué se está apuntando (palancas, botones, agarrables, atriles).
2. El contorno de las cajas y de los interactuables se ve como líneas raras.

## 2. De dónde salían las «líneas raras»

Hay tres contornos en juego:
- **`InkOutline` de `StylizedLit`:** la tinta de todo el mapa, en píxeles.
- **`OutlineRendererFeature`:** el de pantalla.
- **El casco crema/dorado** del shader `Resources/OutlineHighlight.shader`. Lo usan:
  - `AimOutline`, que marca lo apuntado;
  - `OutlineHighlight`, el contorno fijo de libros, herramientas, tinteros y sellos;
  - `InteractHint`, el resplandor del tutorial.

**La causa es el casco.** Se extruía siguiendo la normal de cada vértice. Las mallas low-poly de normales planas (las cajas `TowerCrate_Unit`, los libros
y las herramientas) tienen vértices propios por cara, así que al empujarlas cada cara se iba por su lado. El casco quedaba hecho tiras sueltas, con huecos en las
esquinas, en vez de un borde. En una caja de 0,5 m el contorno de apuntado empuja 2 cm (`AimOutlineMath.BaseWidth`), y en los libros el contorno fijo empuja 12 mm: por eso se
notaba tanto justo en cajas e interactuables.

`InkOutline` no es la causa: ya extruye por la normal suavizada (tangent.w = 2 de `LowPolyMesh`) y en píxeles. Tampoco el ShadowCaster
nuevo de opt-batcher, que no dibuja color. No los toqué.

**Arreglo:** la dirección del casco depende solo de la posición del vértice, así que los vértices que comparten posición se mueven igual y el
casco queda cerrado.
- **Con la caja local de la malla:** cada casco recibe el centro y la media caja de su malla (`OutlineHighlight.SetHullBounds`, por
  `MaterialPropertyBlock`, una vez al crear el casco). El shader empuja según la posición relativa a ese centro dividida por la media caja, llevada
  al mundo con la rotación del objeto y sin su escala.
  - Es como la normal suavizada de una caja: en las esquinas de un libro, un lápiz o una caja escalada empuja lo mismo en sus tres ejes, y
    funciona igual con el objeto girado. Lo radial puro casi no engordaba lo fino; lo señaló audit-render.
  - Abarca la malla entera: una caja de tablas tiene un solo borde, no uno por tabla. Por eso no se usa la normal suavizada de `LowPolyMesh`
    (tangent.w = 2), que es por pieza.
- **Respaldos:** sin esos datos, la caja del renderer en el mundo (`unity_RendererBounds`); si tampoco hay, radial desde el origen del objeto.
- **Costo:** sin materiales nuevos ni pases. Los cascos con bloque de propiedades salen del SRP Batcher, pero son pocos (hasta 24 del apuntado,
  y los de libros y herramientas ya tenían material propio).
- **Instancing:** no prender `enableInstancing` en estos materiales (hoy está apagado). `multi_compile_instancing` queda por el estéreo de un solo
  pase del visor.
- **Límite:** sobre algo con batching estático, la malla compartida es la del lote entero y la caja también. El casco sigue cerrado, pero
  más grande. Lo agarrable no es estático.
- **Ancho:** sigue en metros, escalado por tamaño con `AimOutlineMath` (mínimo 5 mm, tope 2 cm). audit-render sugirió pasarlo a píxeles en clip space
  para que lo chico no se infle. Lo dejo anotado: cambiaría el diseño acordado del contorno y sus tests.
- **Coordinación:** el shader lo comparten los tres usos. Le avisé a audit-render (`local_04dd31c9`) que cambia `OutlineHighlight.shader`, no
  `StylizedLit`.

## 1. Señalizar lo apuntado

Ya existía un contorno crema que late sobre lo apuntado (`AimOutline`, PC y VR), pero:
- **solo marcaba lo agarrable** (`currentHovered`): palancas, botones, perillas, atriles y puertas no se marcaban;
- **en lo agarrable salía roto** por el punto 2.

Cambios:
- **`PlayerInteractor.Aim.cs`:** marca lo que se agarra, lo que se aprieta (palancas, botones del laboratorio y del grimorio,
  atriles/libros, puertas, marcadores del mapa), lo que se manipula (perillas, deslizadores) y lo que se da vuelta. Sigue sin marcar lo que ya se lleva, en vista
  completa ni leyendo.
- **`AimOutline.cs`:**
  - saltea el texto 3D (TMP), porque un casco por letra se veía como cajitas;
  - mientras marca un objeto, oculta su contorno fijo (libro, herramienta, tutorial), porque dos cascos de ancho parecido se pisaban. Al dejar de apuntarlo
    lo devuelve como estaba.
- **`OutlineHighlight.cs`:** `SetSuppressed(bool)`, separado de `SetVisible`. Así no se pisa con `InteractHint`, que maneja la visibilidad de su
  resplandor.

**Barato para Quest y sin materiales nuevos por objeto (fase A):**
- `AimOutline` usa un solo material para todo, cascos reciclados de un pool (hasta 24 por objeto) y nada de allocations por frame.
- El ocultado del contorno fijo usa una lista pre-alocada y solo corre al cambiar de objeto.
- No se agrega ningún pase ni renderer feature.

## Archivos

| Archivo | Fuente |
|---|---|
| `Assets/_Project/Resources/OutlineHighlight.shader` (reemplazo completo) | `apuntado17/src/OutlineHighlight.shader` |
| `Assets/_Project/Scripts/Rendering/OutlineHighlight.cs` | `apuntado17/parche_outlinehighlight.txt` (2 pares) |
| `Assets/_Project/Scripts/Rendering/AimOutline.cs` | `apuntado17/parche_aimoutline.txt` (5 pares) |
| `Assets/_Project/Scripts/Player/PlayerInteractor.Aim.cs` | `apuntado17/parche_aim.txt` (2 pares) |
| `Assets/_Project/Editor/HarnessPlaySmoke.cs` | `apuntado17/parche_smoke.txt` (1 par: chequeo nuevo) |

Los pares van en formato `rep('''viejo''', '''nuevo''')` sobre origin/pc2.

- **Compilación offline:** `git fetch` y `node Logs/tanda/apuntado17/compilar_apuntado17.mjs <scratch>`. Contra origin/pc2 dcd78441 da Runtime, Editor,
  Tests.EditMode y `CapturasApuntado17.RunCommand.cs` OK.
- **El shader no se puede compilar fuera de Unity.** Es HLSL chico, igual al de antes salvo el vértice; usa `_HullCenter`/`_HullExtent` (bloque de propiedades), `GetObjectToWorldMatrix`, `SafeNormalize` y `unity_RendererBounds_Min/Max` de `UnityInput.hlsl`
  de URP 17, que está declarado. Si al importarlo da error, el contorno
  no aparece y `AimOutline.Create` devuelve null; el chequeo del smoke lo marca.
- **Build:** no hace falta para el contorno (es runtime y un shader de Resources). La build del Quest sí tiene que salir de un commit con la tanda
  para verlo en el visor.
- **Orden:** no depende de otras tandas.

## Mensaje de commit

```
Contorno de lo apuntado: cerrado en las mallas low-poly y en todo lo interactuable

El casco de OutlineHighlight (contorno de apuntado, de libros y herramientas, y resplandor del tutorial) se extruía por la normal
plana: en cajas, libros y herramientas las caras se separaban y quedaban tiras sueltas en vez de un borde. Ahora la dirección sale
de la posición dentro de la caja local de la malla (pasada por bloque de propiedades al crear el casco) y el casco queda cerrado,
también con el objeto girado o escalado. El contorno de apuntado marca también palancas, botones, perillas, atriles y puertas, saltea el
texto 3D y oculta el contorno fijo del objeto mientras lo marca. Sin materiales nuevos ni pases. Chequeo nuevo en el smoke.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## PC1: chequeo y capturas

- **Smoke:** chequeo nuevo «contorno de lo apuntado: tapa el contorno fijo y lo devuelve como estaba». El de antes («marca con cascaras propias…»)
  tiene que seguir verde.
- **Capturas:** `Logs/tanda/apuntado17/CapturasApuntado17.RunCommand.cs`, en Edit con Pradera abierta, sin Play.
  - **Primera corrida:** antes de aplicar la tanda, con `Phase = "antes"`.
  - **Segunda corrida:** después de aplicarla, cambiando la constante a `"despues"`.
  - **Qué hace:** marca una caja de la torre (`Crate_*`), un libro de la biblioteca y una palanca, y saca primeros planos
    `Docs/Capturas/hud/apuntado17_{antes|despues}_{caja,libro,palanca}.png`.
  - **Qué se espera:** antes, tiras con huecos en las esquinas; después, un borde crema cerrado.
  - **Si el borde sale corrido para un lado o enorme:** avisar a la PC2 con la captura.
- **Objeto girado (Quest):** pedido de audit-render. Mirar en el visor un libro o una caja girada unos 45° con el rayo encima: el borde tiene que
  verse cerrado y parejo.
- **En Play (PC), a mano:** apuntar una palanca, un botón del laboratorio, una perilla y un atril: cada uno tiene que quedar con el borde crema
  latiendo. Apuntar un libro de la biblioteca: el borde dorado fijo se cambia por el crema y vuelve al dejar de apuntarlo.
- **Quest, a mano:** lo mismo con el rayo, y mirar que en una caja el borde se vea cerrado en los dos ojos.

## Visto de paso (no lo toqué)

- **Material por objeto:** `OutlineHighlight` crea un material por objeto marcado (libros, herramientas, tinteros, sellos). Va contra «nada de materiales nuevos
  por objeto» de la fase A. No se puede compartir tal cual, porque cada libro sin leer late con su propio ancho. Habría que pasar ese latido a un global o
  agrupar por estilo. Es del área de optimización.
- **Cajas a rayas:** las cajas de tablas (`SM_Caja_Unidad`) tienen tinta en cada tabla, porque el `InkOutline` sigue cada pieza. Si Tamara las sigue viendo
  «a rayas» después de esta tanda, se puede bajar la tinta en las cajas sin tocar el shader: el material de las cajas, con `_OutlineWidth` menor.
