// ui25-textos: un solo juego de gestos (B7), grimorio sin teclas de PC (A6, A14, C4, B5), libros y grimorio (A3, A5, A8).
import fs from 'fs';
const root = process.argv[2] + '/Assets/_Project/';
let file, s;
function open(p) { file = root + p; s = fs.readFileSync(file, 'utf8'); }
function save() { fs.writeFileSync(file, s); console.log('ok', file.slice(root.length)); }
function rep(a, b) { if (!s.includes(a)) throw new Error(file + ' no está: ' + a.slice(0, 100)); if (s.split(a).length > 2) throw new Error('repetido: ' + a.slice(0, 80)); s = s.replace(a, b); }

// ---------------------------------------------------------------- B7: chuleta con el reloj (no los toques en muñeca y dorso)
open('Scripts/Player/ControlHintMath.cs');
rep(String.raw`        // Modo manos (manos4): se toca con el índice de la otra mano, del lado del dorso.
        public const string HandRowUndo = "<sprite name=\"hand_touch\"> Tocá esta muñeca: deshacer";
        public const string HandRowGrimoire = "<sprite name=\"hand_palm\"> Juntá y separá las palmas: grimorio";
        public const string HandRowSwitch = "<sprite name=\"hand_touch\"> Tocá este dorso: soltar · mantener: arrojar";
        public const string HandRowReload = "<sprite name=\"hand_touch\"> Tocá esta muñeca: recargar · mantener: cambiar tinta";`,
String.raw`        // Modo manos. ui25-textos (B7, Tamara): un solo juego de gestos, el de Docs/GAME_DESIGN.md, igual en la chuleta, el grimorio y el
        // cartel de controles: girar la muñeca como para mirar la hora abre el reloj de esa mano (izq. herramientas y tintas; der.
        // botones). Los toques en muñeca y dorso (manos4) siguen andando, pero ya no se enseñan.
        public const string HandRowUndo = "<sprite name=\"hand_touch\"> Reloj de esta mano: Deshacer";
        public const string HandRowGrimoire = "<sprite name=\"hand_palm\"> Juntá y separá las palmas: grimorio";
        public const string HandRowSwitch = "<sprite name=\"hand_touch\"> Reloj de esta mano: tocá otra herramienta";
        public const string HandRowReload = "<sprite name=\"hand_touch\"> Reloj de esta mano: Recargar";`);
rep(String.raw`        /// <summary>
        /// Renglones pendientes de una mano con las manos rastreadas (manos4): la muñeca izquierda deshace; el dorso derecho cambia de
        /// objeto sostenido (mantener: arrojar la herramienta); la muñeca derecha recarga; juntar y separar las palmas abre el grimorio.
        /// Cada renglón va en la mano que se toca.
        /// </summary>`, String.raw`        /// <summary>
        /// Renglones pendientes de una mano con las manos rastreadas (ui25-textos): el reloj derecho (girar la muñeca como para mirar la
        /// hora) tiene Recargar y Deshacer; el izquierdo, las herramientas; juntar y separar las palmas abre el grimorio. Cada renglón va
        /// en la mano de su reloj.
        /// </summary>`);
rep(String.raw`            if (rightHand && ctx.InkEmpty) Add(into, learned, PlayerAction.Reload, HandRowReload);
            if (!rightHand && ctx.HasTool && ctx.DrewOnce) Add(into, learned, PlayerAction.Undo, HandRowUndo);
            if (!rightHand) Add(into, learned, PlayerAction.Grimoire, HandRowGrimoire);
            if (rightHand && ctx.CanSwitchOrThrow) Add(into, learned, PlayerAction.NextSlot, HandRowSwitch);`,
String.raw`            if (rightHand && ctx.InkEmpty) Add(into, learned, PlayerAction.Reload, HandRowReload);
            if (rightHand && ctx.HasTool && ctx.DrewOnce) Add(into, learned, PlayerAction.Undo, HandRowUndo);
            if (!rightHand && ctx.CanSwitchOrThrow) Add(into, learned, PlayerAction.NextSlot, HandRowSwitch);
            if (!rightHand) Add(into, learned, PlayerAction.Grimoire, HandRowGrimoire);`);
save();

