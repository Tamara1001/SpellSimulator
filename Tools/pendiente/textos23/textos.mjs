// textos23: reescribe los textos de los carteles en el arbol dado (argv[2]).
import fs from 'node:fs';
const T = process.argv[2];
const M = 'Assets/_Project/Editor/Map/';
function load(rel) { const f = T + '/' + rel; let s = fs.readFileSync(f, 'utf8'); const crlf = s.includes('\r\n'); return { f, crlf, s: s.replace(/\r\n/g, '\n') }; }
function save(o) { fs.writeFileSync(o.f, o.crlf ? o.s.replace(/\n/g, '\r\n') : o.s); }
const q = (t) => '"' + t.replace(/\\/g, '\\\\').replace(/"/g, '\\"').replace(/\n/g, '\\n') + '"';

function setConst(o, name, text) {
  const re = new RegExp('(public const string ' + name + ' = )"(?:[^"\\\\]|\\\\.)*";');
  if (!re.test(o.s)) throw new Error('const ' + name);
  o.s = o.s.replace(re, (_, a) => a + q(text) + ';');
}
// Argumentos de la llamada que empieza en idx: [{start,end}] (offsets en o.s)
function argSpans(s, idx) {
  let i = s.indexOf('(', idx) + 1, depth = 0, str = false, start = i; const out = [];
  for (; i < s.length; i++) {
    const c = s[i];
    if (str) { if (c === '\\') { i++; continue; } if (c === '"') str = false; continue; }
    if (c === '"') { str = true; continue; }
    if ('([{'.includes(c)) depth++;
    else if (')]}'.includes(c)) { if (depth === 0) { out.push({ start, end: i }); return out; } depth--; }
    else if (c === ',' && depth === 0) { out.push({ start, end: i }); start = i + 1; }
  }
  throw new Error('call');
}
function setArgs(o, marker, replacements) {
  const at = o.s.indexOf(marker);
  const idx = marker.includes('(') ? at : o.s.lastIndexOf('Sign(', at);
  if (at < 0 || idx < 0) throw new Error('no call ' + marker);
  const spans = argSpans(o.s, idx);
  const items = Object.entries(replacements).map(([k, v]) => [k < 0 ? spans.length + +k : +k, v]).sort((a, b) => b[0] - a[0]);
  for (const [k, v] of items) {
    const sp = spans[k];
    const lead = o.s.slice(sp.start, sp.end).match(/^\s*/)[0];
    o.s = o.s.slice(0, sp.start) + lead + v + o.s.slice(sp.end);
  }
}

// ---------------------------------------------------------------- torre (PC)
const mt = load(M + 'MapTutorial.cs');
setArgs(mt, 'Card(parent, material, "Note_Tutorial_Skip"', { '-2': q('<b>Saltear tutorial</b>'), '-1': q('[E] en la palanca: al Nexo') });
setArgs(mt, 'Card(parent, material, "Note_Tutorial_Move"', { '-2': q('<b>Caminar</b> · [WASD]'), '-1': q('<b>Mirar</b> · [Mouse]') });
setArgs(mt, 'Card(parent, material, "Note_Tutorial_Crouch"', { '-2': q('<b>Agacharse</b>'), '-1': q('[C] · bajo la viga') });
setArgs(mt, 'Card(parent, material, "Note_Tutorial_Jump"', { '-2': q('<b>Saltar</b>'), '-1': q('[Espacio] · sobre el muro') });
setArgs(mt, 'WallCard(parent, material, "Note_Tutorial_Door"', { '-2': q('<b>La puerta está trabada</b>'), '-1': q('Dibujá <b>viento</b> en el lienzo\ny apuntá a la puerta') });
setConst(mt, 'Arrival1', '<b>Estaciones 1 a 5</b>');
setConst(mt, 'Arrival2', 'Brilla la que sigue\n[E] agarra · [Q] arroja');
setConst(mt, 'Grab', '<b>1 · Agarrar y soltar</b>\nApuntá y [E]: agarrás\n[E] otra vez: soltás\nTambién de lejos');
setConst(mt, 'Pin', '<b>2 · Que flote en el cubo</b>\nAgarralo y mantené [E]\nUn toque lo suelta');
setConst(mt, 'Upright', '<b>3 · Acomodá el lienzo</b>\n[Rueda]: alejar o acercar\nAl mínimo vuelve a la mano\n[Clic der.] + mouse: girar\nAl fantasma: mantené [E]');
setConst(mt, 'Target', '<b>4 · Tirá a la diana</b>\nDesde la alfombra:\n[Q] arroja la caja');
setConst(mt, 'Pile1', '<b>5 · Mové las cajas</b>');
setConst(mt, 'Pile2', '[E] · despejá la bajada');
setConst(mt, 'Table1', '<b>1 · Pluma y tinta</b>');
setConst(mt, 'Table2', '[E]: agarrá la pluma\nApuntá al tintero\ny [R]: cargala');
setConst(mt, 'Book', '<b>2 · Cómo es un hechizo</b>\n[E]: leé el libro');
setConst(mt, 'Sigil', '<b>3 · El sigilo</b>\nCalcá el de <b>Tierra</b>');
setConst(mt, 'Signs', '<b>4 · Los símbolos</b>\nCalcá la <b>Columna</b>\nalrededor');
setConst(mt, 'Ring', '<b>5 · El círculo</b>\nCerralo de un trazo:\nasí se lanza');
setConst(mt, 'Erase', '<b>6 · Borrar</b>\nSacá las dos rayas de más\nGoma: un trazo\n[Ctrl+Z] o [G]: deshacer\nTrapo: todo');
setConst(mt, 'Final', '<b>7 · Tu primer hechizo</b>\nDibujá <b>Tierra</b> sin plantilla\ny se abre la cortina');
save(mt);

// ---------------------------------------------------------------- torre (VR)
const vr = load('Assets/_Project/Scripts/World/VrTutorialTexts.cs');
const VR = {
  Skip: '<b>Saltear tutorial</b>\n[Gatillo de abajo] en la palanca\nBajala hasta el tope: al Nexo',
  Move: '<b>Caminar</b> · [Stick izq.]\n<b>Girar</b> · [Stick der.]',
  Crouch: '<b>Agacharse</b>\n[Stick der.] abajo',
  Jump: '<b>Saltar</b>\n[Stick der.] arriba',
  Practice: '<b>Estaciones 1 a 5</b>\nBrilla la que sigue\nCerca: queda en la mano\nLejos: mantené y soltá',
  Grab: '<b>1 · Agarrar y soltar</b>\n[Gatillo de abajo]\nCerca: queda en la mano\nOtro toque: la soltás\nLejos: mantené y soltá',
  Pin: '<b>2 · Que flote en el cubo</b>\nMantené [B]\no el [Gatillo de abajo]\nen lo que tenés pegado',
  Upright: '<b>3 · Acomodá el lienzo</b>\n[Stick der.] arriba o abajo:\nalejar o acercar\nAl mínimo vuelve a la mano\nManos: pellizcá con la otra\nAl fantasma: girá la muñeca\ny mantené [B]',
  Target: '<b>4 · Tirá a la diana</b>\nDesde la alfombra:\n[Gatillo de abajo],\nenvión y soltá',
  Pile: '<b>5 · Mové las cajas</b>\n[Gatillo de abajo]\nDe lejos, el stick las acerca',
  Refill: '<b>1 · Pluma y tinta</b>\n[Gatillo de abajo]: la pluma\nMetela en el tintero\no apuntalo y [A]',
  Book: '<b>2 · Cómo es un hechizo</b>\n[Gatillo de abajo]\nen el libro: leelo',
  Erase: '<b>6 · Borrar</b>\nSacá las dos rayas de más\nGoma: un trazo\n[X] con la pluma: deshacer\nTrapo: todo',
};
for (const [k, t] of Object.entries(VR)) {
  const re = new RegExp('(\\{ "Note_Tutorial_' + k + '", )"(?:[^"\\\\]|\\\\.)*"( \\})');
  if (!re.test(vr.s)) throw new Error('vr ' + k);
  vr.s = vr.s.replace(re, (_, a, b) => a + q(t) + b);
}
save(vr);

// ---------------------------------------------------------------- carteles de madera de afuera (titulo, texto)
const outside = {
  'MapStructures.cs': [
    ['"Sign_Struct_Watchtower"', null, 'Subí por la rampa:\naltura, portal\ny runas de piedra'],
    ['"Sign_Struct_" + name', null, 'string.IsNullOrEmpty(bookId) ? ' + q('Mesa con tinta\ny papeles') + ' : ' + q('Mesa con tinta,\npapeles y un libro'), true],
    ['"Sign_Struct_Cave"', null, 'Portal, tinta\ny runas de metal\nen la cámara'],
    ['"Sign_Struct_StoneCircle"', null, 'Dibujá el sello\ndel portal en la placa\npara viajar'],
    ['"Sign_Struct_Shrine"', null, 'Dejá runas gastadas\no papeles en el círculo:\nel altar te da otros.\nEl relicario: runa de oro'],
    ['"Sign_Struct_SupplyStall"', 'Suministros', 'Papeles y runas\nde piedra: se reponen\ncon el tiempo'],
    ['"Sign_EarthShop_1"', null, '<b>Tierra</b> en el suelo\ny cerrá el anillo:\ncrece una roca.\nAnillo grande, roca grande'],
    ['"Sign_EarthShop_2"', null, 'Tierra + <b>columna</b>:\nen el suelo, un muro;\nen una pared, un puente.\n<b>Convergencia</b>: queda fijo\n<size=80%>Si no, se hunde en 60 s</size>'],
    ['"Sign_EarthShop_3"', null, 'Tierra + <b>región</b>:\nla roca sale disparada.\nCon <b>levitación</b> flota:\nagarrala'],
    ['"Sign_EarthShop_4"', null, 'Tierra + <b>crush</b> apuntado:\nla roca se hace polvo\ny el murito se abre.\nEn el pasto, hunde el suelo\n<size=80%>No rompe libros ni portales</size>'],
    ['"Sign_WaterLab_1"', null, 'Caballete <b>invertido</b>:\nel hechizo sale por detrás.\nDibujá mirando al lago\ny giralo hacia las cajas'],
    ['"Sign_WaterLab_2"', '1 · Columna', 'Agua + <b>columna</b>:\nun chorro recto.\nDos opuestas lo alargan.\n<b>Convergencia</b>: más fino'],
    ['"Sign_WaterLab_3"', '2 · Dispersión', 'Agua + <b>dispersión</b>:\nlluvia en abanico.\nUn <b>pull</b> atrae el agua'],
  ],
  'MapStructures.Archive.cs': [
    ['"Sign_Archive_0"', null, 'Libros, signos y práctica.\nAgua: oeste · Fuego: suroeste\nTierra: este · Viento: noreste\nTiendas: sur'],
    ['"Sign_Archive_1"', null, 'Leé el libro del atril.\nCalcá y lanzá la <b>luz</b>\na la lámpara del rincón'],
    ['"Sign_Archive_2"', null, 'Calcá y lanzá:\n<b>levitar</b> sube la caja,\n<b>dispersión</b> vuela plumas.\n¿Llegan a la canasta?'],
    ['"Sign_Archive_3"', null, 'Calcá y lanzá:\n<b>columna</b>, <b>región</b> y\n<b>aplastar</b> sobre la arena'],
    ['"Sign_Archive_4"', null, 'Diez signos poco comunes.\nVarios se entienden\nmejor combinados'],
  ],
  'MapStructures.FireField.cs': [
    ['"Sign_FireField_1"', null, 'Dibujá <b>Fuego</b> en el\ncírculo del piso o en\nun papel y cerralo:\nse enciende'],
    ['"Sign_FireField_2"', null, 'Fuego + <b>columna</b>:\nuna llama dirigida.\nFuego + <b>dispersión</b>:\nbrasas en abanico'],
    ['"Sign_FireField_3"', null, 'El fuego prende pasto\ny madera; el <b>agua</b> lo apaga.\nMás tinta, más fuego.\nHay agua en la entrada'],
  ],
  'MapStructures.WindField.cs': [
    ['"Sign_WindField_1"', null, 'Dibujá <b>Viento</b> en\nel círculo: sopla\nhacia adelante. Mirá\nveletas y mangas'],
    ['"Sign_WindField_2"', null, 'Viento + <b>columna</b>:\nráfaga que empuja.\nViento + <b>levitación</b>:\nsostiene en el aire'],
    ['"Sign_WindField_3"', null, 'Empujá hojas y plumas\ny agitá la ropa tendida'],
  ],
  'MapToys.cs': [['"Sign_Bowling"', null, '1 · Arriba: tierra + <b>orbe</b>,\nuna pelota que los voltee.\n2 · Abajo: un muro\nque la desvíe']],
  'MapTutorialStations.cs': [['"Sign_RuneLesson"', null, 'En el papel, el sello\nsale al cerrar el anillo.\nEn una <b>runa</b> se guarda:\ntirala y sale donde pega']],
  'MapWindGarden.cs': [['"Sign_WindGarden"', null, 'Soplá con <b>Viento</b>\no tirales piedras:\n¡todo se mueve!']],
  'MapLab.cs': [
    ['"Sign_NoDamage"', null, 'Bajala: sin daño\nSubila: con daño'],
    ['SignName, at, dir', null, '1 Elegí un hechizo\n2 Ajustá los controles\n3 Tocá LANZAR\n4 Mirá con los lentes'],
  ],
  'TowerProps.cs': [
    ['"Sign_WindStation"', null, 'Dibujá <b>Viento</b>\nen la pizarra: vuelan\npapeles y banderines'],
    ['"Sign_WaterStation"', null, 'Dibujá <b>Agua</b> en la\npizarra: el chorro mueve\nel barquito.\n<size=80%>El agua borra la tinta</size>'],
  ],
};
for (const [file, list] of Object.entries(outside)) {
  const o = load(M + file);
  for (const [marker, title, hint, raw] of list) {
    const rep = { '-1': raw ? hint : q(hint) };
    if (title) rep['-2'] = q(title);
    setArgs(o, marker, rep);
  }
  save(o);
}

// ---------------------------------------------------------------- zonas de practica (voseo, tildes, cortos)
const zp = load(M + 'CanvasDesigns.Practice.cs');
const zones = [
  ['Orilla este', 'Agua y hielo\nfrente al lago'], ['Muelle norte', 'Un sello\nmueve el agua'], ['Orilla oeste', 'Viento sobre\nel agua'],
  ['Playa del lago', 'Probá el rayo\ncerca del agua'], ['Orilla sur', 'Práctica\ntranquila'], ['Piedras del lago', 'Fuego y vapor:\ncuidado con el pasto'],
  ['Camino al lago', 'Dibujá y lanzá'], ['Mirador', 'Probá glifos\nnuevos'], ['Camino al campo', 'Práctica junto\nal sendero'], ['Entrada del campo', 'Acá empieza\nel campo de práctica'],
];
for (const [title, hint] of zones) {
  const re = new RegExp('(' + q(title).replace(/[.*+?^${}()|[\]\\]/g, '\\$&') + ', )"(?:[^"\\\\]|\\\\.)*"(\\))');
  if (!re.test(zp.s)) throw new Error('zona ' + title);
  zp.s = zp.s.replace(re, (_, a, b) => a + q(hint) + b);
}
save(zp);
console.log('textos reescritos');
