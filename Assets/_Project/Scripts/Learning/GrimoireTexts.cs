using TMPro;
using UnityEngine;

namespace SpellSimulator.Learning
{
    /// <summary>Una hoja doble del grimorio: titulo y texto de la pagina izquierda y de la derecha.</summary>
    public readonly struct GrimoireSpread
    {
        public readonly string LeftTitle, LeftBody, RightTitle, RightBody;

        public GrimoireSpread(string leftTitle, string leftBody, string rightTitle, string rightBody)
        {
            LeftTitle = leftTitle;
            LeftBody = leftBody;
            RightTitle = rightTitle;
            RightBody = rightBody;
        }
    }

    /// <summary>
    /// Textos fijos del grimorio (Magia, Sellos, Controles) y el formato comun (titulos con inicial, filas de teclas).
    /// Breves a proposito: se leen en un libro flotando a ~0.8 m.
    /// </summary>
    public static class GrimoireTexts
    {
        /// <summary>Tinta de los textos y colores de acento (rubrica roja, oro viejo).</summary>
        public static readonly Color Ink = new Color(0.23f, 0.13f, 0.07f);
        public const string Rubric = "#7a1f14";
        public const string Faded = "#7a5a3a";

        /// <summary>
        /// Pista de primeras veces al agarrar un cuaderno o abrir el libro en la mano (Player.PageHints, hojear18b) y al acercarse a
        /// un libro de atril en VR. Sin flechas desde libros23: el gesto nuevo es barrer la página. libros24: con mandos la hoja se
        /// agarra con el gatillo de arriba (el de abajo agarra el libro); con las manos, con el pellizco.
        /// </summary>
        public const string PageHintVr = "Gatillo de arriba en el borde y arrastrá, o barré la página";
        public const string PageHintHands = "Pellizcá el borde y arrastrá, o barré la página";
        public const string PageHintPc = "Z / X o flechas: pasá la página";
        /// <summary>[VR] Pistas al pie del libro abierto en la mano (<see cref="Player.VrHeldBook"/>). Solo acá: info-tutoriales las pasa a íconos.</summary>
        public const string BookHintTurn = "Gatillo de arriba en el borde: pasá la hoja";
        public const string BookHintTurnHands = "Pellizcá el borde: pasá la hoja";
        /// <summary>Pie de los libros abiertos en los atriles (libros23): en VR se hojean ahi mismo; en PC se leen en grande con E.</summary>
        public const string LecternHintVr = "Gatillo de arriba: la hoja · de abajo: el libro";
        public const string LecternHintHands = "Pellizco: la hoja · cerrar la mano: el libro";
        public const string LecternHintPc = "E: leerlo en grande";
        public const string BookHintPanel = "A/X: verlo en el panel";
        /// <summary>ui25-textos (B5): con las manos no hay A ni X; se toca el botón del libro.</summary>
        public const string BookHintPanelHands = "tocá «Ver en panel»";
        public const string Gold = "#c9a24a";

        /// <summary>Titulo con inicial grande en rojo y el resto en versalitas.</summary>
        public static string Title(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return $"<cspace=0.04em><color={Rubric}><size=130%>{text.Substring(0, 1)}</size></color><smallcaps>{text.Substring(1)}</smallcaps></cspace>";
        }

        /// <summary>Encabezado chico de seccion dentro de una pagina.</summary>
        public static string Heading(string text) => $"<smallcaps><b><color={Rubric}>{text}</color></b></smallcaps>";

        /// <summary>Fila tecla / descripcion con sangria colgante (la descripcion envuelta queda alineada).</summary>
        public static string Row(string key, string description, int indentPercent = 34) =>
            $"<b><color=#5a2410>{key}</color></b><indent={indentPercent}%>{description}</indent>\n";

        private static string Intro(string text) => $"<i><color={Faded}>{text}</color></i>\n\n";

        // ---------------------------------------------------------------- Magia