open('Tests/EditMode/ControlHintMathTests.cs');
rep(String.raw`        public void ModoManosConLosGestosEnLaManoQueSeToca()
        {
            var rows = new List<SheetRow>();
            var ctx = new SheetContext { MainRight = true, HasTool = true, DrewOnce = true, CanSwitchOrThrow = true, InkEmpty = true };
            ControlHintMath.BuildHandRows(true, ctx, Learned, rows);
            CollectionAssert.AreEqual(new[] { PlayerAction.Reload, PlayerAction.NextSlot }, Actions(rows));
            ControlHintMath.BuildHandRows(false, ctx, Learned, rows);
            CollectionAssert.AreEqual(new[] { PlayerAction.Undo, PlayerAction.Grimoire }, Actions(rows));
            StringAssert.Contains("hand_palm", rows[1].Text);
        }`, String.raw`        public void ModoManosConLosGestosEnLaManoDeSuReloj()
        {
            // ui25-textos (B7): reloj derecho = Recargar y Deshacer; reloj izquierdo = herramientas; palmas = grimorio.
            var rows = new List<SheetRow>();
            var ctx = new SheetContext { MainRight = true, HasTool = true, DrewOnce = true, CanSwitchOrThrow = true, InkEmpty = true };
            ControlHintMath.BuildHandRows(true, ctx, Learned, rows);
            CollectionAssert.AreEqual(new[] { PlayerAction.Reload, PlayerAction.Undo }, Actions(rows));
            ControlHintMath.BuildHandRows(false, ctx, Learned, rows);
            CollectionAssert.AreEqual(new[] { PlayerAction.NextSlot, PlayerAction.Grimoire }, Actions(rows));
            StringAssert.Contains("hand_palm", rows[1].Text);
        }`);
save();

// ---------------------------------------------------------------- B7: cartel de controles (fuente del juego único) y A14
open('Scripts/Player/VrControlsPanel.cs');
rep(String.raw`Dibujar: apoyá la punta; a distancia, el Gatillo.\n" +`, String.raw`Dibujar: apoyá la punta; a distancia, el Gatillo de arriba.\n" +`);
rep(String.raw`            "<b>Girar</b>: pulgar arriba der. y golpe al costado (arriba salta, abajo agacha)\n" +
            "<b>Reloj</b>: girá la muñeca como para mirar la hora (izq. herramientas · der. botones)\n" +`,
String.raw`            "<b>Girar</b>: pulgar arriba der. y golpe al costado (arriba: saltar · abajo: agacharse)\n" +
            "<b>Reloj</b>: girá la muñeca como para mirar la hora (izq. herramientas · der. botones)\n" +`);
rep(String.raw`            "<b>Girar</b>: mano derecha, pulgar arriba y golpe al costado (arriba salta, abajo agacha)\n" +`,
String.raw`            "<b>Girar</b>: mano derecha, pulgar arriba y golpe al costado · <b>saltar</b>: golpe arriba · <b>agacharse</b>: golpe abajo\n" +`);
rep(String.raw`            "     Derecha: deshacer, soltar, recargar, fijar grimorio, ayuda, menú, altura y limpiar dedo · palma izq. a la cara + pellizco = menú\n" +`,
String.raw`            "     Derecha: deshacer, dejar flotando, recargar, fijar grimorio, ayuda, menú, cinturón aquí, altura y limpiar dedo · palma izq. a la cara + pellizco = menú\n" +`);
rep(String.raw`            "<b>Extras</b>: teletransporte (señalá con el índice izquierdo y pellizcá) · juntar las palmas y separarlas = grimorio\n" +`,
String.raw`            "<b>Teletransporte</b>: señalá con el índice izquierdo (sale un arco al piso) y tocá el costado del dedo mayor con el pulgar, o pellizcá\n" +
            "<b>Extras</b>: juntar las palmas y separarlas = grimorio\n" +`);
save();

// ---------------------------------------------------------------- B7 + A6 + A14 + C4 + B5: grimorio
open('Scripts/Learning/GrimoireTexts.cs');
rep(String.raw`        public const string BookHintPanel = "A/X: verlo en el panel";`, String.raw`        public const string BookHintPanel = "A/X: verlo en el panel";
        /// <summary>ui25-textos (B5): con las manos no hay A ni X; se toca el botón del libro.</summary>
        public const string BookHintPanelHands = "tocá «Ver en panel»";`);
// A6: hojas Magia sin teclas de PC (las lee también quien juega en VR; los controles de cada dispositivo están en Controles y ayuda).
rep(String.raw`                Row("Tintero", "recarga la pluma (R)", 30) +`, String.raw`                Row("Tintero", "recarga la pluma", 30) +`);
rep(String.raw`                "Con <b>E</b> tomás una herramienta y queda en tu barra (<b>1-2-3</b>): <b>clic izquierdo</b> la usa y <b>Ctrl+Z</b> o <b>G</b> deshace.\n\n" +
                "Con <b>E</b> sobre una hoja, una caja o este libro, lo tomás con la otra mano (hojas y libretas, en la mano; lo grande, arrastrado): <b>F</b> da vuelta la hoja y, mientras mantenés <b>Tab</b>, la hoja viene delante de tu cara para dibujar cómodo (al soltar Tab vuelve a la mano)."),`,
String.raw`                "Una herramienta que tomás queda en tu mano principal y en tu barra: con ella dibujás, borrás o limpiás, y siempre podés deshacer el último trazo.\n\n" +
                "Una hoja, una caja o este libro se toman con la otra mano: las hojas y libretas quedan en la mano y lo grande se arrastra. La hoja se puede dar vuelta y traer delante de la cara para dibujar cómodo.\n\n" +
                $"<i><color={Faded}>Los controles de cada dispositivo están en Pausa → Controles y ayuda.</color></i>"),`);
