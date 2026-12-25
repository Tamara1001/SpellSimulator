import fs from 'fs';
const root = process.argv[2] + '/Assets/_Project/';
let file, s;
function open(p) { file = root + p; s = fs.readFileSync(file, 'utf8'); }
function save() { fs.writeFileSync(file, s); console.log('ok', file.slice(root.length)); }
function rep(a, b) { if (!s.includes(a)) throw new Error(file + ' no está: ' + a.slice(0, 90)); if (s.split(a).length > 2) throw new Error('repetido: ' + a.slice(0, 80)); s = s.replace(a, b); }

// ---------------------------------------------------------------- juguetes: «Probá» con renglones escritos
open('Scripts/World/Map/TutorialChallenges.cs');
const hints = [
  ['Probá: soplá el puente con <b>Ráfaga</b>. Se hamaca; una roca pesada lo corta.', String.raw`Probá: soplá el puente\ncon <b>Ráfaga</b>: se hamaca\nUna roca pesada lo corta`],
  ['Probá: un <b>Muro de piedra</b> en el camino del tronco. Lo frena o lo desvía.', String.raw`Probá: un <b>Muro de piedra</b>\nen el camino del tronco\nLo frena o lo desvía`],
  ['Probá: prendé la leña con <b>Llama pequeña</b>. El aire caliente sube los farolitos.', String.raw`Probá: prendé la leña\ncon <b>Llama pequeña</b>\nEl aire sube los farolitos`],
  ['Probá: soplá las velas con <b>Ráfaga</b>. El <b>Chorro de agua</b> también los empuja.', String.raw`Probá: soplá las velas\ncon <b>Ráfaga</b> o con\nun <b>Chorro de agua</b>`],
  ['Probá: pasá una caja por el aro con <b>Ráfaga</b>. Cada pasada prende una cuenta.', String.raw`Probá: pasá una caja\npor el aro con <b>Ráfaga</b>\nCada pasada suma una cuenta`],
  ['Probá: soplá las palas con <b>Ráfaga</b>. El molino gira y sube el balde.', String.raw`Probá: soplá las palas\ncon <b>Ráfaga</b>: el molino\ngira y sube el balde`],
];
for (const [a, b] of hints) rep('Hint = "' + a + '"', 'Hint = "' + b + '"');
rep(`        /// <summary>Linea del cartelito de un juguete («Probá: …»), debajo de la plaquita con el sello.</summary>`,
    `        /// <summary>Linea del cartelito de un juguete («Probá: …»), debajo de la plaquita con el sello. textos24: tres renglones cortos escritos (el cartelito no corta solo).</summary>`);
save();

open('Editor/Map/MapTutorialStations.cs');
rep(String.raw`        private static readonly Vector3 HintBoard = new Vector3(0.62f, 0.17f, 0.02f);`,
    String.raw`        private static readonly Vector3 HintBoard = new Vector3(0.62f, 0.24f, 0.02f); // textos24: 0,24 de alto para tres renglones legibles (antes 0,17)`);
rep(String.raw`            label.fontSizeMin = 0.12f;
            label.fontSizeMax = 0.42f;
            label.color = new Color(0.14f, 0.08f, 0.04f);
            label.text = text;
        }`, String.raw`            label.fontSizeMin = 0.12f;
            label.fontSizeMax = 0.42f;
            label.textWrappingMode = TMPro.TextWrappingModes.NoWrap; // textos24: los saltos vienen escritos en el desafío; el tamaño se achica hasta que entren
            label.color = CanvasDesigns.SignInk;
            label.spriteAsset = AssetDatabase.LoadAssetAtPath<TMPro.TMP_SpriteAsset>(InfoIconsPath);
            label.text = SpellSimulator.UI.ControlScheme.ToRich(text);
        }`);
rep(String.raw`        /// <summary>
        /// Cartelito «empujala / soplala» junto a la campana de la torre, si fisica6 ya la colgo (si no, no hace nada). El texto mira al centro.
        /// </summary>`, String.raw`        /// <summary>
        /// Cartelito «empujala / soplala» junto a la campana de la torre, si fisica6 ya la colgo (si no, no hace nada). El texto mira al centro.
        /// textos24: con las medidas, la tinta y el ícono de los carteles de madera (CanvasDesigns.Sign), apoyado en el piso de la torre. En PC
        /// la campana (boca a 2,55 m) no se alcanza con el cuerpo: el texto y el ícono de PC dicen solo Ráfaga; en VR, empujarla con la mano.
        /// </summary>`);
