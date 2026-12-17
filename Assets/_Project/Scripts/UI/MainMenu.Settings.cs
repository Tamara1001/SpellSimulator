using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using SpellSimulator.Core;
using SpellSimulator.Learning;
using SpellSimulator.Player;
using SpellSimulator.Rendering;

namespace SpellSimulator.UI
{
    /// <summary>
    /// Rework del grimorio E2 (plan v2, aprobado por Tamara el 2026-12-07): lo que era «Opciones», «Pausa» y «Controles» del grimorio
    /// vive ahora en el menu principal. Boton «Ajustes» (hoja con Juego, Control, Video, VR y Sonido), «Información» pasa a
    /// «Controles y ayuda» (hoja con los controles de PC y de VR) y Esc en el juego abre este menu como pausa («Volver al juego»).
    /// Las hojas se arman por codigo una sola vez (Bind) como libros abiertos (MainMenu.Book), con las clases de MainMenu.uss y su propia hoja de estilo
    /// (Resources/UI/MainMenuSettings.uss). Los botones se registran con <see cref="On"/>, asi el puntero de VR (VrUiPress) los aprieta.
    /// Teclado / cruceta: arriba y abajo eligen, izquierda y derecha cambian el valor, Enter aprieta, Esc vuelve.
    /// </summary>
    public partial class MainMenu
    {
        private const string SandboxText = "Modo Sandbox", ResumeText = "Volver al juego";
        private const string HelpText = "Controles y ayuda", SettingsText = "Ajustes";
        private const float SheetFadeMs = 250f;

        private Button settingsButton;
        private Label sandboxLabel;
        private VisualElement settingsPanel, helpPanel;
        private bool paused;

        // Navegacion de la hoja abierta: botones en orden y, para los que tienen valor, que hace izquierda/derecha.
        private readonly List<Button> settingsOrder = new List<Button>(24);
        private readonly List<Button> helpOrder = new List<Button>(4);
        private readonly Dictionary<Button, Action<int>> sheetSteps = new Dictionary<Button, Action<int>>(16);
        private readonly List<Action> settingsRefresh = new List<Action>(16);

        // Confirmaciones de dos toques (PauseMenuMath): reiniciar el mundo y olvidar lo aprendido.
        private float resetArmedAt = PauseMenuMath.Disarmed, forgetArmedAt = PauseMenuMath.Disarmed;
        private Button resetButton, forgetButton;

        // Volver al inicio del tutorial (menus28): deshabilitado en una sala multijugador, con la explicación en su nota.
        private Button tutorialRestartButton;
        private Label tutorialRestartNote;

        // Páginas de Ajustes con desplazamiento (menus28): sin esto las filas se encogían y los textos se tapaban entre sí.
        private ScrollView settingsLeftScroll;

        // Pagina derecha de Ajustes: pestañas Control y Video (con todos los ajustes de video no entraban las dos secciones).
        private Button settingsControlTab, settingsVideoTab, settingsKeysTab;
        private VisualElement settingsControlBox, settingsVideoBox, settingsKeysBox;
        // Pestañas en orden (Control, Teclas [solo PC], Rendimiento) y sus páginas; para izquierda / derecha del teclado.
        private readonly List<Button> settingsTabs = new List<Button>(3);
        private readonly List<VisualElement> settingsBoxes = new List<VisualElement>(3);
        private string rebindingId;

        // Rendimiento (rendimiento26): preset con confirmación, grupos (plegables, o páginas en el visor) y filas por plataforma.
        private Button presetValueButton;
        private float presetArmedAt = PauseMenuMath.Disarmed;
        private bool videoPages;
        private int openGroup;
        private readonly Button[] groupHeaders = new Button[GraphicsOptions.GroupCount];
        private readonly VisualElement[] groupBodies = new VisualElement[GraphicsOptions.GroupCount];
        private readonly List<VisualElement> videoRows = new List<VisualElement>(20);
        private readonly List<GraphicsSetting> videoRowSettings = new List<GraphicsSetting>(20);

        // Controles y ayuda.
        private ControlDevice helpDevice;
        private Button helpPcTab, helpVrTab, helpPadTab;
        private Label helpLeft, helpRight;
        private ScrollView helpScroll, helpScrollRight;

        /// <summary>¿El menu se abrio desde el juego como pausa? (el boton principal dice «Volver al juego»).</summary>
        public bool IsPause => paused && state != State.Playing;

        /// <summary>¿Esta abierta la hoja de Ajustes? (harness)</summary>
        public bool SettingsOpen => state == State.Settings;

        /// <summary>¿Esta abierta la hoja de Controles y ayuda? (harness)</summary>
        public bool HelpOpen => state == State.Help;

        // ---------------------------------------------------------------- armado (una vez, desde Bind)

        private void BindSettings()
        {
            StyleSheet sheet = Resources.Load<StyleSheet>("UI/MainMenuSettings");
            if (sheet != null) menu.styleSheets.Add(sheet);
            else Debug.LogWarning("[Menu] Falta Resources/UI/MainMenuSettings.uss: Ajustes se ve sin estilo propio.");

            sandboxLabel = sandbox != null ? sandbox.Q<Label>(className: "mm-label") : null;

            // «Información» pasa a «Controles y ayuda» (Tamara, pregunta A).
            if (info != null)
            {
                Label infoLabel = info.Q<Label>(className: "mm-label");
                if (infoLabel != null) infoLabel.text = HelpText;
                info.clicked -= OpenInfo;
                actions.Remove(info);
                On(info, OpenHelp);
            }

            // Boton «Ajustes», con la misma forma que los otros, antes de «Créditos».
            settingsButton = MakeColumnButton("settings", SettingsText);
            VisualElement buttons = credits != null ? credits.parent : null;
            if (buttons != null)
            {
                buttons.Insert(buttons.IndexOf(credits), settingsButton);
                int at = order.IndexOf(credits);
                order.Insert(at < 0 ? order.Count : at, settingsButton);
            }
            On(settingsButton, OpenSettings);
            settingsButton.RegisterCallback<PointerEnterEvent>(_ => { if (state == State.Menu) settingsButton.Focus(); });
            settingsButton.RegisterCallback<PointerLeaveEvent>(_ => { if (menu.focusController?.focusedElement == settingsButton) settingsButton.Blur(); });

            BuildSettingsSheet();
            BuildHelpSheet();
        }