rep(String.raw`                "El hechizo sale por la <b>cara con tinta</b> de la hoja: dala vuelta (<b>F</b>) para apuntarlo.\n\n" +`,
String.raw`                "El hechizo sale por la <b>cara con tinta</b> de la hoja: dala vuelta para apuntarlo.\n\n" +`);
// A14 + C4: «gatillo» a secas y el toque con la mano, que los botones del grimorio no tienen.
rep(String.raw`                "<b>T</b> (en VR, <b>Y</b>, o sacalo de la cintura con el gatillo de abajo) lo abre y lo cierra. Apuntá y hacé <b>clic</b>; <b>Z / X</b> o <b>flechas</b> pasan páginas. En VR, apuntá a la flecha del libro y apretá el gatillo o tocala con la mano.\n\n" +
                "<b>E</b> lo mueve o suelta. En VR mantené el gatillo de abajo para moverlo. En PC, <b>B</b> lo fija a la vista.\n\n" +`,
String.raw`                "Se abre y se cierra con <b>T</b> en PC; en VR, con <b>Y</b>, juntando y separando las palmas o sacándolo de la cintura. Para pasar páginas apuntá a la flecha del libro: <b>clic</b> en PC (o <b>Z / X</b>), gatillo de arriba con mandos, pellizco con las manos; también podés tocarla con el dedo o la punta del mando.\n\n" +
                "En PC, <b>E</b> lo mueve o suelta y <b>B</b> lo fija a la vista. En VR se agarra como cualquier objeto.\n\n" +`);
rep(String.raw`                "Hay sellos en la mesa del campo y en el escritorio. Tomá uno (<b>E</b>), abrí un glifo en <b>Glifos</b> y apretá <b>Cargar en el sello</b>.\n\n" +
                "Después, <b>clic izquierdo</b> sobre un papel o el piso para estamparlo (5 usos). Un sigilo sale con el anillo abierto: cerralo con la pluma."),`,
String.raw`                "Hay sellos en la mesa del campo y en el escritorio. Tomá uno, abrí un glifo en <b>Glifos</b> y apretá <b>Cargar en el sello</b>.\n\n" +
                "Después usalo sobre un papel o el piso para estamparlo (5 usos). Un sigilo sale con el anillo abierto: cerralo con la pluma."),`);
// B7: el juego único de gestos, con lo que faltaba (girar, saltar, agacharse, teletransporte, pintar con el dedo).
const a = s.indexOf('                // Modo manos (tanda manos4 de vr-manos)');
const endMark = `Row("Menú", "palma izq. + pellizco; adentro, pellizcá «Volver»", 44)),`;
const b = s.indexOf(endMark);
if (a < 0 || b < 0 || b < a) throw new Error('no encuentro la sección de manos del grimorio');
// el "\n" + Heading(...) que va antes de la marca queda dentro del bloque reemplazado: se arranca en la línea anterior.
const lineBefore = s.lastIndexOf('\n', a - 1);
const prev = s.slice(s.lastIndexOf('\n', lineBefore - 1) + 1, lineBefore);
if (!prev.includes('Row("Y / Menú"')) throw new Error('la línea anterior no es Y / Menú: ' + prev);
s = s.slice(0, a) + String.raw`                // ui25-textos (B7): el juego único de gestos con las manos, compartido con la pausa (Controles y ayuda).
                "\n" + Hands),` + s.slice(b + endMark.length);
