// ui25-textos: portada y avisos del grimorio por dispositivo (A3, A5); el toque en los botones ya anda (ui25-vr C4).
import fs from 'fs';
const root = process.argv[2] + '/Assets/_Project/';
let file, s;
function open(p) { file = root + p; s = fs.readFileSync(file, 'utf8'); }
function save() { fs.writeFileSync(file, s); console.log('ok', file.slice(root.length)); }
function rep(a, b) { if (!s.includes(a)) throw new Error(file + ' no está: ' + a.slice(0, 100)); if (s.split(a).length > 2) throw new Error('repetido: ' + a.slice(0, 80)); s = s.replace(a, b); }

open('Scripts/Learning/Grimoire.Screens.cs');
rep(String.raw`            Label(Left, 0f, BarY, ContentWidth, 0.024f, $"<color={GrimoireTexts.Faded}><i>T</i> cierra   ·   <i>B</i> a pantalla</color>", SmallSize, TextAlignmentOptions.Center);`,
String.raw`            // ui25-textos (A5): la pista de la portada con los controles del dispositivo en uso (T y B son de PC).
            string coverHint = ControlHintProgress.Text("<i>T</i> cierra   ·   <i>B</i> a pantalla", "<i>Y</i> cierra   ·   «Fijar» lo deja quieto",
                "juntá y separá las palmas: cierra");
            Label(Left, 0f, BarY, ContentWidth, 0.024f, $"<color={GrimoireTexts.Faded}>{coverHint}</color>", SmallSize, TextAlignmentOptions.Center);`);
rep(String.raw`                else DebugTools.DiagnosticBus.OnDiagnosticsUpdated?.Invoke("<b>[Sello]</b> Agarra un sello (E) y volve a apretar el boton.");`,
String.raw`                else DebugTools.DiagnosticBus.OnDiagnosticsUpdated?.Invoke("<b>[Sello]</b> " + ControlHintProgress.Text("Agarrá un sello (E) y volvé a apretar el botón.",
                    "Agarrá un sello (gatillo de abajo) y volvé a apretar el botón.", "Agarrá un sello (cerrá la mano) y volvé a tocar el botón."));`);
save();

open('Scripts/Learning/Grimoire.cs');
rep(String.raw`            Hud.Notify("book", "El grimorio volvio a tu inventario (T)", 3f);`,
String.raw`            Hud.Notify("book", ControlHintProgress.Text("El grimorio volvió a tu inventario (T)", "El grimorio volvió a tu cintura (Y)",
                "El grimorio volvió a tu cintura (juntá y separá las palmas)"), 3f); // ui25-textos (A3)`);
save();
