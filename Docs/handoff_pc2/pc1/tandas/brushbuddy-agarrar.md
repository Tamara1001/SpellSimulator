# Tanda 18: brushbuddy-agarrar

Sale de la prueba de Tamara: el jugador puede agarrar al Brushbuddy, levantarlo un poco con la cola colgando y tirarlo. Al soltarlo cae, reacciona y vuelve a seguir al jugador. Anda en PC y en VR, con el gatillo, como en agarre17.

- **Base:** hice fetch; origin/pc2 está en `4853a7fa`.
- **Va después de modelos17.** Se apoya en su capa Ignore Raycast y en su `IgnorePlayer`. Si modelos17 no está aplicada, el apply falla sin tocar nada.
- **Sin Build ni Play** en la PC2. Para probarlo hace falta una Build; no hay que regenerar el mapa.

## Cómo funciona

- **Agarrar:**
  - Es `IInteractable`, así que lo agarra el mismo pedido que cualquier objeto: `PlayerInteractor.TryGrab` → `GrabSecondary`. En VR va con el gatillo, de cerca (`VrNearGrab`) o con el rayo. En PC, con E o clic.
  - Como mide 1 m (`ObjectMover.PrefersRemote`: radio de más de 0,28), lo lleva el movedor de objetos en las dos plataformas, igual que una caja grande. Soltar, tirar con Q y el envión de VR son los de siempre.
- **El rayo lo tiene que ver.** Desde modelos17 la cápsula está en Ignore Raycast, y el rayo de agarrar (`interactLayer`, en la escena: todo menos la capa 2) no la ve.
  - Se agrega un trigger hijo `Brushbuddy_Agarre` en la capa Default, del tamaño de la cápsula y 3 cm más gordo.
  - Al ser trigger no choca con nada, y los rayos de piso y escalón de `PlayerMovement` ignoran triggers. Lo de modelos17 sigue valiendo.
  - Revisé quién más pregunta con triggers: el viento, los campos mágicos y la fogata ignoran triggers; el cristal los saltea para los cuerpos. No hay efectos dobles.
- **Agarrado:**
  - Pasa a `Airborne`, así la copia de red patalea, pero no decide nada ni reaparece: `Update` y `FixedUpdate` cortan antes.
  - La cápsula queda acostada (`FreezeRotation`) y gira hacia el jugador.
  - El rig cuelga el modelo de la cabeza, con la cola abajo (80° y hamaca: `BrushbuddyGrabMath.DanglePose`). Mueve la cola, patalea tranquilo y dobla el cuello para mirarte. Entra y sale con una mezcla suave.
- **No empuja:** el movedor ignora al jugador mientras lo lleva. Al soltarlo, el movedor **le devolvía** el choque con el jugador (`IgnorePlayerCollisions(false)`). Por eso, al soltarlo, el Brushbuddy vuelve a llamar a `IgnorePlayer` enseguida y en cada tick durante 3 s.
- **Al soltarlo:**
  - Cae dando vueltas, sin restricciones, como con el viento.
  - Al tocar el piso el cerebro lo saca de `Airborne` y `Enter` lo endereza.
  - La reacción depende de la rapidez con que salió de la mano: se mide en el primer paso de física libre, porque `LaunchBody` pone la velocidad después de soltar.
    - Menos de 2,5 m/s (dejado): **alegría**, dos saltitos (`Rig.Celebrate`).
    - 2,5 m/s o más (Q en PC, envión en VR): **susto** (`Rig.Startle`).
  - Los contadores `Celebrations` y `Startles` suben, así que la copia de red reacciona igual.
  - Después vuelve a seguirte (`AfterLanding`).
- **Multijugador:** cada uno agarra solo el suyo, porque la copia de red no tiene collider. No toqué red ni `NetPlayer`, así que no hizo falta coordinar con multiplayer. Los demás ven la copia en el aire, pataleando donde la llevás (acostada, no colgando), y su reacción al caer.

## Límites conocidos

- **VR, agarre con ancla:** si se lo agarra de la cola, la mano queda donde tocó y la cabeza (que es la que cuelga) queda en el centro de la cápsula, hasta 0,5 m de la mano. En PC no pasa: el movedor lleva el centro.
- **Cápsula acostada:** mientras cuelga, la cápsula invisible sigue horizontal y choca con las paredes así.
- **Copia de red:** no cuelga. Haría falta mandar un bit de «agarrado»; se puede pedir a multiplayer si Tamara lo quiere.