        private static Button MakeColumnButton(string name, string text)
        {
            var b = new Button { name = name };
            b.AddToClassList("mm-button");
            var gem = new VisualElement { pickingMode = PickingMode.Ignore };
            gem.AddToClassList("mm-gem");
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            box.AddToClassList("mm-button-text");
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("mm-label");
            box.Add(label);
            b.Add(gem);
            b.Add(box);
            return b;
        }

        private Button SheetButton(string text, string extraClass, Action action, List<Button> navOrder)
        {
            var b = new Button { text = text };
            b.AddToClassList("mm-back");
            if (extraClass != null) b.AddToClassList(extraClass);
            On(b, action);
            b.RegisterCallback<PointerEnterEvent>(_ => b.Focus());
            b.RegisterCallback<PointerLeaveEvent>(_ => { if (menu.focusController?.focusedElement == b) b.Blur(); });
            navOrder?.Add(b);
            return b;
        }

        /// <summary>
        /// Contenido desplazable de una página de Ajustes (menus28). Al enfocar un botón (teclado, cruceta o el stick del visor) se lo
        /// trae a la vista, así en VR se llega a todo sin arrastrar.
        /// </summary>
        private static ScrollView SheetScroll(VisualElement page)
        {
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("ms-scroll");
            scroll.AddToClassList("ms-sheet-scroll");
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Auto;
            scroll.RegisterCallback<FocusInEvent>(e => ScrollIntoView(scroll, e.target as VisualElement));
            page.Add(scroll);
            return scroll;
        }

        /// <summary>Trae <paramref name="target"/> a la vista de <paramref name="scroll"/>, solo si ya hay layout (la hoja recién mostrada aún no lo tiene).</summary>
        private static void ScrollIntoView(ScrollView scroll, VisualElement target)
        {
            if (scroll == null || target == null || target == scroll) return;
            float h = scroll.contentViewport.layout.height;
            if (float.IsNaN(h) || h <= 0f || float.IsNaN(target.layout.height)) return;
            if (!scroll.contentContainer.Contains(target)) return;
            scroll.ScrollTo(target);
        }

        private static void Heading(VisualElement parent, string text)
        {
            var h = new Label(text.ToUpperInvariant());
            h.AddToClassList("ms-heading");
            parent.Add(h);
        }

        private static void Note(VisualElement parent, string text)
        {
            var n = new Label(text);
            n.AddToClassList("ms-note");
            parent.Add(n);
        }

        /// <summary>
        /// Fila «nombre ... [valor]»: tocar el valor lo cambia (+1); con <paramref name="stepper"/> suma botones − y +.
        /// Izquierda / derecha del teclado o la cruceta tambien lo cambian.
        /// </summary>
        private void ValueRow(VisualElement parent, string name, Func<string> value, Action<int> change, bool stepper)
        {
            var row = new VisualElement();
            row.AddToClassList("ms-row");
            var label = new Label(name);
            label.AddToClassList("ms-row-name");
            row.Add(label);
            var box = new VisualElement();
            box.AddToClassList("ms-value-box");

            Button valueButton = null;
            void Apply(int dir)
            {
                change(dir);
                valueButton.text = value();
            }
            if (stepper)
            {
                Button minus = SheetButton("−", "ms-step", () => Apply(-1), null);
                box.Add(minus);
            }
            valueButton = SheetButton(value(), "ms-value", () => Apply(1), settingsOrder);
            box.Add(valueButton);
            if (stepper)
            {
                Button plus = SheetButton("+", "ms-step", () => Apply(1), null);
                box.Add(plus);
            }
            sheetSteps[valueButton] = Apply;
            settingsRefresh.Add(() => valueButton.text = value());
            row.Add(box);
            parent.Add(row);
        }