        public static readonly GrimoireSpread[] Magic =
        {
            new GrimoireSpread(
                "La magia",
                "Para hacer magia sólo hacen falta dos cosas: <b>tinta de conjuro</b> y saber dibujar <b>sellos</b>. Cualquiera puede aprender.\n\n" +
                "Un sello tiene tres partes: el <b>sigilo</b> al centro, los <b>signos</b> alrededor y el <b>anillo</b> que lo encierra todo.\n\n" +
                "El hechizo se lanza en el momento en que se cierra el anillo.",
                "Tres principios",
                "<b>I.</b> El sigilo elige el elemento: fuego, agua, tierra, viento o luz.\n\n" +
                "<b>II.</b> Los signos le dan forma, tamaño y dirección: columna, levitación, atracción, dispersión...\n\n" +
                "<b>III.</b> La prolijidad importa: un sello torpe o chico es débil o falla.\n\n" +
                $"<i><color={Faded}>Borrar, mojar o romper un sello detiene su magia.</color></i>"),
            new GrimoireSpread(
                "Objetos",
                Row("Pluma", "dibuja con tinta", 30) +
                Row("Pluma gruesa", "trazo ancho, gasta más", 30) +
                Row("Goma", "borra trazo a trazo", 30) +
                Row("Trapo", "limpia toda la hoja", 30) +
                Row("Tintero", "recarga la pluma", 30) +
                Row("Sello", "copia un glifo del libro", 30) +
                "\nPapeles, cuadernos, pizarras y caballetes son superficies para dibujar. Cajas, pesas y piedras se mueven y se arrojan.",
                "Cómo se usan",
                "Una herramienta que tomás queda en tu mano principal y en tu barra: con ella dibujás, borrás o limpiás, y siempre podés deshacer el último trazo.\n\n" +
                "Una hoja, una caja o este libro se toman con la otra mano: las hojas y libretas quedan en la mano y lo grande se arrastra. La hoja se puede dar vuelta y traer delante de la cara para dibujar cómodo.\n\n" +
                $"<i><color={Faded}>Los controles de cada dispositivo están en Pausa → Controles y ayuda.</color></i>"),
            new GrimoireSpread(
                "El dibujo",
                "Dibujá el sigilo grande y centrado. Agregá los signos alrededor, sin tocarlo. Cerrá el anillo de un solo trazo: ahí se lanza.\n\n" +
                "El hechizo sale por la <b>cara con tinta</b> de la hoja: dala vuelta para apuntarlo.\n\n" +
                "Cuanto más grande el anillo, más fuerte el hechizo.",
                "Este libro",
                "Se abre y se cierra con <b>T</b> en PC; en VR, con <b>Y</b>, juntando y separando las palmas o sacándolo de la cintura. Para pasar páginas apuntá a la flecha del libro: <b>clic</b> en PC (o <b>Z / X</b>), gatillo de arriba con mandos, pellizco con las manos; también podés tocarla con el dedo o la punta del mando.\n\n" +
                "En PC, <b>E</b> lo mueve o suelta y <b>B</b> lo fija a la vista. En VR se agarra como cualquier objeto.\n\n" +
                "Cada glifo descubierto queda escrito en <b>Glifos</b>."),
        };

        // ---------------------------------------------------------------- Sellos

        public static readonly GrimoireSpread[] Seals =
        {
            new GrimoireSpread(
                "Sellos",
                "Un sello cerrado se lanza al instante por la cara con tinta. Si el anillo queda <b>abierto</b>, el sello está preparado: brilla y espera a que lo cierres.\n\n" +
                "También se dibuja sobre el piso, la torre y las cajas: el sello se pega ahí y sale hacia afuera. Un cráter, fuego o agua encima lo rompen.",
                "Sellos",
                "Hay sellos en la mesa del campo y en el escritorio. Tomá uno, abrí un glifo en <b>Glifos</b> y apretá <b>Cargar en el sello</b>.\n\n" +
                "Después usalo sobre un papel o el piso para estamparlo (5 usos). Un sigilo sale con el anillo abierto: cerralo con la pluma."),
            new GrimoireSpread(
                "En objetos",
                "Las <b>piedras de impacto</b> y la <b>placa de presión</b> guardan el sello armado: dibujalo cerrado y se lanza con un golpe fuerte o con peso encima.\n\n" +
                "La placa se vuelve a armar sola y aguanta 5 usos.",
                "Sellos partidos",
                "Dibujá cada parte del sello en una <b>mitad de piedra</b> y juntalas lado a lado, con la tinta hacia el mismo lado: los trazos se unen y se lanza.\n\n" +
                $"<i><color={Faded}>Una mitad sola nunca lanza.</color></i>"),
        };

