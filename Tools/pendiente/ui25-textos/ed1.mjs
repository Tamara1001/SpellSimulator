// ui25-textos: tutorial, avisos por dispositivo, chuleta, ayuda de la mano, arranque, laboratorio.
import fs from 'fs';
const root = process.argv[2] + '/Assets/_Project/';
let file, s;
function open(p) { file = root + p; s = fs.readFileSync(file, 'utf8'); }
function save() { fs.writeFileSync(file, s); console.log('ok', file.slice(root.length)); }
function rep(a, b) { if (!s.includes(a)) throw new Error(file + ' no está: ' + a.slice(0, 100)); if (s.split(a).length > 2) throw new Error('repetido: ' + a.slice(0, 80)); s = s.replace(a, b); }

// ---------------------------------------------------------------- helper: texto según el dispositivo
open('Scripts/Player/ControlHintProgress.cs');
rep(String.raw`        /// <summary>Hay algo aprendido (la fila de Ajustes ofrece «Volver a mostrar»).</summary>`,
String.raw`        /// <summary>
        /// ui25-textos: el texto del dispositivo en uso para avisos y pistas (PC, mandos o manos; lo que falta cae al anterior, ver
        /// <see cref="World.DeviceTextMath"/>). Así los avisos de la HUD no muestran teclas de PC en VR ni gatillos con las manos.
        /// </summary>
        public static string Text(string pc, string controllers, string hands = null) =>
            World.DeviceTextMath.For(CurrentDevice, pc, controllers, hands);

        /// <summary>Hay algo aprendido (la fila de Ajustes ofrece «Volver a mostrar»).</summary>`);
save();

// ---------------------------------------------------------------- A1 + B1: carteles del tutorial en VR, también salteando y con manos
open('Scripts/World/TowerTutorial.cs');
rep(String.raw`        public void Skip()
        {
            progress.Skip();`, String.raw`        public void Skip()
        {
            progress.Skip();
            VrTutorialTexts.Apply(); // ui25-textos (A1): salteando el tutorial los carteles de la torre también pasan a VR`);
save();