        private void BuildSettingsSheet()
        {
            // Libro abierto: a la izquierda Juego y Sonido, a la derecha Control y Video.
            settingsPanel = MakeBook("settings-panel", "mm-book--settings", CloseSettings,
                out VisualElement left, out VisualElement right, out VisualElement footer);

            // Juego: el mundo y el progreso (antes, Opciones del grimorio).
            PageHead(left, "Ajustes", "Juego");
            // menus28: el contenido de la página va en un ScrollView (el encabezado queda fijo). Antes las filas, que no entraban,
            // se encogían (flex-shrink) y «Reiniciar el mundo» tapaba «Juego».
            settingsLeftScroll = SheetScroll(left);
            left = settingsLeftScroll;
            resetButton = SheetButton(PauseMenuMath.ResetLabel(false), "ms-action", PressResetWorld, settingsOrder);
            left.Add(resetButton);
            Note(left, "Todo vuelve a su lugar.");
            forgetButton = SheetButton(ForgetLabel(false), "ms-action", PressForget, settingsOrder);
            left.Add(forgetButton);
            Note(left, "El grimorio vuelve al inicio: solo lo que sabías al empezar.");
            // menus28: el mismo camino que «Hacer el tutorial» (TutorialRestart.Restart); en una sala no se puede.
            tutorialRestartButton = SheetButton("Volver al inicio del tutorial", "ms-action", PressTutorialRestart, settingsOrder);
            left.Add(tutorialRestartButton);
            Note(left, "");
            tutorialRestartNote = (Label)left[left.childCount - 1];
            settingsRefresh.Add(RefreshTutorialRestart);
            ValueRow(left, "Lo roto se rehace solo", () => World.Regrowth.On ? "Sí (2 min)" : "No", _ => World.Regrowth.Toggle(), false);
            // destruible22: en una sala ajena muestra lo que decidio el anfitrion y no cambia (Toggle devuelve false).
            ValueRow(left, "Mundo destruible", () => Core.DestructibleWorld.Label(Core.DestructibleWorld.On, Core.DestructibleWorld.FromHost),
                _ => Core.DestructibleWorld.Toggle(), false);
            // optim27b: «Mundo vivo» de las salas propias; en una sala ajena, lo del anfitrión y no cambia (Toggle devuelve false).
            ValueRow(left, "Mundo vivo", Core.RoomRules.CurrentLabel, _ => Core.RoomRules.ToggleLivingWorld(), false);
            ValueRow(left, "Mano principal", () => PlayerSettings.MainHandRight ? "Derecha" : "Izquierda",
                _ => PlayerSettings.MainHandRight = !PlayerSettings.MainHandRight, false);
            ValueRow(left, "Ayudas de controles", () => ControlHintProgress.AnyLearned ? "Volver a mostrar" : "Se muestran",
                _ => ControlHintProgress.ResetAll(), false);

            // Sonido pasa a esta columna para dejarle lugar a Video.
            Heading(left, "Sonido");
            ValueRow(left, "General", () => GrimoireOptions.Percent(GrimoireOptions.MasterVolume),
                dir => GrimoireOptions.MasterVolume = GrimoireOptions.StepVolume(GrimoireOptions.MasterVolume, dir), true);
            ValueRow(left, "Música", () => GrimoireOptions.Percent(GrimoireOptions.MusicVolume),
                dir => GrimoireOptions.MusicVolume = GrimoireOptions.StepVolume(GrimoireOptions.MusicVolume, dir), true);
            ValueRow(left, "Efectos", () => GrimoireOptions.Percent(GrimoireOptions.EffectsVolume),
                dir => GrimoireOptions.EffectsVolume = GrimoireOptions.StepVolume(GrimoireOptions.EffectsVolume, dir), true);

            // Control y video, en pestañas.
            var head = new VisualElement();
            head.AddToClassList("mm-page-head");
            var kicker = new Label("AJUSTES");
            kicker.AddToClassList("mm-page-kicker");
            head.Add(kicker);
            var tabs = new VisualElement();
            tabs.AddToClassList("ms-tabs");
            settingsControlTab = SheetButton("Control", "ms-tab", () => ShowSettingsTab(settingsControlBox), settingsOrder);
            settingsVideoTab = SheetButton("Rendimiento", "ms-tab", () => ShowSettingsTab(settingsVideoBox), settingsOrder);
            tabs.Add(settingsControlTab);
            // Teclas (reasignar las de PC): no existe en el visor.
            if (!PlatformDetector.IsVR)
            {
                settingsKeysTab = SheetButton("Teclas", "ms-tab", () => ShowSettingsTab(settingsKeysBox), settingsOrder);
                tabs.Add(settingsKeysTab);
            }
            tabs.Add(settingsVideoTab);
            head.Add(tabs);
            var rule = new VisualElement { pickingMode = PickingMode.Ignore };
            rule.AddToClassList("mm-page-rule");
            head.Add(rule);
            right.Add(head);
            // menus28: cada pestaña desplaza su contenido (Rendimiento con un grupo abierto no entraba y las filas se tapaban).
            settingsControlBox = SheetScroll(right);
            settingsControlBox.AddToClassList("ms-tab-body");
            settingsVideoBox = SheetScroll(right);
            settingsVideoBox.AddToClassList("ms-tab-body");
            settingsTabs.Add(settingsControlTab);
            settingsBoxes.Add(settingsControlBox);
            if (settingsKeysTab != null)
            {
                settingsKeysBox = SheetScroll(right);
                settingsKeysBox.AddToClassList("ms-tab-body");
                settingsTabs.Add(settingsKeysTab);
                settingsBoxes.Add(settingsKeysBox);
                BuildKeysTab(settingsKeysBox);
            }
            settingsTabs.Add(settingsVideoTab);
            settingsBoxes.Add(settingsVideoBox);

            VisualElement control = settingsControlBox;
            // ui25-vr C6: en VR no hay mouse; la misma opción da la velocidad del giro suave (PlayerLook), con nombre propio.
            ValueRow(control, PlatformDetector.IsVR ? "Velocidad de giro suave" : "Sensibilidad", () => GrimoireOptions.Multiplier(PlayerSettings.LookSensitivity),
                dir => PlayerSettings.LookSensitivity = GrimoireOptions.StepSensitivity(PlayerSettings.LookSensitivity, dir), true);
            if (PlatformDetector.IsVR)
                ValueRow(control, "Giro", () => PlayerSettings.VrSmoothTurn ? "Suave" : "A saltos",
                    _ => PlayerSettings.VrSmoothTurn = !PlayerSettings.VrSmoothTurn, false);
            else
                ValueRow(control, "Invertir vertical", () => PlayerSettings.InvertY ? "Sí" : "No",
                    _ => PlayerSettings.InvertY = !PlayerSettings.InvertY, false);
            if (PlatformDetector.IsVR)
                ValueRow(control, "Libros de la biblioteca", () => PlayerSettings.VrBooksInHand ? "En la mano" : "En panel",
                    _ => PlayerSettings.VrBooksInHand = !PlayerSettings.VrBooksInHand, false);
            // Cinturón (cinturon21): De pie / Sentada / A medida (esta última aparece después de usar «Cinturón aquí» en la muñeca).
            if (PlatformDetector.IsVR)
                ValueRow(control, "Cinturón", () => PlayerSettings.VrBeltPostureLabel(PlayerSettings.VrBeltPosture),
                    _ => PlayerSettings.VrBeltPosture = PlayerSettings.NextVrBeltPosture(PlayerSettings.VrBeltPosture, PlayerSettings.HasVrBeltCustom), false);

            // Rendimiento (rendimiento26, aprobado por Tamara el 2026-12-09): arriba el preset (Bajo / Medio / Alto, y Ultra en PC); si se
            // toca una fila suelta dice «Personalizado» y volver al preset pide un segundo toque. Abajo, cinco grupos con el costo de cada
            // fila (● poco … ●●● mucho): en PC y el navegador se pliegan (uno abierto a la vez); en el visor son pestañas, una página por
            // grupo, para no tener que desplazar con el puntero. Las filas que la plataforma no usa no aparecen. Cada plataforma (PC,
            // navegador, visor) tiene su tabla: la nota dice cuál se está editando.
            VisualElement video = settingsVideoBox;
            var platformNote = new Label();
            platformNote.AddToClassList("ms-note");
            video.Add(platformNote);
            settingsRefresh.Add(() => platformNote.text =
                $"Valores para {GraphicsOptions.PlatformName(GraphicsQuality.Platform)}. ● cuesta poco, ●●● cuesta mucho: bajá primero lo más caro.");
            ValueRow(video, "Preset", PresetValueText, StepPreset, true);
            presetValueButton = video[video.childCount - 1].Q<Button>(className: "ms-value");
            // Campo de vision (tanda menu19): solo PC; en VR lo fija el visor. De 60 a 100 de a 5, se guarda (PlayerSettings) y
            // PlayerLook lo aplica a la camara en vivo (tambien a la del menu).
            if (!PlatformDetector.IsVR)
                ValueRow(video, "Campo de visión", () => PlayerSettings.FieldOfView.ToString("0") + "°",
                    dir => PlayerSettings.FieldOfView = PlayerSettings.StepFov(PlayerSettings.FieldOfView, dir), true);

            videoPages = PlatformDetector.IsVR;
            if (videoPages)
            {
                // Visor: las pestañas de los grupos, todas arriba (y primero en el orden del teclado / la cruceta).
                var groupTabs = new VisualElement();
                groupTabs.AddToClassList("ms-tabs");
                groupTabs.AddToClassList("ms-group-tabs");
                video.Add(groupTabs);
                for (int g = 0; g < GraphicsOptions.GroupCount; g++)
                {
                    int gi = g;
                    groupHeaders[g] = SheetButton(GraphicsOptions.GroupName((GraphicsGroup)g), "ms-tab", () => ToggleGroup(gi), settingsOrder);
                    groupHeaders[g].AddToClassList("ms-group-tab");
                    sheetSteps[groupHeaders[g]] = dir => StepGroupPage(dir);
                    groupTabs.Add(groupHeaders[g]);
                }
            }
            for (int g = 0; g < GraphicsOptions.GroupCount; g++)
            {
                var group = (GraphicsGroup)g;
                int gi = g;
                if (!videoPages)
                {
                    // PC y navegador: título plegable; izquierda / derecha lo cierran o lo abren.
                    groupHeaders[g] = SheetButton(GraphicsOptions.GroupName(group), "ms-group", () => ToggleGroup(gi), settingsOrder);
                    sheetSteps[groupHeaders[g]] = dir => ShowGroup(dir > 0 ? gi : (openGroup == gi ? -1 : openGroup));
                    video.Add(groupHeaders[g]);
                }
                groupBodies[g] = new VisualElement();
                groupBodies[g].AddToClassList("ms-group-body");
                video.Add(groupBodies[g]);
                IReadOnlyList<GraphicsSetting> rows = GraphicsOptions.Rows(group);
                for (int r = 0; r < rows.Count; r++) VideoRow(groupBodies[g], rows[r]);
            }
            settingsRefresh.Add(RefreshVideoLayout);
            ShowGroup(0);
            ShowSettingsTab(settingsControlBox);

            footer.Add(SheetButton("Volver", "mm-book-back", CloseSettings, settingsOrder));
        }