        // ---------------------------------------------------------------- Controles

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

        public static readonly GrimoireSpread[] Controls =
        {
            new GrimoireSpread(
                "Moverse",
                Row("{k:moveup} {k:moveleft} {k:movedown} {k:moveright}", "caminar") +
                Row("{k:run}", "correr (sigue hasta parar)") +
                Row("{k:crouch}", "agacharse / levantarse (un toque)") +
                Row("Ctrl", "agacharse (mantenido)") +
                Row("{k:jump}", "saltar") +
                Row("J", "en red: lista de jugadores") +
                Row("{k:zoom}", "zoom (mantenido)") +
                "\n" + Heading("Menú") + "\n" +
                Row("{k:book}", "abre o cierra el grimorio") +
                Row("{k:bookfocus}", "fija el grimorio a la vista (pantalla completa)") +
                Row("{k:pageprev} / {k:pagenext}", "página anterior / siguiente") +
                Row("Clic en pestaña", "cuaderno: salta a esa hoja") +
                Row("Esc", "pausa: menú, ajustes y controles") +
                Row("{k:debug}", "depuración") +
                Row("Rueda / clic", "sobre un anillo de portal: lo gira") +
                Row("{k:focus}", "vista completa (pared, mapa); mantenida: dibujar en lo sostenido") +
                Row("{k:reset}", "reiniciar el mundo"),
                "Mano principal",
                Intro("La barra 1-2-3: el objeto equipado.") +
                Row("{k:interact}", "agarra herramientas y sellos a la barra") +
                Row("Clic izq.", "usa") +
                Row("Ctrl+Z / G", "deshace") +
                Row("Rueda", "tamaño de la goma") +
                Row("{k:reload}", "recarga tinta") +
                Row("{k:ink}", "cambia la tinta activa (cinturón y 2+ clases)") +
                Row("{k:throw}", "arroja: un toque, cerca; mantenida, carga y va más lejos") +
                "\n" + Heading("Otro jugador, de cerca") + "\n" +
                Row("Clic izq.", "lo empuja") +
                Row("{k:interact}", "le agarra el brazo; otra vez, lo suelta") +
                Row("{k:jump}", "si te agarran, te zafás")),
            new GrimoireSpread(
                "Mano secundaria",
                Intro("Lo agarrado con E se arrastra.") +
                Row("Rueda", "acerca o aleja lo agarrado (una hoja sale de la mano; acercala del todo y vuelve)", 44) +
                Row("Clic der.", "solo gira con el mouse (una hoja en la mano sale a distancia)", 44) +
                Row("Shift + rueda", "inclina", 44) +
                Row("{k:flip}", "da vuelta la hoja (sale de la vista completa)", 44) +
                Row("{k:focus} mantenida", "la hoja viene a dibujar (al soltar vuelve)", 44) +
                Row("{k:interact} (toque)", "lo suelta", 44) +
                Row("{k:interact} mantenida / rueda", "lo deja flotando", 44) +
                Row("{k:throw}", "arroja: un toque, cerca; mantenida, carga y va más lejos", 44),
                "Realidad virtual",
                // controles21: el agarre (gatillo de abajo, dedo mayor) agarra; el gatillo (índice) usa y aprieta botones.
                Row("Gatillo de abajo", "dedo mayor: agarrá todo (mundo, cintura, frascos, libros, palancas)", 44) +
                Row("De cerca", "con la mano al lado queda pegado; otro toque del gatillo de abajo lo suelta", 44) +
                Row("Otro jugador", "mano rápida: lo empujás; gatillo de abajo en su brazo: lo agarrás; saltar zafa", 44) +
                Row("De lejos", "con el rayo, mantené el gatillo de abajo; al soltarlo lo arrojás", 44) +
                Row("Herramienta", "queda en la mano; otro toque del gatillo de abajo la suelta (en la cintura, a su funda)", 44) +
                Row("Gatillo de arriba", "índice: dibujá o borrá a distancia y apretá botones", 44) +
                Row("Dibujar", "de cerca alcanza con apoyar la punta", 44) +
                Row("Anillo", "gatillo de abajo y arrastrá: gira el portal", 44) +
                Row("Cintura", "gatillo de abajo: saca; frasco: mojá la pluma", 44) +
                Row("Muñeca", "como mirar la hora: izq. objetos, der. acciones", 44) +
                Row("Libro", "en el atril ya está abierto; gatillo de abajo: lo agarrás y se abre en la mano", 44) +
                // hojear18 + libros23 + libros24: el gatillo de arriba agarra la hoja (el de abajo, el libro) o se barre la pagina sin agarrar.
                Row("Hojear", "gatillo de arriba en el borde y arrastrá, o barré la página con la mano; stick a los lados también", 44) +
                Row("Pestañas", "del cuaderno: tocá una o apuntá + gatillo de arriba: salta a esa hoja", 44) +
                Row("A", "recarga (mantener: cambia la tinta)", 44) +
                Row("Deshacer", "X; si la mano principal es la izquierda, un toque de B", 44) +
                Row("B mantenido", "0,4 s: deja flotando lo que tenés", 44) +
                Row("Stick der.", "girá, agachate o saltá; arrastrando o con una hoja en la mano: acercá o alejá", 44) +
                Row("Clic stick izq.", "toque en marcha: corré; mantené: controles", 44) +
                Row("Clic stick der.", "vista de frente del lienzo", 44) +
                Row("Y / Menú", "Y: grimorio (mantener: reinicia); Menú: pausa", 44) +
                // ui25-textos (B7): el juego único de gestos con las manos, compartido con la pausa (Controles y ayuda).
                "\n" + Hands),
            // tanda gamepad21: el mando completo, coherente con PC (Docs/GAME_DESIGN.md → «Mando»; PlayerInputReader.Gamepad).
            new GrimoireSpread(
                "Mando",
                Row("Stick izq.", "caminar; clic: correr", 44) +
                Row("Stick der.", "mirar; clic: agacharse", 44) +
                Row("A", "saltar", 44) +
                Row("RT", "agarrar (E)", 44) +
                Row("LT", "usar (clic izq.)", 44) +
                Row("B", "deshacer; mantenido + stick der.: gira lo sostenido", 44) +
                Row("X", "recargar; mantenida: cambia la tinta", 44) +
                Row("Y", "grimorio", 44) +
                Row("LB", "arrojar (mantenido: carga, más lejos)", 44) +
                Row("RB", "dar vuelta la hoja; mantenido: zoom", 44),
                "Mando: menú y vista",
                Row("Cruceta ▲▼", "acercar o alejar lo sostenido; tamaño de la goma", 44) +
                Row("Cruceta ◀▶", "páginas; sin páginas a mano: objeto anterior / siguiente", 44) +
                Row("Select", "vista completa; con el grimorio abierto: lo fija", 44) +
                Row("Select mantenido", "1,5 s: reiniciar el mundo", 44) +
                Row("Start", "pausa; en el menú, volver", 44) +
                Row("En red", "jugadores y código: grimorio, «Jugadores»", 44)),
        };