rep(String.raw`        // ---------------------------------------------------------------- Controles
`, String.raw`        // ---------------------------------------------------------------- Controles

        /// <summary>
        /// ui25-textos (B7, Tamara): el único juego de gestos con las manos, el de la guía (Docs/GAME_DESIGN.md → «Manos sin mandos»), igual
        /// que el cartel de controles (<see cref="Player.VrControlsPanel.HandsText"/>) y la chuleta: girar la muñeca como para mirar la hora
        /// abre los menús de muñeca. Los toques en muñeca y dorso siguen andando, pero ya no se enseñan.
        /// </summary>
        public static readonly string Hands =
            Heading("Con las manos") + "\n" +
            Intro("Girá la muñeca como para mirar la hora: se abre el reloj de esa mano.") +
            Row("Apuntar", "el rayo sale de la mano estirada", 44) +
            Row("Pellizco", "índice y pulgar: usá la herramienta, apretá botones y dibujá de lejos; también toma las plumas", 44) +
            Row("Cerrar la mano", "agarra; abrirla quieta suelta; tirando rápido, arroja", 44) +
            Row("Palma arriba", "abrí la mano subiéndola suave: deja flotando lo agarrado", 44) +
            Row("Caminar", "mano izq.: pellizco en el aire y arrastrá (poco = despacio)", 44) +
            Row("Teletransporte", "señalá con el índice izq. y tocá el costado del dedo mayor con el pulgar", 44) +
            Row("Girar", "mano der.: pulgar arriba y golpe al costado", 44) +
            Row("Saltar", "pulgar arriba der. y golpe hacia arriba", 44) +
            Row("Agacharse", "pulgar arriba der. y golpe hacia abajo", 44) +
            Row("Pintar con el dedo", "apoyá el índice en el lienzo; mojalo en un tintero para otra tinta", 44) +
            Row("Reloj izq.", "herramientas y tintas: tocá una celda con el índice derecho", 44) +
            Row("Reloj der.", "deshacer, dejar flotando, recargar, fijar grimorio, ayuda, menú, cinturón aquí, altura, limpiar dedo", 44) +
            Row("Hoja en la mano", "pellizcala con la otra mano y arrastrá: la aleja o la acerca", 44) +
            Row("Hojear", "pellizcá el borde y arrastralo, o barré la página; tocá una pestaña: salta a esa hoja", 44) +
            Row("Lo que flota", "empujalo con la palma abierta o tiralo hacia vos", 44) +
            Row("Sacudir la mano", "abierta sobre la hoja: borra el trazo más cercano; lejos: limpia el dedo", 44) +
            Row("Palmas", "juntalas y separalas: grimorio", 44) +
            Row("Marco", "pulgares e índices de las dos manos: lienzo de frente", 44) +
            Row("Menú", "palma izq. a la cara + pellizco; adentro, pellizcá «Volver»", 44);
`);
save();

// ---------------------------------------------------------------- B5: pista del libro en la mano
open('Scripts/Player/VrHeldBook.cs');
rep(String.raw`        private const string HeldHintHands = GrimoireTexts.BookHintTurnHands + "  ·  " + GrimoireTexts.BookHintPanel;`,
String.raw`        private const string HeldHintHands = GrimoireTexts.BookHintTurnHands + "  ·  " + GrimoireTexts.BookHintPanelHands; // ui25-textos (B5)`);
save();

// ---------------------------------------------------------------- A8: libros sin la T de PC (y con tildes)
open('Scripts/Learning/LibraryBook.cs');
rep(`los caminos quedan anotados en la sección Portales de tu grimorio (T). Es solo`, `los caminos quedan anotados en la sección Portales de tu grimorio. Es solo`);
rep(`Podés repasarlos en la sección Hechizos de tu grimorio (T)."`, `Podés repasarlos en la sección Hechizos de tu grimorio."`);
rep(`los hechizos pasan a la sección Hechizos de tu grimorio (T), con el dibujo`, `los hechizos pasan a la sección Hechizos de tu grimorio, con el dibujo`);
rep(`glifos nuevos pasan")} a tu grimorio (T). Desde ahí`, `glifos nuevos pasan")} a tu grimorio. Desde ahí`);
rep(`"Ya conocías todos los glifos de este libro. Podés repasarlos en tu grimorio (T).",`, `"Ya conocías todos los glifos de este libro. Podés repasarlos en tu grimorio.",`);
rep(String.raw`            string where = info.Portals.Count > 0 ? "la seccion Portales del grimorio (T)" : info.Spells.Count > 0 ? "la seccion Hechizos del grimorio (T)" : "el grimorio (T)";`,
String.raw`            // ui25-textos (A8): sin la T, que es de PC.
            string where = info.Portals.Count > 0 ? "la sección Portales del grimorio" : info.Spells.Count > 0 ? "la sección Hechizos del grimorio" : "el grimorio";`);
rep(String.raw`                ? $"<b>[Libro] {info.Title}</b>\nAprendiste: {names}. Abri {where} para verlos."
                : $"<b>[Libro] {info.Title}</b>\nYa conocias: {names}.");`,
String.raw`                ? $"<b>[Libro] {info.Title}</b>\nAprendiste: {names}. Abrí {where} para verlos."
                : $"<b>[Libro] {info.Title}</b>\nYa conocías: {names}.");`);
save();