rep(String.raw`            var b = new LowPolyMesh();
            var post = new Color(0.3f, 0.19f, 0.12f);
            b.Box(Matrix4x4.Translate(new Vector3(0f, 0.55f, 0.05f)), new Vector3(0.07f, 1.1f, 0.06f), post);
            b.Box(Matrix4x4.Translate(new Vector3(0f, 1.1f, 0f)), new Vector3(0.6f, 0.3f, 0.04f), new Color(0.72f, 0.57f, 0.38f));
            var go = MapBuilder.Place(BellSignName, tower.transform, MapBuilder.SaveMesh(b.Build(BellSignName)), material, at, Quaternion.LookRotation(-viewer));
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.55f, 0.03f);
            col.size = new Vector3(0.6f, 1.1f, 0.12f);
            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 1.1f, -0.025f);
            var label = labelGo.AddComponent<TMPro.TextMeshPro>();
            var font = FontBuilder.LoadBookFont();
            if (font != null) label.font = font;
            var icons = AssetDatabase.LoadAssetAtPath<TMPro.TMP_SpriteAsset>(InfoIconsPath);
            if (icons != null) label.spriteAsset = icons;
            label.rectTransform.sizeDelta = new Vector2(0.56f, 0.26f);
            label.alignment = TMPro.TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 0.12f;
            label.fontSizeMax = 0.45f;
            label.color = new Color(0.14f, 0.08f, 0.04f);
            label.text = (icons != null ? "<sprite name=\"hand_palm\"> " : "") + "<b>Empujala</b>\n<size=75%>o soplala con <b>Ráfaga</b></size>";
            Undo.RegisterCreatedObjectUndo(go, BellSignName);`, String.raw`            // Mismo tablero que CanvasDesigns.Sign (1 x 0,55 sobre un poste de 1,7 m); Sign no sirve tal cual porque apoya el cartel en el
            // terreno y este va sobre el piso de la torre.
            const float boardW = 1.0f, boardH = 0.55f, boardY = 1.45f;
            var b = new LowPolyMesh();
            b.Box(Matrix4x4.Translate(new Vector3(0f, 0.85f, 0.07f)), new Vector3(0.1f, 1.7f, 0.09f), CanvasDesigns.SignPost);
            b.Box(Matrix4x4.Translate(new Vector3(0f, boardY, 0f)), new Vector3(boardW, boardH, 0.05f), CanvasDesigns.SignBoard);
            var go = MapBuilder.Place(BellSignName, tower.transform, MapBuilder.SaveMesh(b.Build(BellSignName + "_v2")), material, at, Quaternion.LookRotation(-viewer));
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.85f, 0.04f);
            col.size = new Vector3(boardW, 1.7f, 0.18f);
            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, boardY, -0.03f);
            var label = labelGo.AddComponent<TMPro.TextMeshPro>();
            var font = FontBuilder.LoadBookFont();
            if (font != null) label.font = font;
            label.spriteAsset = AssetDatabase.LoadAssetAtPath<TMPro.TMP_SpriteAsset>(InfoIconsPath);
            label.rectTransform.sizeDelta = new Vector2(boardW - 0.05f, boardH - 0.05f);
            label.alignment = TMPro.TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 0.2f;
            label.fontSizeMax = 0.7f;
            label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            label.color = CanvasDesigns.SignInk;
            float iconWidth = SignIcons.Add(go, material, new Vector3(0f, boardY, 0f), boardW, boardH, -0.025f);
            if (iconWidth > 0f)
            {
                label.rectTransform.sizeDelta = new Vector2(boardW - iconWidth - 0.04f, boardH - 0.05f);
                labelGo.transform.localPosition = new Vector3((iconWidth - 0.04f) * 0.5f, boardY, -0.03f);
            }
            go.AddComponent<SpellSimulator.World.DeviceText>().Setup(label, "<b>Soplala</b>\ncon <b>Ráfaga</b>", "<b>Empujala</b>\no soplala con <b>Ráfaga</b>");
            Undo.RegisterCreatedObjectUndo(go, BellSignName);`);
save();