        /// <summary>
        /// Fila de un ajuste suelto (<see cref="GraphicsQuality.StepOption"/>): tocar el valor pasa al siguiente. El nombre, el costo y las
        /// opciones dependen de la plataforma (en el visor, «Escala de render»), así que se refrescan; la fila se oculta donde no se usa.
        /// </summary>
        private void VideoRow(VisualElement parent, GraphicsSetting setting)
        {
            ValueRow(parent, VideoRowName(setting), () => GraphicsQuality.OptionLabel(setting), dir =>
            {
                GraphicsQuality.StepOption(setting, dir);
                RefreshPresetText();
            }, setting != GraphicsSetting.Bloom);
            VisualElement row = parent[parent.childCount - 1];
            Label name = row.Q<Label>(className: "ms-row-name");
            settingsRefresh.Add(() => name.text = VideoRowName(setting));
            videoRows.Add(row);
            videoRowSettings.Add(setting);
        }

        /// <summary>Nombre de la fila con su costo en la plataforma (● / ●● / ●●●, en bronce).</summary>
        private static string VideoRowName(GraphicsSetting setting)
        {
            GraphicsPlatform platform = GraphicsQuality.Platform;
            return GraphicsOptions.RowName(setting, platform) + "  <color=#9a6b3a>" + GraphicsOptions.CostMark(setting, platform) + "</color>";
        }

        /// <summary>
        /// ¿Se muestra la fila? La de la frecuencia del visor, solo si el visor deja cambiarla y ofrece al menos dos (<see cref="VrRefreshRate.Choosable"/>);
        /// la de SpaceWarp, solo si el visor lo soporta (<see cref="AppSpaceWarp.Available"/>).
        /// </summary>
        private static bool VideoRowShown(GraphicsSetting setting) =>
            GraphicsOptions.Visible(setting, GraphicsQuality.Platform) && (setting != GraphicsSetting.RefreshRate || VrRefreshRate.Choosable)
            && (setting != GraphicsSetting.SpaceWarp || AppSpaceWarp.Available);

