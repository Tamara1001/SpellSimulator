import fs from 'fs';
const f = process.argv[2] + '/Assets/_Project/Editor/Map/MapRestocker.cs';
let s = fs.readFileSync(f, 'utf8');
function rep(a, b) { if (!s.includes(a)) throw new Error('no está: ' + a.slice(0, 80)); if (s.split(a).length > 2) throw new Error('repetido: ' + a.slice(0, 80)); s = s.replace(a, b); }

// Paleta: madera clara de los carteles.
rep(String.raw`public Material wood, darkWood, plank, metal, brass, cream, board, cloudA, cloudB, lantern, leather, teal, green, blue;`,
    String.raw`public Material wood, darkWood, plank, metal, brass, cream, board, cloudA, cloudB, lantern, leather, teal, green, blue, signBoard;`);
rep(String.raw`                blue = CanvasFrameMaterials.Solid("ShopClothBlue", new Color(0.24f, 0.4f, 0.7f)),
            };`, String.raw`                blue = CanvasFrameMaterials.Solid("ShopClothBlue", new Color(0.24f, 0.4f, 0.7f)),
                signBoard = CanvasFrameMaterials.Solid("ShopSignBoard", CanvasDesigns.SignBoard),   // textos24: madera clara de los carteles
            };`);

// Notas del fondo de cada puesto: tablero de cartel con ícono.
rep(String.raw`            TMP_Text brushReadout = Text(penShop, "BrushReadout", new Vector3(0f, 1.72f, 0.42f), "Agarrá la que quieras\nse repone sola", 0.065f, new Color(0.95f, 0.9f, 0.7f), null, new Vector2(1.5f, 0.45f));`,
    String.raw`            TMP_Text brushReadout = Note(penShop, "Shop_Note_Pens", "<b>Agarrá la que quieras</b>\nse repone sola");`);
rep(String.raw`            Text(canvasShop, "Note", new Vector3(0f, 1.72f, 0.42f), "Agarrá el que quieras\nse repone solo", 0.065f, new Color(0.95f, 0.9f, 0.7f), null, new Vector2(1.5f, 0.45f));`,
    String.raw`            Note(canvasShop, "Shop_Note_Canvas", "<b>Agarrá el que quieras</b>\nse repone solo");`);
rep(String.raw`            Text(shop, "Note", new Vector3(0f, 1.72f, 0.42f), "Agarrá un frasco\nse guarda como cartucho", 0.065f, new Color(0.95f, 0.9f, 0.7f), null, new Vector2(1.5f, 0.45f));`,
    String.raw`            Note(shop, "Shop_Note_Ink", "<b>Agarrá un frasco</b>\nse guarda como cartucho");`);
rep(String.raw`            Text(shop, "Note", new Vector3(0f, 1.72f, 0.42f), "Se cargan con un glifo\ndesde el grimorio (T)", 0.065f, new Color(0.95f, 0.9f, 0.7f), null, new Vector2(1.5f, 0.45f));`,
    String.raw`            // textos24: la T es de PC; en VR el grimorio cuelga del cinturón (DeviceText cambia el texto en el juego).
            Note(shop, "Shop_Note_Stamps", "<b>Se cargan con un glifo</b>\ndesde el grimorio [T]", "<b>Se cargan con un glifo</b>\ndesde el grimorio del cinturón");`);
rep(String.raw`            Text(shop, "Note", new Vector3(0f, 1.72f, 0.42f), "Dibujale un glifo y golpeala\nse repone sola", 0.065f, new Color(0.95f, 0.9f, 0.7f), null, new Vector2(1.5f, 0.45f));`,
    String.raw`            Note(shop, "Shop_Note_Runes", "<b>Dibujale un glifo y golpeala</b>\nse repone sola");`);

// Título del cartel colgante: cara de madera clara y tinta oscura.
rep(String.raw`            // Nombre sobre el cartel colgante del modelo.
            Text(shop, "SignText", new Vector3(0f, 1.94f, -0.83f), title, 0.095f, p.brass.color, null, new Vector2(1.5f, 0.3f), sign: true);`,
    String.raw`            // Nombre sobre el cartel colgante del modelo (tablero oscuro de 1,5 x 0,3 con marco de latón, cara a z -0,82). textos24: como los
            // demás carteles, tinta oscura sobre una cara de madera clara (antes letras doradas sobre la madera oscura).
            Part(shop, PrimitiveType.Cube, "SignFace", p.signBoard, new Vector3(0f, 1.94f, -0.824f), new Vector3(1.42f, 0.24f, 0.008f));
            Text(shop, "SignText", new Vector3(0f, 1.94f, -0.832f), "<b>" + title + "</b>", 0.095f, CanvasDesigns.SignInk, null, new Vector2(1.34f, 0.2f));`);