open('Scripts/World/VrTutorialTexts.cs');
rep(String.raw`            { "Note_Tutorial_Erase", "<b>6 · Borrar</b>\nSacá las dos rayas de más\nGoma: un trazo\n[X] con la pluma: deshacer\nTrapo: todo" },
        };

        private static bool applied;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => applied = false;

        /// <summary>Cambia los textos de los carteles por los de VR. No hace nada en PC ni si ya se aplico.</summary>
        public static void Apply()
        {
            if (applied || !PlatformDetector.IsVR) return;
            applied = true;
            var labels = Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < labels.Length; i++)
            {
                Transform note = labels[i].transform.parent;
                // textos23: solo el texto del cartel («Label» y «LabelBack»); el ícono de iconos23 («Icon») es otro TMP hijo y lo maneja SignIcon.
                if (!labels[i].name.StartsWith("Label", System.StringComparison.Ordinal)) continue;
                if (note != null && Texts.TryGetValue(note.name, out string text)) labels[i].text = SpellSimulator.UI.ControlScheme.ToRich(text);
            }
        }`, String.raw`            { "Note_Tutorial_Erase", "<b>6 · Borrar</b>\nSacá las dos rayas de más\nGoma: un trazo\n[X] con la pluma: deshacer\nTrapo: todo" },
        };

        /// <summary>
        /// ui25-textos (fila 25 de textos24, confirmada por Tamara): los mismos carteles con las manos, con los gestos de la guía
        /// (Docs/GAME_DESIGN.md → «Manos sin mandos»): sin gatillos, stick ni botones. Lo que no está acá usa el texto de mandos.
        /// </summary>
        private static readonly Dictionary<string, string> HandTexts = new Dictionary<string, string>
        {
            { "Note_Tutorial_Skip", "<b>Saltear tutorial</b>\nCerrá la mano en la palanca\nBajala hasta el tope: al Nexo" },
            { "Note_Tutorial_Move", "<b>Caminar</b> · pellizco izq.\nen el aire y arrastrá\n<b>Girar</b> · pulgar arriba der.\ny golpe al costado" },
            { "Note_Tutorial_Crouch", "<b>Agacharse</b>\nPulgar arriba der.\ny golpe hacia abajo" },
            { "Note_Tutorial_Jump", "<b>Saltar</b>\nPulgar arriba der.\ny golpe hacia arriba" },
            { "Note_Tutorial_Practice", "<b>Estaciones 1 a 5</b>\nBrilla la que sigue\nCerrá la mano: agarrar\nAbrila quieta: soltar" },
            { "Note_Tutorial_Grab", "<b>1 · Agarrar y soltar</b>\nCerrá la mano: agarrar\nAbrila quieta: soltar\nDe lejos: apuntá y cerrala" },
            { "Note_Tutorial_Pin", "<b>2 · Que flote en el cubo</b>\nPalma arriba: abrí la mano\nsubiéndola suave\nO «Dejar flotando»\nen el reloj derecho" },
            { "Note_Tutorial_Upright", "<b>3 · Acomodá el lienzo</b>\nPellizcalo con la otra mano\ny arrastrá: alejar o acercar\nAl mínimo vuelve a la mano\nAl fantasma: girá la muñeca\ny abrí la mano, palma arriba" },
            { "Note_Tutorial_Target", "<b>4 · Tirá a la diana</b>\nDesde la alfombra:\ncerrá la mano, envión\ny abrila tirando" },
            { "Note_Tutorial_Pile", "<b>5 · Mové las cajas</b>\nCerrá la mano\nDe lejos: pellizco de la otra\ny arrastrá para acercarlas" },
            { "Note_Tutorial_Refill", "<b>1 · Pluma y tinta</b>\nPellizcá la pluma\nMetela en el tintero\no «Recargar» del reloj der." },
            { "Note_Tutorial_Book", "<b>2 · Cómo es un hechizo</b>\nCerrá la mano\nen el libro: leelo" },
            { "Note_Tutorial_Erase", "<b>6 · Borrar</b>\nSacá las dos rayas de más\nGoma: un trazo\nDeshacer: reloj derecho\nTrapo: todo" },
        };

        /// <summary>Dispositivo con el que se aplicaron los textos (-1: todavía no).</summary>
        private static int appliedDevice = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => appliedDevice = -1;

        /// <summary>Texto de un cartel en VR (con manos o con mandos), o null si ese cartel no cambia. Lógica pura (tests).</summary>
        public static string TextFor(string note, bool hands)
        {
            if (string.IsNullOrEmpty(note)) return null;
            if (hands && HandTexts.TryGetValue(note, out string handText)) return handText;
            return Texts.TryGetValue(note, out string text) ? text : null;
        }

        /// <summary>
        /// Cambia los textos de los carteles por los del dispositivo de VR en uso (mandos o manos). No hace nada en PC ni si ya están
        /// los de ese dispositivo. Lo llaman el tutorial al empezar o saltearse y <see cref="Refresh"/> al cambiar entre mandos y manos.
        /// </summary>
        public static void Apply()
        {
            if (!PlatformDetector.IsVR) return;
            HintDevice device = ControlHintProgress.CurrentDevice;
            if ((int)device == appliedDevice) return;
            appliedDevice = (int)device;
            bool hands = device == HintDevice.Hands;
            var labels = Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < labels.Length; i++)
            {
                Transform note = labels[i].transform.parent;
                // textos23: solo el texto del cartel («Label» y «LabelBack»); el ícono de iconos23 («Icon») es otro TMP hijo y lo maneja SignIcon.
                if (note == null || !labels[i].name.StartsWith("Label", System.StringComparison.Ordinal)) continue;
                string text = TextFor(note.name, hands);
                if (text != null) labels[i].text = SpellSimulator.UI.ControlScheme.ToRich(text);
            }
        }

        /// <summary>ui25-textos: al pasar de mandos a manos (o al revés) se rearman, si ya se habían aplicado (VrHandInput).</summary>
        public static void Refresh()
        {
            if (appliedDevice >= 0) Apply();
        }`);
save();

open('Scripts/Player/VrHandInput.cs');
rep(String.raw`            if (handsOn) Hud.Notify("vrhands", "Manos: apuntá con la mano · pellizco = usar · puño = agarrar · mano izquierda: pellizco y arrastrar = caminar · pulgar arriba y golpe al costado = girar · mirá la palma izquierda = reloj", 10f);`,
String.raw`            // ui25-textos (B4): el reloj se abre girando la muñeca como para mirar la hora (dorso a los ojos); la palma a la cara es el menú.
            if (handsOn) Hud.Notify("vrhands", "Manos: apuntá con la mano · pellizco = usar · puño = agarrar · mano izquierda: pellizco y arrastrar = caminar · pulgar arriba y golpe al costado = girar · girá la muñeca como para mirar la hora = reloj", 10f);
            World.VrTutorialTexts.Refresh(); // ui25-textos (B1): los carteles del tutorial pasan a los gestos (o vuelven a los mandos)`);
