# Tanda: manos9b (la manga de las manitos VR deja de ser un cilindro: se abre hacia el codo, con boca, color de la túnica)

Tamara eligió la **opción A** (ver `manos9.md`). **Va sobre el árbol de hoy** (d8300410, con manos6–8 ya instaladas). Sin Build propio ni
escenas: se ve en el próximo build.
**Compilada fuera de Unity:** `node Tools/pendiente/manos9b/compilar_cadena.mjs <scratch>` → **Runtime OK, Editor OK, ManosPalma OK, ManosPinza
OK, Tests.EditMode OK** (`VrSleeveTests` incluido). Los tests no los corrí.
- Ojo: en el árbol hay `SoftGroundMathTests.cs` sin trackear, de otra sesión, que hoy no compila contra el Runtime (no encuentra
  `SoftGroundMath`).
- Para compilar los tests saqué solo ese archivo. Con él adentro, el ensamblado de tests falla, pero no por esta tanda.

## Qué cambia (solo `VrFloatingHands.cs`)
- **Forma (`CuffMesh`):** era un tubo liso con tapa. Ahora es una manga torneada (18 lados):
  - **boca** en la muñeca, con dobladillo enrollado; adentro se ve tela, no una tapa;
  - **se abre hacia el codo**: 1,45 veces el ancho de la boca (`SleeveFlare`);
  - cierra en cúpula.
  - Mide 8,5 cm (antes 5,5) y tapa 1,8 cm de la mano, como antes.
  - Normales del perfil y costura sin corte de luz.
- **Color (`SleeveTint`):** antes era azul fijo. Ahora es el del puño de la túnica, igual que el avatar:
  - con la túnica de fábrica, el de `Masculine_Cuff.mat`, crema tostado;
  - con otra túnica del ropero, su color × 0,88 (`CuffTone`).
  - Si se cambia la túnica en el ropero, la manga cambia sola (`AvatarAppearance.Changed`).
- **Límite:** las manos de los jugadores remotos comparten el material, así que se ven con la túnica del jugador local. Para mostrar la
  de cada uno hace falta que la red mande la túnica; queda anotado.

## 1. Archivos (mover, no copiar)
- `Tools/pendiente/manos9b/VrFloatingHands.cs` → `Assets/_Project/Scripts/Player/VrFloatingHands.cs` (reemplaza; base HEAD = c3e7645a).
- `Tools/pendiente/manos9b/VrSleeveTests.cs` → `Assets/_Project/Tests/EditMode/VrSleeveTests.cs` (nuevo).

## 2. Chequeos para la PC1 (uno)
- EditMode `VrSleeveTests` (1): la manga es más ancha del lado del codo que en la boca, la boca es hueca y el color es el del puño de la
  túnica. `VrFloatingHandsTests` tiene que seguir verde: el radio y la posición del puño no cambiaron.
- En el visor, con el próximo build: mirar las muñecas.
  - Esperado: una manga de tela clara que se abre hacia el codo, con el borde enrollado en la muñeca.
  - Ya no tiene que haber un cilindro azul.

## 3. Commit
Pathspec:
```
Assets/_Project/Scripts/Player/VrFloatingHands.cs Assets/_Project/Tests/EditMode/VrSleeveTests.cs Assets/_Project/Tests/EditMode/VrSleeveTests.cs.meta
```
```
VR manos: la manga de las manitos se abre hacia el codo, con boca y del color de la túnica

El puño de las manitos flotantes (KI-186) era un cilindro azul liso que en el visor se veía raro. Ahora es una manga torneada:
boca con dobladillo en la muñeca, se abre hacia el codo y cierra en cúpula, con el color del puño de la túnica elegida
(Masculine_Cuff por defecto) y sigue al ropero.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## 4. Docs
`Docs/CHANGELOG.md`: «2026-12-08 — Manos (PC2): la manga de las manitos VR deja de ser un cilindro azul: se abre hacia el codo, con boca y del
color de la túnica.»
`Docs/KNOWN_ISSUES.md` KI-186: sumar «manga con forma y color de la túnica (manos9b), falta probar en el visor».