// Plaquitas: madera clara y tinta oscura.
rep(String.raw`            Part(shop, PrimitiveType.Cube, name, p.darkWood, local, new Vector3(width, h, 0.012f));
            Text(shop, name + "_Text", local + new Vector3(0f, 0f, -0.012f), text, twoLines ? 0.065f : 0.1f, p.cream.color, null, new Vector2(width, h));
        }`, String.raw`            Part(shop, PrimitiveType.Cube, name, p.signBoard, local, new Vector3(width, h, 0.012f));
            Text(shop, name + "_Text", local + new Vector3(0f, 0f, -0.008f), text, twoLines ? 0.065f : 0.1f, CanvasDesigns.SignInk, null, new Vector2(width - 0.03f, h - 0.02f));
        }

        /// <summary>
        /// textos24: nota del fondo del puesto como un cartel de madera (estándar de CanvasDesigns.Sign): tablero claro contra la pared del
        /// fondo, ícono de <see cref="SignIconMath"/> por el nombre a la izquierda y texto en Lora con los renglones escritos. Si se pasa
        /// <paramref name="vrText"/>, el texto cambia según el dispositivo (<see cref="DeviceText"/>). Devuelve el texto (la tienda de plumas
        /// lo usa para mostrar la pluma elegida).
        /// </summary>
        private static TMP_Text Note(Transform shop, string name, string text, string vrText = null)
        {
            const float w = 1.6f, h = 0.5f, depth = 0.03f, wallFront = 0.46f;
            var b = new LowPolyMesh();
            b.Box(Matrix4x4.identity, new Vector3(w, h, depth), CanvasDesigns.SignBoard);
            Mesh mesh = MapBuilder.SaveMesh(b.Build("Shop_NoteBoard"));
            var board = MapBuilder.Place(name, shop, mesh, litMaterial, shop.TransformPoint(new Vector3(0f, 1.72f, wallFront - depth * 0.5f)), shop.rotation);
            board.isStatic = false;
            const float faceZ = -depth * 0.5f;
            float iconWidth = SignIcons.Add(board, litMaterial, Vector3.zero, w, h, faceZ);
            float textWidth = w - 0.08f - (iconWidth > 0f ? iconWidth - 0.04f : 0f);
            TMP_Text label = Text(board.transform, "Label", new Vector3(iconWidth > 0f ? (iconWidth - 0.04f) * 0.5f : 0f, 0f, faceZ - 0.004f), text, 0.075f,
                CanvasDesigns.SignInk, null, new Vector2(textWidth, h - 0.08f));
            if (!string.IsNullOrEmpty(vrText)) board.AddComponent<DeviceText>().Setup(label, text, vrText);
            return label;
        }`);

// Texto común: Lora, sin cortes automáticos (los saltos van escritos), achica hasta que entre y controles en rojo.
rep(String.raw`        private static TMP_Text Text(Transform parent, string name, Vector3 local, string text, float fontSize, Color color, Quaternion? rotation, Vector2 size, bool sign = false)
        {`, String.raw`        /// <summary>
        /// textos24: todos los textos de los puestos con el formato de los carteles: Lora, renglones escritos (NoWrap) y tamaño automático
        /// hasta <paramref name="fontSize"/> (m de em), con los controles entre corchetes en rojo tinta (<c>ControlScheme.ToRich</c>).
        /// </summary>
        private static TMP_Text Text(Transform parent, string name, Vector3 local, string text, float fontSize, Color color, Quaternion? rotation, Vector2 size)
        {`);
rep(String.raw`            if (sign && SignFont != null) label.font = SignFont; // titulos de cartel en Lora; el resto usa la fuente por defecto (Nunito)
            label.rectTransform.sizeDelta = size;
            label.enableAutoSizing = false;
            label.fontSize = fontSize * 10f;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.alignment = TextAlignmentOptions.Center;
            label.color = color;
            label.text = text;`, String.raw`            if (SignFont != null) label.font = SignFont;
            label.rectTransform.sizeDelta = size;
            label.enableAutoSizing = true;
            label.fontSizeMax = fontSize * 10f;
            label.fontSizeMin = Mathf.Min(0.2f, fontSize * 10f);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.alignment = TextAlignmentOptions.Center;
            label.color = color;
            label.spriteAsset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(InfoIconsBuilder.SpriteAssetPath);
            label.text = SpellSimulator.UI.ControlScheme.ToRich(text);`);

fs.writeFileSync(f, s);
console.log('MapRestocker ok');