save();

// ---------------------------------------------------------------- A2-A4, A9: avisos sin teclas de PC en VR
open('Scripts/World/PhysicalTool.cs');
rep(String.raw`            Hud.Notify("ink", $"Sin tinta ({toolName}): recarga con R junto a un tintero", 0f); // permanente hasta recargar`,
String.raw`            // ui25-textos (A2): el control de recargar del dispositivo en uso.
            Hud.Notify("ink", $"Sin tinta ({toolName}): " + ControlHintProgress.Text("recargá con R junto a un tintero", "recargá con A o mojá la punta en un tintero",
                "mojá la punta en un tintero o tocá «Recargar» en el reloj derecho"), 0f); // permanente hasta recargar`);
// B2: pistas de la herramienta con las manos (la tarjeta «Ayuda» de la mano).
rep(String.raw`        private const string PenHintsCycle =`, String.raw`        // ui25-textos (B2): con las manos, gestos (pellizco, abrir la mano, reloj derecho, marco) en vez de gatillos y botones.
        private const string HandPenHints = "Pellizco o apoyar la punta: dibujar | Abrir la mano: soltar · en la cintura, guarda | Reloj der.: deshacer · recargar"
            + " | Tinta: mojá la punta en un tintero | Marco con los dedos: vista de frente";
        private const string HandEraserHints = "Pellizco o apoyar la goma: borrar | Abrir la mano: soltar · en la cintura, guarda | Reloj der.: deshacer"
            + " | Marco con los dedos: vista de frente";
        private const string HandCleanerHints = "Pellizco: limpiar el lienzo | Abrir la mano: soltar · en la cintura, guarda";
        private const string PenHintsCycle =`);
rep(String.raw`        public string HudHints => PlatformDetector.IsVR ? (kind == ToolKind.Pen ? VrPenHints : kind == ToolKind.Eraser ? VrEraserHints : VrCleanerHints)`,
String.raw`        public string HudHints => PlatformDetector.IsVR && PlatformDetector.HandsActive ? (kind == ToolKind.Pen ? HandPenHints : kind == ToolKind.Eraser ? HandEraserHints : HandCleanerHints)
            : PlatformDetector.IsVR ? (kind == ToolKind.Pen ? VrPenHints : kind == ToolKind.Eraser ? VrEraserHints : VrCleanerHints)`);
save();

open('Scripts/Player/PlayerInteractor.cs');
rep(String.raw`Hud.Notify("inkinfo", "Tintero fijo: apuntalo y apreta R para recargar", 2f);`,
String.raw`Hud.Notify("inkinfo", ControlHintProgress.Text("Tintero fijo: apuntalo y apretá R para recargar",
                    "Tintero fijo: mojá la punta o apuntalo y apretá A", "Tintero fijo: mojá la punta de la pluma o el índice"), 2f); // ui25-textos (A3)`);
rep(String.raw`Hud.Notify("belt", "Cinturon equipado: guarda una clase de tinta por slot (V cambia la activa)", 3f);`,
String.raw`Hud.Notify("belt", ControlHintProgress.Text("Cinturón equipado: guarda una clase de tinta por slot (V cambia la activa)",
                        "Cinturón equipado: guarda una clase de tinta por frasco (A mantenida cambia la activa)",
                        "Cinturón equipado: guarda una clase de tinta por frasco (tocá la tinta en la muñeca para cambiarla)"), 3f); // ui25-textos (A3)`);
rep(String.raw`Hud.Notify("inkinfo", "Guardalo con E para tener sus cartuchos", 2f);`,
String.raw`Hud.Notify("inkinfo", ControlHintProgress.Text("Guardalo con E para tener sus cartuchos", "Agarralo con el gatillo de abajo para tener sus cartuchos",
                        "Cerrá la mano sobre el frasco para tener sus cartuchos"), 2f); // ui25-textos (A3)`);
