# opt-romper (PC2, física, fase A de la auditoría)

Fase A aprobada por Tamara, puntos de `Docs/handoff_pc2/auditoria/fisica.md`: el 2 (`Breakable`) y los dos de ráfagas del punto 3 (`CrystalShards` y `Shatter`).
El presupuesto global de escombros queda para la fase B. Sin Play ni Build.

- **Compilado fuera de Unity contra `origin/main` 4ac16a9c:** Runtime, Editor y Tests EditMode **OK**.
- **Instalar (sobre main):** `node Logs/tanda/opt-romper/instalar.cjs`.
  - Parchea `Breakable.cs` y `Crystallized.cs` (texto exacto).
  - Reemplaza `CrystalShards.cs` y `Shatter.cs`, y antes comprueba con md5 que sean los de origin/main.
  - Agrega `CrystalThawMath.cs`, `ShatterMath.cs` y `Tests/EditMode/OptRomperTests.cs` (4 tests).
  - No hace falta regenerar el mapa.
- **Es independiente de smoke16-fisica:** no tocan los mismos archivos y se pueden instalar en cualquier orden.

## A10 · `Breakable`: el collider del corte se cocina en un job, de a uno por cuadro

- **`DeferColliderBake = true` por defecto.** El job (`Physics.BakeMesh`) ya existía y estaba apagado.
- **Cola nueva:** `Cut` ya no lanza el job, lo pide (`QueueBake`). En cada cuadro, `BakeRunner`:
  - asigna como mucho **un** collider ya cocinado;
  - lanza como mucho **un** cocinado nuevo, en el orden en que se rompieron.
- **Varios cortes seguidos al mismo rompible se juntan en un solo cocinado.** Cumple la misma función que el cooldown de ~0,3 s que proponía la auditoría.
  - Si llega un corte mientras su job corre, se espera ese job (como antes) y el corte nuevo vuelve a la cola.
- **`BakePending` cuenta también lo que está en cola.** Así sigue valiendo el chequeo «corte repartido en frames» del smoke, que espera hasta 30 cuadros.
- **`Restore` y `OnDisable` vacían la cola.** El reinicio no deja cocinados colgados.
- **Sensación:** el hueco deja pasar uno a tres cuadros más tarde (unos 30 ms). Mientras tanto, una piedra puede rebotar en un hueco que ya se ve abierto.
  - La cáscara de la torre sigue siendo solo visual y no cocina nada.
- **Para medir en la PC1:** `PhysicsProbe` loguea `[Fisica] BreakableCut` y `ColliderAssign`. Comparar `MaxMs` con el bloque de romper del smoke.

## Punto 3 · `CrystalShards`: un sistema global y fin escalonado

- **Antes:** cada cuerpo que dejaba de estar cristalizado creaba un GameObject con un `ParticleSystem` nuevo. Con 40 cuerpos que vencían juntos eran 40 `AddComponent` más basura en un cuadro.
- **Ahora hay un solo `ParticleSystem` en espacio mundo por aspecto** (normalmente uno, el del cristal), creado una vez. Cada ráfaga es un `Emit` con `EmitParams`, como `Puffs` y `LeafBurst`.
  - Se ve igual que antes: 10 a 14 esquirlas desde una esfera de 0,2 m, a 1-3 m/s, gravedad 0,8 y 0,7 s de vida, con el mismo color, material y malla.
  - Respeta `ParticleBudget.Scale`. Tope: 192 partículas en PC y 96 en VR.
- **Fin escalonado (`CrystalThawMath`):** cada cuerpo cristalizado suma un corrimiento de 0 a 0,42 s a su duración (8 tandas separadas 0,06 s).
  - Los 40 de un cast vuelven a ser dinámicos en 8 tandas de 5, no en el mismo cuadro: se reparten también el despertar y los pares de contacto.
  - Es una onda corta. Al volver a cristalizar un cuerpo, se mantiene su corrimiento.

## Punto 3 · `Shatter`: tope en VR y bloques en 2 o 3 cuadros

- **Tope en VR (`ShatterMath.PerAxis`):** como mucho 3 bloques por eje, o sea 27 en vez de 64, que era el pool entero de Quest.
  - En PC sigue igual: lo que diga el perfil, de 1 a 4, o 2 sin perfil.
- **Activación por cuadros:** los bloques se activan de a 24.
  - El primer grupo sale en el mismo cuadro de la rotura, así el objeto nunca desaparece sin nada en su lugar.
  - El resto sale en los cuadros siguientes: 64 bloques en 3 cuadros, 27 en 2 y 8 en 1.
  - La cola se reusa (sin allocations) y `Shatter.ClearAll`, que llaman el reinicio del mundo y el laboratorio, la vacía.
  - Fuera de Play (tests, editor) sale todo junto, como antes.
- **Sensación:** en VR una roca se rompe en 27 pedazos en vez de 64. Los últimos bloques de una rotura grande aparecen 20 a 40 ms después, dentro de la nube de la explosión.

## Qué mirar en la PC1

- **Tests EditMode:** `OptRomperTests`, 4 tests.
- **Play Smoke:**
  - «corte repartido en frames»: debería decir pocos frames;
  - «el reinicio rehace lo roto»;
  - los chequeos de crush y de paredes de la torre.
- **A mano:**
  - romper una pared con crush y tirar una piedra por el hueco enseguida;
  - cristalizar varias cajas con un cast y verlas terminar en onda;
  - romper una mesa en VR.
