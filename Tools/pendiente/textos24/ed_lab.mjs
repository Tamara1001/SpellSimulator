import fs from 'fs';
const root = process.argv[2] + '/Assets/_Project/';
let file, s;
function open(p) { file = root + p; s = fs.readFileSync(file, 'utf8'); }
function save() { fs.writeFileSync(file, s); console.log('ok', file.slice(root.length)); }
function rep(a, b) { if (!s.includes(a)) throw new Error(file + ' no está: ' + a.slice(0, 90)); if (s.split(a).length > 2) throw new Error('repetido: ' + a.slice(0, 80)); s = s.replace(a, b); }

open('Scripts/Lab/LabHelpStrip.cs');
rep(String.raw`        private string idleText = "Apuntá un control para ver qué hace.";
`, String.raw`        private string idleText = "Apuntá un control para ver qué hace.";
        [SerializeField, Tooltip("textos24: texto sin control apuntado en VR (vacío = el de PC)."), TextArea]
        private string idleTextVr;

        private string idleShown;
`);
rep(String.raw`        /// <summary>Lo llama el generador de escena (Editor) despues de AddComponent.</summary>
        public void Configure(TMP_Text text, Transform scope, string idleText)
        {
            this.text = text;
            this.scope = scope;
            if (!string.IsNullOrEmpty(idleText)) this.idleText = idleText;
        }

        private void Awake()
        {
            if (text == null) text = GetComponent<TMP_Text>();
        }`, String.raw`        /// <summary>
        /// Lo llama el generador de escena (Editor) despues de AddComponent. textos24: <paramref name="idleTextVr"/> es el texto en VR (sin
        /// teclas de PC); los controles entre corchetes salen en rojo (<c>ControlScheme.ToRich</c>).
        /// </summary>
        public void Configure(TMP_Text text, Transform scope, string idleText, string idleTextVr = null)
        {
            this.text = text;
            this.scope = scope;
            if (!string.IsNullOrEmpty(idleText)) this.idleText = idleText;
            this.idleTextVr = idleTextVr;
            if (text != null) text.text = SpellSimulator.UI.ControlScheme.ToRich(this.idleText);
        }

        private void Awake()
        {
            if (text == null) text = GetComponent<TMP_Text>();
            // La plataforma no cambia en la partida: se elige y se colorea una sola vez.
            string idle = SpellSimulator.Player.PlatformDetector.IsVR && !string.IsNullOrEmpty(idleTextVr) ? idleTextVr : idleText;
            idleShown = SpellSimulator.UI.ControlScheme.ToRich(idle);
        }`);
rep(String.raw`            text.SetText(target != null ? HelpFor(target) : idleText);`, String.raw`            text.SetText(target != null ? HelpFor(target) : idleShown);`);
save();

open('Editor/Map/MapLab.V7.cs');
rep(String.raw`            Text(easel, "PadHint", ledge, Quaternion.LookRotation(-EaselNormal, EaselUp), new Vector2(0.62f, 0.035f), 0.19f, TextDark,
                "Dibujá con tu lapicera · PC: Tab = vista completa");`, String.raw`            // textos24: la Tab es de PC; en VR la vista de frente es el clic del stick derecho (DeviceText cambia el texto en el juego).
            var padHint = Text(easel, "PadHint", ledge, Quaternion.LookRotation(-EaselNormal, EaselUp), new Vector2(0.62f, 0.035f), 0.19f, TextDark,
                "Dibujá con tu lapicera · [Tab]: vista completa");
            padHint.gameObject.AddComponent<SpellSimulator.World.DeviceText>().Setup(padHint, "Dibujá con tu lapicera · [Tab]: vista completa",
                "Dibujá con tu lapicera · [Stick der.] clic: de frente", "Dibujá con tu lapicera");`);
rep(String.raw`            Transform s = StandingPanel(bench, material, "LabPanel_Advanced", AdvancedPanelLocal, "Sello avanzado",
                "Tocá las flechas para cambiar un paso. PC: también arrastrá o usá la rueda; doble clic vuelve al valor inicial.");`,
    String.raw`            Transform s = StandingPanel(bench, material, "LabPanel_Advanced", AdvancedPanelLocal, "Sello avanzado",
                "Tocá las flechas para cambiar un paso. También arrastrá o usá la [Rueda]; doble [Clic]: valor inicial.",
                "Tocá las flechas para cambiar un paso.");`);
rep(String.raw`        private static Transform StandingPanel(Transform bench, Material material, string name, Vector3 local, string title, string idle)
        {`, String.raw`        private static Transform StandingPanel(Transform bench, Material material, string name, Vector3 local, string title, string idle, string idleVr = null)
        {`);
rep(String.raw`            strip.Configure(help, panel.transform, idle);`, String.raw`            strip.Configure(help, panel.transform, idle, idleVr);`);
save();
