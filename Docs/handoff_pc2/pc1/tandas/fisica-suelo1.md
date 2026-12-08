# Tanda: fisica-suelo1 (destrucción C: suelo blando) · **sin Build**

Pedido de Tamara (2026-12-08, vía coordinador): estilo de destrucción C + D + algo de E. Quiere que «se sienta el impacto» al perforar el piso con un hechizo, sin que sea extremo ni realista. Se descartan los bloques rectangulares de F3. Esta es la tanda 1 de 4 (plan abajo). Nada está en `Assets/`.

## Qué se ve
- Un **golpe de tierra** en el pasto del valle hunde un **cráter redondeado** con el borde apenas levantado.
  - Tamaño: radio 0,9-1,8 m y hondura 0,3-0,7 m, según la fuerza del golpe.
  - El fondo y las paredes pasan a tierra.
  - Saltan 2-4 terrones del `DebrisPool` y se levanta polvo. Las estacas de piedra siguen brotando, ahora en el borde.
- Si se golpea dos veces el mismo lugar, el cráter se hace más hondo, pero **nunca pasa de 1 m** (D7). Debajo siempre hay piso: no hay vacío.
- Lo que está suelto encima (cajas, piedras, escombros) cae adentro.
- **No se hunde** en caminos, el lago y su playa, el arroyo y la cascada, la colina de la torre, la montaña del borde ni a menos de ~1,4 m de un objeto fijo (casas, árboles, cercos, carteles, mesas de tutorial). Ahí queda la marca de siempre: calco y estacas.
- **Relleno:**
  - solo, a los 2 min sin golpes, a 0,25 m/s, y nunca mientras el jugador esté dentro o en el borde;
  - de golpe con el reinicio;
  - se apaga con el interruptor de Opciones «Se rehace solo».
- La zona de bloques «CampoTierra» desaparece: `BlockTerrainZone.Sites` queda vacío y la clase no arma nada.

## Cómo (sin regenerar el mapa)
`SoftGround` se arma al cargar la escena, como antes `BlockTerrainZone`:
1. El collider del suelo (208 m) se parte en 441 trozos de 10 m, alineados con las celdas de 2,5 m de `MapBuilder.BuildTerrain`. Se hace una sola vez y con mallas chicas.
2. El suelo se dibuja con una copia de su malla, porque la original puede estar en un lote estático.
3. El trozo que recibe un golpe pasa a una **malla fina de 0,5 m** (800 triángulos, unos 2400 vértices). Cada cara fina toma el color y los pesos de textura del triángulo grueso que la contiene (la grilla fina nunca cruza su diagonal), así que plano se ve igual que antes. La copia deja de dibujar esos 10 m.
4. Se deforma la grilla fina y se recalcula **solo el collider de ese trozo**, como mucho 2 por frame y el del centro primero. El trozo grueso se apaga recién cuando el fino ya tiene collider: nunca queda un frame sin piso.
5. Cuando el trozo vuelve a quedar plano, regresa a la malla gruesa.
6. Tope de 12 trozos finos a la vez. Si se pasa, el golpe deja la marca de siempre.
7. Todos los trozos se rellenan juntos y al mismo paso, así los bordes compartidos nunca se separan.

Red (D2): viaja cada cráter (`fx.crt`: punto, radio, hondura) y quien entra tarde recibe los vivos. En el cliente no se hunde nada por su cuenta: espera el aviso del anfitrión.

## Archivos
- Nuevos:
  - `Scripts/Reactions/SoftGround.cs`;
  - `Scripts/Reactions/SoftGroundMath.cs` (lógica pura: forma del cráter, topes, dónde se permite, grilla, baricéntricas);
  - `Tests/EditMode/SoftGroundMathTests.cs` (8 tests).
- Reemplazados (salen de HEAD c3732994):
  - `GroundMarks.cs`: el golpe de tierra prueba primero el cráter; `CraterRadius` y `CraterDepth`; estacas en el borde;
  - `BlockTerrainZone.cs`: sin zonas;
  - `Net/World/NetEffectsSync.cs`: mensaje `fx.crt`.