        /// <summary>Muestra u oculta filas y grupos según la plataforma (y el harness, que la puede cambiar) y vuelve a abrir el grupo.</summary>
        private void RefreshVideoLayout()
        {
            for (int i = 0; i < videoRows.Count; i++)
                videoRows[i].style.display = VideoRowShown(videoRowSettings[i]) ? DisplayStyle.Flex : DisplayStyle.None;
            if (openGroup >= 0 && !GroupHasRows(openGroup)) openGroup = 0;
            ShowGroup(openGroup);
        }

        private bool GroupHasRows(int group)
        {
            IReadOnlyList<GraphicsSetting> rows = GraphicsOptions.Rows((GraphicsGroup)group);
            for (int r = 0; r < rows.Count; r++) if (VideoRowShown(rows[r])) return true;
            return false;
        }

        /// <summary>Abre el grupo <paramref name="group"/> (-1 = ninguno, solo con los plegables) y cierra los demás.</summary>
        private void ShowGroup(int group)
        {
            if (videoPages && group < 0) group = openGroup >= 0 ? openGroup : 0;
            openGroup = group;
            for (int g = 0; g < GraphicsOptions.GroupCount; g++)
            {
                if (groupHeaders[g] == null) continue;
                bool any = GroupHasRows(g);
                bool open = g == group && any;
                groupHeaders[g].style.display = any ? DisplayStyle.Flex : DisplayStyle.None;
                groupBodies[g].style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
                if (videoPages) groupHeaders[g].EnableInClassList("ms-tab--on", open);
                else
                {
                    groupHeaders[g].text = (open ? "▾  " : "▸  ") + GraphicsOptions.GroupName((GraphicsGroup)g).ToUpperInvariant();
                    groupHeaders[g].EnableInClassList("ms-group--open", open);
                }
            }
        }

        /// <summary>Tocar un grupo: en el visor pasa a su página; con los plegables lo abre, o lo cierra si ya estaba abierto.</summary>
        private void ToggleGroup(int group) => ShowGroup(!videoPages && openGroup == group ? -1 : group);

        /// <summary>Izquierda / derecha sobre las pestañas del visor: página anterior o siguiente (salta los grupos vacíos).</summary>
        private void StepGroupPage(int dir)
        {
            int g = openGroup < 0 ? 0 : openGroup;
            for (int tries = 0; tries < GraphicsOptions.GroupCount; tries++)
            {
                g = GraphicsOptions.Step(g, dir, GraphicsOptions.GroupCount);
                if (GroupHasRows(g)) break;
            }
            ShowGroup(g);
            groupHeaders[g].Focus();
        }

        /// <summary>Texto del preset: su nombre, «Personalizado», o la pregunta del segundo toque.</summary>
        private string PresetValueText()
        {
            if (PauseMenuMath.IsArmed(presetArmedAt, Time.unscaledTime))
                return "¿Volver a " + GraphicsOptions.PresetLabel(GraphicsQuality.CurrentPreset) + "?";
            return GraphicsQuality.PresetText;
        }

        /// <summary>
        /// Cambia el preset. Con ajustes sueltos («Personalizado»), el primer toque pregunta y el segundo vuelve al preset (descarta los
        /// sueltos), para no perderlos sin querer; sin ajustes sueltos pasa al preset siguiente o anterior.
        /// </summary>
        private void StepPreset(int dir)
        {
            float now = Time.unscaledTime;
            if (GraphicsQuality.IsCustom)
            {
                if (!PauseMenuMath.IsArmed(presetArmedAt, now))
                {
                    presetArmedAt = now;
                    presetValueButton?.schedule.Execute(() =>
                    {
                        if (PauseMenuMath.IsArmed(presetArmedAt, Time.unscaledTime)) return;
                        presetArmedAt = PauseMenuMath.Disarmed;
                        RefreshPresetText();
                    }).StartingIn((long)(PauseMenuMath.ConfirmSeconds * 1000f) + 50);
                    return;
                }
                presetArmedAt = PauseMenuMath.Disarmed;
                GraphicsQuality.CurrentPreset = GraphicsQuality.CurrentPreset;
            }
            else GraphicsQuality.CurrentPreset = GraphicsQuality.NextPreset(dir);
            for (int i = 0; i < settingsRefresh.Count; i++) settingsRefresh[i]();
        }

        private void RefreshPresetText()
        {
            if (presetValueButton != null) presetValueButton.text = PresetValueText();
        }

        /// <summary>Pestañas de la pagina derecha de Ajustes: Control o Rendimiento.</summary>
        private void ShowSettingsTab(VisualElement box)
        {
            for (int i = 0; i < settingsBoxes.Count; i++)
            {
                bool on = settingsBoxes[i] == box;
                settingsBoxes[i].style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
                settingsTabs[i].EnableInClassList("ms-tab--on", on);
            }
        }

        /// <summary>[Harness] Abre la pestaña Video de Ajustes (capturas).</summary>
        public void ShowVideoSettings() => ShowSettingsTab(settingsVideoBox);

        /// <summary>[Harness] Abre la pestaña Teclas de Ajustes (capturas); false en el visor.</summary>
        public bool ShowKeysSettings()
        {
            if (settingsKeysBox == null) return false;
            ShowSettingsTab(settingsKeysBox);
            return true;
        }

        // ---------------------------------------------------------------- Teclas (reasignar las de PC)