## Archivos

| Fuente | Destino |
|---|---|
| parche (`Logs/tanda/brushbuddy-agarrar_apply.js`) | `Scripts/World/Companion/Brushbuddy.cs`, `Scripts/World/Companion/BrushbuddyRig.cs` |
| `Logs/tanda/brushbuddy-agarrar/BrushbuddyGrabMath.cs` | `Assets/_Project/Scripts/World/Companion/BrushbuddyGrabMath.cs` (nuevo) |
| `Logs/tanda/brushbuddy-agarrar/BrushbuddyGrabMathTests.cs` | `Assets/_Project/Tests/EditMode/BrushbuddyGrabMathTests.cs` (nuevo: 4 tests, 6 casos) |
| `Logs/tanda/brushbuddy-agarrar/chequeo.cs` | (no se copia) RunCommand para la PC1, en dos pasos |

## Verificación en la PC2

`node Logs/tanda/brushbuddy-agarrar_compilar.mjs <scratch>`:
- arma una copia limpia de `origin/pc2` (4853a7fa) con `git archive`;
- le aplica modelos17 y esta tanda;
- compila Runtime, Editor, Tests y `chequeo.cs`: todo da **OK**.

Los tests no corren fuera de Unity.

## Pasos (PC2)

1. Aplicar modelos17, si todavía no está.
2. `node Logs/tanda/brushbuddy-agarrar_apply.js`.
3. `node Logs/tanda/brushbuddy-agarrar_stage.js`, para la entrada del CHANGELOG.
4. Commit:
```
node Logs/tanda/brushbuddy-agarrar_stage.js --stage-only
git add -- Assets/_Project/Scripts/World/Companion/Brushbuddy.cs Assets/_Project/Scripts/World/Companion/BrushbuddyRig.cs Assets/_Project/Scripts/World/Companion/BrushbuddyGrabMath.cs Assets/_Project/Tests/EditMode/BrushbuddyGrabMathTests.cs
git commit -m "Brushbuddy: se agarra, cuelga de la cabeza y reacciona al caer" -m "Prueba de Tamara. Se agarra con el gatillo (VR) o E/clic (PC); lo lleva el movedor de objetos. Un trigger hijo en la capa Default es lo que apunta el rayo (la cápsula está en Ignore Raycast desde modelos17). Agarrado no decide nada y el modelo cuelga de la cabeza con la cola abajo. Al soltarlo cae dando vueltas y al aterrizar se alegra (dejado) o se asusta (tirado); después vuelve a seguir al jugador. Vuelve a ignorar al jugador enseguida (el movedor le devolvía el choque). BrushbuddyGrabMathTests." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```
Las `.meta` de los dos archivos nuevos las crea Unity al compilar.

## Para la PC1

1. **Tests EditMode:** `BrushbuddyGrabMathTests` en verde. `BrushbuddyHatMathTests` también tiene que seguir en verde.
2. **Play en Pradera, avisando antes a Tamara.** `Logs/tanda/brushbuddy-agarrar/chequeo.cs` en dos pasos:
   - con `Paso = 1`: tiene que salir `paso 1 OK` (lo agarra);
   - esperar 1 s;
   - con `Paso = 2`: tiene que salir `paso 2 OK` (lo suelta y vuelve a ignorar al jugador);
   - mirar `Docs/Capturas/brushbuddy_agarrado.png`: tiene que colgar de la cabeza, con la cola abajo.
3. **A ojo, en PC y en Quest:**
   - Apuntarlo y agarrarlo: el cartel dice «Agarrar a Brushbuddy».
   - Pasear con él: no te empuja.
   - Soltarlo quieto: cae, salta contento y vuelve a seguirte.
   - Tirarlo (Q, o con envión): da vueltas, se asusta al caer y vuelve.
   - **Si cuelga con la cara mirando al cielo en vez de a vos:** el signo del cuello es `HeldNeckBend` en `BrushbuddyRig` (KI-160: el signo del cabeceo no está verificado).