// ---------------------------------------------------------------- carteles en inglés
open('Editor/Map/MapStructures.cs');
rep(String.raw`"Tierra + <b>crush</b> apuntado:`, String.raw`"Tierra + <b>aplastar</b> apuntado:`);
rep(String.raw`Un <b>pull</b> atrae el agua");`, String.raw`<b>Atracción</b> trae el agua");`);
save();

// ---------------------------------------------------------------- palanca y cinturón: «Gatillo de abajo»
open('Scripts/World/PullLever.cs');
rep(String.raw`        private const string VrHelp = "Grip: agarrala y bajala hasta el tope";`,
    String.raw`        // textos24: el botón de agarrar se llama por su posición en el mando (ControlScheme.GripName); con manos, cerrar la mano.
        private const string VrHelp = SpellSimulator.UI.ControlScheme.GripName + ": agarrala y bajala hasta el tope";
        private const string HandsHelp = "Cerrá la mano para agarrarla y bajala hasta el tope";`);
rep(String.raw`        public string HelpText => PlatformDetector.IsVR ? VrHelp : PcHelp;`,
    String.raw`        public string HelpText => PlatformDetector.IsVR ? (PlatformDetector.HandsActive ? HandsHelp : VrHelp) : PcHelp;`);
save();

open('Scripts/Player/VrInventoryBelt.cs');
rep(String.raw`: "Funda vacía: guardá una herramienta tocando el grip junto a la cintura", 2f);`,
    String.raw`: "Funda vacía: guardá una herramienta con el " + SpellSimulator.UI.ControlScheme.GripName.ToLowerInvariant() + " junto a la cintura", 2f); // textos24`);
save();

// ---------------------------------------------------------------- íconos que faltaban
open('Scripts/World/SignIconMath.cs');
rep(String.raw`            Pair("Sign_Struct_SupplyStall", new SignIconSet("dest_shops")),`, String.raw`            Pair("Sign_Struct_SupplyStall", new SignIconSet("dest_shops")),
            // textos24 (auditoría estandares24): cabañas, palanca de daño del laboratorio y cartelito de la campana.
            Pair("Sign_Struct_Cabin_*", new SignIconSet("obj_inkwell")),
            Pair("Sign_NoDamage", new SignIconSet("obj_lever")),
            Pair("Toy_BellSign", new SignIconSet("glyph_wind_directs_air", "hand_palm", "hand_palm")),
            // textos24: notas del fondo de las tiendas del Archivo (MapRestocker.Note).
            Pair("Shop_Note_Pens", new SignIconSet("obj_quill")),
            Pair("Shop_Note_Canvas", new SignIconSet("obj_sheet")),
            Pair("Shop_Note_Ink", new SignIconSet("obj_bottle")),
            Pair("Shop_Note_Stamps", new SignIconSet("obj_stamp")),
            Pair("Shop_Note_Runes", new SignIconSet("obj_rock")),`);
rep(`    /// (MapTutorial.Note y CanvasDesigns.Sign) al armar el cartel`, `    /// (MapTutorial.Note, CanvasDesigns.Sign y, desde textos24, las notas de las tiendas y la campana) al armar el cartel`);
save();

open('Tests/EditMode/SignIconMathTests.cs');
rep(String.raw`            Assert.IsFalse(SignIconMath.TryGet("Sign_NoDamage", out _));`, String.raw`            Assert.IsFalse(SignIconMath.TryGet("Sign_QueNoExiste", out _));`);
rep(String.raw`        [Test]
        public void TodosLosIconosExistenEnElAtlas()`, String.raw`        [Test]
        public void Textos24_CartelesQueNoTenianIcono()
        {
            foreach (string name in new[] { "Sign_Struct_Cabin_1", "Sign_Struct_Cabin_2", "Sign_NoDamage", "Shop_Note_Pens", "Shop_Note_Canvas",
                         "Shop_Note_Ink", "Shop_Note_Stamps", "Shop_Note_Runes" })
                Assert.IsTrue(SignIconMath.TryGet(name, out _), name);
            Assert.IsTrue(SignIconMath.TryGet("Toy_BellSign", out var bell));
            Assert.AreEqual("glyph_wind_directs_air", bell.For(HintDevice.Pc), "en PC la campana no se alcanza: Ráfaga");
            Assert.AreEqual("hand_palm", bell.For(HintDevice.Controllers));
            Assert.AreEqual("hand_palm", bell.For(HintDevice.Hands));
        }

        [Test]
        public void TodosLosIconosExistenEnElAtlas()`);
save();