        /// <summary>Texto de la pagina izquierda del indice de glifos.</summary>
        public static string GlyphIntro(int known, int total, int sigils, int signs) =>
            "Los glifos son los dibujos que forman un sello. Los <b>sigilos</b> van al centro y eligen el elemento; los <b>signos</b> van alrededor y le dan forma y rumbo.\n\n" +
            "Se aprenden leyendo los libros de la biblioteca o dibujando bien uno nuevo.\n\n" +
            $"<i><color={Faded}>Conocés {known} de {total}: {sigils} sigilos y {signs} signos.</color></i>";

        // ---------------------------------------------------------------- Hechizos

        /// <summary>Texto de la pagina izquierda de la lista de hechizos.</summary>
        public static string SpellIntro(int known, int total) =>
            "Hechizos listos para hacer. Cada página muestra el <b>sello completo</b> dibujándose: sigilo al centro, signos sobre el anillo y el <b>círculo casi cerrado</b>.\n\n" +
            "Copialo en el papel y cerrá el anillo a mano para lanzarlo. Los básicos ya los sabés; los demás los enseñan los <b>libros de hechizos</b> de la biblioteca.\n\n" +
            $"<i><color={Faded}>Conocés {known} de {total}.</color></i>";

        /// <summary>Pagina izquierda de Portales.</summary>
        public static string PortalsIntro(int known, int total) =>
            "Cada portal tiene una <b>identidad</b>: un sigilo y dos signos. Para viajar a uno, girá los <b>anillos</b> de otro portal hasta que su identidad quede arriba, bajo la aguja dorada: se abren los dos por 30 segundos.\n\n" +
            "Los <b>libros de caminos</b> de la biblioteca anotan acá los destinos que explican. Es solo una guía: nada te impide probar otras combinaciones.\n\n" +
            $"<i><color={Faded}>Anotados {known} de {total}.</color></i>";