- Smoke (`smoke_edits.cjs`): el chequeo de F3 pasa a ser el del suelo blando:
  - el golpe baja más de 0,4 m;
  - el camino y la torre no se hunden;
  - el reinicio aplana.
- `capturas-play.cs` (RunCommand, en Play, una corrida): 2 cráteres y las capturas `Docs/Capturas/fisicas_suelo1_{cerca,lejos}.png`. Después aplana.

## Instalar
`node Logs/tanda/fisica-suelo1/instalar.cjs` (desde la raíz). Falla sin escribir si alguno de los 3 reemplazos tiene cambios sin commitear o si el smoke no tiene el bloque de F3. No necesita Build.

## Chequeos (una vez cada uno)
1. Compilación: Runtime, Editor (con el smoke editado), Tests y `capturas-play.cs` compilan bien fuera de Unity sobre HEAD c3732994 (`node Logs/tanda/fisica-suelo1/compilar.mjs <scratch> --head`, con `HPS=<copia editada>`).
2. EditMode: `SoftGroundMathTests` (8). Los de `BlockGridMath` siguen, porque la clase queda.
3. Smoke: «suelo blando: el golpe hunde un cráter (True, baja ~0,6 m, 2 trozos finos), camino y torre no se hunden (True) y el reinicio lo aplana (True)».
4. Capturas: correr `capturas-play.cs` una vez en Play.
5. Quest (tanda 4): `[Fisica] BlockDig` mide el cráter (armar y deformar la malla fina) y `ColliderAssign` el collider de cada trozo. Calculo ~1 ms por trozo. Si `BlockDig` pasa de 2 ms, se baja a 1 collider por frame.

## Si algo falla
- Smoke «hunde False» en el pasto abierto: avisame. Puede que un objeto nuevo de MAPA haya quedado a menos de 1,4 m de (29,75; −42,75).
- Si se ve una costura de color en el borde de un trozo fino, avisame con captura (se arregla en la tanda 2).
- Pendiente conocido: el **pasto en mechones** (sin collider) puede quedar flotando sobre un cráter. Lo resuelve la tanda 2.

## Plan (aprobado el estilo)
1. **fisica-suelo1** (esta): cráter del golpe de tierra.
2. **fisica-suelo2** (C + E):
   - la roca pesada que pega en el suelo hace un cráter chico;
   - aplastar y perforar hunden más hondo; la tierra que sube levanta un montículo (`SoftGround.Crater` ya acepta hondura negativa);
   - se esconde el pasto sobre los cráteres;
   - calcos de impacto con astillas en caminos y piedra.
3. **fisica-romper1** (D): pre-rotos en cabañas, cercos, muros, peñascos y menhires, con trozos cortados de las mallas nuevas de arte-mapa y un tope de 32 escombros vivos en Quest.
4. Medición en Quest y ajuste.

## Docs
- `Docs/CHANGELOG.md`: «- fisica-suelo1 (destrucción C): el golpe de tierra hunde un cráter redondeado en el pasto del valle (hasta 1 m, con borde, terrones y polvo; no en caminos, agua, montaña, la torre ni junto a objetos fijos); se rellena solo a los 2 min o con el reinicio y viaja por red. Reemplaza la zona de bloques de F3.»
- `Docs/FISICAS_PLAN.md`, F3: «reemplazada por el suelo blando (`SoftGround`, fisica-suelo1): cráteres redondeados en todo el valle; `BlockTerrainZone` queda sin zonas».
- `Docs/KNOWN_ISSUES.md`, nuevo: «El pasto en mechones puede quedar flotando sobre un cráter del suelo blando (fisica-suelo2 lo esconde).»

## Mensaje de commit
```
Física: suelo blando, el golpe de tierra hunde un cráter (destrucción C)

SoftGround parte el collider del suelo en trozos de 10 m al cargar; el trozo golpeado pasa a una
malla fina de 0,5 m con los mismos colores y pesos, se deforma (cuenco con borde, hasta 1 m) y
recalcula solo su collider (2 por frame). No en caminos, agua, montaña, torre ni junto a objetos
fijos (ahí queda la marca). Se rellena solo a los 2 min o con el reinicio; viaja por red (fx.crt).
La zona de bloques de F3 queda sin uso. Lógica pura en SoftGroundMath con tests.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