save();

open('Scripts/Player/PlayerInputReader.cs');
rep(String.raw`crouched ? "Agachado (A o stick abajo: levantarte)" : "De pie");`,
String.raw`crouched ? "Agachado (stick der. arriba o abajo: levantarte)" : "De pie"); // ui25-textos (A4): la A ya no levanta, recarga`);
save();

open('Scripts/World/Stamp.cs');
rep(String.raw`        public string HudHints => string.IsNullOrEmpty(glyph) ? "Vacia: abri un glifo en el grimorio (T) y 'Cargar en el sello' | Q: arrojar" : "Clic: estampar | Q: arrojar";`,
String.raw`        // ui25-textos (A9): «Vacía» no es una tecla (antes salía dibujada como tecla); el grimorio sin la T, que es de PC.
        public string HudHints => string.IsNullOrEmpty(glyph) ? "Sello vacío: cargalo desde un glifo del grimorio | Q: arrojar" : "Clic: estampar | Q: arrojar";`);
rep(String.raw`                Say("El sello esta vacio. Abri el grimorio en un glifo y cargalo (G o Ctrl+Z / A apuntando al libro).");`,
String.raw`                Say(ControlHintProgress.Text("El sello está vacío. Abrí el grimorio (T) en un glifo y apretá «Cargar en el sello».",
                    "El sello está vacío. Abrí el grimorio (Y) en un glifo y apretá «Cargar en el sello».",
                    "El sello está vacío. Abrí el grimorio (juntá y separá las palmas) en un glifo y tocá «Cargar en el sello»."));`);
rep(String.raw`            if (book == null || !book.IsOpen) { Say("Abri el grimorio (T) en un glifo y apreta el boton Cargar en el sello."); return; }
            if (!Aim(out RaycastHit hit, ~0) || !book.Owns(hit.collider)) { Say("Apunta al grimorio para cargar el sello."); return; }`,
String.raw`            if (book == null || !book.IsOpen)
            {
                Say(ControlHintProgress.Text("Abrí el grimorio (T) en un glifo y apretá el botón «Cargar en el sello».",
                    "Abrí el grimorio (Y) en un glifo y apretá el botón «Cargar en el sello».",
                    "Abrí el grimorio (juntá y separá las palmas) en un glifo y tocá el botón «Cargar en el sello»."));
                return;
            }
            if (!Aim(out RaycastHit hit, ~0) || !book.Owns(hit.collider)) { Say("Apuntá al grimorio para cargar el sello."); return; }`);
save();

// ---------------------------------------------------------------- B2: tarjeta «Ayuda» con las manos
open('Scripts/UI/VrHandHelpText.cs');
rep(String.raw`        /// <param name="holdingPageable">Lo agarrado tiene paginas.</param>
        public static List<HudText.Hint> Compose(string mainHints, bool mainIsThisHand, bool mainUsesInk, bool holding,
            bool holdingPageable, List<HudText.Hint> into = null)
        {`, String.raw`        /// <param name="holdingPageable">Lo agarrado tiene paginas.</param>
        /// <param name="hands">ui25-textos (B2): con las manos rastreadas; las filas de lo agarrado explican gestos, no gatillos ni botones.</param>
        public static List<HudText.Hint> Compose(string mainHints, bool mainIsThisHand, bool mainUsesInk, bool holding,
            bool holdingPageable, List<HudText.Hint> into = null, bool hands = false)
        {`);
rep(String.raw`            else if (holding)
            {`, String.raw`            else if (holding && hands)
            {
                into.Add(new HudText.Hint("Abrir la mano", "Quieta: soltar · tirando: lanzar"));
                into.Add(new HudText.Hint("Palma arriba", "Abrila subiendo suave: dejar flotando"));
                if (holdingPageable) into.Add(new HudText.Hint("Pellizco en el borde", "Pasar página"));
            }
            else if (holding)
            {`);
save();

open('Scripts/Player/VrHandHelp.cs');
rep(String.raw`            VrHandHelpText.Compose(hints, mainHere, usesInk, holdHere, holdHere && interactor.HoldsPageable, rows);`,
String.raw`            VrHandHelpText.Compose(hints, mainHere, usesInk, holdHere, holdHere && interactor.HoldsPageable, rows, PlatformDetector.HandsActive);`);
save();