        /// <summary>Una fila por tecla reasignable: tocar el valor y apretar la nueva (Esc cancela); abajo, «Restaurar teclas».</summary>
        private void BuildKeysTab(VisualElement box)
        {
            Note(box, "Tocá una tecla y apretá la nueva. Esc cancela. Si otra acción ya la usaba, se intercambian. Ctrl, G, Esc, el mouse y el mando no se cambian.");
            foreach (KeyBindingInfo info in KeyBindingTable.All)
            {
                string id = info.Id;
                ValueRow(box, info.Label, () => rebindingId == id ? "Apretá una tecla…" : PlayerInputReader.KeyLabel(id),
                    dir => { if (dir > 0) StartKeyRebind(id); }, false);
            }
            Button restore = SheetButton("Restaurar teclas", "ms-action", () =>
            {
                input?.RestoreKeyBindings();
                for (int i = 0; i < settingsRefresh.Count; i++) settingsRefresh[i]();
            }, settingsOrder);
            box.Add(restore);
            Note(box, "Vuelven todas a las de fábrica.");
        }

        private void StartKeyRebind(string id)
        {
            if (input == null || input.RebindBusy || settingsKeysBox == null) return;
            rebindingId = id;
            // Un instante de espera: así el Enter / clic que abrió la fila no se toma como la tecla nueva.
            settingsKeysBox.schedule.Execute(() =>
            {
                // Se cerró Ajustes (o se pidió otra) en esos 150 ms: no quedarse esperando una tecla con el menú cerrado.
                if (state != State.Settings || rebindingId != id || input == null) { if (rebindingId == id) rebindingId = null; return; }
                input.BeginRebind(id, _ =>
                {
                    rebindingId = null;
                    for (int i = 0; i < settingsRefresh.Count; i++) settingsRefresh[i]();
                });
            }).StartingIn(150);
            for (int i = 0; i < settingsRefresh.Count; i++) settingsRefresh[i]();
        }

        /// <summary>Un boton de la hoja se ve si nada de su linea esta oculto (pestaña cerrada).</summary>
        private bool SheetButtonShown(Button b)
        {
            // menus28: un botón deshabilitado (volver al tutorial en una sala) no toma el foco; sin saltearlo la navegación se trababa.
            if (!b.enabledSelf) return false;
            for (VisualElement e = b; e != null && e != settingsPanel; e = e.parent)
                if (e.style.display.value == DisplayStyle.None) return false;
            return true;
        }

        private static string ForgetLabel(bool armed) => armed ? "¿Seguro? Se borra lo aprendido" : "Olvidar lo aprendido";

        private void BuildHelpSheet()
        {
            // Libro abierto: cada pagina con su texto (y su desplazamiento); las pestañas del dispositivo, arriba a la derecha.
            helpPanel = MakeBook("help-panel", "mm-book--help", CloseHelp,
                out VisualElement left, out VisualElement right, out VisualElement footer);
            PageHead(left, "Controles y ayuda", "Cómo se juega");

            var head = new VisualElement();
            head.AddToClassList("mm-page-head");
            var kicker = new Label("ELEGÍ CÓMO JUGÁS");
            kicker.AddToClassList("mm-page-kicker");
            head.Add(kicker);
            var tabs = new VisualElement();
            tabs.AddToClassList("ms-tabs");
            helpPcTab = SheetButton("Teclado y mouse", "ms-tab", () => ShowHelp(ControlDevice.Pc), helpOrder);
            helpVrTab = SheetButton("Realidad virtual", "ms-tab", () => ShowHelp(ControlDevice.Vr), helpOrder);
            helpPadTab = SheetButton("Mando", "ms-tab", () => ShowHelp(ControlDevice.Gamepad), helpOrder);
            tabs.Add(helpPcTab);
            tabs.Add(helpPadTab);
            tabs.Add(helpVrTab);
            head.Add(tabs);
            var rule = new VisualElement { pickingMode = PickingMode.Ignore };
            rule.AddToClassList("mm-page-rule");
            head.Add(rule);
            right.Add(head);

            helpScroll = HelpPage(left, out helpLeft);
            helpScrollRight = HelpPage(right, out helpRight);
            footer.Add(SheetButton("Volver", "mm-book-back", CloseHelp, helpOrder));
        }

        private static ScrollView HelpPage(VisualElement page, out Label text)
        {
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("ms-scroll");
            text = new Label { enableRichText = true };
            text.AddToClassList("ms-help-text");
            scroll.Add(text);
            page.Add(scroll);
            return scroll;
        }

        /// <summary>Llena la hoja de ayuda con los textos de <see cref="GrimoireTexts"/> (fuente unica de los controles, con GAME_DESIGN).</summary>
        private void ShowHelp(ControlDevice device)
        {
            helpDevice = device;
            bool vr = helpDevice == ControlDevice.Vr;
            bool pad = helpDevice == ControlDevice.Gamepad;
            helpPcTab.EnableInClassList("ms-tab--on", !vr && !pad);
            helpVrTab.EnableInClassList("ms-tab--on", vr);
            helpPadTab.EnableInClassList("ms-tab--on", pad);
            GrimoireSpread moving = GrimoireTexts.Controls[0], hands = GrimoireTexts.Controls[1], objects = GrimoireTexts.Magic[1];
            if (pad)
            {
                // tanda gamepad21: la ultima hoja de Controles es la del mando.
                GrimoireSpread padSpread = GrimoireTexts.Controls[GrimoireTexts.Controls.Length - 1];
                helpLeft.text = HelpBlock(padSpread.LeftTitle, padSpread.LeftBody);
                helpRight.text = HelpBlock(padSpread.RightTitle, padSpread.RightBody) + HelpBlock(objects.LeftTitle, objects.LeftBody);
            }
            else if (vr)
            {
                helpLeft.text = HelpBlock(hands.RightTitle, hands.RightBody);
                helpRight.text = HelpBlock(objects.LeftTitle, objects.LeftBody);
            }
            else
            {
                helpLeft.text = HelpBlock(moving.LeftTitle, moving.LeftBody) + HelpBlock(moving.RightTitle, moving.RightBody);
                helpRight.text = HelpBlock(hands.LeftTitle, hands.LeftBody) + HelpBlock(objects.LeftTitle, objects.LeftBody)
                    + HelpBlock(objects.RightTitle, objects.RightBody);
            }
            helpScroll.scrollOffset = Vector2.zero;
            helpScrollRight.scrollOffset = Vector2.zero;
        }

