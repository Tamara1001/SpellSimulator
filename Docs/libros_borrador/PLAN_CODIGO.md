# Libros: cambios de código pendientes (esperan a que Unity y las builds estén libres)

Pedido de Tamara tras ver «Los cuatro elementos»: sin capitular grande; más íconos y dibujitos; el mismo estilo en los 14 libros.

1. **Capitular fuera.** `LibraryBook.BuildPages`: quitar `DropCap = lore.How(g) != null` y el de la apertura. (`BookReaderUI.Render` ya ignora `DropCap` falso; se puede borrar el campo después.)
2. **Más dibujitos (PC, `BookReaderUI` + `SpellUI.uss` + `Hud.uxml`):**
   - Emblema del elemento del libro, chico, junto al rótulo de la hoja derecha (`ReaderPage.Emblem` = id de sigilo o trazos).
   - Índice con mini-glifo/sello por entrada en vez de «·».
   - «Se usa en»: debajo de los parientes, 1-2 sellos de hechizo de ejemplo (sale solo de `Data/Spells`: primer hechizo que usa ese glifo; mapa glifo→hechizos ya verificado).
   - Separador ornamental (rombitos/estrella) y viñeta en la nota de la maestra; marco de esquina con el color del libro.
3. **VR (`VrHeldBook`):** mismas miniaturas como quads o texto con íconos; letra del cuerpo +~25 % revisando `HeldBookMath.MinCapDegrees` y `HeldBookMathTests`.
4. **Datos:** `node Docs/libros_borrador/merge.js` (textos de los otros 13 libros y 23 glifos, ya validados contra `glifos.json`).
5. **Verificar:** compilar, EditMode, capturas de 3-4 libros (glifos, hechizos, portales) y del cierre; sin smoke completo.
6. **Docs:** `CHANGELOG.md`, `GAME_DESIGN.md` (qué enseña cada libro) y `GLYPHS.md` si cambian descripciones.