open('Tests/EditMode/VrHandHelpTests.cs');
rep(String.raw`            Assert.AreEqual("Gatillo de arriba", rows[0].Key, "las pistas de la herramienta, desde la primera");
        }`, String.raw`            Assert.AreEqual("Gatillo de arriba", rows[0].Key, "las pistas de la herramienta, desde la primera");
        }

        [Test]
        public void ConLasManos_LoAgarradoSeExplicaConGestos()
        {
            var rows = VrHandHelpText.Compose(null, false, false, true, true, null, true);
            Assert.AreEqual(3, rows.Count);
            foreach (var row in rows)
            {
                StringAssert.DoesNotContain("Gatillo", row.Key + row.Action);
                StringAssert.DoesNotContain("mantenido", row.Key);
            }
            Assert.AreEqual("Abrir la mano", rows[0].Key);
        }`);
save();

// ---------------------------------------------------------------- B3: avisos de arranque, cuando ya se sabe si hay manos
open('Scripts/Player/VrControlsPanel.cs');
rep(String.raw`            Hud.Notify("vrcontrols", "Mantené el clic del stick izq.: controles", 8f);
        }`, String.raw`            // ui25-textos (B3): el aviso sale unos segundos después, cuando ya se sabe si se juega con manos o con mandos.
            startHintAt = Time.unscaledTime + VrStartHints.Delay;
        }

        private float startHintAt = -1f;`);
rep(String.raw`        private void Update()
        {
            if (input == null) return;`, String.raw`        private void Update()
        {
            if (input == null) return;
            if (startHintAt > 0f && Time.unscaledTime >= startHintAt)
            {
                startHintAt = -1f;
                Hud.Notify("vrcontrols", VrStartHints.Controls(PlatformDetector.HandsActive), 8f);
            }`);
save();

open('Scripts/Player/VrUiPanel.cs');
rep(String.raw`            Hud.Notify("vrmenu", "Botón Menú (≡): menú", 6f);
        }`, String.raw`            // ui25-textos (B3): unos segundos después, con el texto de manos o de mandos.
            menuHintAt = Time.unscaledTime + VrStartHints.Delay;
        }

        private float menuHintAt = -1f;`);
rep(String.raw`        private void Update()
        {`, String.raw`        private void Update()
        {
            if (menuHintAt > 0f && Time.unscaledTime >= menuHintAt)
            {
                menuHintAt = -1f;
                Hud.Notify("vrmenu", VrStartHints.Menu(PlatformDetector.HandsActive), 6f);
            }`);
save();

// ---------------------------------------------------------------- B6 + A12: laboratorio
open('Scripts/Lab/LabControl.cs');
rep(String.raw`            helpText = this.label + " | Clic: " + verb + (PlatformDetector.IsVR ? (kind == LabControlKind.Slider ? " (mové la mano por el riel)" : " (girá la muñeca)") + " | Stick: ajuste fino" : " (mouse) | Rueda: un paso");`,
String.raw`            // ui25-textos (B6): en VR el control se nombra por el dispositivo (Gatillo de arriba con mandos, pellizco con las manos) y con
            // las manos no hay stick para el ajuste fino.
            string how = kind == LabControlKind.Slider ? " (mové la mano por el riel)" : " (girá la muñeca)";
            helpText = this.label + " | Clic: " + verb + " (mouse) | Rueda: un paso";
            helpVr = this.label + " | " + SpellSimulator.UI.ControlScheme.TriggerName + ": " + verb + how + " | Stick: ajuste fino";
            helpHands = this.label + " | Pellizco: " + verb + how;`);
rep(String.raw`        public string HelpText => helpText;`, String.raw`        public string HelpText => PlatformDetector.IsVR ? (PlatformDetector.HandsActive ? helpHands : helpVr) : helpText;
        private string helpVr = "", helpHands = "";`);
save();

open('Scripts/Lab/LabHelpStrip.cs');
rep(String.raw`            return Line(env.Label, "Doble clic: valor por defecto · Rueda: un paso.");`,
String.raw`            // ui25-textos (A12): en VR no hay doble clic ni rueda; las flechas ◀ ▶ dan un paso.
            return Line(env.Label, SpellSimulator.Player.PlatformDetector.IsVR ? "Flechas ◀ ▶: un paso." : "Doble clic: valor por defecto · Rueda: un paso.");`);
save();