        /// <summary>Pestañas de ayuda en orden PC → Mando → VR; izquierda / derecha pasan a la vecina (sin dar la vuelta).</summary>
        private static ControlDevice HelpTabStep(ControlDevice current, int side)
        {
            int i = current == ControlDevice.Pc ? 0 : current == ControlDevice.Gamepad ? 1 : 2;
            i = UnityEngine.Mathf.Clamp(i + (side < 0 ? -1 : 1), 0, 2);
            return i == 0 ? ControlDevice.Pc : i == 1 ? ControlDevice.Gamepad : ControlDevice.Vr;
        }

        private static string HelpBlock(string title, string body) =>
            PlayerInputReader.Resolve($"<size=122%><b><color=#5c3a7c>{title}</color></b></size>\n{body}\n\n");

        // ---------------------------------------------------------------- abrir / cerrar

        public void OpenSettings()
        {
            if (state != State.Menu || settingsPanel == null) return;
            state = State.Settings;
            for (int i = 0; i < settingsRefresh.Count; i++) settingsRefresh[i]();
            if (settingsLeftScroll != null) settingsLeftScroll.scrollOffset = Vector2.zero;
            DisarmConfirms();
            RevealSheet(settingsPanel);
            if (settingsOrder.Count > 0) settingsOrder[0].Focus();
        }

        public void CloseSettings()
        {
            if (state != State.Settings) return;
            state = State.Menu;
            CancelKeyRebind();
            BackSound();
            DisarmConfirms();
            HideSheet(settingsPanel);
            settingsButton?.Focus();
        }

        public void OpenHelp()
        {
            if (state != State.Menu || helpPanel == null) return;
            state = State.Help;
            ShowHelp(PlatformDetector.IsVR ? ControlDevice.Vr : ControlDeviceTracker.Current);
            RevealSheet(helpPanel);
            (helpDevice == ControlDevice.Vr ? helpVrTab : helpDevice == ControlDevice.Gamepad ? helpPadTab : helpPcTab).Focus();
        }

        public void CloseHelp()
        {
            if (state != State.Help) return;
            state = State.Menu;
            BackSound();
            HideSheet(helpPanel);
            info?.Focus();
        }

        private static void RevealSheet(VisualElement panel)
        {
            panel.RemoveFromClassList("mm-credits--hidden");
            panel.AddToClassList("mm-credits--fading");
            panel.schedule.Execute(() => panel.RemoveFromClassList("mm-credits--fading")).StartingIn(30);
        }

        private void HideSheet(VisualElement panel)
        {
            panel.AddToClassList("mm-credits--fading");
            panel.schedule.Execute(() =>
            {
                // Si se volvio a abrir en el medio, no se esconde.
                if ((panel == settingsPanel && state == State.Settings) || (panel == helpPanel && state == State.Help)) return;
                panel.AddToClassList("mm-credits--hidden");
            }).StartingIn((long)SheetFadeMs);
        }

        /// <summary>Esconde las hojas sin animacion (al entregar el control o al volver a mostrar el menu).</summary>
        private void HideSheetsNow()
        {
            settingsPanel?.AddToClassList("mm-credits--hidden");
            helpPanel?.AddToClassList("mm-credits--hidden");
            if (state == State.Settings || state == State.Help) state = State.Menu;
            CancelKeyRebind();
        }

        /// <summary>Corta la espera de tecla al salir de Ajustes: si no, la próxima tecla que se apriete jugando quedaba asignada sin aviso.</summary>
        private void CancelKeyRebind()
        {
            rebindingId = null;
            input?.CancelRebind();
        }

        // ---------------------------------------------------------------- acciones de Ajustes

        /// <summary>Primer toque arma la confirmacion (3 s); el segundo reinicia el mundo y vuelve al juego.</summary>
        private void PressResetWorld()
        {
            if (PauseMenuMath.IsArmed(resetArmedAt, Time.unscaledTime))
            {
                DisarmConfirms();
                Grimoire.RequestWorldReset();
                HideSheetsNow();
                EnterSandbox();
                return;
            }
            resetArmedAt = Time.unscaledTime;
            SetArmed(resetButton, PauseMenuMath.ResetLabel(true));
            resetButton.schedule.Execute(() => { if (!PauseMenuMath.IsArmed(resetArmedAt, Time.unscaledTime)) DisarmConfirms(); })
                .StartingIn((long)(PauseMenuMath.ConfirmSeconds * 1000f) + 50);
        }

        /// <summary>Volver al inicio del tutorial (menus28): cierra la hoja y deja al jugador en la terraza con el tutorial rearmado.</summary>
        private void PressTutorialRestart()
        {
            if (!TutorialRestart.Available) { RefreshTutorialRestart(); return; }
            DisarmConfirms();
            // Como «Hacer el tutorial»: la tinta tapa la pantalla y recién ahí se lo lleva a la terraza.
            StartInk(() => TutorialRestart.Restart());
        }

        /// <summary>En una sala multijugador el botón queda deshabilitado y la nota dice por qué.</summary>
        private void RefreshTutorialRestart()
        {
            bool available = TutorialRestart.Available;
            tutorialRestartButton?.SetEnabled(available);
            if (tutorialRestartNote != null)
                tutorialRestartNote.text = available ? "A la terraza de la torre, con el tutorial desde el principio." : TutorialRestart.BlockedReason;
        }

