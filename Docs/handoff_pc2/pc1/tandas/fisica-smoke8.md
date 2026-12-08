# Tanda: fisica-smoke8 (KI-214: los 4 de física que fallan en el smoke de main 3dd01bd6) · **sin cambios de código, sin Build**

## Causa: el smoke corrió sobre un main sin los arreglos de la tanda 4
`3dd01bd6` («Merge pc2 en main: tanda 3 y 4») incluye fisica-t3fix (`f4d36ab2`), pero **no incluye fisica-t3fix2** (`b0ba3b3d`). Esa es la tanda que arregla exactamente estos 4 chequeos. Lo comprobé con `git merge-base --is-ancestor`, y en `3dd01bd6` faltan los cinco cambios:
- `BoatKeel.rightingStrength`;
- el `OverlapBoxNonAlloc` de `RingCounter`;
- `Windmill.spinTorquePerMeter`;
- la línea comentada de los faroles en `MapTowerJoints`;
- el bloque «fisica-t3fix2» del smoke.

Los cinco están en pc2 HEAD `6a7e951e` y en `origin/main` (`b294a309`, que además ya regeneró el mapa en la PC1).

La prueba de que el smoke es viejo: el mensaje del farol dice «vuelve a colgar». Ese texto ya no existe desde t3fix2; ahora dice «la campana suena … y los faroles colgados quedan fijos».

| Chequeo (texto de la PC1) | Por qué falla en 3dd01bd6 | Qué lo arregla (t3fix2, ya en main) |
|---|---|---|
| Barquitos «altura -1,37, corrido 2,9 m» | La altura y el corrimiento dan bien. Falla «se enderezan»: `WaterVolume` empuja en el centro de masa, sin par, así que nada endereza el barco. | Es un problema del **juguete**. `BoatKeel` agrega un resorte angular mientras flota. |
| Aro «pasadas 0» | La sonda cruza el aro (7,9 m en la tanda 4), pero los eventos del trigger no cuentan. | Es un problema del **juguete**. `RingCounter` cuenta con `OverlapBox` en cada paso de física. |
| Molino «balde 0,00 m» | El par (400 N·m/m) deja el rotor en ~0,8 rad/s, y el balde recién sube con más de ~1,04 rad/s. | Es un problema del **juguete**. `spinTorquePerMeter` = 4000; el campo se renombró para que la escena no lo pise, y Unity limita el giro a 7 rad/s. |
| Farol «no vuelve a colgar» | El péndulo del farol no se hamacaba y después quedaba corrido. No se pudo asegurar leyendo el código. | **Apagado**: los faroles quedan fijos. El chequeo pasa a mirar la campana y que los faroles queden fijos. Necesita Build, que ya hizo la PC1 en `b294a309`. |

En ninguno el problema era el chequeo. Los tres primeros son del juguete, y el farol se apagó.

## Archivos
Ninguno.

## Chequeos para la PC1
1. Correr el Play smoke sobre `origin/main` `b294a309`, o sobre lo que salga de mergear pc2. **No sobre 3dd01bd6.** Esperado:
   - barquitos «… se enderezan» True (inclinación < 30°);
   - aro «pasadas 1, cero True, sonda ~6-8 m»;
   - molino «giro > 1 (hasta 7), balde > 0,3»;
   - torre «la campana suena (True) y los faroles colgados quedan fijos (True)».
2. Si alguno falla **en ese main**, ya es otra cosa: mandame el texto exacto. En `Logs/tanda/fisica-t3fix2.md`, «Si algo sigue fallando», está qué tocar en cada caso.

## Mensaje de commit
No hay commit (solo esta nota). Si se quiere dejar constancia en `Docs/KNOWN_ISSUES.md`, KI-214: «Cerrado: el smoke corrió en 3dd01bd6, sin fisica-t3fix2 (b0ba3b3d); con t3fix2 pasan barquitos, aro, molino y torre».
