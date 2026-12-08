# Tanda sellos-vr: en VR no se puede estampar un sello (ni con mandos ni con manos)

Bug de la prueba de Tamara en el Quest, build de main 3dd01bd6. Es de la sesión **agarre**.

**Compila sin Unity** con los archivos de la tanda puestos en su lugar (`node Logs/tanda/compilar_sellos.mjs`; los toma de `Logs/tanda/sellos-vr/` sin tocar `Assets/`): Runtime, Editor y Tests.EditMode OK. Los patches aplican sobre HEAD **b6777b47** (probado en un índice temporal).

## Causa

`Stamp.cs`, solo en VR:

1. **El sello apunta 90° corrido del rayo que se ve.**
   - En VR, `OnInteract` lo dejaba con `localRotation = identidad` en el punto de agarre del mando, y `Aim` tiraba el rayo por `raycastOrigin.forward`, que es el +Z del mando.
   - Pero el rayo visible del mando es `Quaternion.AngleAxis(VrRayPitch, hand.right) * hand.forward`, con `vrRayPitchOffset = 90°` (`PlayerInteractor.VrPointerRay`).
   - La pluma ya lo corrige (`PhysicalTool`, en la línea de `aimInHand` con `VrRayPitch`); el sello quedó sin corregir.
   - Así el gatillo nunca tocaba el papel: el rayo iba para arriba o para abajo del mando.
   - Por el mismo `Aim`, **tampoco cargaba** con el secundario apuntando al grimorio. El botón «Cargar en el sello» de la página sí funciona.
2. **El rayo no saltea al jugador.** Es un `Physics.Raycast` simple desde la base. En los dos `Aim` con máscara `~0` (calcomanía en superficies y carga desde el grimorio), lo primero puede ser un collider de la propia mano o del cinturón.

**Lo que no era:**

- `PlatformDetector.IsVR`: se usa bien.
- El agarre: el sello va a la mano principal y `mainUsable` le manda `OnUseStart` con el gatillo.
- `SealTrigger`: es el disparador de sellos armados (golpe o presión) y no participa en estampar.
- No hay estampado por contacto: el sello estampa con el gatillo, tirando un rayo desde la base.

## Arreglo

- **`Stamp.OnInteract` en VR:** `localRotation = StampAimMath.HeldRotationVr(PlayerInteractor.VrRayPitch)`. La base (−Y local; el modelo tiene la base en y=0 y el mango arriba) queda sobre el rayo visible. Además el sello se ve apuntando a donde estampa.
- **`Stamp.Aim` en VR:**
  - el rayo sale de la base hacia −Y del sello (cuando está en la mano);
  - `RaycastNonAlloc` con un buffer estático; `StampAimMath.Nearest` toma el golpe más cercano que no cuelga del `PlayerInteractor` que lo lleva;
  - excepción: lo que `Grimoire.Owns` (el grimorio puede estar en la otra mano, y es a donde se apunta para cargar);
  - sin allocations: se corre solo al hacer clic, con el delegado cacheado.
- **PC sin cambios.**
- **Manos:** el sello se sostiene en el mismo punto de agarre que la pluma, que usa la misma corrección `VrRayPitch`, así que con manos debería andar igual. Si en modo manos el pellizco no manda `IsUsingTool`, eso es de vr-manos (no lo cambié).

## Archivos

Ninguno tocado en `Assets/`: todo está en `Logs/tanda/sellos-vr/`.

| Instalar en | Desde |
|---|---|
| `Assets/_Project/Scripts/World/Stamp.cs` | `git apply Logs/tanda/sellos-vr/Stamp.patch` |
| `Assets/_Project/Scripts/World/StampAimMath.cs` (nuevo) | copiar `Logs/tanda/sellos-vr/StampAimMath.cs` |
| `Assets/_Project/Tests/EditMode/StampAimMathTests.cs` (nuevo) | copiar `Logs/tanda/sellos-vr/StampAimMathTests.cs` |
| `Docs/CHANGELOG.md` (solo mi entrada) | `git apply --cached Logs/tanda/sellos-vr/CHANGELOG.patch` |

Las .meta de los dos archivos nuevos las genera Unity al importar: agregarlas al commit.

## ¿Build?

**Sí, para probarlo en el Quest** (es solo VR). EditMode y smoke no lo necesitan.

## Chequeos (PC1)

1. Compilación limpia en Unity.
2. EditMode con el filtro `StampAimMathTests`: 3 verdes.
3. Smoke completo sin fallos nuevos. En PC el sello no cambia: tienen que seguir verdes los chequeos de sellos y estampas que ya hay.
4. En el Quest, con Tamara:
   - agarrar un sello, cargarlo desde la página del grimorio (el botón) y también con el secundario apuntando al libro abierto;
   - apuntar con el rayo a un papel y apretar el gatillo: tiene que estampar donde toca el rayo;
   - lo mismo sobre una pared o una caja: tiene que dejar una calcomanía;
   - con manos: agarrar el sello y estampar con el pellizco.

## Commit

```
git apply Logs/tanda/sellos-vr/Stamp.patch
cp Logs/tanda/sellos-vr/StampAimMath.cs Assets/_Project/Scripts/World/StampAimMath.cs
cp Logs/tanda/sellos-vr/StampAimMathTests.cs Assets/_Project/Tests/EditMode/StampAimMathTests.cs
# (abrir Unity para que genere las .meta)
git add -- Assets/_Project/Scripts/World/Stamp.cs Assets/_Project/Scripts/World/StampAimMath.cs Assets/_Project/Scripts/World/StampAimMath.cs.meta Assets/_Project/Tests/EditMode/StampAimMathTests.cs Assets/_Project/Tests/EditMode/StampAimMathTests.cs.meta
git apply --cached Logs/tanda/sellos-vr/CHANGELOG.patch
git commit -m "Sellos en VR: la estampa apunta por el rayo visible del mando" -m "En VR el sello se sostenía con rotación identidad y tiraba el rayo por el +Z del mando, 90° corrido del rayo visible (VrRayPitch), así que nunca tocaba el papel ni cargaba apuntando al grimorio. Ahora la base va sobre el rayo visible y el rayo saltea al jugador que lo lleva (salvo el grimorio en la otra mano). PC sin cambios. Test EditMode StampAimMathTests." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

**Ojo:** si `Stamp.cs` tiene cambios de otra sesión sin commitear cuando se instale, usar `git apply --cached` para el patch en vez de `git add` del archivo entero.

## Devolver

Hash, EditMode, smoke y lo que diga Tamara en el Quest.