        /// <summary>Lo llama <see cref="TutorialRestart.Restart"/>: no se vuelve a preguntar por el tutorial y se entrega el control.</summary>
        internal void LeaveForTutorialRestart()
        {
            tutorialAsked = true;
            if (state == State.Playing) return;
            HideSheetsNow();
            EnterSandbox();
        }

        /// <summary>Olvidar lo aprendido, con doble confirmacion (Tamara, pregunta E).</summary>
        private void PressForget()
        {
            if (PauseMenuMath.IsArmed(forgetArmedAt, Time.unscaledTime))
            {
                DisarmConfirms();
                Discovery.Instance?.ResetProgress();
                Hud.Notify("forget", "El grimorio volvió al inicio", 3f);
                return;
            }
            forgetArmedAt = Time.unscaledTime;
            SetArmed(forgetButton, ForgetLabel(true));
            forgetButton.schedule.Execute(() => { if (!PauseMenuMath.IsArmed(forgetArmedAt, Time.unscaledTime)) DisarmConfirms(); })
                .StartingIn((long)(PauseMenuMath.ConfirmSeconds * 1000f) + 50);
        }

        private static void SetArmed(Button b, string text)
        {
            if (b == null) return;
            b.text = text;
            b.AddToClassList("ms-action--armed");
        }

        private void DisarmConfirms()
        {
            resetArmedAt = forgetArmedAt = presetArmedAt = PauseMenuMath.Disarmed;
            RefreshPresetText();
            if (resetButton != null) { resetButton.text = PauseMenuMath.ResetLabel(false); resetButton.RemoveFromClassList("ms-action--armed"); }
            if (forgetButton != null) { forgetButton.text = ForgetLabel(false); forgetButton.RemoveFromClassList("ms-action--armed"); }
        }

        // ---------------------------------------------------------------- pausa y teclado

        /// <summary>
        /// En el juego (PC): Esc abre el menu como pausa. No si el lector de libros o la vista de lienzo se quedaron con ese Esc, ni si el
        /// grimorio esta abierto (Esc lo cierra; <see cref="Grimoire.EscapeConsumedFrame"/>). En VR la pausa es el boton del menu (VrUiPanel).
        /// </summary>
        private void CheckPauseKey()
        {
            if (input == null || PlatformDetector.IsVR || !input.IsPressingEscape) return;
            // Recien cerrada la pausa, otro Esc no la reabre (si no, la camara rehacia el viaje a la torre en bucle; tanda esc20).
            if (!PauseMenuMath.CanOpenPause(Time.unscaledTime, pauseClosedAt)) return;
            int frame = Time.frameCount;
            if (BookReaderUI.IsOpen || frame == BookReaderUI.ClosedFrame || frame == Grimoire.EscapeConsumedFrame) return;
            Grimoire book = Grimoire.Instance;
            if (book != null && book.IsOpen) return;
            ShowMenu();
        }

        /// <summary>Rotulo del boton principal segun si el menu es la pausa del juego o la entrada.</summary>
        private void SetPauseMode(bool pause)
        {
            paused = pause;
            if (sandboxLabel != null) sandboxLabel.text = pause ? ResumeText : SandboxText;
            HideSheetsNow();
        }

        /// <summary>Teclas de las hojas: arriba/abajo eligen, izquierda/derecha cambian el valor, Enter aprieta, Esc vuelve.</summary>
        private void HandleSheetKeys(bool back, bool submit, int move)
        {
            bool settings = state == State.Settings;
            if (input != null && input.RebindBusy) return; // reasignando una tecla: el teclado es de eso
            if (back)
            {
                if (settings) CloseSettings(); else CloseHelp();
                return;
            }
            List<Button> nav = settings ? settingsOrder : helpOrder;
            if (nav.Count == 0) return;
            Focusable f = menu.focusController?.focusedElement;
            int i = -1;
            for (int k = 0; k < nav.Count; k++) if (f == nav[k]) { i = k; break; }

            Keyboard kb = Keyboard.current;
            Gamepad g = Gamepad.current;
            int side = 0;
            if ((kb != null && (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)) || (g != null && g.dpad.left.wasPressedThisFrame)) side = -1;
            else if ((kb != null && (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)) || (g != null && g.dpad.right.wasPressedThisFrame)) side = 1;

            if (move != 0)
            {
                // Salta los botones de la pestaña cerrada.
                for (int tries = 0; tries < nav.Count; tries++)
                {
                    i = i < 0 ? 0 : (i + move + nav.Count) % nav.Count;
                    if (SheetButtonShown(nav[i])) break;
                }
                nav[i].Focus();
            }
            else if (side != 0 && i >= 0)
            {
                if (sheetSteps.TryGetValue(nav[i], out Action<int> step)) step(side);
                else if (settings && settingsTabs.Contains(nav[i]))
                {
                    int t = Mathf.Clamp(settingsTabs.IndexOf(nav[i]) + side, 0, settingsTabs.Count - 1);
                    ShowSettingsTab(settingsBoxes[t]);
                    settingsTabs[t].Focus();
                }
                else if (!settings) ShowHelp(HelpTabStep(helpDevice, side));
            }
            else if (!settings && move == 0 && side == 0 && kb != null && helpScroll != null)
            {
                // Re Pag / Av Pag desplazan la ayuda.
                float dy = kb.pageDownKey.wasPressedThisFrame ? 300f : kb.pageUpKey.wasPressedThisFrame ? -300f : 0f;
                if (dy != 0f)
                {
                    helpScroll.scrollOffset += new Vector2(0f, dy);
                    helpScrollRight.scrollOffset += new Vector2(0f, dy);
                }
            }
            if (submit)
            {
                if (i >= 0) TryActivate(nav[i]);
                else nav[0].Focus();
            }
        }
    }
}
