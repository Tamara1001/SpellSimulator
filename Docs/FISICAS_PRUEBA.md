---
tags: [doc, fisicas, pruebas]
---
# Prueba manual de física (F1/F2, agua) y medición en Quest

Para Tamara. Lleva ~15 min en PC y ~15 min en el visor. El harness ya prueba solo lo que dice «(auto)»: mirá esos puntos solo si se ven raros.
Plan y números: [FISICAS_PLAN](FISICAS_PLAN.md).

## A. Medir los picos en Quest (5 min)

1. Conectá el visor por USB (depuración USB ya permitida) e instalá el APK de siempre.
2. En una consola de la PC (PowerShell), antes de abrir el juego:
   ```powershell
   adb logcat -c
   ```
   ```powershell
   adb logcat -s Unity | findstr Fisica
   ```
   Dejala abierta: cada línea nueva es una medición.
3. En el visor, rompé cosas durante 2-3 min:
   - **Pared** (`BreakableCut`): sello de tierra con golpe (Crush) contra una pared de la torre o el muro del taller de tierra, 4-5 veces.
   - **Muebles** (`FracturedBreak`): tierra o viento fuerte contra una mesa, silla o barril.
   - **Bloques** (`BlockDig`): tierra sobre el campo de bloques al costado del taller de tierra.
4. Apretá **Reiniciar mundo**. Salen las líneas de resumen, una por medición:
   `[Fisica] resumen BreakableCut: pico 7.80 ms, prom 4.10 ms, n 5`
5. Copiá las líneas de resumen y mandámelas (o pegalas en la sesión de FÍSICA).

**Cómo leerlo.** A 72 Hz un frame dura 13,9 ms. Si el **pico de `BreakableCut` pasa de ~10 ms**, romper una pared se nota como un tirón:

- Hay una opción lista: `Breakable.DeferColliderBake = true` (en `Scripts/World/Breakable.cs`). Con eso, el collider del hueco se arma en
  otro hilo y se pone 1-2 frames después. El hueco ya se ve en el momento, pero por 1-2 frames no se puede pasar por él. El smoke ya la prueba.
- No la enciendas vos: avisá el número y la enciende FÍSICA. Después hay que hacer un APK nuevo y medir de nuevo: debería bajar `BreakableCut` y
  aparecer `ColliderAssign`, que tiene que quedar en menos de 1 ms.
- Si `FracturedBreak` o `BlockDig` pasan de ~5 ms, avisá también: tienen otros arreglos (menos piezas por golpe, repartir trozos).

## B. Prueba a mano en PC (10 min, en este orden)

Empezá en el Nexo con el mundo recién reiniciado. Marcá ✔ o ✘ y anotá lo raro.

1. **Viento sobre una caja liviana** (laboratorio, caja de 25 kg): rueda y se despierta. La de 600 kg casi no se mueve. (auto)
2. **Viento sobre un árbol**: caen hojas, como mucho una tanda cada ~1,5 s.
3. **Viento fuerte sobre una silla o mesa** (F2): se desarma en piezas que salen viento abajo. (auto)
4. **Fuego sobre madera** (mesa, cerca): lo negro avanza desde donde pega, quedan brasas y al final ceniza. (auto)
5. **Tierra contra un mueble** (F2): se rompe en sus pedazos; las piezas no atraviesan el piso. (auto)
6. **Chorro de agua** (`water_jet`): se ve un tubo celeste continuo, no gotitas sueltas, y empuja la caja de 25 kg. (auto)
7. **Masa de agua** (`water_orb`, sello de agua con esferas): una bola de agua tiembla sobre el sello y gotea; al soltar cae y revienta en un charco. (auto)
8. **Agua sobre un lienzo con tinta** (no el que lanza): tras ~1 s de chorro pleno se borra, con un poco de vapor.
9. **Agua sobre algo que arde**: se apaga con vapor. (auto)
10. **Agua sobre el suelo y caminar encima**: barro, vas a ~45 % de velocidad; se seca a los ~25 s. (auto)
11. **Reiniciar mundo**: todo vuelve (muebles armados, paredes cerradas, barro seco, sin escombros). (auto)

## C. Lo mismo en Quest (10 min)

Repetí del 1 al 11 en el visor, y además:

- Al recibir un golpe (una piedra que te pega), **vibra el control**.
- **Fuego + vapor + hojas a la vez** en el mismo lugar: los FPS no bajan (≤ 48 bocanadas y ≤ 64 hojas).
- El **chorro de agua y la masa de agua** se ven (son transparentes) y no bajan los FPS al mirarlos de cerca.
- El quemado de un mueble en la torre no baja los FPS.

Si algo se siente mal (muy lento, muy fuerte), anotá cuál y cuánto. Los números se ajustan sin rehacer nada (`ElementPhysicsMath`, `MudPatches`).