        public const string NoPortals = "Aún no anotaste ningún camino.\n\nBuscá los libros de caminos: uno en la torre de vigía y otro en el círculo de piedra.";

        /// <summary>Una entrada de portal: nombre y su identidad (nombres de glifos).</summary>
        public static string PortalEntry(string name, string sigil, string signs) =>
            $"<b>{name}</b>\n<color={Faded}>{sigil}  +  {signs}</color>";

        /// <summary>Rumor de un hechizo aun no descubierto (su pista ya empieza con «Se dice que...»), o "" si no hay.</summary>
        public static string Rumor(string hint) =>
            string.IsNullOrWhiteSpace(hint) ? "" : "\n\n<i><color=" + Gold + ">" + hint.Trim() + "</color></i>";

        public const string NoSpells = "Aún no conocés ningún hechizo.\n\nBuscá los libros de hechizos en la biblioteca.";

        /// <summary>Pagina derecha de un hechizo: ficha, descripcion y como hacerlo.</summary>
        public static string SpellPage(SpellDef spell) =>
            (spell.Origin == SpellLibrary.PlayerOrigin
                ? $"<i><color={Faded}>{spell.ElementName} · hechizo propio</color></i>\n\n"
                : $"<i><color={Faded}>{spell.ElementName} · dificultad {spell.Difficulty} de 3</color></i>\n\n") +
            $"{spell.Description}\n\n{Heading("Cómo hacerlo")}\n{spell.HowTo}";

        // ---------------------------------------------------------------- creacion de textos

        /// <summary>Crea un texto 3D (TextMeshPro) hijo de parent. Solo en la construccion del libro.</summary>
        public static TextMeshPro MakeText(string name, Transform parent, Vector2 size, float fontSize, TextAlignmentOptions alignment, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshPro>();
            if (SpellSimulator.UI.UiFonts.Book != null) t.font = SpellSimulator.UI.UiFonts.Book; // el grimorio es un libro: Lora
            t.rectTransform.sizeDelta = size;
            t.fontSize = fontSize;
            t.alignment = alignment;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Truncate;
            t.color = color;
            t.lineSpacing = 8f;
            t.paragraphSpacing = 0f;
            return t;
        }
    }
}
