# Tanda «tutorial17»: carteles de adentro de la torre como los de afuera y sin la lámpara tiesa del piso de agarre · **necesita regenerar el mapa (`MapBuilder.Build()`) y Build**

Sale de la prueba de Tamara de la build 15.

## 1. Lámpara tiesa en el piso del tutorial de agarre — **sacada** (el candidato claro)

Tamara dijo que no es ninguno de los farolitos de «hecho», y esos quedan como están. Busqué en el código del Build y en `MapBaseline.json` todo lo que fuera lámpara, farol o vela en la torre y alrededor:

| Candidato | Dónde (marco de la torre) | Qué es | Qué hice |
|---|---|---|---|
| **Farol en el piso del rincón de lectura** | **piso 2** (y 10), r 2,9 m, 242° ≈ (-1,36; 10; -2,56), junto a la silla `Chair#1` (-1,81; 10; -2,01) | Linterna de Coco de 0,5 m **horneada en la malla estática** `TowerDecor_Piso2`: no se mueve ni se agarra, y está en el piso donde se practica agarrar | **La saqué** (`TowerDecor.cs`): es decorativa y es la única lámpara apoyada en el piso 2 |
| Farol en el piso del rincón de lectura | planta baja (y 0,05), r 5,3 m, 170° | Igual que la de arriba, pero en la biblioteca, no en el tutorial | La dejé. Si Tamara la ve igual de rara, se saca con la misma línea |
| `FloatProp_Candle` | piso 2, (1,78; 11,35; 1,61) | Vela que arranca flotando (`StartsFloating`), agarrable | Nada: es del ejercicio |
| Apliques con vela (`Sconce`) | piso 2, paredes de 252° y 306° a 2,05 m | Decoración de pared, sin collider | Nada: no están en el piso |
| `TutorialLamp_1` | piso 2 alto, (5,36; 13,1; -1,34) | Farol de nivel, de pared | Nada |
| `EasterEgg_Lamp` | **cabaña 1**, sobre la mesa (-0,5; 1,08; -1,58 local) | Linterna de Coco del easter egg | No está en la torre. Desde modelos11 ya se arma con `MovablesSetup.MakeMovable` (Movable + Respawnable): si la PC1 la vio sin eso, era una escena anterior a ese Build |

Si Tamara se refería a otra, la lista sirve para ubicarla.

## 2. Carteles de adentro con el estilo de afuera — **listo**

Los carteles de afuera (`CanvasDesigns.Sign`: talleres, bolos, campo de viento) son un tablero de madera clara con poste de madera oscura y letras en **Lora**, la fuente de los libros y las tiendas. Los de adentro (`MapTutorial.Note`) eran una tarjeta de pergamino con un marco finito y la fuente por defecto de TMP.

- **`MapTutorial.Note`**, todos los `Note_Tutorial_*` (los de las estaciones, los de pared y los de los postes de la terraza):
  - tablero en `CanvasDesigns.SignBoard`, el mismo color del de afuera, de 3 cm de espesor;
  - marco más ancho (3,5 cm) en `CanvasDesigns.SignPost`, la madera del poste de afuera;
  - letras en Lora con `CanvasDesigns.SignInk`;
  - los textos, tamaños, nombres, posiciones y la física (los que flotan siguen flotando) no cambian.
- **Misma tipografía (Lora)** en las pizarritas de gestos (`Slate_*`), las placas de los pedestales y el rótulo «tirá desde acá». Sus formas no cambian: pizarra con tiza y placa de latón.
- **`CanvasDesigns.Practice.cs`:** los colores del cartel de afuera pasan a constantes compartidas (`SignBoard`, `SignPost`, `SignInk`). El cartel de afuera queda igual.

## Archivos

- `git apply Tools/pendiente/tutorial17/tutorial17.patch`. Toca:
  - `Editor/Map/MapTutorial.cs`;
  - `Editor/Map/CanvasDesigns.Practice.cs`;
  - `Editor/Map/TowerDecor.cs` (el farol del piso 2).
- Hice fetch antes de compilar: `origin/pc2` estaba en `dcd78441`.
- Compilé fuera de Unity con `node Tools/pendiente/tutorial17/compilar_tutorial17.mjs <scratch>`: Runtime, Editor y Tests dan OK.
  - Los dos archivos tocados salen de `origin/pc2` con el parche aplicado.
  - El resto sale del árbol de la PC2.

## Chequeo (PC1, uno)

`MapBuilder.Build()` y una captura del piso 2 de la torre desde el centro, en `Docs/Capturas/informacion/torre_carteles.png`. Se espera que los carteles de las estaciones y el de la pared «E · Agarrar…» sean tablas de madera con marco oscuro y letras en Lora, como el cartel «Bolos» de afuera. Y que en el rincón de lectura del piso 2, junto a la silla, ya no haya farol en el piso.

## Pathspec

```
Assets/_Project/Editor/Map/MapTutorial.cs Assets/_Project/Editor/Map/CanvasDesigns.Practice.cs Assets/_Project/Editor/Map/TowerDecor.cs Docs/CHANGELOG.md Docs/Capturas/informacion/torre_carteles.png Assets/_Project/Scenes/Pradera.unity
```

La escena va solo si el Build es de esta tanda.

## Docs (pegar)

`Docs/CHANGELOG.md`: «- Torre (tutorial17): los carteles del tutorial de adentro usan el estilo de los de afuera (tabla de madera, marco oscuro, letras en Lora); pizarritas y placas también en Lora; sin el farol decorativo apoyado en el piso 2 (era estático y parecía agarrable).»

## Mensaje

```
Información: los carteles del tutorial de la torre con el estilo de los de afuera (tutorial17)

Tamara pidió carteles más lindos adentro de la torre, como los de afuera. Note pasa de tarjeta de
pergamino a tabla de madera con el marco y los colores del cartel de afuera (constantes compartidas en
CanvasDesigns) y letras en Lora; las pizarritas, las placas y el rótulo de la alfombra también en Lora. Sale el farol decorativo
apoyado en el piso 2 (horneado en la malla estática: parecía agarrable y no se movía).

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
