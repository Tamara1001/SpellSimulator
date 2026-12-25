using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using SpellSimulator.Rendering;
using SpellSimulator.Canvas;
using SpellSimulator.Lab;
using SpellSimulator.Learning;
using SpellSimulator.Player;
using SpellSimulator.Reactions;
using SpellSimulator.World;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Test de humo de Play Mode (un solo comando, sin mouse ni teclado): entra a Play en la escena abierta (Pradera),
    /// recorre lo esencial del juego (inventario de dos manos, cuaderno, grimorio, reinicio del mundo, fuego, Laboratorio,
    /// ausencia de errores en consola) y escribe el resultado en Logs/harness-playsmoke.txt ("RUNNING", "PASS ..." o "FAIL ...").
    /// Uso por MCP: HarnessPlaySmoke.Run(); despues leer el archivo hasta que no diga RUNNING (~20 s: el bloque del Laboratorio espera varios frames).
    /// Vive en el asmdef de Editor pero corre dentro del Play del editor (sobrevive a la recarga de dominio via SessionState).
    /// </summary>
    public static class HarnessPlaySmoke
    {
        private const string FlagKey = "HarnessPlaySmoke.Running";
        private const string StartFrameKey = "HarnessPlaySmoke.StartFrame";
        private const int WarmupFrames = 40;
        private static readonly string ResultPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "harness-playsmoke.txt"));

        private static string firstError;
        private static readonly List<string> failures = new List<string>();
        private static readonly StringBuilder passed = new StringBuilder();
        private static int errorLogs;

        // Bloque del Laboratorio (varios frames) y su registro CSV redirigido a Logs/.
        private const float LabTimeoutSeconds = 150f;
        private static readonly string LabLogPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "harness-lab-registro.csv"));
        private static IEnumerator labRoutine;
        private static float labDeadline;

        [MenuItem("SpellSimulator/Harness/Run Play Smoke")]
        public static void Run()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ResultPath));
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();   // sin cartel de guardar escena al entrar a Play
            File.WriteAllText(ResultPath, "RUNNING");
            SessionState.SetBool(FlagKey, true);
            SessionState.SetInt(StartFrameKey, -1);
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        private static void Hook() => EditorApplication.update += Tick;

        private static void Tick()
        {
            if (labRoutine != null)
            {
                StepLab();
                return;
            }
            if (!SessionState.GetBool(FlagKey, false) || !EditorApplication.isPlaying) return;
            int start = SessionState.GetInt(StartFrameKey, -1);
            if (start < 0)
            {
                start = Time.frameCount;
                SessionState.SetInt(StartFrameKey, start);
                Application.logMessageReceived += OnLog;
                return;
            }
            if (Time.frameCount - start < WarmupFrames) return;

            SessionState.SetBool(FlagKey, false);
            failures.Clear();
            passed.Clear();
            try { Checks(); }
            catch (System.Exception e) { failures.Add("excepcion en el test: " + e.Message); }
            // El bloque del Laboratorio necesita varios frames (enfriamientos, agrupado del registro, Destroy diferido): sigue
            // en los proximos ticks y recien despues se escribe el resultado.
            labRoutine = LabChecks();
            labDeadline = Time.realtimeSinceStartup + LabTimeoutSeconds;
        }

        /// <summary>Avanza el bloque del Laboratorio un tick; al terminar (o al agotarse el tiempo) escribe el resultado.</summary>
        private static void StepLab()
        {
            bool more;
            if (!EditorApplication.isPlaying)
            {
                failures.Add("laboratorio: se salio de Play antes de terminar");
                more = false;
            }
            else
            {
                try { more = labRoutine.MoveNext(); }
                catch (System.Exception e)
                {
                    failures.Add("excepcion en el laboratorio: " + e.Message);
                    more = false;
                }
                if (more && Time.realtimeSinceStartup > labDeadline)
                {
                    failures.Add("laboratorio: tiempo agotado");
                    more = false;
                }
            }
            if (more) return;
            labRoutine = null;
            Finish();
        }

        /// <summary>Velocidad de simulacion de los bloques de fisica del laboratorio (fisica8): mismos pasos, menos tiempo real.</summary>
        private const float SmokeSimSpeed = 4f;

        private static void Finish()
        {
            Time.timeScale = 1f;
            Application.logMessageReceived -= OnLog;
            if (errorLogs > 0) failures.Add($"{errorLogs} errores/excepciones en la consola durante la prueba (primero: {firstError})");

            string result = failures.Count == 0 ? "PASS " + passed : "FAIL " + string.Join(" | ", failures) + " (ok: " + passed + ")";
            File.WriteAllText(ResultPath, result);
            Debug.Log("[PlaySmoke] " + result);
            EditorApplication.isPlaying = false;
        }

        private static void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                if (errorLogs++ == 0) firstError = condition + " @ " + (stackTrace ?? "").Split('\n')[0];
            }
        }

        private static void Check(bool ok, string name)
        {
            if (ok) passed.Append(name).Append("; ");
            else failures.Add(name);
        }

        /// <summary>
        /// Mira de Lucio en el HUD (UI Toolkit): existe con su sprite, arranca en «idle» y pasa a «selected» al apuntar a una caja
        /// (Movable) puesta delante de la cámara. El hover del interactor se recalcula en el acto (HandleHover por reflexión: acá no
        /// pasan frames) y después la HUD lee el mismo criterio que CrosshairSwap.
        /// </summary>
        private static void CheckCrosshair(PlayerInteractor interactor)
        {
            var hud = Object.FindFirstObjectByType<SpellSimulator.UI.HudController>();
            var cam = Camera.main;
            var element = hud != null ? hud.CrosshairElement : null;
            if (element == null || cam == null) { failures.Add("mira de Lucio: falta el elemento «crosshair» en el HUD (o la cámara)"); return; }
            var bg = element.resolvedStyle.backgroundImage;
            Check(bg.texture != null || bg.sprite != null, "la mira de Lucio tiene su sprite (crosshair2_idle)");
            var handleHover = typeof(PlayerInteractor).GetMethod("HandleHover",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (handleHover == null) { failures.Add("mira de Lucio: no encuentro PlayerInteractor.HandleHover"); return; }

            var probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            probe.name = "SmokeCrosshairProbe";
            probe.transform.localScale = Vector3.one * 0.4f;
            probe.transform.position = cam.transform.position + cam.transform.forward * 1.2f;
            probe.AddComponent<Movable>().Body.isKinematic = true; // RequireComponent agrega el Rigidbody
            Physics.SyncTransforms();
            handleHover.Invoke(interactor, null);
            hud.UpdateCrosshair();
            int over = hud.CrosshairState;
            bool selectedClass = element.ClassListContains("crosshair--selected");
            bool aimed = interactor.HoverInteractable || interactor.HoveredObject != null;
            Object.DestroyImmediate(probe);
            Physics.SyncTransforms();
            handleHover.Invoke(interactor, null);
            hud.UpdateCrosshair();
            bool aimedAfter = interactor.HoverInteractable || interactor.HoveredObject != null;
            int after = hud.CrosshairState;
            Check(aimed && over == 2 && selectedClass,
                "la mira de Lucio cambia a selected al apuntar algo agarrable");
            Check(aimedAfter ? after == 2 : after == 1 && !element.ClassListContains("crosshair--selected"),
                "la mira de Lucio vuelve a idle al dejar de apuntar");
        }

        private static void CheckPcVisuals()
        {
            var camera = Camera.main;
            var lake = Find("WaterVolume")?.GetComponent<WaterVolume>();
            if (camera == null || lake == null)
            {
                Check(false, "visuales PC: cámara y lago disponibles");
                return;
            }

            Vector3 original = camera.transform.position;
            Vector3 center = lake.Bounds.center;
            var volume = Find("PostProcess")?.GetComponent<Volume>();
            CheckAdaptiveBloom(camera, volume);
            var originalProfile = volume != null && volume.HasInstantiatedProfile() ? volume.profile : volume?.sharedProfile;
            try
            {
                camera.transform.position = new Vector3(center.x, lake.SurfaceY - 0.02f, center.z);
                bool shallow = PcVisualComparison.SetProposal(true)
                    && SpellSimulator.Rendering.PcVisuals.TryGetWaterBounds(camera, out Bounds water)
                    && Mathf.Approximately(water.max.y, lake.SurfaceY);
                bool baseline = PcVisualComparison.SetProposal(false)
                    && !SpellSimulator.Rendering.PcVisuals.TryGetWaterBounds(camera, out _)
                    && volume != null && volume.profile != originalProfile;
                camera.transform.position = new Vector3(center.x, lake.SurfaceY + 0.1f, center.z);
                bool dry = PcVisualComparison.SetProposal(true)
                    && !SpellSimulator.Rendering.PcVisuals.TryGetWaterBounds(camera, out _);
                var restored = volume != null && volume.HasInstantiatedProfile() ? volume.profile : volume?.sharedProfile;
                Check(shallow && baseline && dry && restored != null && restored == originalProfile,
                    "visuales PC: tinte cerca de la superficie, salida del agua y recuperación del Volume editado");
            }
            finally
            {
                camera.transform.position = original;
                PcVisualComparison.SetProposal(true);
            }
        }

        private static void CheckAdaptiveBloom(Camera camera, Volume sceneVolume)
        {
            const GraphicsFormat format = GraphicsFormat.R32_SFloat;
            if (!SystemInfo.supportsAsyncGPUReadback
                || !SystemInfo.IsFormatSupported(format, GraphicsFormatUsage.Render)
                || !SystemInfo.IsFormatSupported(format, GraphicsFormatUsage.ReadPixels)) return;

            if (!camera.TryGetComponent<AdaptiveBloom>(out var adaptation))
            {
                camera.Render();
                adaptation = camera.GetComponent<AdaptiveBloom>();
            }

            var overlay = adaptation != null ? adaptation.GetComponentInChildren<Volume>() : null;
            var profile = overlay != null ? overlay.sharedProfile : null;
            bool thresholdOnly = false;
            if (profile != null && profile.components.Count == 1 && profile.TryGet<Bloom>(out var bloom))
            {
                thresholdOnly = bloom.threshold.overrideState;
                foreach (var parameter in bloom.parameters)
                    if (parameter != bloom.threshold && parameter.overrideState) thresholdOnly = false;
            }

            Check(thresholdOnly && sceneVolume != null && profile != sceneVolume.sharedProfile,
                "bloom adaptativo: el renderer de PC solo modifica el umbral en un Volume temporal");
        }

        private static GameObject Find(string name) => GameObject.Find(name);

        /// <summary>
        /// KI-167: el puntero de VR (rayo + gatillo de cualquiera de los dos mandos, o pellizco) aprieta los botones del menu real con
        /// <see cref="VrUiPress"/>, lo mismo que usa <see cref="VrUiPanel"/>: (1) cada boton del menu principal queda bajo el puntero en su
        /// centro y tiene accion; (2) de punta a punta, Creditos/Volver y Multijugador/Volver cambian el estado del menu. Informa si el
        /// clic lo dio el boton solo (Clickable) o el respaldo del menu, para saber cual anda. Que el gatillo de cada mando produzca el
        /// Down/Up lo cubren los tests EditMode de <see cref="VrUiPointerMath.Step"/>.
        /// </summary>
        private static void CheckMenuPointer(SpellSimulator.UI.MainMenu menu)
        {
            // El documento del menu: hay varios UIDocument en la escena (HUD, menu) y Q solo busca dentro del propio.
            var doc = menu.Document;
            var root = doc != null ? doc.rootVisualElement : null;
            var panel = root != null ? root.panel : null;
            UnityEngine.UIElements.Button Btn(string n) => root != null ? UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Button>(root, n) : null;
            if (panel == null) { Check(false, "menu (KI-167): no hay panel del menu"); return; }
            panel.Pick(Vector2.zero); // valida estilos y layout antes de leer worldBound
            Rect layout = panel.visualTree.layout;

            var failed = new System.Collections.Generic.List<string>();
            int tried = 0;
            foreach (string n in new[] { "sandbox", "multiplayer", "duel", "info", "credits", "quit" })
            {
                var b = Btn(n);
                if (b == null || b.resolvedStyle.display == UnityEngine.UIElements.DisplayStyle.None) continue;
                tried++;
                var under = VrUiPress.ButtonAt(panel, b.worldBound.center);
                if (under != b) failed.Add($"{n}(apunta a {(under != null ? under.name : "nada")})");
                else if (!menu.HasAction(b)) failed.Add($"{n}(sin accion)");
            }
            Check(tried >= 5 && failed.Count == 0,
                $"menu (KI-167): el puntero de VR llega a cada boton del menu y tiene accion ({tried} probados, fallan: {(failed.Count == 0 ? "ninguno" : string.Join(", ", failed))}; panel {layout.width:0}x{layout.height:0}, doc {doc.name})");

            var press = new VrUiPress();
            string how = "";
            bool Click(UnityEngine.UIElements.Button b)
            {
                if (b == null) return false;
                panel.Pick(Vector2.zero);
                Vector2 p = b.worldBound.center;
                press.Move(panel, p);
                press.Down(panel, p);
                bool ok = press.Up(panel, p);
                how += $" {b.name}:{(ok ? (press.LastWasNative ? "boton" : "respaldo") : "nada")}";
                return ok;
            }
            void EndFade(string n)
            {
                var sheet = UnityEngine.UIElements.UQueryExtensions.Q(root, n);
                if (sheet == null || !sheet.ClassListContains("mm-credits--fading")) return;
                sheet.AddToClassList("mm-credits--hidden"); // lo mismo que MainMenu.HideCreditsNow/HideNetNow al terminar el fundido
                sheet.RemoveFromClassList("mm-credits--fading");
            }
            bool opened = false, closed = false, netOpened = false, netClosed = false;
            Click(Btn("credits"));
            opened = menu.CreditsOpen;
            Click(Btn("credits-back"));
            closed = !menu.CreditsOpen;
            EndFade("credits-panel"); // la hoja tarda 0,25 s en irse y mientras tapa los botones: aca no pasan frames
            Click(Btn("multiplayer"));
            netOpened = menu.NetOpen;
            Click(Btn("net-back"));
            netClosed = !menu.NetOpen;
            EndFade("net-panel");
            press.Move(panel, VrUiPointerMath.Outside);
            Check(opened && closed && netOpened && netClosed,
                $"menu (KI-167): con el puntero de VR se entra y se vuelve (creditos {opened}/{closed}, multijugador {netOpened}/{netClosed};{how})");
        }

        /// <summary>
        /// Plan estetico del menu, puntos 5 a 8 (MainMenu.Fx / MainMenu.Logo): un chequeo por cosa, sin esperar cuadros.
        /// </summary>
        private static void CheckMenuAesthetics(SpellSimulator.UI.MainMenu menu)
        {
            bool vr = PlatformDetector.IsVR;
            var doc = menu.Document;
            var root = doc != null ? doc.rootVisualElement : null;
            var art = root != null ? UnityEngine.UIElements.UQueryExtensions.Q(root, null, "mm-logo-art") : null;
            float w = art != null ? art.resolvedStyle.width : float.NaN;
            Check(menu.FxEnabled && w > 0f && w <= 640f && menu.LogoParallax == !vr,
                $"estetica 5: logo mas chico ({w:0} px) con pulso; parallax {(menu.LogoParallax ? "con el mouse" : "apagado")}{(vr ? " (VR)" : "")}");

            bool volumeOk = vr ? !menu.HasMenuVolume : menu.HasMenuVolume && menu.MenuVolumeWeight > 0f;
            Check(menu.WorldMotesPlaying && volumeOk,
                $"estetica 6: motas en el mundo {(menu.WorldMotesPlaying ? "si" : "no")}; volumen del menu {(vr ? (menu.HasMenuVolume ? "creado en VR (no deberia)" : "no en VR") : $"peso {menu.MenuVolumeWeight:0.00}")}");

            var panel = root != null ? root.panel : null;
            var sandbox = root != null ? UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Button>(root, "sandbox") : null;
            bool entered = false;
            menu.StartInk(() => entered = true);
            bool covering = menu.InkCovering && !entered && menu.Ink != null
                && menu.Ink.style.display.value == UnityEngine.UIElements.DisplayStyle.Flex;
            bool blocks = panel != null && sandbox != null && VrUiPress.ButtonAt(panel, sandbox.worldBound.center) == null;
            menu.CompleteInkNow();
            Check(covering && blocks && entered && !menu.InkCovering,
                $"estetica 7: la tinta tapa y bloquea los botones antes de entrar (tapa {covering}, bloquea {blocks}, entra al completar {entered})");

            var library = SpellSimulator.Audio.AudioDirector.Instance != null ? SpellSimulator.Audio.AudioDirector.Instance.Library : null;
            bool cues = library != null && library.Get("ui_hover") != null && library.Get("ui_back") != null;
            menu.OpenCredits();
            menu.CloseCredits();
            Check(cues && menu.LastUiSound == "ui_back",
                $"estetica 8: sonidos de la interfaz (cues ui_hover/ui_back {(cues ? "si" : "no: correr AudioSetup.BuildLibrary")}, ultimo {menu.LastUiSound ?? "ninguno"})");
        }

        /// <summary>
        /// Duelo oculto para la entrega (<see cref="SpellSimulator.GameFeatures.DuelEnabled"/>): el boton no se ve ni se puede apuntar,
        /// <c>OpenDuel</c> no abre nada y no queda pedido un duelo para la proxima sala.
        /// </summary>
        /// <summary>
        /// Configurar teclas (PC): reasignar una tecla cambia la accion de verdad, se guarda, sobrevive a «recargar» (como reabrir el
        /// juego), una tecla repetida se intercambia, los textos con {k:id} muestran la vigente y «restaurar» vuelve a las de fabrica.
        /// </summary>
        private static void CheckKeyRebinds(SpellSimulator.UI.MainMenu menu, PlayerInputReader reader)
        {
            if (reader == null) { Check(false, "teclas: hay lector de entrada"); return; }
            string saved = PlayerPrefs.GetString("SpellSim.KeyBindings", "");
            reader.RestoreKeyBindings();
            reader.SetKey("interact", "g");
            bool changed = reader.BoundKey("interact") == "g" && PlayerInputReader.KeyOf("interact") == "g";
            reader.ReloadKeyBindings(); // vuelve a leer lo guardado
            bool persisted = reader.BoundKey("interact") == "g" && PlayerInputReader.Resolve("{k:interact}") == "G";
            reader.SetKey("reload", "g"); // g ya era de «agarrar»: se intercambian
            bool swapped = reader.BoundKey("reload") == "g" && reader.BoundKey("interact") == "r";
            reader.SetKey("moveup", "i"); // parte de un compuesto (WASD)
            bool composite = reader.BoundKey("moveup") == "i" && reader.BoundKey("movedown") == "s";
            reader.RestoreKeyBindings();
            bool restored = !PlayerInputReader.AnyKeyChanged && reader.BoundKey("interact") == "e" && reader.BoundKey("moveup") == "w"
                && PlayerPrefs.GetString("SpellSim.KeyBindings", "x") == "";
            bool tab = PlatformDetector.IsVR || menu.ShowKeysSettings();
            Check(changed && persisted && swapped && composite && restored && tab,
                $"teclas: reasignar, guardar, recargar, intercambiar y restaurar (cambia {changed}, guarda {persisted}, intercambia {swapped}, compuesto {composite}, restaura {restored}, pestaña {tab})");
            if (!string.IsNullOrEmpty(saved)) { PlayerPrefs.SetString("SpellSim.KeyBindings", saved); reader.ReloadKeyBindings(); }
        }

        private static void CheckDuelHidden(SpellSimulator.UI.MainMenu menu)
        {
            var root = menu.Document != null ? menu.Document.rootVisualElement : null;
            var duel = root != null ? UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Button>(root, "duel") : null;
            bool hiddenButton = duel != null && duel.resolvedStyle.display == UnityEngine.UIElements.DisplayStyle.None;
            bool unreachable = duel != null && root.panel != null && VrUiPress.ButtonAt(root.panel, duel.worldBound.center) != duel;
            bool wasNet = menu.NetOpen;
            menu.OpenDuel();
            bool notOpened = menu.NetOpen == wasNet;
            if (menu.NetOpen && !wasNet) menu.CloseNet();
            bool noWish = !SpellSimulator.Net.NetDuel.WantDuel;
            Check(!SpellSimulator.GameFeatures.DuelEnabled && hiddenButton && unreachable && notOpened && noWish,
                $"duelo oculto: sin boton (oculto {hiddenButton}, no se apunta {unreachable}), OpenDuel no abre nada ({notOpened}) y no hay duelo pedido ({noWish})");
        }

        /// <summary>
        /// paneles24: un panel que aparece delante de la cabeza (menú, controles, grimorio) no queda detrás de una pared. Arma lejos de la
        /// escena (y = 500) una pared a 0,6 m (se acerca delante de ella y se achica) y después un tabique pegado que tapa el frente y los
        /// 30° de cada lado (se gira al lado libre). Una caja con Rigidbody delante no cuenta como pared.
        /// </summary>
        private static void CheckPanelWallGuard()
        {
            Vector3 eye = new Vector3(0f, 500f, 0f);
            var made = new System.Collections.Generic.List<GameObject>();
            GameObject Wall(Vector3 center, Vector3 size, bool dynamic = false)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "HarnessPanelWall";
                go.transform.position = center;
                go.transform.localScale = size;
                if (dynamic) go.AddComponent<Rigidbody>().isKinematic = true;
                made.Add(go);
                return go;
            }
            try
            {
                Physics.SyncTransforms();
                PanelSpot open = PanelWallGuard.Place(eye, 0f, 1.3f);
                Wall(eye + new Vector3(0f, 0f, 0.65f), new Vector3(4f, 3f, 0.1f));
                Physics.SyncTransforms();
                PanelSpot front = PanelWallGuard.Place(eye, 0f, 1.3f);
                bool pulled = Mathf.Abs(front.Yaw) < 0.01f && front.Distance < 0.6f && front.Distance >= PanelPlacementMath.MinDistance && front.Scale < 1f;
                // Rincón: un tabique pegado al frente (a 0,25 m, 0,5 m de ancho) tapa el frente y los 30° de cada lado; a 60° está libre.
                foreach (GameObject g in made) Object.DestroyImmediate(g);
                made.Clear();
                Wall(eye + new Vector3(0f, 0f, 0.3f), new Vector3(0.5f, 3f, 0.1f));
                Physics.SyncTransforms();
                PanelSpot corner = PanelWallGuard.Place(eye, 0f, 1.3f);
                bool turned = Mathf.Abs(corner.Yaw) >= 59f && corner.Distance > 1.0f;
                foreach (GameObject g in made) Object.DestroyImmediate(g);
                made.Clear();
                Wall(eye + new Vector3(0f, 0f, 0.6f), new Vector3(1f, 1f, 0.3f), true);
                Physics.SyncTransforms();
                PanelSpot box = PanelWallGuard.Place(eye, 0f, 1.3f);
                bool ignoresBox = Mathf.Abs(box.Distance - 1.3f) < 0.001f;
                Check(Mathf.Abs(open.Distance - 1.3f) < 0.001f && pulled && turned && ignoresBox,
                    $"paneles24: panel delante de la pared (libre {open.Distance:0.00} m; pared a 0,6: {front.Distance:0.00} m x{front.Scale:0.00}; rincón: gira {corner.Yaw:0}° a {corner.Distance:0.00} m; caja con Rigidbody ignorada {ignoresBox})");
            }
            finally
            {
                foreach (GameObject g in made) if (g != null) Object.DestroyImmediate(g);
                Physics.SyncTransforms();
            }
        }

        /// <summary>
        /// paneles24: el fondo de un cartel chico de VR cubre todo el texto aunque el texto se le ponga estando oculto (antes salía de
        /// textBounds, vacío con el cartel oculto, y el fondo quedaba en el mínimo). También al mostrarlo y con varias líneas.
        /// </summary>
        /// <summary>
        /// avisos25: los carteles 3D de VR usan el material legible (cara engrosada + contorno suave de la tinta) y la altura real de la
        /// x de Nunito en TMP coincide con lo que supone <see cref="VrTextMath"/> (TmpEmPerFontSize × NunitoXHeight, ±25 %): si no,
        /// los tamaños mínimos de los tests EditMode estarían mal calculados.
        /// </summary>
        private static void CheckVrTextReadable()
        {
            var go = new GameObject("HarnessVrText");
            try
            {
                var tmp = go.AddComponent<TMPro.TextMeshPro>();
                tmp.fontSize = 1f;
                VrPanelStyle.StyleText(tmp);
                // avisos28: textBounds de «x» mide el renglón entero (ascendente + descendente = 0,1364 m a fontSize 1), no la x. Se mide el
                // glifo real de la x de la fuente (métricas × la escala de TMP 3D: fontSize / pointSize × scale × 0,1).
                var face = tmp.font.faceInfo;
                float fontScale = 1f / face.pointSize * face.scale * VrTextMath.TmpEmPerFontSize;
                float measured = tmp.font.characterLookupTable.TryGetValue('x', out TMPro.TMP_Character xc) && xc.glyph != null
                    ? xc.glyph.metrics.height * fontScale
                    : face.meanLine * fontScale;
                float expected = VrTextMath.TmpEmPerFontSize * VrTextMath.NunitoXHeight;
                Material m = tmp.fontSharedMaterial;
                bool styled = m != null && m == VrPanelStyle.Readable
                    && m.GetFloat(TMPro.ShaderUtilities.ID_FaceDilate) > 0.1f && m.GetFloat(TMPro.ShaderUtilities.ID_OutlineWidth) > 0.05f;
                // La cara engrosada suma un poco a la x medida: se acepta hasta +25 %.
                bool size = measured > expected * 0.75f && measured < expected * 1.35f;
                Check(styled && size, $"avisos25: texto VR legible (material {(m != null ? m.name : "ninguno")}, engrosado {styled}; x de Nunito a fontSize 1 = {measured:0.0000} m, supuesto {expected:0.0000})");
            }
            finally { Object.DestroyImmediate(go); }
        }

        private static void CheckTooltipPlate()
        {
            var label = new VrWorldLabel("HarnessTooltip", 0.14f, TMPro.TextAlignmentOptions.Center, new Vector2(0.5f, 0f));
            try
            {
                label.SetText("Gatillo: agarrar | B mantenido: dejar flotando | A: recargar la tinta");
                Vector2 hiddenPlate = label.PlateSize, text = label.TextSize;
                label.SetVisible(true);
                Vector2 shownPlate = label.PlateSize;
                label.SetText("Pluma\nTinta 80 %\nGatillo: dibujar\nX: deshacer");
                Vector2 multi = label.PlateSize, multiText = label.TextSize;
                bool ok = hiddenPlate.x >= text.x && hiddenPlate.y >= text.y && shownPlate.x >= text.x && shownPlate.y >= text.y
                    && multi.x >= multiText.x && multi.y >= multiText.y && text.x > 0.1f;
                Check(ok, $"paneles24: el fondo del cartel VR cubre el texto (oculto {hiddenPlate.x:0.000}x{hiddenPlate.y:0.000} ≥ texto {text.x:0.000}x{text.y:0.000}; visible {shownPlate.x:0.000}; 4 líneas {multi.y:0.000} ≥ {multiText.y:0.000})");
            }
            finally { label.Destroy(); }
        }

        private static void CheckVrArms()
        {
            const string path = VrArmsRig.ModelResource;
            var asset = Resources.Load<GameObject>(path);
            var clips = Resources.LoadAll<AnimationClip>(path);
            var model = asset != null ? asset.GetComponentInChildren<SkinnedMeshRenderer>() : null;
            Check(model != null && clips.Length == 1 && clips[0].name == "VR_Grip_Reference",
                "VR: el modelo de brazos trae piel y pose de agarre");
            if (!PlatformDetector.IsVR)
            {
                var pcArms = Object.FindFirstObjectByType<VrArmsRig>();
                Check(pcArms != null && pcArms.name == "BrazosPC" && pcArms.GetComponentInChildren<SkinnedMeshRenderer>() != null,
                    "PC: las manos (BrazosPC) se instancian en primera persona");
            }
        }

        /// <summary>
        /// Portales con anillos (KI-162): los 5 tienen <see cref="PortalDials"/> con tantos anillos como pide portals.json, cada anillo
        /// con su MeshCollider (para apuntarlo) y la cantidad de símbolos correcta, y en reposo marcan su propio código. Un código
        /// desconocido no gira nada. La apertura de rutas la cubre <c>HarnessPortalDials</c> (no se abre acá para no tocar el resto).
        /// </summary>
        private static void CheckPortalDials()
        {
            string[] ids = { "tower-study", "watchtower", "field-circle", "cave", "archive" };
            int ok = 0;
            string bad = null;
            foreach (string id in ids)
            {
                Portal portal = Portal.Find(id);
                PortalDials dials = portal != null ? portal.GetComponent<PortalDials>() : null;
                if (dials == null) { bad ??= id + ": sin PortalDials"; continue; }
                var layout = SpellSimulator.Casting.PortalDialMath.Layout(portal.Recipes.Identities);
                if (dials.RingCount != layout.RingCount || layout.RingCount < 2) { bad ??= $"{id}: {dials.RingCount} anillos (pide {layout.RingCount})"; continue; }
                bool rings = true;
                for (int r = 0; r < dials.RingCount; r++)
                {
                    PortalRing ring = dials.Ring(r);
                    if (ring == null || ring.Slots != layout.Slots(r).Length || ring.GetComponent<MeshCollider>() == null) { rings = false; break; }
                }
                if (!rings) { bad ??= id + ": un anillo sin collider o con otra cantidad de símbolos"; continue; }
                var selected = new int[dials.RingCount];
                dials.Selected(selected);
                int match = SpellSimulator.Casting.PortalDialMath.Match(layout, selected, portal.Recipes.Identities);
                if (match < 0 || portal.Recipes.Portals[match].Id != id) { bad ??= id + ": en reposo no marca su propio código"; continue; }
                ok++;
            }
            Check(ok == ids.Length, $"portales con anillos: {ok}/{ids.Length} con anillos completos y su código en reposo{(bad != null ? " (" + bad + ")" : "")}");
            PortalDials study = Portal.Find("tower-study")?.GetComponent<PortalDials>();
            Check(study != null && !study.DialTo("no-existe"), "portales con anillos: un código desconocido no gira nada");
        }

        /// <summary>Baldosas WHA (MapGlowTiles): cada una tiene GlowTile con su trigger, y pisarla (Step) la ilumina enseguida.</summary>
        private static void CheckGlowTiles()
        {
            var tiles = Object.FindObjectsByType<GlowTile>(FindObjectsSortMode.None);
            float level = -1f;
            bool trigger = tiles.Length > 0 && tiles[0].TryGetComponent(out BoxCollider box) && box.isTrigger;
            if (tiles.Length > 0) { tiles[0].Step(); level = tiles[0].Level; }
            Check(tiles.Length >= 6 && trigger && level > 0.9f, $"baldosas WHA: {tiles.Length} con trigger; la pisada se ilumina ({level:F2})");
        }

        /// <summary>Brushbuddy (KI-160): si está encendido en PlayerPrefs, aparece con su rig cerca del jugador.</summary>
        private static void CheckTutorialStations()
        {
            int stations = 0, ok = 0;
            string bad = "";
            foreach (string station in SpellSimulator.World.Map.TutorialChallenges.Stations())
            {
                stations++;
                var pages = SpellSimulator.World.Map.TutorialChallenges.StationPages(station);
                var go = GameObject.Find(SpellSimulator.World.Map.TutorialChallenges.CanvasName(station));
                var guide = go != null ? go.GetComponent<SpellSimulator.Lab.TutorialPaperGuide>() : null;
                bool lamp = !pages.Exists(p => p.Goal == SpellSimulator.World.Map.ChallengeGoal.LampLit)
                    || GameObject.Find("TutLamp_" + station.Replace('.', '_')) != null;
                if (guide != null && guide.PageCount == pages.Count && lamp) ok++;
                else bad += station + " ";
            }
            Check(stations > 0 && ok == stations, $"tutoriales: {ok}/{stations} atriles de practica con lienzo, paginas y lampara (faltan: {bad})");
        }

        /// <summary>
        /// palancas17: arrastra una <see cref="PullLever"/> como el mouse de PC (clic capturado, <paramref name="mouseY"/> pixeles en
        /// cuatro pasos; negativo = hacia abajo) y la suelta. Devuelve el recorrido al soltar (0 arriba, 1 abajo).
        /// </summary>
        private static float DragLever(PullLever pull, float mouseY)
        {
            pull.BeginManipulation(default);
            for (int i = 0; i < 4; i++)
                pull.UpdateManipulation(new SpellSimulator.Interfaces.ManipulationInput(new Vector2(0f, mouseY / 4f), Vector3.zero, 0f,
                    Vector3.zero, Vector3.forward, Vector3.right, 0f, false));
            float travel = pull.Travel;
            pull.EndManipulation();
            return travel;
        }

        /// <summary>
        /// KI-184: la tinta guia de TODOS los lienzos de tutorial escala con el papel (proporcional al lado menor, con minimo legible)
        /// y es mas fina que el lapiz del jugador (8 mm), asi en los papeles chicos se entiende el dibujo.
        /// </summary>
        private static void CheckTutorialGuideWidth()
        {
            var guides = Object.FindObjectsByType<SpellSimulator.Lab.TutorialPaperGuide>(FindObjectsSortMode.None);
            int n = 0, bad = 0;
            float minSide = float.MaxValue, maxSide = 0f, minW = float.MaxValue, maxW = 0f;
            string firstBad = "";
            foreach (var g in guides)
            {
                var dc = g.GetComponent<DrawingCanvas>();
                if (dc == null) continue;
                n++;
                Vector2 size = dc.WorldSize;
                float side = Mathf.Min(size.x, size.y), w = g.GhostWidth;
                minSide = Mathf.Min(minSide, side); maxSide = Mathf.Max(maxSide, side);
                minW = Mathf.Min(minW, w); maxW = Mathf.Max(maxW, w);
                bool ok = w < SpellSimulator.Core.BrushRules.LegacyPenWidth && w >= SpellSimulator.World.TutorialTraceRules.GuideMinWidth - 1e-6f
                    && Mathf.Abs(w - SpellSimulator.World.TutorialTraceRules.GuideWidth(size)) < 1e-6f;
                if (!ok) { bad++; if (firstBad.Length == 0) firstBad = $"{g.name} lado {side:F2} m -> {w * 1000f:F1} mm"; }
            }
            Check(n > 0 && bad == 0, $"tutoriales KI-184: tinta guia proporcional al papel y mas fina que el lapiz en {n} lienzos " +
                $"(lado {minSide:F2}-{maxSide:F2} m -> {minW * 1000f:F1}-{maxW * 1000f:F1} mm){(bad > 0 ? ", mal: " + firstBad : "")}");
        }


        /// <summary>
        /// tutoext30 (tutoriales externos): lo que midio HarnessTutorials con el sello de verdad, como precondiciones baratas de la escena:
        /// la fogata apunta (con el desvio de 55° del chorro de una columna) a la leña, el aro tiene el papel detras de la caja C y apunta a
        /// ella, la piedrita del Taller es «Piedra suelta» con el papel acostado a menos de 1 m, y las tablitas de pista de los juguetes no
        /// quedan detras del parante del caballete; la tinta de las hojitas es fina.
        /// </summary>
        private static void CheckTutorialExternal30()
        {
            string bad = "";
            var campfire = GameObject.Find("TutCanvas_toy_campfire");
            var logs = GameObject.Find("Campfire_Logs");
            if (campfire != null && logs != null)
            {
                var lr = logs.GetComponentInChildren<Renderer>();
                Vector3 jet = Quaternion.AngleAxis(-55f, campfire.transform.right) * campfire.transform.forward;   // normal girado hacia el «arriba» del papel
                float a = Vector3.Angle(jet, (lr != null ? lr.bounds.center : logs.transform.position) - campfire.transform.position);
                if (a > 8f) bad += $"fogata (chorro a {a:0}° de la leña) ";
            }
            else bad += "fogata (falta) ";
            var ring = GameObject.Find("TutCanvas_toy_ring");
            var crate = GameObject.Find("WindField_Crate_C");
            if (ring != null && crate != null)
            {
                float a = Vector3.Angle(ring.transform.forward, crate.transform.position - ring.transform.position);
                if (a > 8f) bad += $"aro (papel a {a:0}° de la caja C) ";
            }
            else bad += "aro (falta) ";
            var rockCanvas = GameObject.Find("TutCanvas_earth_pulverize");
            var rock = GameObject.Find(SpellSimulator.World.Map.TutorialChallenges.EarthCrushRock);
            if (rockCanvas != null && rock != null)
            {
                var er = rock.GetComponent<SpellSimulator.Reactions.ElementReactive>();
                Vector3 d = rock.transform.position - rockCanvas.transform.position; d.y = 0f;
                if (er == null || er.Profile == null || er.Profile.name != "PiedraSuelta" || d.magnitude > 1.0f || rockCanvas.transform.forward.y > -0.9f)
                    bad += $"piedrita (perfil {(er != null && er.Profile != null ? er.Profile.name : "-")}, a {d.magnitude:0.0} m) ";
            }
            else bad += "piedrita (falta) ";
            int hints = 0;
            foreach (var board in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (board.name != "HintBoard") continue;
                hints++;
                var br = board.GetComponent<Renderer>();
                foreach (var col in (board.parent != null && board.parent.parent != null ? board.parent.parent : board.root).GetComponentsInChildren<BoxCollider>())
                    if (col.name == "Col_Post" && br != null && br.bounds.Intersects(col.bounds)) { bad += $"tablita de {board.parent.parent.name} tapada por el parante "; break; }
            }
            int thick = 0;
            foreach (var plaque in Object.FindObjectsByType<SpellSimulator.Lab.SealPlaque>(FindObjectsSortMode.None))
                foreach (var line in plaque.GetComponentsInChildren<LineRenderer>())
                    if (line.widthMultiplier * Mathf.Abs(line.transform.lossyScale.x) > 0.0035f) { thick++; break; }
            if (thick > 0) bad += $"{thick} hojitas con tinta gruesa ";
            Check(bad.Length == 0, $"tutoriales externos (tutoext30): fogata, aro, piedrita, {hints} tablitas y tinta de las hojitas bien{(bad.Length > 0 ? ", mal: " + bad : "")}");
        }

        /// <summary>
        /// tutoext30 fase B: los ejercicios nuevos de viento y agua tienen su atril (lienzo, hojita y tablita en los juguetes), el laboratorio del
        /// lago quedo pegado a la orilla (factor de lago <= 1,5 y atriles en seco) y los barquitos siguen al alcance del chorro.
        /// </summary>
        private static void CheckTutorialPhaseB30()
        {
            string bad = "";
            foreach (string id in new[] { "wind_pull", "toy_whirl", "toy_breath", "toy_wall", "water_jet", "toy_downpour", "toy_wave", "toy_boats" })
                if (GameObject.Find("TutCanvas_" + id) == null) bad += id + " (sin atril) ";
            var pull = GameObject.Find("TutCanvas_wind_pull");
            var leaf = GameObject.Find("WindField_Leaf_6");
            if (pull != null && leaf != null)
            {
                float d = Vector3.Distance(pull.transform.position, leaf.transform.position);
                var lr = leaf.GetComponent<SpellSimulator.Reactions.ElementReactive>();
                if (d > 2.2f) bad += $"hoja de viento a {d:0.0} m del atril del viento que agarra ";
                if (lr == null || lr.Element != SpellSimulator.Compiler.ElementType.Wind) bad += "hoja del pasto sin elemento viento ";
            }
            else bad += "hoja de viento (falta) ";
            var lab = GameObject.Find("Struct_WaterLab");
            if (lab != null)
            {
                float factor = SpellSimulator.World.Map.ValleyShape.LakeFactor(lab.transform.position.x, lab.transform.position.z);
                if (factor > 1.5f) bad += $"laboratorio del lago a factor {factor:0.00} (pide <= 1,5) ";
                foreach (string id in new[] { "water_jet", "toy_downpour", "toy_wave", "toy_boats" })
                {
                    var canvas = GameObject.Find("TutCanvas_" + id);
                    if (canvas != null && SpellSimulator.World.Map.ValleyShape.Height(canvas.transform.position.x, canvas.transform.position.z) < SpellSimulator.World.Map.ValleyShape.WaterLevel + 0.1f)
                        bad += id + " (atril en el agua) ";
                }
                foreach (string boat in new[] { "Boat_0", "Boat_1", "Boat_2", "Boat_3" })
                {
                    var b = GameObject.Find(boat);
                    if (b == null || Vector3.Distance(b.transform.position, lab.transform.position) > 16f) bad += boat + " (lejos del laboratorio) ";
                }
            }
            else bad += "laboratorio del lago (falta) ";
            Check(bad.Length == 0, $"tutoriales externos fase B (tutoext30): viento que agarra, remolino, aliento, muro, chorro con barquitos, aguacero y ola con atril{(bad.Length > 0 ? ", mal: " + bad : "")}");
        }

        /// <summary>
        /// Traza unificada (Docs/TRAZA_UNIFICADA_PLAN.md): cada lienzo de tutorial sabe que sigilo ensenia y usa el color de esa sigilo de la
        /// paleta unica; cada atril de las zonas tiene su hojita (SealPlaque) con la misma tinta.
        /// </summary>
        private static void CheckTraceGuideColors()
        {
            int n = 0, bad = 0;
            string firstBad = "";
            foreach (var g in Object.FindObjectsByType<SpellSimulator.Lab.TutorialPaperGuide>(FindObjectsSortMode.None))
            {
                n++;
                string s = g.GuideSigil;
                bool ok = SpellSimulator.World.TraceGuidePalette.Known(s) && g.GuideColor == SpellSimulator.World.TraceGuidePalette.For(s);
                if (!ok) { bad++; if (firstBad.Length == 0) firstBad = $"{g.name} (sigilo «{s}»)"; }
            }
            int sheets = Object.FindObjectsByType<SpellSimulator.Lab.SealPlaque>(FindObjectsSortMode.None).Length;
            Check(n > 0 && bad == 0 && sheets > 0, $"traza unificada: {n} lienzos con el color de su sigilo, {sheets} hojitas en las zonas" +
                (bad > 0 ? $", sin color de la paleta: {bad} (primero {firstBad})" : ""));
        }

        /// <summary>
        /// Torre, piso 1: RECARGAR (vaciar la pluma del pedestal y recargarla en su tintero prende el farolito) y BORRAR (el papel trae 2 rayas
        /// de mas; sacarlas con deshacer, sin tocar el dibujo, prende el farolito; el rearme y el papel vacio vuelven a armar el ejercicio).
        /// </summary>
        private static void CheckTowerEraseRefill()
        {
            var erase = Object.FindFirstObjectByType<SpellSimulator.Lab.TutorialEraseStation>();
            var refill = Object.FindFirstObjectByType<TutorialRefillStation>();
            if (erase == null || refill == null || erase.Exercise == null || refill.Exercise == null)
            {
                Check(false, $"torre: estaciones de BORRAR ({erase != null}) y RECARGAR ({refill != null}) con su ejercicio (necesitan Build)");
                return;
            }
            // BORRAR
            var dc = erase.GetComponent<DrawingCanvas>();
            erase.Exercise.Rearm();
            erase.Seed();
            int extras0 = erase.ExtrasLeft, keep0 = erase.KeepLeft;
            // torre23: la tinta de ejemplo con el ancho de la pluma media (antes, el pincel por defecto: demasiado gruesa).
            bool thinInk = dc.Session.Strokes.Count > 0;
            foreach (var st in dc.Session.Strokes) if (Mathf.Abs(st.Width - SpellSimulator.Lab.TutorialEraseStation.SeedInkWidth) > 1e-5f) thinInk = false;
            erase.Step();
            bool pending = !erase.Exercise.Done;
            dc.Session.UndoLastStroke();
            dc.Session.UndoLastStroke();
            dc.Redraw();
            erase.Step();
            bool erased = erase.Exercise.Done && erase.KeepLeft == keep0;
            erase.Exercise.Rearm();
            erase.Step();
            bool rearmed = erase.ExtrasLeft == 2 && !erase.Exercise.Done;
            dc.Clear();
            erase.Step();
            bool reseeded = erase.ExtrasLeft == 2 && erase.KeepLeft > 0 && !erase.Exercise.Done;

            // RECARGAR: la pluma y el tintero del pedestal.
            PhysicalTool pen = null;
            Inkwell well = null;
            float bestPen = 1.5f, bestWell = 1.5f;
            foreach (var tool in Object.FindObjectsByType<PhysicalTool>(FindObjectsSortMode.None))
            {
                float d = Vector3.Distance(tool.transform.position, refill.transform.position);
                if (tool.UsesInk && d < bestPen) { bestPen = d; pen = tool; }
            }
            foreach (var w in Object.FindObjectsByType<Inkwell>(FindObjectsSortMode.None))
            {
                float d = Vector3.Distance(w.transform.position, refill.transform.position);
                if (d < bestWell) { bestWell = d; well = w; }
            }
            bool lit = false;
            float got = 0f;
            if (pen != null && well != null)
            {
                refill.Exercise.Rearm();
                pen.DrainInk();
                got = pen.RefillFrom(well);
                lit = refill.Exercise.Done;
                refill.Exercise.Rearm();
            }
            Check(extras0 == 2 && keep0 > 0 && pending && erased && rearmed && reseeded && lit && thinInk,
                $"torre: BORRAR (rayas {extras0}, dibujo {keep0}, pendiente {pending}, deshacer 2 y farolito {erased}, rearme {rearmed}, papel vacio rearma {reseeded}, tinta de pluma media {thinInk}) " +
                $"y RECARGAR (pluma {pen != null}, tintero {well != null}, recargo {got:F0}, farolito {lit})");
        }

        /// <summary>
        /// Torre, tanda tutoriales-torre2 (Tamara, build c8d8a002). Piso 2: los objetos que arrancan flotando estan fijados, dejar uno flotando
        /// en el cubo de la estacion 1 prende su farolito (y apoyado, no), la caja de ejemplo arranca apoyada (flotar14), la pila tiene 4 cajas y la diana tiene alfombra de tiro con 3 cajitas.
        /// Piso 1: las 5 estaciones van en orden desde la llegada (pluma y tinta, 3 calcos, borrar), RECARGAR tiene la pluma fantasma y el
        /// atril de la tierra es el caballete chico de KI-198 (papel de 0,45 m a 1,30 m, sin Movable).
        /// </summary>
        private static void CheckTowerTutorial2()
        {
            var tutorial = Object.FindFirstObjectByType<TowerTutorial>(FindObjectsInactive.Include);
            var pin = Object.FindFirstObjectByType<TutorialPinStation>();
            if (tutorial == null || pin == null || pin.Exercise == null)
            {
                Check(false, $"torre 2: estacion FLOTAR del piso 2 ({pin != null}) (necesita Build)");
                return;
            }
            Transform t = tutorial.transform;
            float fh = SpellSimulator.EditorTools.Map.TowerBuilder.FloorHeight;

            // Piso 2: flotantes, cubo y pila. Solo los del tutorial (bajo TutorialProps): desde Ambiente 6 los papeles del Archivo
            // tambien arrancan flotando y el conteo daba 7 (KI-216).
            var props = t.Find(SpellSimulator.EditorTools.Map.MapTutorial.PropsName);
            var floaters = System.Array.FindAll(Object.FindObjectsByType<StartsFloating>(FindObjectsSortMode.None), f => props != null && f.transform.IsChildOf(props));
            int pinnedAtStart = 0;
            foreach (var f in floaters) if (f.TryGetComponent(out PinnedBody _)) pinnedAtStart++;
            // flotar14: la caja de ejemplo arranca apoyada (sin StartsFloating ni PinnedBody), cerca del piso y fuera del cubo.
            var exampleBox = props != null ? props.Find(SpellSimulator.EditorTools.Map.MapTutorial.ExampleBoxName) : null;
            bool boxRests = exampleBox != null && exampleBox.GetComponent<StartsFloating>() == null && exampleBox.GetComponent<PinnedBody>() == null
                && exampleBox.TryGetComponent(out Rigidbody boxRb) && !boxRb.isKinematic && boxRb.useGravity
                // pisos24 (Tamara): apoyada sobre la tapa del pedestal del cubo (0,9 m), justo debajo del cubo, no en el piso del pasillo.
                && Mathf.Abs(exampleBox.position.y - (pin.transform.position.y - SpellSimulator.EditorTools.Map.MapTutorial.PinCubeY + 0.9f)) < 0.15f
                && new Vector2(exampleBox.position.x - pin.transform.position.x, exampleBox.position.z - pin.transform.position.z).magnitude < 0.35f;
            bool restDoesNot = false, floatCounts = false;
            if (floaters.Length > 0)
            {
                var rb = floaters[0].GetComponent<Rigidbody>();
                Vector3 home = rb.position;
                Quaternion homeRot = rb.rotation;
                pin.Exercise.Rearm();
                PinnedBody.Unpin(rb);
                rb.isKinematic = false;
                rb.position = pin.transform.position;
                floaters[0].transform.position = pin.transform.position;
                Physics.SyncTransforms();
                restDoesNot = !pin.Step() && !pin.Exercise.Done;     // en el cubo pero sin fijar (cayendo): no cuenta
                PinnedBody.Pin(rb, false, true);
                floatCounts = pin.Step() && pin.Exercise.Done;
                pin.Exercise.Rearm();
                PinnedBody.Unpin(rb);
                floaters[0].transform.SetPositionAndRotation(home, homeRot);
                rb.position = home;
                rb.rotation = homeRot;
                PinnedBody.Pin(rb, false, true);
            }
            int pile = 0, throwBoxes = 0;
            bool oldGone = props != null && props.Find("TutorialCrate_C") == null && props.Find("TutorialBarrel") == null && props.Find("Practice_BigBox") == null;
            if (props != null)
                for (int i = 0; i < props.childCount; i++)
                {
                    string n = props.GetChild(i).name;
                    if (n.StartsWith("TutorialCrate_") || n == "TutorialBox_A" || n == "TutorialBox_B") pile++;
                    if (n.StartsWith("Throw_Box_")) throwBoxes++;
                }
            var target = Find("Exercise_Target");
            var targetCol = target != null ? target.GetComponent<BoxCollider>() : null;
            bool bigTarget = targetCol != null && targetCol.size.x >= 1.25f && Find("Tutorial_ThrowMat") != null;
            // pisos22: estaciones del piso 2 en el orden del camino desde la escalera (antihorario, por la baranda) hasta la pila, con un cartel de
            // madera fijo detras de cada una, el cerco abierto frente a la diana, el estante que corta el atajo y la guia de faroles.
            bool grabOrdered = true;
            float grabLast = -1f;
            foreach (string n in new[] { "Exercise_Grab_Pedestal", "Exercise_Pin", "Exercise_Upright", "Exercise_Target", "TutorialCrate_A" })
            {
                var go = Find(n);
                if (go == null) { grabOrdered = false; break; }
                Vector3 p = t.InverseTransformPoint(go.transform.position);
                float along = SpellSimulator.World.Map.GrabFloorRules.AlongPath(Mathf.Atan2(p.z, p.x) * Mathf.Rad2Deg);
                grabOrdered &= along > grabLast;
                grabLast = along;
            }
            int grabSigns = 0;
            foreach (string n in new[] { "Note_Tutorial_Grab", "Note_Tutorial_Pin", "Note_Tutorial_Upright", "Note_Tutorial_Target", "Note_Tutorial_Pile" })
            {
                var sign = Find(n);
                if (sign != null && sign.GetComponent<FloatingNote>() == null) grabSigns++;
            }
            bool layout2 = Find("Tutorial_Shelf_2") != null && Find("Tutorial_Fence_2") == null && Find("Grab_Far_Pot") != null
                && Find("Tutorial_Runner_2") == null && Find("Exercise_Float") == null;
            var guide2 = Find(SpellSimulator.EditorTools.Map.MapTutorial.GuideName2)?.GetComponent<TutorialFloorGuide>();
            int lights2 = 0;
            for (int i = 1; i <= 5; i++) if (Find($"Tutorial_Guide_2_{i}")?.GetComponent<Light>() != null) lights2++;
            Check(grabOrdered && grabSigns == 5 && layout2 && guide2 != null && guide2.StepCount == 5 && lights2 == 5,
                $"torre 2, piso 2: estaciones en el orden del camino hasta la pila ({grabOrdered}), carteles fijos {grabSigns}/5, estante y maceta de lejos, sin cerco ni sendero viejo ({layout2}), " +
                $"guia ({guide2 != null}, {guide2?.StepCount ?? 0}/5 estaciones), faroles {lights2}/5");
            // piso2-23 (Tamara probo una build con el piso 2 viejo): una sola estacion de lienzo y las estaciones en los angulos del plano v3c
            // (Docs/Torre/v3c/piso2.svg), con tolerancia. Los angulos van escritos aca a proposito: si alguien cambia GrabFloorRules sin
            // actualizar el plano, falla.
            int paperSteps = 0;
            foreach (var ex in tutorial.GetComponentsInChildren<TutorialExercise>(true))
            {
                float floorY = t.InverseTransformPoint(ex.transform.position).y;
                if ((ex.Mode == TutorialExercise.Kind.Float || ex.Mode == TutorialExercise.Kind.Upright) && floorY > 9.5f && floorY < 14f) paperSteps++;
            }
            // Medido (smoke29): la hoja es un PhysicalCanvas y, al agarrarla o soltarla, se desprende de TutorialProps (SetParent(null)): contarla
            // como hija de props daba 0. Se cuenta por nombre en la escena del mapa y por la altura del piso 2.
            int paperSheets = 0;
            var paperScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var sheetCanvas in Object.FindObjectsByType<PhysicalCanvas>(FindObjectsSortMode.None))
            {
                if (sheetCanvas.gameObject.scene != paperScene) continue;
                float floorY = t.InverseTransformPoint(sheetCanvas.transform.position).y;
                if (sheetCanvas.name.StartsWith("Exercise_") && sheetCanvas.name.EndsWith("_Paper") && floorY > 9.5f && floorY < 14f) paperSheets++;
            }
            string v3cWrong = "";
            foreach (var (n, angle) in new[] { ("Exercise_Grab_Pedestal", 339f), ("Exercise_Pin", 40f), ("Exercise_Upright", 80f), ("Exercise_Target", 125f), ("TutorialCrate_A", 198f) })
            {
                var go = Find(n);
                if (go == null) { v3cWrong += $" {n}: falta"; continue; }
                Vector3 p = t.InverseTransformPoint(go.transform.position);
                float at = Mathf.Repeat(Mathf.Atan2(p.z, p.x) * Mathf.Rad2Deg, 360f);
                if (Mathf.Abs(Mathf.DeltaAngle(at, angle)) > 6f) v3cWrong += $" {n}: {at:F0}° (plano {angle:F0}°)";
            }
            var diagPaper = Find("Exercise_Upright_Paper");
            string paperDiag = diagPaper == null ? " [Exercise_Upright_Paper: no existe/inactivo]"
                : $" [Exercise_Upright_Paper: padre {(diagPaper.transform.parent != null ? diagPaper.transform.parent.name : "ninguno")}, y local {t.InverseTransformPoint(diagPaper.transform.position).y:F2}, props {(props != null)}]";
            Check(paperSteps == 1 && paperSheets == 1 && v3cWrong.Length == 0,
                $"torre 2, piso 2 como el plano v3c: estaciones de lienzo {paperSteps}/1, papeles {paperSheets}/1{paperDiag}, angulos" + (v3cWrong.Length == 0 ? " ok (±6°)" : ":" + v3cWrong));
            // pisos22 (Tamara): la estacion 1 de cada piso se ve al bajar la escalera: a 1-2 m del pie y a menos de 25° de la direccion de llegada.
            foreach (var (floor, n) in new[] { (1, "StudyTable"), (2, "Exercise_Grab_Pedestal") })
            {
                var st1 = Find(n);
                bool inView = false;
                float dist = -1f, off = -1f;
                if (st1 != null)
                {
                    Vector3 p = t.InverseTransformPoint(st1.transform.position);
                    var xz = new Vector2(p.x, p.z);
                    dist = SpellSimulator.World.Map.TowerArrivalRules.Distance(xz);
                    off = SpellSimulator.World.Map.TowerArrivalRules.OffAxis(xz);
                    inView = SpellSimulator.World.Map.TowerArrivalRules.InView(xz);
                }
                Check(inView, $"torre 2, piso {floor}: la estacion 1 ({n}) se ve al bajar la escalera: a {dist:F2} m del pie (1-2) y {off:F1}° de la llegada (≤25)");
            }
            Check(floaters.Length == 3 && pinnedAtStart == 3 && boxRests && restDoesNot && floatCounts && oldGone && pile == 4 && throwBoxes == 3 && bigTarget,
                $"torre 2, piso 2: flotantes {pinnedAtStart}/{floaters.Length} fijados (3), caja de ejemplo apoyada {boxRests}, en el cubo sin fijar no cuenta {restDoesNot} y flotando si {floatCounts}, " +
                $"pila de 4 ({pile}, sin la caja C ni el barril {oldGone}), diana grande con alfombra {bigTarget} y {throwBoxes} cajitas" +
                // smoke16: con 4 flotantes y la caja sin apoyar, la escena es anterior a flotar14 (la caja de ejemplo flotaba): regenerar el mapa.
                (floaters.Length == 4 && !boxRests ? " · ESCENA VIEJA: la caja de ejemplo todavia flota (anterior a flotar14), correr MapBuilder.Build()" : ""));

            // Piso 1 (pisos22): 7 estaciones en el orden del camino desde la escalera (antihorario, sobre la baranda), atriles de 45° con su
            // cartel detras, pista de la pluma, atril final con el pedestal de la piedra, cuerdas, faroles de guia y la cortina por guion.
            string[] order = { "Tutorial_Refill", SpellSimulator.EditorTools.Map.MapTutorial.BookStationName, "Trace_Earth", "Trace_Column", "Trace_Ring", "Tutorial_Erase", "Easel_Earth_Canvas" };
            float last = -1f;
            bool ordered = true;
            foreach (string n in order)
            {
                var go = Find(n);
                if (go == null) { ordered = false; break; }
                Vector3 p = t.InverseTransformPoint(go.transform.position);
                float along = SpellSimulator.World.Map.TutorialLecternRules.AlongPath(Mathf.Atan2(p.z, p.x) * Mathf.Rad2Deg);
                ordered &= along > last;
                last = along;
            }
            int tilted = 0;
            foreach (string n in new[] { "Trace_Earth_Paper", "Trace_Column_Paper", "Trace_Ring_Paper", "Tutorial_Erase_Paper", "Easel_Earth_Canvas" })
            {
                var paper = Find(n);
                if (paper == null) continue;
                float up = Vector3.Angle(-paper.transform.forward, Vector3.up);   // la cara con tinta (-Z) mira arriba, a 45°
                if (Mathf.Abs(up - SpellSimulator.World.Map.TutorialLecternRules.Tilt) < 3f && paper.GetComponent<PhysicalCanvas>() == null) tilted++;
            }
            int signs = 0;
            foreach (string n in new[] { "Note_Tutorial_Refill", "Note_Tutorial_Book", "Note_Tutorial_TraceEarth", "Note_Tutorial_TraceColumn", "Note_Tutorial_TraceRing", "Note_Tutorial_Erase", "Note_Tutorial_Final" })
                if (Find(n) != null) signs++;
            bool dipHint = Object.FindFirstObjectByType<TutorialDipHint>() != null;
            var easel = Find("Easel_Earth");
            var easelCanvas = Find("Easel_Earth_Canvas");
            var easelDc = easelCanvas != null ? easelCanvas.GetComponent<DrawingCanvas>() : null;
            float easelSide = easelDc != null ? Mathf.Min(easelDc.WorldSize.x, easelDc.WorldSize.y) : 0f;
            float easelY = easelCanvas != null ? t.InverseTransformPoint(easelCanvas.transform.position).y - fh : 0f;
            bool smallEasel = easel != null && easel.GetComponent<Movable>() == null && Mathf.Abs(easelSide - SpellSimulator.EditorTools.Map.MapTutorialStations.CanvasSize) < 0.03f
                && Mathf.Abs(easelY - SpellSimulator.World.Map.TutorialLecternRules.PaperCenterY) < 0.08f && Find("Easel_Earth_Catch") != null;
            // pisos24: en vez de la cortina, una puerta con bisagra (HingeJoint), traba (pasador) y Movable (se agarra, pero trabada no se abre).
            var stoneDoorGo = Find(SpellSimulator.EditorTools.Map.MapTutorial.StoneDoorName);
            var stoneDoor1 = stoneDoorGo != null ? stoneDoorGo.GetComponent<StoneDoor>() : null;
            bool doorBuilt = stoneDoor1 != null && stoneDoorGo.GetComponent<HingeJoint>() != null && stoneDoor1.Bolt != null && stoneDoorGo.GetComponent<Movable>() != null
                && Find("TutorialCloth") == null && Find("Tutorial_Fence_1") == null && Find("Tutorial_Rugs_1") == null && Find(SpellSimulator.EditorTools.Map.MapTutorial.RopeRingName) != null;
            // pisos24 (Tamara): ningun atril de dibujo del piso 1 sin plantilla. Los calcos y el atril 7 llevan TutorialPaperGuide con su glifo
            // (el 7, el sello de Tierra con su circulo); el de borrar trae el dibujo hecho (TutorialEraseStation).
            string noTemplate = "";
            foreach (var (n, glyph) in new[] { ("Trace_Earth_Paper", "earth"), ("Trace_Column_Paper", "column"), ("Trace_Ring_Paper", SpellSimulator.Lab.TutorialPaperGuide.RingId),
                ("Easel_Earth_Canvas", "earth"), ("Tutorial_Erase_Paper", "") })
            {
                var paperGo = Find(n);
                var pg = paperGo != null ? paperGo.GetComponent<SpellSimulator.Lab.TutorialPaperGuide>() : null;
                bool ok = glyph.Length == 0 ? paperGo != null && paperGo.GetComponent<SpellSimulator.Lab.TutorialEraseStation>() != null
                    : pg != null && pg.GlyphId == glyph;
                if (!ok) noTemplate += " " + n;
            }
            var floorGuide = Find(SpellSimulator.EditorTools.Map.MapTutorial.GuideName)?.GetComponent<TutorialFloorGuide>();
            // Medido (smoke29): fuera del tutorial las cuerdas estan abajo A PROPOSITO (TutorialFloorGuide: active && ...). El estado del tutorial
            // depende del perfil guardado del Editor; para contar las cuerdas se lo arma como una partida nueva.
            var ropeTutorial = TowerTutorial.Instance;
            bool ropeArmed = ropeTutorial != null && !ropeTutorial.IsActive;
            if (ropeArmed) ropeTutorial.Begin();
            if (floorGuide != null) floorGuide.Refresh();
            int ropes = 0, guideLights = 0, skipSigns = floorGuide != null ? floorGuide.HiddenSkipSigns : 0;
            for (int i = 1; i <= 7; i++)
            {
                if (Find($"Tutorial_Rope_1_{i}") != null) ropes++;
                if (Find($"Tutorial_Guide_1_{i}")?.GetComponent<Light>() != null) guideLights++;
            }
            bool oldCardsGone = Find("Note_Tutorial_Ink") == null && Find("Note_Tutorial_Cloth") == null;
            bool earthGone = true;
            foreach (var lb in Object.FindObjectsByType<SpellSimulator.Learning.LibraryBook>(FindObjectsSortMode.None)) if (lb.BookId == "earth-primer") earthGone = false;
            Check(ordered && tilted == 5 && signs == 7 && dipHint && smallEasel && doorBuilt && noTemplate.Length == 0,
                $"torre 2, piso 1: estaciones en el orden del camino ({ordered}), atriles a 45° {tilted}/5, carteles {signs}/7, pluma fantasma en el tintero ({dipHint}), " +
                $"atril final (lado {easelSide:F2} m, centro a {easelY:F2} m, con pedestal de la piedra {smallEasel}), plantillas en todos los atriles" + (noTemplate.Length == 0 ? " ok" : ", faltan:" + noTemplate) + $", puerta con bisagra, traba y circulo de sogas sin macetas ni alfombras ({doorBuilt})");
            // tanda29: se deja el tutorial como estaba (armado, la reja de la terraza cambia la prueba del vidrio).
            if (ropeArmed) { ropeTutorial.Skip(); if (floorGuide != null) floorGuide.Refresh(); }
            Check(floorGuide != null && floorGuide.StepCount == 7 && ropes == 6 && guideLights == 7 && skipSigns == 7 && oldCardsGone && earthGone,
                $"torre 2, piso 1: guia ({floorGuide != null}, {floorGuide?.StepCount ?? 0}/7 estaciones), cuerdas {ropes}/6 [tutorial activo {TowerTutorial.Instance != null && TowerTutorial.Instance.IsActive}, cuerdas arriba {(floorGuide != null ? (floorGuide.RopeUp(0) ? 1 : 0) + (floorGuide.RopeUp(1) ? 1 : 0) + (floorGuide.RopeUp(2) ? 1 : 0) : -1)}/3 primeras], faroles {guideLights}/7, avisos apagados {skipSigns}/7, " +
                $"sin los carteles sueltos viejos ({oldCardsGone}), sin el tomo de la tierra ({earthGone})");
            CheckTowerWalkways(t);
        }

        /// <summary>
        /// pisos24 (Tamara: «falta lugar para caminar»): en el piso 2 no queda ninguna silla y por las estaciones de los dos pisos hay un pasillo
        /// libre de al menos 1,2 m (una capsula de 1,2 m de diametro a lo largo del recorrido no toca nada; las cuerdas entre estaciones se saltan
        /// y caen, no cuentan).
        /// </summary>
        private static void CheckTowerWalkways(Transform tower)
        {
            int chairs = 0;
            foreach (var m in Movable.All)
            {
                if (m == null || !m.name.StartsWith("Chair")) continue;
                Vector3 p = tower.InverseTransformPoint(m.transform.position);
                if (p.y > 9f && p.y < 14.5f && new Vector2(p.x, p.z).magnitude < SpellSimulator.EditorTools.Map.TowerBuilder.InnerRadius) chairs++;
            }
            float width = SpellSimulator.World.Map.TutorialLecternRules.MinAisle, fh = SpellSimulator.EditorTools.Map.TowerBuilder.FloorHeight;
            string floor1 = AisleBlockers(tower, fh, 2.25f, 15f, 185f, width);
            string floor2 = AisleBlockers(tower, fh * 2f, 2.5f, -20f, 200f, width);
            Check(chairs == 0 && floor1.Length == 0 && floor2.Length == 0,
                $"torre 2, pasillos: sin silla en el piso 2 ({chairs}), pasillo libre de {width:F1} m por las estaciones del piso 1" + (floor1.Length == 0 ? " ok" : ":" + floor1) +
                " y del piso 2" + (floor2.Length == 0 ? " ok" : ":" + floor2) + " (necesita Build)");
        }

        /// <summary>Lo que toca una capsula de <paramref name="width"/> m de diametro a lo largo del arco de radio r (cada 5°), salvo el jugador y las cuerdas entre estaciones.</summary>
        private static string AisleBlockers(Transform tower, float floorY, float r, float fromDeg, float toDeg, float width)
        {
            float half = width * 0.5f;
            var seen = new HashSet<Collider>();
            var sb = new StringBuilder();
            for (float a = fromDeg; a <= toDeg + 0.01f; a += 5f)
            {
                Vector3 c = tower.TransformPoint(SpellSimulator.EditorTools.Map.TowerBuilder.Polar(r, a, floorY));
                Vector3 p0 = c + Vector3.up * (half + 0.05f), p1 = c + Vector3.up * 1.7f;
                foreach (var col in Physics.OverlapCapsule(p0, p1, half, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (col == null || !seen.Add(col)) continue;
                    if (col is CharacterController || col.GetComponentInParent<PlayerMovement>() != null) continue;
                    Transform tr = col.transform;
                    bool stationRope = false;
                    for (Transform k = tr; k != null; k = k.parent) if (k.name.StartsWith("Tutorial_Rope_1_")) { stationRope = true; break; }
                    if (stationRope) continue;
                    sb.Append(' ').Append(col.name).Append(" a ").Append(Mathf.Repeat(a, 360f).ToString("F0")).Append('°');
                }
            }
            return sb.ToString();
        }

        /// <summary>
        /// KI-169: en un atril del Archivo (plantilla visible) la plantilla esta pintada en el papel, la tinta del jugador queda ENCIMA
        /// (el pixel bajo un trazo propio es del color de la tinta, no de la plantilla) y lanzar el sello pedido prende el farolito.
        /// </summary>
        private static void CheckTutorialGuideInkAndLamp()
        {
            var bench = Object.FindFirstObjectByType<LabSealBench>();
            var caster = Object.FindFirstObjectByType<SpellSimulator.Casting.SpellCaster>();
            SpellSimulator.Lab.TutorialPaperGuide guide = null;
            string stationName = "";
            foreach (string st in SpellSimulator.World.Map.TutorialChallenges.Stations())
            {
                if (!st.StartsWith("archive")) continue;
                var go = GameObject.Find(SpellSimulator.World.Map.TutorialChallenges.CanvasName(st));
                var g = go != null ? go.GetComponent<SpellSimulator.Lab.TutorialPaperGuide>() : null;
                if (g != null && g.GhostVisible) { guide = g; stationName = st; break; }
            }
            if (guide == null || bench == null || caster == null) { Check(false, $"tutoriales KI-169: falta un atril del Archivo con plantilla visible (banco {bench != null}, caster {caster != null})"); return; }
            var dc = guide.GetComponent<DrawingCanvas>();
            var strokes = SpellSimulator.Lab.TutorialPaperGuide.PageStrokes(bench, guide.CurrentPage);
            Vector2 iso = dc.UvToIsotropic;
            // Un punto de la plantilla (mitad del trazo mas largo) y una esquina de papel limpio.
            List<Vector2> longest = strokes[0];
            foreach (var s in strokes) if (s.Count > longest.Count) longest = s;
            Vector2 onGhost = LabSealBenchMath.SquareToCanvasUv(longest[longest.Count / 2], iso);
            dc.Clear();
            Color paper = DarkestAround(dc, new Vector2(0.04f, 0.04f));
            Color ghost = DarkestAround(dc, onGhost);
            dc.Session.AddStroke(new SpellSimulator.Core.Stroke(new List<Vector2> { onGhost + new Vector2(-0.06f, 0f), onGhost + new Vector2(0.06f, 0f) }));
            dc.Redraw();
            Color inked = DarkestAround(dc, onGhost);
            Material brush = dc.BrushMaterial;
            Color ink = brush != null && brush.HasProperty("_InkColor") ? brush.GetColor("_InkColor") : Color.black;
            bool ghostPainted = dc.HasUnderlay && Dist(ghost, paper) > 0.08f;
            bool inkOnTop = Dist(inked, ink) < 0.12f && Dist(inked, ghost) > 0.2f;
            // Farolito: el sello pedido, dibujado como la plantilla, lo prende.
            dc.Clear();
            foreach (var s in strokes)
            {
                var pts = new List<Vector2>(s.Count);
                foreach (var p in s) pts.Add(LabSealBenchMath.SquareToCanvasUv(p, iso));
                dc.Session.AddStroke(new SpellSimulator.Core.Stroke(pts));
            }
            dc.Redraw();
            var ir = caster.Cast(dc);
            Transform glow = guide.transform.parent != null ? guide.transform.parent.Find("DoneGlow") : null;
            bool lit = guide.Done && glow != null && glow.gameObject.activeSelf;
            dc.Clear();
            bool ghostKept = dc.HasUnderlay;
            Check(ghostPainted && inkOnTop && lit && ghostKept,
                $"tutoriales KI-169 ({stationName}): plantilla en el papel {ghostPainted} (papel {Fmt(paper)}, plantilla {Fmt(ghost)}), tinta encima {inkOnTop} ({Fmt(inked)} vs tinta {Fmt(ink)}), " +
                $"farolito al lanzar {lit} (sale {ir.sigilId}, valido {ir.valid}), plantilla sigue tras borrar {ghostKept}");
        }

        private static float Dist(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);
        private static string Fmt(Color c) => $"{c.r:F2},{c.g:F2},{c.b:F2}";

        /// <summary>Pixel mas oscuro de la textura del lienzo en un cuadradito de 9x9 alrededor de uv (lectura del harness, no del juego).</summary>
        private static Color DarkestAround(DrawingCanvas dc, Vector2 uv)
        {
            RenderTexture rt = dc.GetRenderTexture();
            if (rt == null) return Color.magenta;
            const int n = 9;
            int x = Mathf.Clamp(Mathf.RoundToInt(uv.x * rt.width) - n / 2, 0, rt.width - n);
            int y = Mathf.Clamp(Mathf.RoundToInt(uv.y * rt.height) - n / 2, 0, rt.height - n);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(x, y, n, n), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            Color best = Color.white;
            float bestSum = 9f;
            foreach (Color c in tex.GetPixels())
            {
                float sum = c.r + c.g + c.b;
                if (sum < bestSum) { bestSum = sum; best = c; }
            }
            Object.DestroyImmediate(tex);
            return best;
        }

        /// <summary>
        /// plumas26: cada lienzo de tutorial (atriles de practica con guia, atriles del piso de dibujo y caballetes de la planta baja) tiene una
        /// pluma a menos de <see cref="SpellSimulator.EditorTools.Map.PenRests.MaxCanvasDistance"/> m, y las plumas de los portaplumas vuelven
        /// a su lugar (Respawnable) y quedan apoyadas (no cayeron por debajo de su bandeja).
        /// </summary>
        private static void CheckTutorialPens()
        {
            var pens = new List<Vector3>();
            int rests = 0, fallen = 0;
            var penScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var tool in Object.FindObjectsByType<PhysicalTool>(FindObjectsSortMode.None))
            {
                // smoke29: las copias de HarnessNearGrab (escenas aparte, descarga asincrona) no son del mapa.
                if (tool.Kind != PhysicalTool.ToolKind.Pen || tool.gameObject.scene != penScene) continue;
                pens.Add(tool.transform.position);
                if (!tool.name.StartsWith(SpellSimulator.EditorTools.Map.PenRests.PenPrefix)) continue;
                rests++;
                var rest = GameObject.Find(SpellSimulator.EditorTools.Map.PenRests.RestPrefix + tool.name.Substring(SpellSimulator.EditorTools.Map.PenRests.PenPrefix.Length));
                bool onTray = rest != null && tool.transform.position.y > rest.transform.position.y - 0.05f
                    && Vector3.Distance(tool.transform.position, rest.transform.position) < SpellSimulator.EditorTools.Map.PenRests.PostHeight + 0.3f;
                if (!onTray || tool.GetComponent<Respawnable>() == null) fallen++;
            }
            int canvases = 0;
            var far = new List<string>();
            foreach (var dc in Object.FindObjectsByType<DrawingCanvas>(FindObjectsSortMode.None))
            {
                string n = dc.name;
                if (dc.gameObject.scene != penScene) continue;
                bool tutorial = dc.GetComponent<TutorialPaperGuide>() != null || n.StartsWith("Easel_Earth") || n.StartsWith("Easel_Door")
                    || (n.EndsWith("_Paper") && (n.StartsWith("Trace_") || n.StartsWith("Tutorial_")));
                if (!tutorial) continue;
                canvases++;
                float best = float.MaxValue;
                Vector3 bestPen = default;
                // torre24: dentro de la torre queda un par de plumas por piso (no una por atril): a menos de 12 m y en el mismo piso (±2,5 m).
                var towerForPens = TowerTutorial.Instance;
                bool inTower = towerForPens != null && SpellSimulator.World.Map.TutorialRules.InsideTower(towerForPens.transform.InverseTransformPoint(dc.transform.position));
                foreach (var p in pens)
                {
                    float d = Vector3.Distance(p, dc.transform.position);
                    if (inTower && Mathf.Abs(p.y - dc.transform.position.y) > 2.5f) d = float.MaxValue;
                    if (d < best) { best = d; bestPen = p; }
                }
                if (best > (inTower ? 12f : SpellSimulator.EditorTools.Map.PenRests.MaxCanvasDistance))
                    far.Add($"{n} ({(best < float.MaxValue ? best.ToString("F1") : "-")} m, lienzo {dc.transform.position}, padre {(dc.transform.parent != null ? dc.transform.parent.name : "-")}, pluma {bestPen})");
            }
            Check(canvases > 0 && far.Count == 0, $"plumas26: los {canvases} lienzos de tutorial tienen una pluma a menos de 2 m"
                + (far.Count > 0 ? "; lejos: " + string.Join(", ", far) : ""));
            Check(rests > 0 && fallen == 0, $"plumas26: {rests} plumas en portaplumas, apoyadas y con Respawnable (caidas o sin respawn: {fallen})");
        }

        private static void CheckBrushbuddy()
        {
            if (PlayerPrefs.GetInt(SpellSimulator.World.Companion.BrushbuddySpawner.PrefKey, 1) == 0)
            {
                passed.Append("Brushbuddy apagado en PlayerPrefs (sin chequear); ");
                return;
            }
            var buddy = SpellSimulator.World.Companion.BrushbuddySpawner.Current;
            var player = SpellSimulator.Core.PlayerRegistry.Local;
            float dist = buddy != null && player != null && player.Root != null ? Vector3.Distance(buddy.transform.position, player.Root.position) : -1f;
            Check(buddy != null && buddy.GetComponentInChildren<Renderer>() != null && dist >= 0f && dist < 8f,
                $"Brushbuddy: aparece con su malla cerca del jugador ({dist:F1} m)");
            if (buddy == null || player == null || player.Root == null) return;

            // KI-160 «desaparece»: perdido lejos y bajo el piso, reaparece junto al jugador, con piso y sin pared en el medio.
            var body = buddy.GetComponent<Rigidbody>();
            body.position = player.Root.position + new Vector3(30f, -20f, 0f);
            buddy.transform.position = body.position;
            buddy.TeleportBehindPlayer();
            Vector3 feet = player.Root.position, at = buddy.transform.position;
            float back = Vector3.Distance(feet, at), dy = at.y - feet.y;
            bool wall = Physics.Linecast(feet + Vector3.up * 0.3f, at + Vector3.up * 0.3f, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)
                        && hit.rigidbody != body && !hit.collider.transform.IsChildOf(player.Root);
            var skinned = buddy.GetComponentInChildren<SkinnedMeshRenderer>();
            Check(back < 3f && Mathf.Abs(dy) < 1.3f && !wall && skinned != null && skinned.updateWhenOffscreen,
                $"Brushbuddy (KI-160): perdido, reaparece junto al jugador ({back:F1} m, altura {dy:F2} m, pared {wall}) y no se apaga por culling");
        }

        /// <summary>Espejo WHA (W4): uno de prueba frente a la camara se arma con su luna y prende el reflejo; de espaldas, no. Espejo falso
        /// (espejo18): sin camaras.</summary>
        /// <summary>
        /// dibujar30 (KI-251): se puede empezar un trazo en una mesa y sobre el espejo (la tinta queda sobre el vidrio), y un trazo largo en el
        /// suelo que cruza trozos del terreno no se corta. Misma puntería que la pluma (PhysicalTool.TryShootRay); medición completa: HarnessDrawSurfaces.
        /// </summary>
        private static void CheckDrawSurfaces30()
        {
            var pen = GameObject.Find("Pen") != null ? GameObject.Find("Pen").GetComponent<SpellSimulator.World.PhysicalTool>() : null;
            if (pen == null || SpellSimulator.World.Inscribable.Fallback == null) { Check(false, "dibujar30: sin Pen o sin superficie de reserva"); return; }
            // 1) una mesa
            string tableName = "-"; bool tableOk = false;
            foreach (var col in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (col.isTrigger || !col.name.EndsWith("Table") || col.attachedRigidbody != null) continue;
                Bounds b = col.bounds;
                if (b.size.y > 1.2f || b.size.x < 0.4f) continue;
                Vector3 top = new Vector3(b.center.x, b.max.y, b.center.z), eye = top + new Vector3(1.2f, 1f, 0f);
                tableName = col.name;
                tableOk = pen.TryShootRay(new Ray(eye, (top - eye).normalized), 5f, out _, out var tc, true) && tc != null;
                break;
            }
            SpellSimulator.World.Inscribable.ClearAll();
            Check(tableOk, $"dibujar30: se puede empezar un trazo sobre una mesa («{tableName}»)");

            // 2) el espejo
            GameObject go = null;
            try
            {
                var stylized = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Stylized.mat");
                go = SpellSimulator.EditorTools.Map.WhaMirror.Place("SmokeMirrorInk", null, stylized, new Vector3(0f, 300f, 0f), 0f, false);
                Physics.SyncTransforms();
                var m = go.GetComponentInChildren<SpellSimulator.World.PlanarMirror>();
                Vector3 c = m.transform.position, eye = c + m.transform.forward * 1.5f;
                bool ok = pen.TryShootRay(new Ray(eye, (c - eye).normalized), 5f, out _, out var mc, true) && mc != null;
                float gap = ok ? Vector3.Dot(mc.transform.position - c, m.transform.forward) : -1f;
                Check(ok && gap > 0f && gap < 0.02f, $"dibujar30: se puede dibujar sobre el espejo y la tinta queda sobre el vidrio (a {gap * 100f:F1} cm, lado {(ok ? mc.transform.lossyScale.x : 0f):F2} m)");
            }
            catch (System.Exception e) { Check(false, "dibujar30: espejo: " + e.Message); }
            finally { if (go != null) Object.DestroyImmediate(go); SpellSimulator.World.Inscribable.ClearAll(); }

            // 3) un trazo de 9 m en el suelo, cruzando trozos del terreno
            int steps = 0, fails = 0; var chunks = new HashSet<string>();
            bool found = false;
            for (float x0 = -60f; x0 <= 60f && !found; x0 += 10f)
                for (float z0 = -60f; z0 <= 60f && !found; z0 += 10f)
                {
                    float y0 = 0f; bool flat = true;
                    for (float d = 0f; d <= 9f && flat; d += 1f)
                    {
                        flat = Physics.Raycast(new Vector3(x0 + d, 300f, z0), Vector3.down, out RaycastHit g, 600f, ~0, QueryTriggerInteraction.Ignore)
                               && g.collider.name.StartsWith("TerrainCol_") && g.normal.y > 0.97f && g.point.y > SpellSimulator.World.Map.ValleyShape.WaterLevel + 0.3f;
                        if (d == 0f) y0 = g.point.y;
                        flat = flat && Mathf.Abs(g.point.y - y0) < 1.5f;
                    }
                    if (!flat) continue;
                    found = true;
                    DrawingCanvas first = null;
                    for (float d = 0f; d <= 9f; d += 0.25f)
                    {
                        Physics.Raycast(new Vector3(x0 + d, 300f, z0), Vector3.down, out RaycastHit g, 600f, ~0, QueryTriggerInteraction.Ignore);
                        chunks.Add(g.collider.name);
                        Vector3 eye = new Vector3(x0 + d - 2.5f, g.point.y + 1.7f, z0);
                        var ray = new Ray(eye, (g.point - eye).normalized);
                        bool hit = pen.TryShootRay(ray, 5f, out _, out var c, d == 0f, first);
                        steps++;
                        if (d == 0f) first = c;
                        if (!hit || c == null || c != first) fails++;
                    }
                }
            SpellSimulator.World.Inscribable.ClearAll();
            Check(found && fails == 0 && chunks.Count >= 2, $"dibujar30: un trazo de 9 m en el suelo no se corta ({fails} de {steps} pasos fallan, cruza {chunks.Count} trozos del terreno)");
        }

        private static void CheckMirror()
        {
            Camera cam = Camera.main;
            if (cam == null) { Check(false, "espejo WHA: no hay Camera.main"); return; }
            GameObject go = null;
            try
            {
                var stylized = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Stylized.mat");
                Vector3 fwd = cam.transform.forward; fwd.y = 0f; fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.forward;
                Vector3 at = cam.transform.position + fwd * 2f; at.y = cam.transform.position.y - 1.5f;
                float yaw = Quaternion.LookRotation(-fwd).eulerAngles.y;
                go = SpellSimulator.EditorTools.Map.WhaMirror.Place("SmokeMirror", null, stylized, at, yaw, false);
                var mirror = go.GetComponentInChildren<SpellSimulator.World.PlanarMirror>();
                bool front = false, back = true;
                if (mirror != null)
                {
                    for (int i = 0; i < 3; i++) mirror.Prepare();
                    front = mirror.IsRendering && go.GetComponentsInChildren<Camera>(true).Length == 0;
                    go.transform.rotation = Quaternion.LookRotation(fwd);
                    for (int i = 0; i < 40; i++) mirror.Prepare();
                    back = mirror.IsRendering;
                }
                Check(mirror != null && front && !back, $"espejo WHA: refleja de frente sin camaras ({front}) y se apaga de espaldas ({!back})");

                // espejo30: lo agarrado y los objetos sueltos frente al vidrio se reflejan (antes solo los cuerpos); la mano de PC la sigue el cuerpo.
                int heldShown = -1, looseShown = -1;
                if (mirror != null)
                {
                    go.transform.rotation = Quaternion.LookRotation(-fwd);
                    var held = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    var loose = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    try
                    {
                        held.transform.position = at + Vector3.up * 1.2f + fwd * -0.5f;
                        loose.transform.position = at + Vector3.up * 0.5f + fwd * -1f;
                        var rb = loose.AddComponent<Rigidbody>();
                        SpellSimulator.World.MirrorSubjects.SetHeld(0, held.transform);
                        for (int i = 0; i < 3; i++) mirror.Prepare();
                        heldShown = mirror.ReflectedProps;
                        Physics.SyncTransforms();
                        for (int i = 0; i < 12; i++) mirror.Prepare();
                        looseShown = mirror.ReflectedProps;
                    }
                    finally
                    {
                        SpellSimulator.World.MirrorSubjects.SetHeld(0, null);
                        Object.Destroy(held); Object.Destroy(loose);
                    }
                }
                var pcArms = SpellSimulator.Player.VrArmsRig.LocalPc;
                bool wrist = pcArms == null || (pcArms.TryGetPcWrist(false, out _) && pcArms.TryGetPcWrist(true, out _));
                Check(heldShown >= 1 && looseShown >= 2 && wrist,
                    $"espejo (espejo30): se reflejan lo agarrado ({heldShown} objeto) y una caja suelta ({looseShown} en total) y los brazos de PC dan la muñeca ({wrist})");
            }
            catch (System.Exception e) { Check(false, "espejo WHA: " + e.Message); }
            finally { if (go != null) Object.Destroy(go); }

            // El de la torre (planta baja, junto a la puerta) solo existe después de regenerar el mapa: si está, que tenga su luna.
            var placed = GameObject.Find(SpellSimulator.EditorTools.Map.WhaMirror.TowerName);
            if (placed != null)
            {
                var towerMirror = placed.GetComponentInChildren<SpellSimulator.World.PlanarMirror>();
                Check(towerMirror != null && placed.GetComponent<Collider>() != null,
                    "espejo WHA: el de la planta baja de la torre tiene luna con reflejo y colisión");
                // espejo18: el cuarto reflejado se hornea en el Build; una escena anterior solo refleja los cuerpos (aviso, no falla).
                if (towerMirror != null && !towerMirror.HasRoom)
                    Debug.LogWarning("[Smoke] espejo de la torre sin cuarto reflejado: regenerar el mapa o «Map > Hornear reflejo del espejo» (espejo18).");
            }
        }

        /// <summary>Arte a1c: StylizedLit trae el pass InkOutline y las mallas del mapa la normal suavizada (tangent.w = 2) y la veta (UV2).</summary>
        private static void CheckInkOutline()
        {
            var table = GameObject.Find("StudyTable");
            var mf = table != null ? table.GetComponentInChildren<MeshFilter>() : null;
            var mr = table != null ? table.GetComponentInChildren<MeshRenderer>() : null;
            bool pass = false, tangents = false, grain = false;
            if (mr != null && mr.sharedMaterial != null)
                pass = mr.sharedMaterial.FindPass("InkOutline") >= 0 || mr.sharedMaterial.FindPass("INKOUTLINE") >= 0;
            if (mf != null && mf.sharedMesh != null && mf.sharedMesh.isReadable)
            {
                var t = mf.sharedMesh.tangents;
                tangents = t.Length > 0 && Mathf.Abs(Mathf.Abs(t[0].w) - SpellSimulator.EditorTools.Map.LowPolyMesh.InkNormalMarker) < 0.5f;
                var uv = new System.Collections.Generic.List<Vector4>();
                mf.sharedMesh.GetUVs(2, uv);
                grain = uv.Count > 0 && uv[0].z > 0.5f;
            }
            Check(pass && tangents && grain, $"arte: contorno de tinta y veta en la mesa de estudio (pass {pass} en {(mr != null && mr.sharedMaterial != null ? mr.sharedMaterial.shader.name : "-")}, normal suavizada {tangents}, veta {grain})");
        }

        /// <summary>Arte A2: la linterna de Coco reemplazo a los faroles y el tramo de baldosas WHA esta con su enganche y contorno.</summary>
        private static void CheckWhaProps()
        {
            // Farol del tutorial: no es estatico (los estaticos comparten la malla combinada en Play y no se pueden contar).
            var lantern = GameObject.Find("TutorialLamp_1");
            var lmf = lantern != null ? lantern.GetComponent<MeshFilter>() : null;
            // Medido (smoke29): desde luz24 el farol son dos submallas (cuerpo y vidrio apagado); solo el submesh 0 (576) no es la linterna
            // entera. El total (954) es la de Coco; el farol simple de antes tenia menos de 100.
            int lanternTris = 0;
            if (lmf != null && lmf.sharedMesh != null)
                for (int sm = 0; sm < lmf.sharedMesh.subMeshCount; sm++) lanternTris += (int)lmf.sharedMesh.GetIndexCount(sm) / 3;
            var path = Object.FindFirstObjectByType<SpellSimulator.World.WhaTilePath>();
            int tiles = path != null ? path.Tiles.Count : 0;
            bool outline = false;
            if (tiles > 0 && path.Tiles[0] != null)
            {
                var mesh = path.Tiles[0].GetComponent<MeshFilter>().sharedMesh;
                var tileRenderer = path.Tiles[0].GetComponent<MeshRenderer>();
                if (mesh != null && mesh.isReadable)
                {
                    var t = mesh.tangents;
                    outline = t.Length > 0 && Mathf.Abs(Mathf.Abs(t[0].w) - SpellSimulator.EditorTools.Map.LowPolyMesh.InkNormalMarker) < 0.5f;
                }
                else if (mesh != null)
                {
                    // smoke21: opt-mapa le saca Read/Write a las baldosas y las tangentes no se pueden leer desde la CPU. Sin leer la malla:
                    // trae el canal de tangentes (la normal suavizada del contorno va ahi) y su material dibuja el pass del contorno.
                    var mat = tileRenderer != null ? tileRenderer.sharedMaterial : null;
                    outline = mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent)
                              && mat != null && (mat.FindPass("InkOutline") >= 0 || mat.FindPass("INKOUTLINE") >= 0);
                }
            }
            bool tileFound = tiles > 0 && path.TileAt(path.Tiles[tiles / 2].transform.position) == tiles / 2;
            Check(lanternTris > 500 && tiles >= 6 && outline && tileFound,
                $"arte A2: linterna de Coco en los faroles (TutorialLamp_1: {lanternTris} tris) y baldosas WHA ({tiles}, contorno {outline}, TileAt {tileFound})");
        }

        /// <summary>
        /// bake25: nada que se mueva quedó en el static batching (se congelaría en su lugar), ninguna luz quedó horneada, la escena no
        /// carga lightmaps (StylizedLit no los lee: serían memoria tirada en Quest) y el cuarto reflejado del espejo no se oculta con el
        /// occlusion culling (está detrás del muro). Las reglas: <see cref="SpellSimulator.EditorTools.Map.BakePolicy"/>.
        /// </summary>
        private static void CheckStaticDynamics()
        {
            var cache = new Dictionary<Transform, List<string>>();
            var frozen = new List<string>();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (r.isPartOfStaticBatch && SpellSimulator.EditorTools.Map.BakePolicy.MovesAtRuntime(SpellSimulator.EditorTools.Map.LightingBakeSetup.Chain(r.transform, cache)))
                    frozen.Add(r.name);
            // luz26c: las luces fijas se hornean a propósito (APV); lo que no puede pasar es que se hornee una que un script prende o anima.
            int baked = 0;
            var toggled = SpellSimulator.EditorTools.Map.LightingBakeSetup.ScriptReferencedLights();
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (light.bakingOutput.lightmapBakeType == LightmapBakeType.Baked && toggled.Contains(light)) baked++;
            int lightmaps = LightmapSettings.lightmaps != null ? LightmapSettings.lightmaps.Length : 0;
            int hidable = 0;
            foreach (var mirror in Object.FindObjectsByType<PlanarMirror>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (var r in mirror.GetComponentsInChildren<Renderer>(true))
                    if (r.allowOcclusionWhenDynamic || (GameObjectUtility.GetStaticEditorFlags(r.gameObject) & StaticEditorFlags.OccludeeStatic) != 0) hidable++;
            Check(frozen.Count == 0 && baked == 0 && lightmaps == 0 && hidable == 0,
                $"bake25: nada que se mueva en el static batching ({frozen.Count}{(frozen.Count > 0 ? ": " + string.Join(", ", frozen.GetRange(0, Mathf.Min(6, frozen.Count))) : "")}), "
                + $"luces que se prenden por script horneadas {baked}, lightmaps {lightmaps}, renderers del espejo ocultables por oclusión {hidable}");
            var apv = GameObject.Find(SpellSimulator.EditorTools.Map.ProbeVolumeSetup.VolumeName);
            if (SpellSimulator.EditorTools.Map.ProbeVolumeSetup.Enabled)
                Check(apv != null && apv.GetComponent<ProbeVolume>() != null, "luz26c: volumen de Adaptive Probe Volumes en la zona jugable");
            else
                Check(apv == null && !SpellSimulator.EditorTools.Map.ProbeVolumeSetup.AnyPipelineUsesApv(),
                    "luzfix27: APV apagadas (sin volumen y los RPAsset con las light probes de siempre: torre clara y WebGL sin negro/blanco)");
        }

        private static void Checks()
        {
            CheckVrArms();
            CheckStaticDynamics();
            CheckPanelWallGuard();
            CheckTooltipPlate();
            CheckVrTextReadable();
            CheckInkOutline();
            CheckWhaProps();
            // Ambiente vivo: viento natural, vaiven de pasto/copas y capas de la pradera con su tope (tambien el de VR).
            { string ambientWhy = HarnessAmbientCheck.Run(); Check(ambientWhy == null, "ambiente vivo: " + HarnessAmbientCheck.Summary() + (ambientWhy != null ? " (" + ambientWhy + ")" : "")); }
            // KI-178: el cinturón de VR salía magenta en Quest (CreatePrimitive con el material por defecto). Cinturón, escombros sin
            // material y toda la escena (grimorio, laboratorio...): ver HarnessRuntimeMaterials y el menú «Auditar shaders de runtime».
            string beltWhy = HarnessRuntimeMaterials.CheckBelt(Object.FindFirstObjectByType<PlayerInteractor>(), Object.FindFirstObjectByType<PlayerInputReader>());
            Check(beltWhy == null, "cinturón VR: materiales que URP dibuja en la build (KI-178)" + (beltWhy != null ? " (" + beltWhy + ")" : ""));
            var magenta = HarnessRuntimeMaterials.SceneOffenders();
            Check(magenta.Count == 0, "escena: ningún renderer con un material que salga magenta en la build (KI-178)"
                + (magenta.Count > 0 ? " (" + magenta.Count + ": " + string.Join(" | ", magenta.GetRange(0, Mathf.Min(6, magenta.Count))) + ")" : ""));
            string debrisWhy = HarnessRuntimeMaterials.CheckDebrisFallback();
            Check(debrisWhy == null, "escombros sin material: plan B URP, no magenta (KI-178)" + (debrisWhy != null ? " (" + debrisWhy + ")" : ""));
            string handsWhy = HarnessVrHands.Run();
            Check(handsWhy == null, "VR manos (fuente falsa): pellizco, puño, rastreo perdido, joystick virtual y menú" + (handsWhy != null ? " (" + handsWhy + ")" : ""));
            // KI-176: hoja en la mano (pose de tabla) paseada por el cuerpo, la otra mano y una caja, y soltada contra el pecho.
            string heldWhy = HarnessVrHeld.Run(out string heldReport);
            Debug.Log("[PlaySmoke] agarre VR (KI-176): " + heldReport);
            Check(heldWhy == null, "VR lienzo en la mano: cerca, sin empujar al jugador ni a lo que toca, sin salir disparado al soltar" + (heldWhy != null ? " (" + heldWhy + ")" : ""));
            // Libros en VR: agarrar abre el libro 3D en la mano, pasar la hoja cambia el texto, letra legible, aprender y «Ver en panel».
            string bookWhy = HarnessHeldBook.Run(out string bookReport);
            Debug.Log("[PlaySmoke] libro en la mano (VR): " + bookReport);
            Check(bookWhy == null, "VR libro en la mano: se abre, pasa la hoja, letra legible, aprender y ver en panel" + (bookWhy != null ? " (" + bookWhy + ")" : ""));
            // Hojear en VR (hojear18): agarrar el borde de la hoja de un cuaderno y arrastrarla; sin pasar la mitad vuelve.
            string flipWhy = HarnessPageFlip.Run(out string flipReport);
            Debug.Log("[PlaySmoke] hojear (VR): " + flipReport);
            Check(flipWhy == null, "VR hojear un cuaderno: agarrar el borde, pasa si cruza la mitad y si no vuelve" + (flipWhy != null ? " (" + flipWhy + ")" : ""));
            // Soltar con E: toque = cae, mantener = flota con efecto; se vuelve a agarrar; API del gesto de manos.
            string floatWhy = HarnessReleaseFloat.Run(Object.FindFirstObjectByType<PlayerInteractor>());
            Check(floatWhy == null, "soltar con E: un toque suelta, mantener deja flotando con efecto, se reagarra" + (floatWhy != null ? " (" + floatWhy + ")" : ""));
            // KI-193: el cuerpo del jugador camina contra una hoja del piso y un atril sin empujarlos.
            string passWhy = HarnessPassThrough.Run(out string passReport);
            Debug.Log("[PlaySmoke] KI-193: " + passReport);
            Check(passWhy == null, "VR: el cuerpo no empuja lienzos ni atriles (KI-193)" + (passWhy != null ? " (" + passWhy + ")" : ""));
            // Matriz de agarre, punto 3: con el mando encima de un objeto, el rayo cercano lo agarra (el de siempre no lo tocaba).
            string nearWhy = HarnessNearGrab.Run(out string nearReport);
            Debug.Log("[PlaySmoke] agarre de cerca: " + nearReport);
            Check(nearWhy == null, "VR mandos: agarre de cerca con la mano encima del objeto" + (nearWhy != null ? " (" + nearWhy + ")" : ""));
            // Agarre-vr3: lo chico apoyado en la mesa se agarra de cerca y de lejos (la mesa no se lleva el rayo; VrAimAssist).
            string tableWhy = HarnessNearGrab.RunTable(out string tableReport);
            Debug.Log("[PlaySmoke] agarre en la mesa: " + tableReport);
            Check(tableWhy == null, "VR mandos: lo chico apoyado en la mesa se agarra de cerca y de lejos" + (tableWhy != null ? " (" + tableWhy + ")" : ""));
            // Agarre-vr3: contorno dorado de lo apuntado (AimOutline): cascaras propias, se van al pool y no rompe si el objeto muere.
            {
                var aimOutline = SpellSimulator.Rendering.AimOutline.Create("AimOutlineSmoke");
                var probe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                probe.transform.position = new Vector3(0f, -450f, 0f);
                bool made = aimOutline != null;
                int hullsOn = 0, hullsOff = -1;
                bool own = false, current = false;
                if (made)
                {
                    aimOutline.Show(probe);
                    hullsOn = aimOutline.HullCount;
                    current = SpellSimulator.Rendering.AimOutline.Current == probe; // InteractHint lo lee para apagar su dorado
                    own = probe.GetComponent<SpellSimulator.Rendering.OutlineHighlight>() == null && probe.transform.Find(SpellSimulator.Rendering.OutlineHighlight.HullName) != null;
                    aimOutline.Show(null);
                    hullsOff = aimOutline.HullCount;
                    current &= SpellSimulator.Rendering.AimOutline.Current == null;
                    aimOutline.Show(probe);
                    Object.DestroyImmediate(probe);
                    aimOutline.Show(null);
                    Object.DestroyImmediate(aimOutline.gameObject);
                }
                else Object.DestroyImmediate(probe);
                Check(made && hullsOn > 0 && hullsOff == 0 && own && current,
                    $"contorno de lo apuntado: marca con cascaras propias y las saca (shader={made}, cascaras {hullsOn} -> {hullsOff}, propias={own}, Current={current})");
            }
            // apuntado17: el contorno fijo (libros, herramientas, tutorial) se oculta mientras se apunta el objeto y vuelve como estaba.
            {
                var aimOutline = SpellSimulator.Rendering.AimOutline.Create("AimOutlineSmoke17");
                var probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                probe.transform.position = new Vector3(0f, -452f, 0f);
                var fixedOutline = SpellSimulator.Rendering.OutlineHighlight.Mark(probe);
                Transform fixedHull = probe.transform.Find(SpellSimulator.Rendering.OutlineHighlight.HullName);
                bool ok = aimOutline != null && fixedHull != null;
                bool hidden = false, back = false, keptOff = false;
                if (ok)
                {
                    aimOutline.Show(probe);
                    hidden = !fixedHull.gameObject.activeSelf;
                    aimOutline.Show(null);
                    back = fixedHull.gameObject.activeSelf;
                    fixedOutline.SetVisible(false);   // como InteractHint fuera de su paso: al dejar de apuntar sigue apagado
                    aimOutline.Show(probe);
                    aimOutline.Show(null);
                    keptOff = !fixedHull.gameObject.activeSelf;
                }
                if (aimOutline != null) Object.DestroyImmediate(aimOutline.gameObject);
                Object.DestroyImmediate(probe);
                Check(ok && hidden && back && keptOff,
                    $"contorno de lo apuntado: tapa el contorno fijo y lo devuelve como estaba (armado={ok}, oculto={hidden}, vuelve={back}, sigue apagado={keptOff})");
            }
            // Agarre-vr5: vista de frente en VR (lienzos reales: tutorial, atril, suelto): de frente, se dibuja y vuelve exacto.
            string viewWhy = HarnessVrCanvasView.Run(out string viewReport);
            Debug.Log("[PlaySmoke] vista de frente VR: " + viewReport);
            Check(viewWhy == null, "VR: la vista de frente trae el lienzo, se dibuja y vuelve exacto a su lugar" + (viewWhy != null ? " (" + viewWhy + ")" : ""));
            // Matriz de agarre: la herramienta soltada adentro de la capsula no sale disparada (HeldBodySafety.ReleaseGrace).
            string dropWhy = HarnessToolDrop.Run(out string dropReport);
            Debug.Log("[PlaySmoke] soltar herramienta: " + dropReport);
            Check(dropWhy == null, "soltar la herramienta: no sale disparada desde la capsula" + (dropWhy != null ? " (" + dropWhy + ")" : ""));
            // El registro del Laboratorio de la escena no escribe en persistentDataPath durante la prueba (los reinicios de abajo
            // agregarian filas): el bloque del Laboratorio usa uno propio redirigido a Logs/.
            var sceneLabLog = Object.FindFirstObjectByType<LabSessionLog>();
            if (sceneLabLog != null) sceneLabLog.enabled = false;

            // --- Controles por dispositivo: pistas de PC traducidas a VR sin «grip» y ayuda de mano armada.
            string vrHints = SpellSimulator.UI.ControlScheme.ConvertHints("E: Agarrar | Clic: dibujar | Tab: Vista completa", SpellSimulator.UI.ControlDevice.Vr);
            var handHelp = SpellSimulator.UI.VrHandHelpText.Compose("Gatillo de arriba: dibujar", true, true, false, false);
            Check(vrHints == "Gatillo de abajo: Agarrar | Gatillo de arriba: dibujar | Stick der. clic: Vista de frente" && handHelp.Count == 1 && handHelp[0].Key == "Gatillo de arriba",
                "controles: agarre de VR para agarrar, gatillo para dibujar y ayuda de la mano (sin «Tintero»: recargar es la A)");

            // --- Menu principal: arranca en pantalla con la entrada cerrada; Sandbox entrega el control (el resto del
            // test asume juego activo).
            var menu = SpellSimulator.UI.MainMenu.Instance;
            Check(menu != null, "el menu principal existe");
            if (menu != null)
            {
                bool shown = SpellSimulator.UI.MainMenu.IsActive;
                var reader = Object.FindFirstObjectByType<PlayerInputReader>();
                bool gated = reader != null && reader.Gate == InputGate.None;
                CheckMenuPointer(menu);
                CheckDuelHidden(menu);
                CheckKeyRebinds(menu, reader);
                CheckMenuAesthetics(menu);
                menu.EnterSandbox();
                bool handed = !SpellSimulator.UI.MainMenu.IsActive && reader != null && reader.Gate == InputGate.Full;
                Check(shown && gated && handed, "el menu arranca activo y Sandbox entrega el control");
            }

            var player = Find("Player");
            Check(player != null, "jugador");
            if (player == null) return;
            var interactor = player.GetComponent<PlayerInteractor>();
            Check(interactor != null, "interactor");
            if (interactor == null) return;

            // --- Sin tinta al aparecer: el jugador no trae cartuchos (los consigue en los tinteros).
            var spawnInk = player.GetComponent<InkSupply>();
            Check(spawnInk != null && spawnInk.Cartridges.TotalCartridges == 0, "el jugador aparece sin cartuchos de tinta");
            if (!PlatformDetector.IsVR) CheckPcVisuals();
            if (!PlatformDetector.IsVR) CheckCrosshair(interactor);
            if (!PlatformDetector.IsVR)
            {
                var r4 = Object.FindFirstObjectByType<SpellSimulator.UI.HudController>();
                var r4Doc = r4 != null ? r4.GetComponent<UnityEngine.UIElements.UIDocument>() : null;
                var r4Hover = r4Doc != null && r4Doc.rootVisualElement != null ? UnityEngine.UIElements.UQueryExtensions.Q(r4Doc.rootVisualElement, "hover-key") : null;
                var r4Bg = r4Hover != null ? r4Hover.resolvedStyle.backgroundImage : default;
                Check(r4 != null && r4.PcHierarchy && !interactor.HasBelt && !r4.CartridgeTrayShown && (r4Bg.texture != null || r4Bg.sprite != null),
                    "HUD de PC (R4): jerarquía puesta, pistas de la mira en pergamino y sin frasco «x0» sin cartuchos");
            }
            if (!PlatformDetector.IsVR)
            {
                // barras25: la mano derecha centrada, la tarjeta sin pisar la barra y el panel escalando por alto (match 1).
                var b25 = Object.FindFirstObjectByType<SpellSimulator.UI.HudController>();
                var b25Doc = b25 != null ? b25.GetComponent<UnityEngine.UIElements.UIDocument>() : null;
                string b25Why = null;
                bool b25Ok = b25 != null && b25.BarLayoutOk(out b25Why);
                bool b25Match = b25Doc != null && b25Doc.panelSettings != null && Mathf.Approximately(b25Doc.panelSettings.match, 1f);
                Check(b25Ok && b25Match, "barra contextual de PC (barras25): mano derecha centrada, tarjeta sobre la barra y escala por alto"
                    + (b25Why != null ? " — " + b25Why : "") + (b25Match ? "" : " — SpellPanelSettings.match no es 1"));
            }

            // multiplayer6 arma el cuerpo bajo el pivote CuerpoGiro: se busca en toda la jerarquia, no como hijo directo.
            var avatar = System.Array.Find(player.GetComponentsInChildren<Transform>(true), node => node.name == PlayerAvatar.VisualName);
            var view = Camera.main;
            int layer = LayerMask.NameToLayer(PlayerAvatar.VisualLayer);
            Check(avatar != null && avatar.gameObject.activeInHierarchy && avatar.GetComponentInChildren<SkinnedMeshRenderer>() != null
                  && layer >= 0 && view != null && (view.cullingMask & (1 << layer)) == 0,
                "avatar local: cuerpo montado y separado de la camara FPS");
            if (!PlatformDetector.IsVR)
            {
                Transform[] rig = avatar != null ? avatar.GetComponentsInChildren<Transform>() : System.Array.Empty<Transform>();
                Transform anchor = System.Array.Find(rig,
                    node => PlayerAvatar.RigNodeName(node.name) == "HeadAnchor");
                // altura25b (Tamara): en PC la cámara no se mueve y TODOS los cuerpos tienen la altura del personaje (VrHeadHeight.StandEye) sobre las
                // suelas, así que la cabeza se compara con esa altura y no con la cámara (la de PC está más abajo: medido 24,7 cm).
                Transform sole = System.Array.Find(rig, node => PlayerAvatar.RigNodeName(node.name) == "Sole_L");
                float eyeError = anchor != null && sole != null ? Mathf.Abs((anchor.position.y - sole.position.y) - SpellSimulator.Player.VrHeadHeight.StandEye) : -1f;
                Check(eyeError >= 0f && eyeError < 0.13f, $"avatar local: altura de la cabeza en PC (diferencia con la altura del personaje {eyeError * 100f:F1} cm)");
                Transform knee = System.Array.Find(rig, node => PlayerAvatar.RigNodeName(node.name) == "Shin_L");
                Transform ankle = System.Array.Find(rig, node => PlayerAvatar.RigNodeName(node.name) == "Foot_L");
                float kneeAngle = knee != null && ankle != null
                    ? Vector3.Angle(knee.position - knee.parent.position, ankle.position - knee.position) : 180f;
                Check(kneeAngle < 30f, $"avatar local: pierna casi recta en reposo ({kneeAngle:F1} grados)");

                var armsRig = player.GetComponentInChildren<VrArmsRig>();
                var armsSkin = armsRig != null ? armsRig.GetComponentInChildren<SkinnedMeshRenderer>() : null;
                int armsLayer = LayerMask.NameToLayer(VrArmsRig.FirstPersonLayer);
                Check(armsSkin != null && armsLayer >= 0 && armsSkin.gameObject.layer == armsLayer && view != null
                      && (view.cullingMask & (1 << armsLayer)) != 0 && (Tools.visibleLayers & (1 << armsLayer)) == 0,
                    "avatar local: brazos detallados en FPS y excluidos de Scene View");
            }

            // --- Inventario de dos manos
            var pen = Find("Pen");
            var eraser = Find("Eraser");
            if (pen != null && eraser != null)
            {
                interactor.GrabItem(pen);
                interactor.GrabItem(eraser);
                interactor.SelectHotbar(0);
                Check(interactor.MainItem == pen, "lapiz equipado en la barra");
                Check(interactor.HotbarItem(1) == eraser, "goma en el slot 2");
                var pcArms = PlatformDetector.IsVR ? null : Object.FindFirstObjectByType<VrArmsRig>();
                float gripError = pcArms != null ? pcArms.PcGripError(SpellSimulator.Player.PlayerSettings.MainHandRight) : 0f;
                Check(PlatformDetector.IsVR || (gripError >= 0f && gripError < 0.005f), $"PC: el lapiz va en la mano según su pose (a {gripError * 100f:F2} cm)");
                // manos-pc: la pose de la pluma sale del asset (ToolGripPose), no de ángulos en código; las manos van con el cuerpo:
                // mirando arriba no se ven, mirando abajo sí. manos31: solo la que agarra (con la pluma, una).
                if (!PlatformDetector.IsVR)
                {
                    var penTool = pen.GetComponent<SpellSimulator.World.PhysicalTool>();
                    var look = Object.FindFirstObjectByType<SpellSimulator.Player.PlayerLook>();
                    Camera penCam = Camera.main;
                    Check(penTool != null && penTool.GripPose != null, $"PC: la pose de la pluma sale del asset ({(penTool != null && penTool.GripPose != null ? penTool.GripPose.name : "sin pose")})");
                    if (pcArms != null && look != null && penCam != null)
                    {
                        look.SetPitch(-60f);
                        int upSeen = pcArms.PcHandsInView(penCam);
                        look.SetPitch(60f);
                        int downSeen = pcArms.PcHandsInView(penCam);
                        look.SetPitch(0f);
                        int frontSeen = pcArms.PcHandsInView(penCam);
                        bool tipOk = penTool != null && penTool.TryGetPenTip(out _, out Vector3 tipDir)
                                     && Vector3.Dot(tipDir, penCam.transform.forward) > 0f && Vector3.Dot(tipDir, penCam.transform.up) < 0f;
                        Check(upSeen == 0 && downSeen == 1 && frontSeen >= 1 && tipOk,
                            $"PC: manos con el cuerpo (manos a la vista: arriba {upSeen}, abajo {downSeen}, frente {frontSeen}; punta adelante y abajo {tipOk})");
                    }
                    else failures.Add("PC: faltan brazos, PlayerLook o cámara para el chequeo de manos-pc");
                }
            }
            else failures.Add("faltan Pen o Eraser en la escena");

            var notebook = Find("Notebook_A");
            if (notebook != null)
            {
                interactor.GrabItem(notebook);
                Check(interactor.SecondaryItem == notebook, "cuaderno en la mano secundaria");
                var pages = notebook.GetComponent<NotebookPages>();
                Check(pages != null, "cuaderno con paginas");
                if (pages != null)
                {
                    pages.Turn(1);
                    Check(pages.Page == 1, "pasar de pagina");
                    pages.Turn(-1);
                }
                var mover = player.GetComponent<ObjectMover>();
                // Matriz de agarre punto 5 (Tamara): en PC el cuaderno va EN LA MANO; Tab mantenida lo lleva a la posicion de
                // dibujo delante de la cara y al soltar Tab vuelve a la mano.
                if (!PlatformDetector.IsVR && Camera.main != null)
                {
                    Transform eye = Camera.main.transform;
                    float Off(GameObject go)
                    {
                        Renderer r = go.GetComponentInChildren<Renderer>();
                        Vector3 c = r != null ? r.bounds.center : go.transform.position;
                        return Vector3.Angle(eye.forward, c - eye.position);
                    }
                    bool inHand = (mover == null || !mover.IsHolding) && notebook.transform.parent != null;
                    float handAngle = Off(notebook);
                    interactor.ApplyHeldFocus(true);
                    bool focused = notebook.TryGetComponent(out PhysicalCanvas focusCanvas) && focusCanvas.Focused;
                    float focusAngle = Off(notebook);
                    interactor.ApplyHeldFocus(false);
                    float backAngle = Off(notebook);
                    bool back = focusCanvas != null && !focusCanvas.Focused && notebook.transform.parent != null && Mathf.Abs(backAngle - handAngle) < 3f;
                    Check(inHand && handAngle > 15f && focused && focusAngle < 6f && back,
                        $"PC: cuaderno en la mano; Tab mantenida lo pone a dibujar y al soltarla vuelve (mano {handAngle:F0}° de la mirada, dibujo {focusAngle:F0}°, vuelve {backAngle:F0}°)");
                }
                interactor.Release(Holdable.LocalOwnerId, false);
                if (mover != null && mover.IsHolding) mover.End(false);
                Check(interactor.SecondaryItem == null, "soltar el cuaderno");
            }

            // --- Piso 1 del tutorial: el calco del sigilo trae plantilla fantasma (lineas aparte, no son trazos); pisos22: el atril final ya no.
            var windPaper = Find("Trace_Earth_Paper");
            if (windPaper != null)
            {
                // KI-169: la plantilla ya no son lineas aparte sino una capa pintada en el papel, debajo de la tinta.
                var windCanvas = windPaper.GetComponent<DrawingCanvas>();
                int ghostStrokes = windCanvas != null && windCanvas.HasUnderlay ? 2 : 0;
                bool noInk = windCanvas != null && windCanvas.Session.Strokes.Count == 0;
                // Captura de la plantilla vista desde arriba (para revisarla a ojo).
                {
                    var camGo = new GameObject("smokeCam");
                    var cam = camGo.AddComponent<Camera>();
                    cam.fieldOfView = 40f;
                    cam.nearClipPlane = 0.05f;
                    var rt = new RenderTexture(900, 900, 24);
                    cam.targetTexture = rt;
                    camGo.transform.position = windPaper.transform.position - windPaper.transform.forward * 1.1f;
                    camGo.transform.LookAt(windPaper.transform.position);
                    cam.Render();
                    RenderTexture.active = rt;
                    var shot = new Texture2D(900, 900, TextureFormat.RGB24, false);
                    shot.ReadPixels(new Rect(0, 0, 900, 900), 0, 0);
                    shot.Apply();
                    System.IO.File.WriteAllBytes("Docs/Capturas/piso1_plantilla.png", shot.EncodeToPNG());
                    RenderTexture.active = null;
                    cam.targetTexture = null;
                    Object.DestroyImmediate(shot);
                    Object.DestroyImmediate(rt);
                    Object.DestroyImmediate(camGo);
                }
                Check(ghostStrokes >= 2 && noInk, $"tutorial piso 1: el calco del sigilo trae plantilla fantasma, sin trazos propios (trazos fantasma {ghostStrokes}, sin tinta {noInk})");
            }
            else failures.Add("falta Trace_Earth_Paper");

            // --- Dibujo y reinicio del mundo
            var paper = Find("Paper_S");
            var world = Object.FindFirstObjectByType<MagicWorld>();
            if (paper != null && world != null)
            {
                var canvas = paper.GetComponent<DrawingCanvas>();
                HarnessSeals.Draw(canvas, "water");
                Check(canvas.Session.Strokes.Count > 0, "dibujar un sello");
                world.ResetWorld();
                Check(canvas.Session.Strokes.Count == 0, "el reinicio borra los lienzos");
            }
            else failures.Add("faltan Paper_S o MagicWorld");

            // --- Fuego del pasto
            var grass = Object.FindFirstObjectByType<GrassFire>();
            if (grass != null)
            {
                grass.Ignite(new Vector3(14f, 0f, -2f), 2f);
                Check(grass.BurningCells > 0, "el fuego prende el pasto");
                if (world != null) world.ResetWorld();
                Check(grass.BurningCells == 0 && grass.BurntCells == 0, "el reinicio apaga el pasto");
            }

            // --- Fisica por elemento (FISICAS_PLAN F1)
            if (world != null)
            {
                // Barro: frena en el centro, no fuera, y el reinicio lo seca.
                MudPatches.Subscribe();
                var mudAt = new Vector3(0f, 0f, 400f);
                MudPatches.Add(mudAt, 1.4f, 25f);
                bool mudSlows = MudPatches.SpeedFactorAt(mudAt) < 0.6f && MudPatches.SpeedFactorAt(mudAt + Vector3.right * 5f) >= 1f;
                world.ResetWorld();
                Check(mudSlows && MudPatches.SpeedFactorAt(mudAt) >= 1f, "el barro frena y el reinicio lo seca");

                // Quemado progresivo: un reactivo de madera con StylizedLit recibe el frente en el shader y el reinicio lo apaga.
                ElementReactive burnable = null;
                foreach (var r in ElementReactive.All)
                {
                    if (r == null || !r.isActiveAndEnabled || r.Profile == null || !r.Profile.progressiveBurn || !r.Profile.parameters.flammable) continue;
                    var rr = r.GetComponentInChildren<Renderer>();
                    if (rr != null && rr.sharedMaterial != null && rr.sharedMaterial.HasProperty("_BurnParams")) { burnable = r; break; }
                }
                if (burnable != null)
                {
                    burnable.NoteHeatSource(burnable.WorldBounds.center + Vector3.right * 3f);
                    burnable.AddExposure(new Exposure { Heat = 20f }, 1f);
                    for (int i = 0; i < 6 && burnable.State.BurnProgress < 0.3f; i++) { burnable.Tick(1f); burnable.AddExposure(new Exposure { Heat = 20f }, 1f); }
                    ElementReactive.FlushAllLooks(); // opt-batcher: el tick encola el repintado
                    var block = new MaterialPropertyBlock();
                    burnable.GetComponentInChildren<Renderer>().GetPropertyBlock(block);
                    bool front = block.GetVector("_BurnParams").x > 0f;
                    // Combo agua + fuego (Verificacion F1): mojar lo que arde lo apaga y suelta vapor.
                    bool wasBurning = burnable.State.Burning;
                    int puffsBefore = Puffs.AliveCount;
                    // Mismo camino que MagicWorld.Tick: los eventos del reactivo pasan por ElementPhysics.OnReacted (vapor, ceniza, polvo).
                    for (int i = 0; i < 12 && burnable.State.Burning; i++)
                    {
                        burnable.AddExposure(new Exposure { Wet = 6f, Heat = -6f }, 1f);
                        ReactionEvents ev = burnable.Tick(0.5f);
                        if (ev != ReactionEvents.None) ElementPhysics.OnReacted(burnable, ev);
                    }
                    int steam = Puffs.AliveCount - puffsBefore;
                    Check(wasBurning && !burnable.State.Burning && steam > 0,
                        $"agua sobre lo que arde: se apaga y suelta vapor ({burnable.name}, ardia {wasBurning}, apagado {!burnable.State.Burning}, bocanadas +{steam})");
                    world.ResetWorld();
                    burnable.GetComponentInChildren<Renderer>().GetPropertyBlock(block);
                    Check(front && block.GetVector("_BurnParams").x <= 0f, $"el quemado progresivo llega al shader ({burnable.name}) y el reinicio lo limpia");
                }
                else Check(false, "hay un reactivo inflamable con StylizedLit para probar el quemado progresivo");

                // Hojas y bocanadas: no fallan (el sistema de hojas es opcional en el mapa).
                var leaves = SpellSimulator.World.AmbientLeaves.Current;
                if (leaves != null) leaves.Shed(new Vector3(0f, 3f, 0f), Vector3.right, 3, 1f);
                Puffs.Emit(Puffs.Kind.Steam, new Vector3(0f, 3f, 0f), 0.4f, 2);
                int puffsAlive = Puffs.AliveCount;
                world.ResetWorld();
                Check(puffsAlive > 0 && Puffs.AliveCount == 0, $"hojas y bocanadas emiten y el reinicio las limpia (bocanadas {puffsAlive}, hojas {(leaves != null ? "si" : "no hay AmbientLeaves")})");
            }

            // --- Props pre-fracturados (FISICAS_PLAN F2): se rompen en sus piezas y el reinicio los rearma.
            if (world != null)
            {
                FracturedProp frac = null;
                int fracProps = 0;
                foreach (var p in FracturedProp.All)
                {
                    if (p == null || !p.isActiveAndEnabled || !p.HasPieces) continue;
                    fracProps++;
                    if (frac == null && p.PieceCount >= 3) frac = p;
                }
                if (frac != null)
                {
                    var fracRenderer = frac.GetComponent<Renderer>();
                    frac.Break(frac.transform.position + Vector3.down * 0.1f, 5f);
                    int released = frac.ReleasedCount;
                    int dynamicNow = FracturedProp.DynamicCount;
                    bool hidden = fracRenderer != null && !fracRenderer.enabled;
                    world.ResetWorld();
                    bool back = frac.ReleasedCount == 0 && fracRenderer != null && fracRenderer.enabled && FracturedProp.DynamicCount == 0;
                    Check(released == frac.PieceCount && dynamicNow > 0 && dynamicNow <= FracturedProp.Capacity && hidden && back,
                        $"props pre-fracturados: {frac.name} suelta {released}/{frac.PieceCount} piezas ({dynamicNow} con fisica, tope {FracturedProp.Capacity}) y el reinicio lo rearma ({fracProps} props)");
                }
                else Check(false, "hay props pre-fracturados (F2) con 3+ piezas en la escena");

                // Viento fuerte: suma impacto por segundo hasta soltar las uniones (pasa por el estado: viaja por red).
                FracturedProp windy = null;
                foreach (var p in FracturedProp.All)
                    if (p != null && p.isActiveAndEnabled && p.WindLoosens && p.TotalMass < FractureMath.WindLoosenReferenceMass * 3f) { windy = p; break; }
                if (windy != null)
                {
                    var wr = windy.GetComponent<ElementReactive>();
                    float impact = FractureMath.WindLoosenImpact(1f, windy.TotalMass);
                    int seconds = 0;
                    for (; seconds < 12 && !wr.State.Broken; seconds++) { wr.AddExposure(new Exposure { Impact = impact }, 1f); wr.Tick(1f); }
                    bool broke = wr.State.Broken;
                    world.ResetWorld();
                    Check(broke && !wr.State.Broken, $"el viento fuerte desarma {windy.name} ({windy.TotalMass:F0} kg) en {seconds} s y el reinicio lo rearma");
                }
                else Check(false, "hay un prop pre-fracturado liviano para el viento");
            }

            // --- Escombros con tope y regeneracion (FISICAS_PLAN F0)
            if (world != null)
            {
                Rigidbody lastDebris = null;
                for (int i = 0; i < DebrisBudget.CapacityPC + 10; i++)
                    lastDebris = DebrisPool.Spawn(new Vector3(0f, 50f + i, 0f), Quaternion.identity, Vector3.one * 0.2f, null, Color.gray, 1f);
                bool capped = DebrisPool.ActiveCount == DebrisPool.Capacity && DebrisPool.Capacity > 0;
                // opt-faseB-fisica: el total de escombros con fisica respeta el tope global y las piezas van a la capa Debris (si existe).
                int debrisTotal = DebrisPool.TotalWithPhysics;
                int debrisLayer = DebrisLayer.Layer;
                bool debrisOnLayer = debrisLayer < 0 || (lastDebris != null && lastDebris.gameObject.layer == debrisLayer);
                world.ResetWorld();
                Check(capped && DebrisPool.ActiveCount == 0, $"los escombros respetan el tope y el reinicio los vacia (tope {DebrisPool.Capacity})");
                Check(debrisTotal <= DebrisPool.GlobalCapacity && debrisOnLayer,
                    $"tope global de escombros {debrisTotal}/{DebrisPool.GlobalCapacity} y capa {(debrisLayer < 0 ? "Debris sin crear (correr Aplicar ajustes de fisica)" : "Debris")}");
                // opt-faseB-fisica2: el cuerpo del jugador esta en la capa Player y esa capa no choca con Debris (el jugador atraviesa escombros).
                var localMover = Object.FindFirstObjectByType<PlayerMovement>();
                int playerLayer = PlayerLayer.Layer;
                bool playerOnLayer = localMover != null && playerLayer >= 0 && localMover.gameObject.layer == playerLayer;
                bool passesDebris = debrisLayer >= 0 && playerLayer >= 0 && Physics.GetIgnoreLayerCollision(playerLayer, debrisLayer);
                Check(playerOnLayer && passesDebris,
                    $"el jugador esta en la capa Player ({(localMover != null ? LayerMask.LayerToName(localMover.gameObject.layer) : "sin jugador")}) y atraviesa los escombros ({passesDebris})");

                // Primer rompible que de verdad se rompe (algunos estan protegidos por libros o portales).
                Breakable wall = null;
                var breakables = new List<Breakable>(Breakable.All);
                foreach (var b in breakables)
                {
                    if (b == null || b.LastCutTime > 0f) continue;
                    MeshBreaker.Break(b.Bounds.center, 1.2f, false);
                    if (b.LastCutTime > 0f) { wall = b; break; }   // corte real (IsBroken se prende aunque no saque triangulos)
                }
                bool broke = wall != null && wall.IsBroken;
                world.ResetWorld();
                bool restored = true;
                foreach (var b in breakables) if (b != null && b.IsBroken) restored = false;
                int stillBroken = 0;
                foreach (var b in breakables) if (b != null && b.IsBroken) stillBroken++;
                Check(broke && restored, $"el reinicio rehace lo roto ({(wall != null ? wall.name : "ninguno se rompio")}, roto {broke}, siguen rotos {stillBroken})");

                // destruible22: con «Mundo destruible» apagado, un golpe fuerte no corta la pared y un reactivo fracturable no se rompe.
                bool hadDestructible = SpellSimulator.Core.DestructibleWorld.Saved;
                try
                {
                    SpellSimulator.Core.DestructibleWorld.TrySet(false);
                    Collider wallCol = wall != null ? wall.GetComponent<Collider>() : null;
                    bool wallKept = wall != null && wallCol != null
                        && !StructureBreak.TryImpact(wallCol, wall.Bounds.center, wall.transform.forward, 1e5f, false) && !wall.IsBroken;
                    ElementReactive fragile = null;
                    foreach (var r in Object.FindObjectsByType<ElementReactive>(FindObjectsSortMode.None))
                        if (r != null && r.Profile != null && r.Profile.parameters.fracturable && !r.State.Broken && r.isActiveAndEnabled) { fragile = r; break; }
                    bool reactiveKept = false;
                    if (fragile != null)
                    {
                        fragile.AddExposure(new Exposure { Impact = 50f }, 1f);
                        ReactionEvents ev = fragile.Tick(1f);
                        reactiveKept = (ev & ReactionEvents.Broken) == 0 && !fragile.State.Broken;
                    }
                    Check(wallKept && reactiveKept && !SpellSimulator.Core.DestructibleWorld.On,
                        $"mundo no destruible: el golpe no corta la pared ({wallKept}) y «{(fragile != null ? fragile.name : "sin reactivo fracturable")}» no se rompe ({reactiveKept})");
                }
                catch (System.Exception e) { Check(false, "mundo no destruible: " + e.Message); }
                finally
                {
                    SpellSimulator.Core.DestructibleWorld.TrySet(hadDestructible);
                    world.ResetWorld();
                }
            }

            // --- optim27a (C1): los trozos del suelo blando vienen hechos del Build (no se cocinan al cargar)
            {
                var soft = SoftGround.Instance;
                var prebuilt = soft != null ? soft.GetComponent<SoftGroundColliders>() : null;
                if (soft == null) failures.Add("optim27a C1: no hay suelo blando");
                else if (prebuilt == null)
                    Debug.LogWarning("[Smoke] optim27a C1: la escena no tiene los trozos del suelo hechos: falta correr el Build del mapa en la PC1 (se arman al cargar, como antes).");
                else
                {
                    // Puede haber pasto, árboles o techos encima: alcanza con que el rayo toque un trozo del suelo.
                    string hitName = "nada";
                    bool groundHit = false;
                    foreach (var h in Physics.RaycastAll(new Vector3(14f, 200f, -2f), Vector3.down, 400f, ~0, QueryTriggerInteraction.Ignore))
                        if (h.collider.name.StartsWith("TerrainCol_")) { groundHit = true; hitName = h.collider.name; break; }
                    Check(soft.PrebuiltColliders && groundHit && hitName.StartsWith("TerrainCol_"),
                        $"suelo blando: los trozos vienen hechos del Build y se pisan (hechos {soft.PrebuiltColliders}, el rayo toca «{hitName}»)");
                }
            }

            // --- optim27a (F1): lo lejano y dormido se congela; lo agarrado no; el reinicio lo suelta
            if (world != null)
            {
                Rigidbody far = null;
                float farthest = 0f;
                foreach (var m in Movable.All)
                {
                    if (m == null) continue;
                    var rb = m.Body;
                    if (rb == null || rb.isKinematic || m.GetComponent<PhysicalCanvas>() != null || m.GetComponent<PinnedBody>() != null
                        || m.GetComponent<CanvasEasel>() != null) continue;
                    if (m.TryGetComponent(out ElementReactive er) && (er.State.Burning || er.State.Broken)) continue;
                    SpellSimulator.Core.PlayerRegistry.Closest(rb.position, out float sqr);
                    if (sqr < 0f && Camera.main != null) sqr = (Camera.main.transform.position - rb.position).sqrMagnitude;
                    if (sqr > farthest) { farthest = sqr; far = rb; }
                }
                if (far == null || farthest < 45f * 45f) failures.Add($"optim27a F1: no hay un objeto que se mueve a más de 45 m (el más lejos a {Mathf.Sqrt(farthest):0} m)");
                else
                {
                    try
                    {
                        var holdable = Holdable.GetOrAdd(far.gameObject);
                        holdable.SetHeldBy(0);
                        far.Sleep();
                        FarFreeze.ScanNow();
                        bool heldKept = !FarFreeze.IsFrozen(far) && !far.isKinematic;
                        holdable.Release();
                        far.Sleep();
                        int count = FarFreeze.ScanNow();
                        bool frozenNow = FarFreeze.IsFrozen(far) && far.isKinematic;
                        world.ResetWorld();
                        bool thawed = !FarFreeze.IsFrozen(far) && !far.isKinematic;
                        Check(heldKept && frozenNow && thawed,
                            $"lejos y dormido se congela «{far.name}» a {Mathf.Sqrt(farthest):0} m (agarrado no {heldKept}, congelado {frozenNow}, {count} en total; el reinicio lo suelta {thawed})");
                    }
                    catch (System.Exception e) { Check(false, "congelar lo lejano: " + e.Message); }
                    finally { FarFreeze.ThawAll(); }
                }
            }

            // --- optim27a: «Mundo vivo» en Calmo: el fuego no salta entre objetos ni por el pasto, y nada se rehace solo
            if (world != null)
            {
                GameObject neighbourGo = null;
                var grassFire = GrassFire.Current;
                try
                {
                    // Objetos: uno ardiendo y una copia pegada al lado.
                    ElementReactive source = null;
                    foreach (var r in ElementReactive.All)
                    {
                        if (r == null || !r.isActiveAndEnabled || r.Profile == null || !r.Profile.parameters.flammable) continue;
                        if (r.Profile.parameters.spreadHeatPerSecond <= 0f || r.State.Burning || r.GetComponent<FoliageBurn>() != null) continue;
                        source = r; break;
                    }
                    bool objectsOk = false;
                    string objectsInfo = "sin reactivo inflamable";
                    if (source != null)
                    {
                        Bounds sb = source.WorldBounds;
                        neighbourGo = Object.Instantiate(source.gameObject, source.transform.position + Vector3.right * (sb.size.x + 0.1f), source.transform.rotation);
                        var neighbour = neighbourGo.GetComponent<ElementReactive>();
                        if (neighbourGo.TryGetComponent(out Rigidbody nrb)) nrb.isKinematic = true;
                        source.AddExposure(new Exposure { Heat = 20f }, 1f);
                        source.Tick(1f);
                        SpellSimulator.Core.RoomRules.ApplyFromHost(false);   // Calmo, como si lo mandara un anfitrión
                        world.StepForSmoke(0.2f);
                        world.StepForSmoke(0.2f);
                        float calmHeat = neighbour.State.Heat;
                        SpellSimulator.Core.RoomRules.ApplyFromHost(true);
                        world.StepForSmoke(0.2f);
                        world.StepForSmoke(0.2f);
                        float livingHeat = neighbour.State.Heat;
                        objectsOk = source.State.Burning && calmHeat <= 0f && livingHeat > 0f;
                        objectsInfo = $"«{source.name}» arde {source.State.Burning}, calor del vecino en Calmo {calmHeat:0.###} y vivo {livingHeat:0.###}";
                    }
                    // Pasto: con propagación segura, en Calmo no se corre; vivo sí.
                    bool grassOk = false;
                    string grassInfo = "sin GrassFire";
                    if (grassFire != null)
                    {
                        grassFire.SetTuning(1f, 1f, 50);
                        SpellSimulator.Core.RoomRules.ApplyFromHost(false);   // Calmo, como si lo mandara un anfitrión
                        grassFire.Ignite(new Vector3(14f, 0f, -2f), 0.6f);
                        int lit = grassFire.BurningCells + grassFire.BurntCells;
                        grassFire.StepForSmoke(4);
                        int calm = grassFire.BurningCells + grassFire.BurntCells;
                        SpellSimulator.Core.RoomRules.ApplyFromHost(true);
                        grassFire.StepForSmoke(4);
                        int living = grassFire.BurningCells + grassFire.BurntCells;
                        grassOk = lit > 0 && calm == lit && living > calm;
                        grassInfo = $"celdas prendidas {lit}, en Calmo {calm}, vivo {living}";
                    }
                    SpellSimulator.Core.RoomRules.ApplyFromHost(false);   // Calmo, como si lo mandara un anfitrión
                    bool regrowOff = !Regrowth.Active;
                    Check(objectsOk && grassOk && regrowOff, $"mundo vivo en Calmo: objetos ({objectsInfo}), pasto ({grassInfo}), sin rebrote {regrowOff}");
                }
                catch (System.Exception e) { Check(false, "mundo vivo en Calmo: " + e.Message); }
                finally
                {
                    SpellSimulator.Core.RoomRules.EndRoom();   // fuera de sala el mundo vuelve a estar vivo
                    if (neighbourGo != null) Object.DestroyImmediate(neighbourGo);
                    if (grassFire != null) grassFire.ApplyDefaults();
                    world.ResetWorld();
                }
            }

            // --- Suelo blando (fisica-suelo1, destrucción C): un golpe hunde un cráter redondeado; caminos y torre no; el reinicio lo aplana
            if (world != null)
            {
                var soft = SoftGround.Instance;
                if (soft != null)
                {
                    // Alto del suelo (solo el suelo: los escombros que saltan no cuentan).
                    float SoilY(Vector3 p)
                    {
                        float best = float.NaN;
                        foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up * 4f, Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore))
                            if (h.collider.transform.IsChildOf(soft.transform) && (float.IsNaN(best) || h.point.y > best)) best = h.point.y;
                        return best;
                    }
                    Vector2 open = SpellSimulator.World.Map.Signposts.EarthFieldCenter + new Vector2(9.75f, 7.25f);
                    Vector3 at = new Vector3(open.x, SpellSimulator.World.Map.ValleyShape.Height(open.x, open.y), open.y);
                    float before = SoilY(at);
                    bool dug = SoftGround.Crater(at, 1.2f, 0.6f);
                    float after = SoilY(at);
                    bool deeper = !float.IsNaN(before) && !float.IsNaN(after) && after < before - 0.4f;
                    Vector2 path = SpellSimulator.World.Map.ValleyShape.Paths[0][3];
                    Vector2 tower = SpellSimulator.World.Map.ValleyShape.TowerCenter + new Vector2(0f, -6f);
                    bool hardRefused = !soft.CanDig(new Vector3(path.x, SpellSimulator.World.Map.ValleyShape.Height(path.x, path.y), path.y), 1f)
                                       && !soft.CanDig(new Vector3(tower.x, SpellSimulator.World.Map.ValleyShape.Height(tower.x, tower.y), tower.y), 1f);
                    int fineUsed = soft.FineChunks;
                    world.ResetWorld();
                    float reset = SoilY(at);
                    bool flat = soft.FineChunks == 0 && !float.IsNaN(reset) && Mathf.Abs(reset - before) < 0.05f;
                    Check(dug && deeper && hardRefused && flat,
                        $"suelo blando: el golpe hunde un cráter ({dug}, baja {(deeper ? before - after : 0f):F2} m, {fineUsed} trozos finos), camino y torre no se hunden ({hardRefused}) y el reinicio lo aplana ({flat})");
                }
                else Check(false, "hay suelo blando (SoftGround) en el mapa");
            }

            // --- Suelo blando 2 (fisica-suelo2): la re-forma levanta un montículo, el pasto lo sigue (textura) y en un camino queda un calco
            if (world != null && SoftGround.Instance != null)
            {
                var soft = SoftGround.Instance;
                Vector2 open = SpellSimulator.World.Map.Signposts.EarthFieldCenter + new Vector2(9.75f, 7.25f);
                Vector3 at = new Vector3(open.x, SpellSimulator.World.Map.ValleyShape.Height(open.x, open.y), open.y);
                bool found = SoftGround.FindGround(at + Vector3.up * 2f, 4f, out Vector3 ground, out _);
                bool mound = SoftGround.Crater(ground, 1.2f, -0.4f) && soft.OffsetAt(ground) > 0.3f;
                bool grassOn = Shader.GetGlobalFloat("_SoftGroundOn") > 0.5f && Shader.GetGlobalTexture("_SoftGroundTex") != null;
                Vector2 path = SpellSimulator.World.Map.ValleyShape.Paths[0][3];
                Vector3 onPath = new Vector3(path.x, SpellSimulator.World.Map.ValleyShape.Height(path.x, path.y), path.y);
                bool decal = !soft.CanDig(onPath, 1f) && GroundMarks.Impact(onPath, Vector3.up, 0.8f);
                world.ResetWorld();
                Check(found && mound && grassOn && decal && soft.FineChunks == 0,
                    $"suelo blando 2: encuentra el suelo ({found}), la re-forma levanta un montículo ({mound}, {soft.OffsetAt(ground):F2} m tras el reinicio), el pasto tiene la textura del suelo ({grassOn}) y en un camino queda un calco ({decal})");
            }

            // --- Estructuras que se rompen de un golpe (fisica-romper1): una cabaña sí (no por el piso), lo que no es blanco no, los exhibidores no
            if (world != null)
            {
                var cabinGo = GameObject.Find("Struct_Cabin_1");
                var cabin = cabinGo != null ? cabinGo.GetComponent<Breakable>() : null;
                bool hitWall = false, floorSafe = false, broke = false, otherSafe = true, stockSafe = true, restored = false;
                string otherName = "-", stallInfo = "sin exhibidor";
                if (cabin != null)
                {
                    Bounds bb = cabin.Bounds;
                    Vector3 from = new Vector3(bb.center.x + bb.extents.x + 6f, bb.min.y + 1.2f, bb.center.z);
                    Vector3 to = new Vector3(bb.center.x, bb.min.y + 1.2f, bb.center.z);
                    hitWall = Physics.Raycast(from, (to - from).normalized, out RaycastHit wallHit, 20f, ~0, QueryTriggerInteraction.Ignore)
                              && StructureBreak.Find(wallHit.collider) == cabin;
                    if (hitWall)
                    {
                        floorSafe = !StructureBreak.TryImpact(wallHit.collider, wallHit.point, Vector3.up, 2000f, false) && !cabin.IsBroken;
                        broke = StructureBreak.TryImpact(wallHit.collider, wallHit.point, wallHit.normal, 2000f, false) && cabin.IsBroken;
                    }
                }
                foreach (var b in Breakable.All)
                {
                    if (b == null || StructureBreak.IsTarget(b)) continue;
                    var col = b.GetComponentInChildren<Collider>();
                    if (col == null) continue;
                    otherName = b.name;
                    otherSafe = !StructureBreak.TryImpact(col, b.Bounds.center, Vector3.right, 2000f, false) && !b.IsBroken;
                    break;
                }
                var stock = Object.FindFirstObjectByType<DisplayStock>();
                if (stock != null && stock.Slots != null && stock.Slots.Count > 0 && stock.Slots[0] != null && stock.transform.parent != null)
                {
                    Transform stallFrameT = stock.transform.parent.Find("Frame");
                    var stallFrame = stallFrameT != null ? stallFrameT.GetComponent<Breakable>() : null;
                    var blocker = stock.transform.parent.GetComponentInChildren<Collider>();
                    stallInfo = stallFrame == null ? "puesto sin Breakable" : stock.transform.parent.name;
                    if (stallFrame != null && blocker != null)
                        stockSafe = !StructureBreak.TryImpact(blocker, stock.Slots[0].position, Vector3.forward, 2000f, false) && !stallFrame.IsBroken;
                }
                world.ResetWorld();
                restored = cabin != null && !cabin.IsBroken;
                Check(cabin != null && hitWall && floorSafe && broke && otherSafe && stockSafe && restored,
                    $"estructuras: un golpe abre un hueco en Struct_Cabin_1 ({broke}; pared encontrada {hitWall}, por el piso no {floorSafe}), {otherName} no se rompe ({otherSafe}), el exhibidor de {stallInfo} queda entero ({stockSafe}) y el reinicio la rearma ({restored})");
            }

            // --- Torre destruible nivel 1 (fisica-romper2): la cascara pierde sillares (solo lo que se ve), nada mas de la torre se rompe
            if (world != null)
            {
                var r2Tower = GameObject.Find("Tower");
                Transform r2ShellT = r2Tower != null ? r2Tower.transform.Find("TowerShell") : null;
                var r2Shell = r2ShellT != null ? r2ShellT.GetComponent<Breakable>() : null;
                bool r2Visual = r2Shell != null && r2Shell.VisualOnly;
                int r2Protected = 0;
                foreach (var b in Breakable.All) if (b != null && StructureBreakMath.TowerProtected(b.name)) r2Protected++;
                int r2SolidsBefore = 0, r2SolidsAfter = 0, r2Ramps = 0;
                if (r2Tower != null) foreach (var c in r2Tower.GetComponentsInChildren<Collider>()) if (c.enabled && c.name.StartsWith("TowerWallSolid")) r2SolidsBefore++;
                int r2Cut = r2Shell != null ? MeshBreaker.Break(TowerWallPoint(), 0.8f, false) : 0;
                bool r2OnlyShell = true;
                foreach (var b in Breakable.All) if (b != null && b.IsBroken && b != r2Shell) r2OnlyShell = false;
                Transform r2Corte = r2ShellT != null ? r2ShellT.Find("Corte") : null;
                bool r2NoBake = r2Corte != null && r2Corte.GetComponent<MeshCollider>() == null;
                if (r2Tower != null)
                    foreach (var c in r2Tower.GetComponentsInChildren<Collider>())
                    {
                        if (!c.enabled) continue;
                        if (c.name.StartsWith("TowerWallSolid")) r2SolidsAfter++;
                        if (c.name.StartsWith("TowerRamp_")) r2Ramps++;
                    }
                world.ResetWorld();
                bool r2Restored = r2Shell != null && !r2Shell.IsBroken;
                // Piedrazo: desde adentro no rompe; desde afuera si.
                Transform r2WallT = r2Tower != null ? r2Tower.transform.Find("TowerWall") : null;
                Collider r2WallCol = r2WallT != null ? r2WallT.GetComponentInChildren<BoxCollider>() : null;
                bool r2Inside = true, r2Outside = false;
                if (r2WallCol != null)
                {
                    Vector3 r2In = r2Tower.transform.position + SpellSimulator.EditorTools.Map.TowerBuilder.Polar(SpellSimulator.EditorTools.Map.TowerBuilder.InnerRadius, 0f, 3f);
                    r2Inside = !StructureBreak.TryImpact(r2WallCol, r2In, Vector3.left, 2000f, false) && !r2Shell.IsBroken;
                    r2Outside = StructureBreak.TryImpact(r2WallCol, TowerWallPoint(), Vector3.right, 2000f, false) && r2Shell.IsBroken;
                }
                world.ResetWorld();
                Check(r2Shell != null && r2Visual && r2Protected == 0 && r2Cut > 0 && r2OnlyShell && r2NoBake && r2SolidsAfter == r2SolidsBefore && r2SolidsBefore > 0
                        && r2Ramps >= 3 && r2Restored && r2Inside && r2Outside,
                    $"torre nivel 1: la cascara pierde {r2Cut} triangulos (solo lo que se ve {r2Visual}, sin recocinar {r2NoBake}, solo la cascara {r2OnlyShell}), muro macizo entero ({r2SolidsAfter}/{r2SolidsBefore} cajas), rampas con collider ({r2Ramps}), piezas protegidas rompibles {r2Protected} (0 = mapa regenerado), piedrazo de adentro no ({r2Inside}) y de afuera si ({r2Outside}), el reinicio la rearma ({r2Restored})");
            }

            // --- Grimorio
            var book = Grimoire.Instance;
            if (book != null)
            {
                book.Open();
                Check(book.IsOpen, "abrir el grimorio");
                int buttons = book.GetComponentsInChildren<GrimoireButton>(false).Length;
                Check(buttons > 0, "el grimorio tiene botones");
                foreach (var b in book.GetComponentsInChildren<GrimoireButton>(false))
                {
                    if (b.GetPressPrompt().StartsWith("Glifos")) { b.Press(); break; }
                }
                CheckAvatarEditor(book, avatar);
                CheckSavedSpells();
                book.Close();
                Check(!book.IsOpen, "cerrar el grimorio");
            }
            else failures.Add("falta el grimorio");

            // --- Puerta de la torre: arranca abierta, E la cierra (y anima), el reinicio la deja abierta.
            var doorGo = Find("TowerDoor");
            var door = doorGo != null ? doorGo.GetComponent<TowerDoor>() : null;
            Check(door != null, "la puerta de la torre existe");
            if (door != null)
            {
                Check(door.IsOpen, "la puerta arranca abierta");
                door.Press();
                bool closing = !door.IsOpen && door.IsMoving && door.GetPressPrompt() == "Abrir puerta";
                door.Press();
                bool reopening = door.IsOpen;
                door.Press();
                if (world != null) world.ResetWorld();
                Check(closing && reopening && door.IsOpen && !door.IsMoving, "la puerta alterna y el reinicio la deja abierta");
            }

            // --- Runas de material (bloque 4): la de metal del campo y la de oro del estudio, con su Rune y sus grietas.
            var metalGo = Find("ImpactMetal_M");
            var goldGo = Find("ImpactGold_S");
            var metalRune = metalGo != null ? metalGo.GetComponent<Rune>() : null;
            var goldRune = goldGo != null ? goldGo.GetComponent<Rune>() : null;
            Check(metalRune != null && metalRune.Kind == RuneKind.Metal && goldRune != null && goldRune.Kind == RuneKind.Gold
                && metalGo.GetComponent<RuneVisuals>() != null && goldGo.GetComponent<RuneVisuals>() != null, "runas de metal y oro con su tipo");

            // --- Fijar en el aire un objeto generico (banco, mesa...) y poder desfijarlo al volver a agarrarlo.
            var pinMover = player != null ? player.GetComponent<ObjectMover>() : null;
            if (pinMover != null)
            {
                var probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                probe.transform.position = new Vector3(0f, 50f, 0f);
                var probeRb = probe.AddComponent<Rigidbody>();
                pinMover.TryBegin(probeRb, 2f);
                pinMover.End(true);
                bool pinned = PinnedBody.IsFloating(probeRb) && !probeRb.isKinematic && !probeRb.useGravity;
                pinMover.TryBegin(probeRb, 2f);
                pinMover.End(false);
                Check(pinned && !probeRb.isKinematic && probeRb.useGravity, "un objeto generico fijado en el aire se puede desfijar");
                Object.DestroyImmediate(probe);
            }

            // --- Cinturon: suma 2 slots chicos (teclas 4 y 5) y la HUD los muestra.
            var hudCtl = Object.FindFirstObjectByType<SpellSimulator.UI.HudController>();
            if (hudCtl != null && interactor != null)
            {
                int before = hudCtl.SlotsShown;
                interactor.SetBelt(true);
                int withBelt = hudCtl.SlotsShown;
                int count5 = interactor.SlotCount;
                interactor.SetBelt(false);
                Check(before == 3 && count5 == 3 && interactor.SlotCount == 3, "el cinturon ya no cambia los 3 slots de la barra");
                Check(withBelt >= 3, "la HUD informa los slots visibles");
            }
            else failures.Add("falta HudController para el chequeo del cinturon");

            // --- HUD
            Check(Object.FindFirstObjectByType<UnityEngine.UIElements.UIDocument>() != null, "HUD UI Toolkit presente");

            // --- Slot de cartuchos: existe y su contador sigue al stock (sumar un cartucho poderoso lo cambia en el acto).
            var hud = Object.FindFirstObjectByType<SpellSimulator.UI.HudController>();
            var supply = player.GetComponent<InkSupply>();
            var hudDoc = hud != null ? hud.GetComponent<UnityEngine.UIElements.UIDocument>() : null;
            bool hasSlot = hudDoc != null && hudDoc.rootVisualElement != null && UnityEngine.UIElements.UQueryExtensions.Q(hudDoc.rootVisualElement, "cartridge") != null;
            if (hud != null && supply != null && hasSlot)
            {
                var stock = supply.Cartridges;
                // Si el stock esta lleno se gasta un cartucho entero para hacer lugar.
                stock.SetBelt(true);
                while (stock.CartridgeCount(SpellSimulator.Core.InkKind.Powerful) >= stock.MaxCartridges && stock.TryUse(out _)) { }
                int before = stock.TotalCartridges;
                bool added = stock.TryAdd(SpellSimulator.Core.InkKind.Powerful);
                Check(added && hud.CartridgeCountShown == before + 1 && hud.CartridgeCountShown == stock.TotalCartridges,
                    "el HUD muestra el slot de cartuchos y su contador cambia al sumar uno");
            }
            else failures.Add("falta el slot de cartuchos del HUD (o el InkSupply del jugador)");

            // --- Estructuras del mapa (MapStructures): los 5 portales, puntos de reaparicion y la estacion de reciclaje.
            bool portals = Portal.Find("tower-study") != null && Portal.Find("watchtower") != null
                && Portal.Find("field-circle") != null && Portal.Find("cave") != null && Portal.Find("archive") != null;
            int supplyPoints = Object.FindObjectsByType<SupplyPoint>(FindObjectsSortMode.None).Length;
            bool recycling = Object.FindFirstObjectByType<RecyclingStation>() != null;
            Check(portals && supplyPoints >= 3 && recycling, "estructuras: 5 portales, 3+ puntos de reaparicion y estacion de reciclaje");

            // Portales circulares: disco atravesable (CrossTrigger es trigger) y animacion (PortalVisuals) en los cuatro.
            int crossable = 0;
            foreach (string id in new[] { "tower-study", "watchtower", "field-circle", "cave", "archive" })
            {
                var portal = Portal.Find(id);
                var cross = portal != null ? portal.transform.Find("CrossTrigger") : null;
                var trigger = cross != null ? cross.GetComponent<Collider>() : null;
                if (trigger != null && trigger.isTrigger && portal.GetComponent<PortalVisuals>() != null) crossable++;
            }
            Check(crossable == 5, $"portales: {crossable}/5 con trigger para atravesar el disco y PortalVisuals");
            // Portal del Archivo (paso 8b; KI-200: en el centro de la rotonda, donde estaba la mesa) con la llegada adentro, sobre el piso.
            var archivePortal = Portal.Find("archive");
            if (archivePortal != null)
            {
                Vector3 ap = archivePortal.transform.position, arr = archivePortal.Arrival != null ? archivePortal.Arrival.position : ap;
                var center = new Vector3(SpellSimulator.World.Map.ValleyShape.ArchiveCenter.x, ap.y, SpellSimulator.World.Map.ValleyShape.ArchiveCenter.y);
                bool inside = Vector3.Distance(ap, center) < 1f;
                bool arrivalIn = Vector3.Distance(new Vector3(arr.x, ap.y, arr.z), center) < 8.5f;
                bool floor = Physics.Raycast(arr + Vector3.up * 0.5f, Vector3.down, 1.5f, ~0, QueryTriggerInteraction.Ignore);
                Check(inside && arrivalIn && floor, $"portal del Archivo: en el centro ({Vector3.Distance(ap, center):F1} m), llegada adentro de la rotonda y sobre piso ({floor})");
            }
            CheckTutorialPens();
            CheckPortalDials();
            CheckBrushbuddy();
            CheckMirror();
            CheckDrawSurfaces30();
            CheckGlowTiles();
            CheckTutorialStations();
            CheckTutorialGuideInkAndLamp();
            CheckTutorialGuideWidth();
            CheckTutorialExternal30();
            CheckTutorialPhaseB30();
            CheckTraceGuideColors();
            CheckTowerEraseRefill();
            CheckTowerTutorial2();

            // --- Tutoriales nuevos, hojas livianas, barquito estable, muros de tierra y Wall Breaker.
            Check(GameObject.Find("Struct_EarthWorkshop") != null && GameObject.Find("Struct_WaterLab") != null && GameObject.Find("Slate_WaterLab") != null,
                "tutoriales nuevos: taller de piedra y laboratorio del lago con su pizarra");
            // Archivo (paso 3): la rotonda existe, tiene los 4 libros que ya no estan en la torre y no queda un pino adentro (r 14).
            {
                bool books = true;
                string missing = "";
                foreach (string id in new[] { "variants", "motion", "shape", "rare" })
                    if (GameObject.Find("Book_" + id) == null) { books = false; missing += id + " "; }
                int treesIn = 0;
                var forest = GameObject.Find("Trees");
                if (forest != null)
                    foreach (Transform tree in forest.transform)
                        if (Vector2.Distance(new Vector2(tree.position.x, tree.position.z), SpellSimulator.World.Map.ValleyShape.ArchiveCenter) < 12f) treesIn++;
                Check(GameObject.Find("Struct_Archive") != null && books && treesIn == 0, $"archivo: rotonda {GameObject.Find("Struct_Archive") != null}, libros {books} {missing}, pinos adentro {treesIn}");
            }
            // Libros de hechizos por elemento (paso 7): uno en cada campo; los libros mixtos viejos ya no estan.
            {
                string missingBooks = "";
                foreach (string id in new[] { "spells-water", "spells-earth", "spells-fire", "spells-wind", "spells-siege", "spells-crystal" })
                    if (GameObject.Find("Book_" + id) == null) missingBooks += id + " ";
                bool oldGone = GameObject.Find("Book_spells-wind-water") == null && GameObject.Find("Book_spells-fire-earth") == null;
                Check(missingBooks.Length == 0 && oldGone, $"libros de hechizos en los campos: faltan [{missingBooks.Trim()}], viejos fuera {oldGone}");
            }
            // Campos de fuego y viento (paso 6): estructuras, blancos que arden y veletas con bisagra; sin pinos a menos de 8 m del centro.
            {
                var fireSite = SpellSimulator.World.Map.ValleyShape.FireFieldCenter;
                var windSite = SpellSimulator.World.Map.ValleyShape.WindFieldCenter;
                bool fireOk = GameObject.Find("Struct_FireField") != null
                    && GameObject.Find("FireTarget_Dummy_FireField") != null && GameObject.Find("FireTarget_Dummy_FireField").GetComponent<SpellSimulator.Reactions.ElementReactive>() != null
                    && GameObject.Find("Sign_FireField_1") != null && GameObject.Find("PaperTray_FireField") != null;
                bool windOk = GameObject.Find("Struct_WindField") != null
                    && GameObject.Find("WindField_Vane_1") != null && GameObject.Find("WindField_Vane_1").GetComponentInChildren<HingeJoint>(true) != null
                    && GameObject.Find("Sign_WindField_1") != null && GameObject.Find("PaperTray_WindField") != null;
                int treesNear = 0;
                var trees = GameObject.Find("Trees");
                if (trees != null)
                    foreach (Transform tree in trees.transform)
                    {
                        Vector2 tp = new Vector2(tree.position.x, tree.position.z);
                        if (Vector2.Distance(tp, fireSite) < 8f || Vector2.Distance(tp, windSite) < 8f) treesNear++;
                    }
                Check(fireOk && windOk && treesNear == 0, $"campos de fuego y viento: fuego {fireOk}, viento {windOk}, pinos adentro {treesNear}");
            }

            // Interior de la torre v2: sin estaciones/alquimia/portal dentro, y los muebles de pared pegados al muro (a menos de 0,7 m).
            {
                Vector3 towerC = SpellSimulator.EditorTools.Map.MapBuilder.TowerOrigin();
                float Flat(Vector3 p) => new Vector2(p.x - towerC.x, p.z - towerC.z).magnitude;
                var towerPortal = Portal.Find("tower-study");
                bool portalOut = towerPortal != null && Flat(towerPortal.transform.position) > SpellSimulator.EditorTools.Map.TowerBuilder.BaseRadius + 2f;
                bool noClutter = GameObject.Find("AlchemyTable") == null && GameObject.Find("WindTable") == null && GameObject.Find("WaterBasin") == null
                    && GameObject.Find("WallBoard_Library") == null && GameObject.Find("DraftingTable") == null;
                bool hugging = true;
                string loose = "";
                foreach (string n in new[] { "Chest_Library_A", "Crate_Library_A", "Bookshelf" })
                {
                    var go = GameObject.Find(n);
                    if (go == null) continue;
                    float gap = SpellSimulator.EditorTools.Map.TowerBuilder.InnerRadius - Flat(go.transform.position);
                    if (gap > 0.9f) { hugging = false; loose += n + " "; }
                }
                // Carteles de pared pegados al muro, y la runa de oro fuera de la torre.
                string farCards = "";
                foreach (string n in new[] { "Note_Tutorial_Practice", "Note_Tutorial_Pile", "Note_Tutorial_Refill", "Note_Tutorial_Door" })
                {
                    var card = GameObject.Find(n);
                    if (card == null) { farCards += n + "(falta) "; continue; }
                    // El cartel de la mesa 1 va en postes pasando la punta de la mesa (pisos24, TutorialLecternRules.TableSignXZ): no es de pared,
                    // pero tiene que quedar adentro de la torre y no en el medio del piso. Los demas, pegados al muro.
                    float wallGap = SpellSimulator.EditorTools.Map.TowerBuilder.InnerRadius - Flat(card.transform.position);
                    if (n == "Note_Tutorial_Refill" ? (wallGap < 0f || wallGap > 3f) : wallGap > 0.25f) farCards += n + " ";
                }
                var gold = GameObject.Find("ImpactGold_S");
                bool goldOut = gold == null || Flat(gold.transform.position) > SpellSimulator.EditorTools.Map.TowerBuilder.BaseRadius + 2f;
                Check(farCards.Length == 0 && goldOut, $"torre v2: carteles pegados al muro (lejos: {farCards}) y runa de oro fuera de la torre ({goldOut})");
                Check(portalOut && noClutter && hugging, $"torre v2: portal fuera de la torre, sin estaciones ni alquimia y muebles pegados al muro (portal fuera {portalOut}, limpio {noClutter}, sueltos: {loose})");
                // iconos23: carteles con ícono (saltar y agacharse, con su flecha de mandos; agarrar; uno de afuera).
                string noIcon = "";
                foreach (string n in new[] { "Note_Tutorial_Jump", "Note_Tutorial_Crouch", "Note_Tutorial_Grab", "Sign_Lab" })
                {
                    var sign = GameObject.Find(n);
                    if (sign == null || sign.GetComponent<SpellSimulator.World.SignIcon>() == null || sign.transform.Find("Icon") == null) noIcon += n + " ";
                }
                var jumpCard = GameObject.Find("Note_Tutorial_Jump");
                var crouchCard = GameObject.Find("Note_Tutorial_Crouch");
                bool arrows = jumpCard != null && jumpCard.transform.Find("IconArrowUp") != null && crouchCard != null && crouchCard.transform.Find("IconArrowDown") != null;
                Check(noIcon.Length == 0 && arrows, $"iconos23: carteles con ícono (sin ícono: {noIcon}; flechas de saltar y agacharse {arrows}) · si falla, correr MapBuilder.Build()");
            }

            var columns = new System.Collections.Generic.List<SpellSimulator.Compiler.SignReading>
            {
                SmokeSign("column", 0f), SmokeSign("column", 180f)
            };
            var wallSpell = new SpellSimulator.Compiler.SpellIR
            {
                element = SpellSimulator.Compiler.ElementType.Earth, inkPower = 1f, range = 0.5f, force = 0.6f,
                plan = SpellSimulator.Compiler.PlanResolver.Resolve(columns, "earth", "earth", 0.9f)
            };
            var frame = new SpellSimulator.Output.SealFrame { Origin = new Vector3(0f, 0.1f, -20f), Right = Vector3.right, Up = Vector3.forward, Normal = Vector3.up, Radius = 0.3f, Scale = 0.3f };
            int piecesBefore = SpellSimulator.Output.SolidPiece.Count;
            int pieces = SpellSimulator.Output.EarthShapes.Spawn(wallSpell, frame, null);
            Check(pieces >= 2 && SpellSimulator.Output.SolidPiece.Count == piecesBefore + pieces, $"tierra + columna levanta un muro de {pieces} piezas");
            int removed = MeshBreaker.Break(TowerWallPoint(), 1.5f, false);
            Check(removed > 0, $"Wall Breaker abre un hueco en la pared de la torre ({removed} triangulos)");
            var studyPortal = Portal.Find("tower-study");
            int safe = studyPortal != null ? MeshBreaker.Break(studyPortal.transform.position, 1.2f, false) : -1;
            Check(safe == 0, "Wall Breaker no corta cerca de un portal");
            MeshBreaker.RestoreAll();
            foreach (var piece in Object.FindObjectsByType<SpellSimulator.Output.SolidPiece>(FindObjectsSortMode.None)) Object.Destroy(piece.gameObject);
        }

        /// <summary>Hechizos propios (ADR-034): guardar, renombrar, borrar y recargar desde disco (archivo temporal, no toca el real) + teclado virtual.</summary>
        private static void CheckSavedSpells()
        {
            string tmp = Path.Combine(Path.GetTempPath(), "hechizos-smoke-" + System.Guid.NewGuid().ToString("N") + ".json");
            SpellLibraryStore.PathOverride = tmp;
            try
            {
                var strokes = new List<List<Vector2>>
                {
                    new List<Vector2> { new Vector2(-0.3f, 0f), new Vector2(0f, 0.4f), new Vector2(0.3f, 0f) },
                    SpellStrokeBuilder.Ring(34f),
                };
                var lib = new SpellLibrary();
                SpellDef def = lib.Add(null, "fire", strokes, 34f, "directed");
                bool saved = def != null && SpellLibraryStore.Save(lib);
                var again = saved ? SpellLibraryStore.Load() : null;
                bool loaded = again != null && again.Count == 1 && again.Items[0].Name == "Fuego · proyectil" && again.Items[0].Strokes.Count == 2;
                bool renamed = loaded && again.Rename(again.Items[0].Id, "Mi llama") && SpellLibraryStore.Save(again) && SpellLibraryStore.Load().Items[0].Name == "Mi llama";
                var third = SpellLibraryStore.Load();
                bool deleted = third.Count == 1 && third.Remove(third.Items[0].Id) && SpellLibraryStore.Save(third) && SpellLibraryStore.Load().Count == 0;
                string typed = "";
                foreach (char c in "mi llama") for (int i = 0; i < VirtualKeyboard.KeyCount; i++) if (VirtualKeyboard.KeyAt(i) == c.ToString()) { typed = VirtualKeyboard.Press(typed, i); break; }
                Check(saved && loaded && renamed && deleted && typed == "Mi Llama",
                    $"hechizos propios: guardar ({saved}), recargar ({loaded}), renombrar ({renamed}), borrar ({deleted}), teclado virtual ('{typed}')");
            }
            finally
            {
                SpellLibraryStore.PathOverride = null;
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            }
        }

        private static void CheckAvatarEditor(Grimoire book, Transform avatar)
        {
            book.OpenCharacter(); // vestidor: el editor solo se abre desde el espejo (antes: Opciones → «Personalizar personaje»)
            GrimoireButton Button(string label) => System.Array.Find(book.GetComponentsInChildren<GrimoireButton>(false),
                button => button.GetPressPrompt() == label);
            bool PreviewReady()
            {
                var picture = System.Array.Find(book.GetComponentsInChildren<MeshRenderer>(false),
                    renderer => renderer.gameObject.name == "Imagen del personaje");
                return picture != null && picture.sharedMaterial.mainTexture is RenderTexture texture && texture.IsCreated();
            }

            bool portrait = PreviewReady();
            bool opened = book.CurrentScreen == GrimoireScreen.Character && PreviewReady();
            bool palette = Button("Color de pelo 12") != null && Button("Color ropa 1 12") != null
                && Button("Color ropa 2 12") != null && Button("Tono de piel 6") != null;
            var previewCamera = System.Array.Find(Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None),
                camera => camera.name == "Cámara de retrato");
            float fullSize = previewCamera != null ? previewCamera.orthographicSize : 0f;
            Button("Acercar cara")?.Press();
            bool zoom = previewCamera != null && previewCamera.orthographicSize < fullSize;
            Button("Cuerpo entero")?.Press();
            zoom &= previewCamera != null && Mathf.Approximately(previewCamera.orthographicSize, fullSize);
            bool slider = Button("Girar personaje") != null;
            var catalog = Resources.Load<AvatarCatalog>("Avatar/Catalog");
            var serialized = catalog != null ? new SerializedObject(catalog) : null;
            bool variants = serialized != null && serialized.FindProperty("hair").arraySize >= 9
                && serialized.FindProperty("faces").arraySize >= 18;
            var mount = avatar != null ? System.Array.Find(avatar.GetComponentsInChildren<Transform>(false),
                node => PlayerAvatar.RigNodeName(node.name) == "HairMount") : null;
            // La ropa y la piel del cuerpo liviano salen de una textura de paleta (AvatarPalette): se lee la casilla.
            var bodyMesh = avatar != null ? System.Array.Find(avatar.GetComponentsInChildren<Renderer>(false),
                renderer => renderer.sharedMaterial != null && renderer.sharedMaterial.name == AvatarPalette.MaterialName) : null;
            var faceMesh = avatar != null ? System.Array.Find(avatar.GetComponentsInChildren<Renderer>(false),
                renderer => renderer.sharedMaterial != null && renderer.sharedMaterial.name == "Avatar_Face") : null;
            var overrides = new MaterialPropertyBlock();
            Color PaletteColor(int cell)
            {
                if (bodyMesh == null) return default;
                bodyMesh.GetPropertyBlock(overrides, 0);
                return overrides.GetTexture("_BaseMap") is Texture2D map ? map.GetPixel(cell, 0) : default;
            }
            Color MantleColor() => PaletteColor(AvatarPalette.CapeCell);
            Color SkinColor() => PaletteColor(AvatarPalette.SkinCell);
            Texture FaceMap()
            {
                if (faceMesh == null) return null;
                faceMesh.GetPropertyBlock(overrides, 0);
                return overrides.GetTexture("_BaseMap");
            }
            GameObject previousHair = null;
            if (mount != null)
                foreach (Transform child in mount)
                    if (child.gameObject.activeSelf) { previousHair = child.gameObject; break; }

            bool hadHair = PlayerPrefs.HasKey("Avatar.Hair"), hadFace = PlayerPrefs.HasKey("Avatar.Face");
            bool hadCape = PlayerPrefs.HasKey("Avatar.Cape");
            bool hadSkin = PlayerPrefs.HasKey("Avatar.Skin");
            int oldHair = PlayerPrefs.GetInt("Avatar.Hair"), oldFace = PlayerPrefs.GetInt("Avatar.Face");
            int oldCape = PlayerPrefs.GetInt("Avatar.Cape");
            int oldSkin = PlayerPrefs.GetInt("Avatar.Skin", 2);
            bool hairChanged = false, faceChanged = false, mantleChanged = false, skinChanged = false;
            if (opened && variants)
            {
                Button("Pelo siguiente")?.Press();
                GameObject currentHair = null;
                if (mount != null)
                    foreach (Transform child in mount)
                        if (child.gameObject.activeSelf) { currentHair = child.gameObject; break; }
                hairChanged = currentHair != previousHair && PlayerPrefs.GetInt("Avatar.Hair") != oldHair
                    && (currentHair == null || Quaternion.Angle(currentHair.transform.localRotation, Quaternion.identity) < 0.1f);
                Button("Pelo anterior")?.Press();
                Texture oldMap = FaceMap();
                Button("Cara siguiente")?.Press();
                faceChanged = FaceMap() != oldMap && PlayerPrefs.GetInt("Avatar.Face") != oldFace;
                Button("Cara anterior")?.Press();
                Color oldColor = MantleColor();
                Button(oldCape == 1 ? "Color ropa 2 3" : "Color ropa 2 2")?.Press();
                mantleChanged = MantleColor() != oldColor;
                Button($"Color ropa 2 {oldCape + 1}")?.Press();
                Color oldSkinColor = SkinColor();
                Texture unchangedFace = FaceMap();
                int nextSkin = oldSkin == 5 ? 0 : 5;
                Button($"Tono de piel {nextSkin + 1}")?.Press();
                skinChanged = SkinColor() != oldSkinColor && PlayerPrefs.GetInt("Avatar.Skin") == nextSkin && FaceMap() == unchangedFace;
                Button($"Tono de piel {oldSkin + 1}")?.Press();
                if (!hadHair) PlayerPrefs.DeleteKey("Avatar.Hair");
                if (!hadFace) PlayerPrefs.DeleteKey("Avatar.Face");
                if (!hadCape) PlayerPrefs.DeleteKey("Avatar.Cape");
                if (!hadSkin) PlayerPrefs.DeleteKey("Avatar.Skin");
                PlayerPrefs.Save();
            }

            int bodyMeshes = avatar != null ? avatar.GetComponentsInChildren<Renderer>(false).Length : 0;
            Check(bodyMeshes > 0 && bodyMeshes <= 3, $"cuerpo liviano: {bodyMeshes} mallas por jugador (hasta 3)");

            Button("Listo")?.Press();
            Check(portrait && opened && palette && slider && zoom && variants && hairChanged && faceChanged && mantleChanged && skinChanged
                && !book.IsOpen,
                $"editor de personaje: retrato {portrait}, cuerpo {opened}, paletas {palette}, giro {slider}, zoom {zoom}, catálogo {variants}, "
                + $"pelo {hairChanged}, cara {faceChanged}, mantle {mantleChanged}, piel {skinChanged} y «Listo» cierra {!book.IsOpen}");
        }

        /// <summary>
        /// Bloque «Laboratorio» (Docs/LABORATORIO_PLAN.md fases 2a/2b y LABORATORIO_V2_PLAN.md): paso de masa, caja de 25 y de
        /// 600 kg, zona de viento, reinicio (borra lo materializado y conserva los valores), tuning del fuego y «por defecto»,
        /// overlay de las lentes; v2: banco de sellos (SetVar/GetVar, cada receta lanzada con temblor 0, gust obligatoria),
        /// controles enlazados, un LabControl que mueve su variable, LabWindVisual con zona; registro CSV redirigido a Logs/
        /// (con la fila «sello»). Corre a lo largo de varios ticks: cada <c>yield return null</c> espera uno.
        /// </summary>
        private static IEnumerator LabChecks()
        {
            var parameters = LabParameters.Current;
            var spawner = LabSpawner.Current;
            var world = Object.FindFirstObjectByType<MagicWorld>();
            var grass = GrassFire.Current;
            Check(parameters != null && spawner != null && world != null, "laboratorio: LabParameters, LabSpawner y MagicWorld en la escena");
            if (parameters == null || spawner == null || world == null) yield break;
            spawner.ClearAll();
            parameters.ResetAll();

            // Registro propio en Logs/: overridePath se lee en Awake, por eso el componente se agrega con el objeto inactivo.
            if (File.Exists(LabLogPath)) File.Delete(LabLogPath);
            var logGo = new GameObject("HarnessLabLog");
            logGo.SetActive(false);
            var log = logGo.AddComponent<LabSessionLog>();
            var logSo = new SerializedObject(log);
            logSo.FindProperty("overridePath").stringValue = LabLogPath;
            logSo.ApplyModifiedPropertiesWithoutUndo();
            logGo.SetActive(true);
            yield return null;

            // --- Perilla: un paso de masa (default 10 -> 25 kg).
            float before = parameters.Get(LabVariableId.Mass);
            parameters.Step(LabVariableId.Mass, 1);
            Check(Mathf.Approximately(before, 10f) && Mathf.Approximately(parameters.Get(LabVariableId.Mass), 25f),
                "laboratorio: la perilla de masa sube un paso (10 -> 25 kg)");
            // El registro agrupa los pasos: la fila de la perilla sale 0,6 s despues del ultimo.
            for (float end = Time.realtimeSinceStartup + LabSessionLog.KnobGroupSeconds + 0.3f; Time.realtimeSinceStartup < end;) yield return null;

            // --- Materializar: caja con la masa de la perilla y zona de viento.
            var light = spawner.Materialize(LabSpawnKind.Box);
            var lightBody = light != null ? light.GetComponent<Rigidbody>() : null;
            Check(lightBody != null && Mathf.Approximately(lightBody.mass, 25f), "laboratorio: materializar crea una caja con Rigidbody.mass = 25");
            var wind = spawner.Materialize(LabSpawnKind.Wind);
            Check(wind != null && wind.GetComponent<LabWindZone>() != null, "laboratorio: materializar viento crea una LabWindZone");

            // Caja de 600 kg (masa maxima = Movable.maxMass), despues del enfriamiento de 1 s por boton (tiempo de juego).
            parameters.Set(LabVariableId.Mass, 600f);
            float pressedAt = Time.time;
            for (float end = Time.realtimeSinceStartup + 5f; Time.time - pressedAt < 1.2f && Time.realtimeSinceStartup < end;) yield return null;
            var heavy = spawner.Materialize(LabSpawnKind.Box);
            var heavyBody = heavy != null ? heavy.GetComponent<Rigidbody>() : null;
            Check(heavyBody != null && Mathf.Approximately(heavyBody.mass, 600f), "laboratorio: caja de 600 kg con Rigidbody.mass = 600");

            // --- Reinicio del mundo: borra lo materializado (Destroy, al final del frame) y conserva los valores de la mesa.
            world.ResetWorld();
            int resetFrame = Time.frameCount;
            while (Time.frameCount < resetFrame + 2) yield return null;
            Check(light == null && heavy == null && wind == null && Mathf.Approximately(parameters.Get(LabVariableId.Mass), 600f),
                "laboratorio: el reinicio borra lo materializado y conserva los valores");

            // --- Fuego: SetTuning se aplica en vivo y «por defecto» (ResetAll) lo restaura.
            if (grass != null)
            {
                parameters.Set(LabVariableId.FireDecay, 0.9f);
                parameters.Set(LabVariableId.FireMaxGenerations, 10f);
                bool applied = Mathf.Abs(grass.GenerationDecay - 0.9f) < 1e-3f && grass.MaxGenerations == 10;
                parameters.ResetAll();
                float defaultDecay = LabCatalog.Get(LabVariableId.FireDecay).Default;
                int defaultGenerations = Mathf.RoundToInt(LabCatalog.Get(LabVariableId.FireMaxGenerations).Default);
                bool restored = Mathf.Abs(grass.GenerationDecay - defaultDecay) < 1e-3f && grass.MaxGenerations == defaultGenerations
                    && Mathf.Approximately(parameters.Get(LabVariableId.Mass), 10f);
                Check(applied, "laboratorio: SetTuning del fuego aplicado (debilitamiento 0,90 y 10 generaciones)");
                Check(restored, "laboratorio: «por defecto» restaura el fuego (0,78 y 6) y la masa");
            }
            else failures.Add("laboratorio: falta GrassFire para el tuning del fuego");

            // --- Lentes: el overlay se prende y se apaga sin excepciones (los errores de su LateUpdate los cuenta OnLog).
            bool toggled;
            try
            {
                LabOverlay.Visible = true;
                bool on = LabOverlay.Visible;
                LabOverlay.Visible = false;
                bool off = !LabOverlay.Visible;
                LabOverlay.Visible = true;
                toggled = on && off && LabOverlay.Visible;
            }
            catch (System.Exception e)
            {
                failures.Add("laboratorio: el overlay lanzo " + e.GetType().Name + ": " + e.Message);
                toggled = false;
            }
            for (float end = Time.realtimeSinceStartup + 0.5f; Time.realtimeSinceStartup < end;) yield return null;
            LabOverlay.Visible = false;
            Check(toggled && !LabOverlay.Visible, "laboratorio: las lentes prenden y apagan el overlay");
            Check(GameObject.Find("LabOverlay") == null, "laboratorio (B8): sin el overlay v5 en la escena (32 etiquetas que no se dibujaban)");

            // --- Lienzos A: marco de cara de disparo, atril con slot (acoplar, cambiar, girar) y libretas de 8 hojas maximo.
            var easelGo = Find("Easel_Field");
            var easelComp = easelGo != null ? easelGo.GetComponent<SpellSimulator.World.CanvasEasel>() : null;
            var slotted = easelComp != null ? easelComp.Occupant : null;
            Check(easelComp != null && slotted != null && slotted.Docked, "lienzos A: el atril del campo arranca con su lienzo acoplado al slot");
            var easelBody = easelGo != null ? easelGo.GetComponent<Rigidbody>() : null;
            Check(easelBody != null && !easelBody.isKinematic && easelGo.GetComponent<SpellSimulator.World.Movable>() != null,
                "lienzos A: el atril es un objeto fisico pesado y agarrable (Rigidbody dinamico + Movable)");
            // atriles25: catálogo de soportes. Los caballetes de tutorial exterior sueltos (C) de las zonas de práctica tienen slot con su lienzo,
            // botón de invertir y física de objeto pesado; el gigante es el grande y ancho (marco de 1,4 × 1,6 con el papel L).
            {
                int fieldEasels = 0, fieldOk = 0;
                foreach (var e in Object.FindObjectsByType<SpellSimulator.World.CanvasEasel>(FindObjectsSortMode.None))
                {
                    if (!e.name.StartsWith("Easel_") || !e.name.EndsWith("_A")) continue;
                    fieldEasels++;
                    var rb = e.GetComponent<Rigidbody>();
                    if (e.Occupant != null && e.Occupant.Docked && rb != null && !rb.isKinematic && e.GetComponent<SpellSimulator.World.Movable>() != null
                        && e.GetComponentInChildren<SpellSimulator.World.EaselReverseButton>(true) != null) fieldOk++;
                }
                var giant = Find("Easel_GiantCanvas_Field");
                var giantMesh = giant != null ? giant.GetComponent<MeshFilter>()?.sharedMesh : null;
                bool giantWide = giantMesh != null && giantMesh.bounds.size.x > 1.6f && giantMesh.bounds.size.x < 2f;
                // atriles25b: la hoja L del gigante no entra en un caballete chico, y en el ancho si.
                var giantEasel = giant != null ? giant.GetComponent<SpellSimulator.World.CanvasEasel>() : null;
                SpellSimulator.World.CanvasEasel smallEasel = null;
                foreach (var e in Object.FindObjectsByType<SpellSimulator.World.CanvasEasel>(FindObjectsSortMode.None))
                    if (e.name.StartsWith("Easel_") && e.name.EndsWith("_A")) { smallEasel = e; break; }
                var paperL = giantEasel != null ? giantEasel.Occupant : null;
                Check(paperL != null && smallEasel != null && !smallEasel.Accepts(paperL) && giantEasel.Accepts(paperL),
                    "atriles25b: la hoja L entra en el caballete ancho y no en el chico");
                Check(fieldEasels > 0 && fieldOk == fieldEasels && giantWide,
                    $"atriles25: {fieldOk}/{fieldEasels} caballetes sueltos de tutorial exterior con slot, botón y física; el gigante es el ancho ({(giantMesh != null ? giantMesh.bounds.size.x : 0f):F2} m)");
            }
            var reverseButton = easelGo != null ? easelGo.GetComponentInChildren<SpellSimulator.World.EaselReverseButton>(true) : null;
            if (reverseButton != null && slotted != null && slotted.TryGetComponent(out DrawingCanvas slottedDrawing))
            {
                float sign0 = slottedDrawing.InkSign;
                reverseButton.Press();
                bool reversed = Mathf.Approximately(slottedDrawing.InkSign, -sign0) && easelComp.Reversed;
                reverseButton.Press();
                bool restored = Mathf.Approximately(slottedDrawing.InkSign, sign0) && !easelComp.Reversed;
                Check(reversed && restored, "lienzos A: el boton del atril invierte el sentido de disparo del lienzo puesto y vuelve");
            }
            else failures.Add("lienzos A: falta el boton de sentido del atril");
            if (easelComp != null && slotted != null)
            {
                // El lienzo sigue al atril cuando se lo lleva a otro lugar (sin fisicas: se teletransporta y se espera un frame).
                Vector3 centerBefore = slotted.WorldCenter;
                Vector3 shift = new Vector3(1.5f, 0f, 0.5f);
                easelGo.transform.position += shift;
                if (easelBody != null) easelBody.position = easelGo.transform.position;
                { int wfEnd = Time.frameCount + 2; while (Time.frameCount < wfEnd) yield return null; } // cuadros de juego de verdad (smoke28)
                Check(slotted.Docked && (slotted.WorldCenter - easelComp.Slot.position).magnitude < 0.1f && (slotted.WorldCenter - centerBefore).magnitude > 0.5f,
                    $"lienzos A: el lienzo acoplado sigue al atril cuando lo mueven (a {(slotted.WorldCenter - easelComp.Slot.position).magnitude:0.00} m del slot, se movio {(slotted.WorldCenter - centerBefore).magnitude:0.00} m)");
                easelGo.transform.position -= shift;
                if (easelBody != null) easelBody.position = easelGo.transform.position;
                // Cambio: un lienzo suelto cerca del slot entra y el anterior sale.
                var other = Find("Notebook_A");
                var otherCanvas = other != null ? other.GetComponent<SpellSimulator.World.PhysicalCanvas>() : null;
                if (otherCanvas != null)
                {
                    other.transform.position = easelComp.Slot.position + easelComp.Slot.forward * 0.4f;
                    bool snapped = SpellSimulator.World.CanvasEasel.TrySnap(otherCanvas);
                    Check(snapped && easelComp.Occupant == otherCanvas && !slotted.Docked, "lienzos A: acercar una libreta al atril ocupado cambia los lienzos");
                    var pagesComp = other.GetComponent<SpellSimulator.World.NotebookPages>();
                    Check(pagesComp != null && pagesComp.PageCount == SpellSimulator.Canvas.CanvasRules.MaxPages, "lienzos A: la libreta tiene 8 hojas");
                }
                if (world != null) world.ResetWorld();
            }

            // --- Lienzos B: pinceles sin deslizador de grosor.
            PhysicalTool brushPen = null;
            foreach (var pt in Object.FindObjectsByType<PhysicalTool>(FindObjectsSortMode.None)) if (pt.Kind == PhysicalTool.ToolKind.Pen) { brushPen = pt; break; }
            if (brushPen != null)
            {
                float widthBefore = brushPen.PenWidthMeters;
                brushPen.CycleWidth(1);
                bool unchanged = brushPen.WidthCount == 0 && Mathf.Approximately(widthBefore, brushPen.PenWidthMeters);
                brushPen.ApplyBrush(SpellSimulator.Core.BrushRules.Catalog[3]);
                bool applied = Mathf.Approximately(brushPen.PenWidthMeters, SpellSimulator.Core.BrushRules.Catalog[3].widthMeters) && brushPen.HudName == SpellSimulator.Core.BrushRules.Catalog[3].name;
                Check(unchanged && applied, $"lienzos B: la pluma no tiene grosor elegible (sin slider {unchanged}) y ApplyBrush la vuelve el pincel pedido ({applied})");
            }
            else failures.Add("lienzos B: no hay pluma en la escena");

            // --- Lienzos C: restocker (pinceles y lienzos a medida; lo sacado no se guarda).
            var restocker = Object.FindFirstObjectByType<SpellSimulator.World.CanvasRestocker>();
            if (restocker == null) failures.Add("lienzos C: no existe el restocker");
            else
            {
                GameObject brushGo = restocker.DispenseBrush(2);
                var brushTool = brushGo != null ? brushGo.GetComponent<PhysicalTool>() : null;
                Check(brushTool != null && Mathf.Approximately(brushTool.PenWidthMeters, SpellSimulator.Core.BrushRules.Catalog[2].widthMeters),
                    "lienzos C: el restocker da el pincel del catalogo con su grosor");
                restocker.Press(SpellSimulator.World.RestockerAction.Kind, 0);
                restocker.Press(SpellSimulator.World.RestockerAction.PagesMore, 0);
                restocker.Press(SpellSimulator.World.RestockerAction.PagesMore, 0);
                restocker.Press(SpellSimulator.World.RestockerAction.PagesMore, 0);
                GameObject bookGo = restocker.DispenseCanvas();
                var bookPages = bookGo != null ? bookGo.GetComponent<SpellSimulator.World.NotebookPages>() : null;
                bool bookOk = bookPages != null && bookPages.PageCount == restocker.Selection.pages && bookPages.PageCount <= SpellSimulator.Canvas.CanvasRules.MaxPages
                    && bookGo.GetComponent<SpellSimulator.World.PhysicalCanvas>() != null;
                Check(bookOk, "lienzos C: el restocker saca una libreta con las hojas elegidas, grabable");
                for (int i = 0; i < SpellSimulator.Canvas.RestockRules.MaxSpawnedPerKind + 3; i++) restocker.DispenseBrush(0);
                Check(restocker.SpawnedBrushes.Count <= SpellSimulator.Canvas.RestockRules.MaxSpawnedPerKind, "lienzos C: el tope de pinceles sacados se respeta");
                foreach (var g in new List<GameObject>(restocker.SpawnedBrushes)) if (g != null) Object.Destroy(g);
                if (bookGo != null) Object.Destroy(bookGo);
            }

            // --- Lienzos 0: sin poste del papel de prueba y «Limpiar efectos» (boton + despawn de marcas).
            bool noStand = GameObject.Find("LabPaperStand") == null;
            bool fxButton = false;
            foreach (var lb in Object.FindObjectsByType<LabBenchButton>(FindObjectsSortMode.None)) if (lb.name == "LabClearEffects") fxButton = true;
            LabEffects.Clear();
            Check(noStand && fxButton, $"lienzos 0: el papel del laboratorio flota (sin poste {noStand}) y existe «Limpiar efectos» ({fxButton})");

            // --- Laboratorio v2: banco de sellos, controles enlazados y viento visible.
            var bench = LabSealBench.Current;
            Check(bench != null && bench.Canvas != null && GameObject.Find("LabBench") != null, "laboratorio v2: banco de sellos (LabBench) con lienzo de prueba");
            if (bench != null && bench.Canvas != null)
            {
                // Tanda lab25: el papel de prueba arranca acostado en el piso, con la cara al cielo y del tamaño de la hoja M (0,55 m).
                // Se vuelve a su arranque con ResetVars de las variables del papel (las mismas del sello por defecto).
                bench.ResetVars(new[] { LabSealVarId.PaperSize, LabSealVarId.PaperPose, LabSealVarId.PaperX, LabSealVarId.PaperDistance,
                    LabSealVarId.PaperYaw, LabSealVarId.PaperHeight, LabSealVarId.PaperTilt });
                bench.Rebuild();
                var lab25Paper = bench.Canvas;
                var lab25Renderer = lab25Paper.GetComponent<Renderer>();
                Vector3 lab25Normal = lab25Paper.transform.TransformDirection(lab25Paper.SurfaceNormalLocal).normalized;
                float lab25Bottom = lab25Renderer != null ? lab25Renderer.bounds.min.y - bench.PaperGroundWorld.y : -1f;
                float lab25Side = lab25Renderer != null ? Mathf.Max(lab25Renderer.bounds.size.x, lab25Renderer.bounds.size.z) : 0f;
                bool lab25Ok = bench.Spec.paperPose == LabSealSpec.DefaultPaperPose && Mathf.Abs(lab25Normal.y) > 0.98f
                    && bench.PaperEmissionWorld.y > 0.95f && lab25Bottom > -0.01f && lab25Bottom < 0.05f
                    && Mathf.Abs(lab25Side - LabSealSpec.DefaultPaperSize) < 0.06f;
                Check(lab25Ok, $"lab25: papel de prueba de arranque acostado en el piso (normal y {lab25Normal.y:F2}, dispara arriba {bench.PaperEmissionWorld.y:F2}, borde a {lab25Bottom * 100f:F1} cm del piso, lado {lab25Side:F2} m, atajo {bench.Spec.paperPose}/{LabSealSpec.DefaultPaperPose})");
                // Los chequeos del laboratorio que siguen se midieron con el papel de pie («Frente»): se fija acá para no cambiar sus condiciones.
                bench.SetVar(LabSealVarId.PaperPose, 0f);

                // SetVar cambia GetVar (y deja una fila «sello» en el registro, agrupada como las perillas).
                float fill = bench.GetVar(LabSealVarId.RingFill);
                float fillTarget = fill > 0.6f ? 0.5f : 0.7f;
                bench.SetVar(LabSealVarId.RingFill, fillTarget);
                Check(Mathf.Abs(bench.GetVar(LabSealVarId.RingFill) - fillTarget) < 1e-3f, "laboratorio v2: SetVar cambia GetVar (llenado del anillo)");
                for (float end = Time.realtimeSinceStartup + LabSessionLog.KnobGroupSeconds + 0.3f; Time.realtimeSinceStartup < end;) yield return null;

                // Cada receta con temblor 0: Launch() compila valido y con el elemento de su sigilo. Solo gust es obligatoria
                // (riesgo 1: el ONNX puede no leer bien trazos sinteticos); el resto se cuenta y se reporta.
                var smokeCaster = Object.FindFirstObjectByType<SpellSimulator.Casting.SpellCaster>();
                var glyphs = smokeCaster != null ? smokeCaster.Glyphs : null;
                var recipes = new List<string>(bench.RecipeIds);
                int total = 0, valid = 0, matching = 0;
                bool gustSeen = false, gustOk = false;
                var missed = new StringBuilder();
                foreach (string id in recipes)
                {
                    if (id == LabSealBenchMath.FreeRecipeId) continue;
                    bench.ApplyRecipe(id);
                    bench.SetVar(LabSealVarId.Tremor, 0f);
                    bench.Launch();
                    total++;
                    var expected = ExpectedElement(glyphs, bench.Spec.sigilId);
                    bool ok = bench.LastCastValid && (expected == SpellSimulator.Compiler.ElementType.None || bench.LastElement == expected);
                    if (bench.LastCastValid) valid++;
                    if (ok) matching++;
                    else missed.Append(id).Append(' ');
                    if (id == "gust")
                    {
                        gustSeen = true;
                        gustOk = ok;
                    }
                    yield return null;
                }
                Check(gustSeen && gustOk, "laboratorio v2: la receta gust (temblor 0) compila valida y de viento");
                string recipeReport = $"laboratorio v2: {matching}/{total} recetas compilan con su elemento ({valid} validas)" +
                                      (missed.Length > 0 ? " [fallan: " + missed.ToString().Trim() + "]" : "");
                passed.Append(recipeReport).Append("; ");
                Debug.Log("[PlaySmoke] " + recipeReport);
                // Agua (Plan W b): la receta water_jet debe crear el tubo continuo (WaterJetTube) y mostrarlo; el reinicio lo borra.
                bool jetRecipe = recipes.Contains("water_jet");
                bool jetLaunched = false, jetTube = false, jetVisible = false;
                if (jetRecipe)
                {
                    world.ResetWorld();
                    bench.ApplyRecipe("water_jet");
                    bench.SetVar(LabSealVarId.Tremor, 0f);
                    bench.Launch();
                    jetLaunched = bench.LastCastValid;
                    for (float end = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < end;)
                    {
                        yield return null;
                        var tubes = Object.FindObjectsByType<SpellSimulator.Output.WaterJetTube>(FindObjectsSortMode.None);
                        if (tubes.Length > 0) jetTube = true;
                        foreach (var tube in tubes)
                            if (tube != null && tube.TryGetComponent(out MeshRenderer tubeRend) && tubeRend.enabled) jetVisible = true;
                        if (jetVisible) break;
                    }
                }
                Check(jetRecipe && jetLaunched && jetTube && jetVisible,
                    $"agua: la receta water_jet lanza un chorro con tubo continuo visible (receta {jetRecipe}, lanzo {jetLaunched}, tubo {jetTube}, visible {jetVisible})");
                // Agua (Plan W c, aprobada por Tamara el 2026-12-07): la receta water_orb (Hold) hace flotar una masa de agua visible sobre el sello.
                bool orbRecipe = recipes.Contains("water_orb");
                bool orbLaunched = false, orbFloating = false, orbVisible = false;
                float orbRadius = 0f;
                string orbSigns = "sin plan";
                if (orbRecipe)
                {
                    world.ResetWorld();
                    bench.ApplyRecipe("water_orb");
                    // El banco arma un solo tipo de signo por sello: para water_orb (columnas + esferas) elige columnas. Se fuerzan esferas.
                    int orbSign = new List<string>(bench.SignIds).IndexOf("orb");
                    if (orbSign >= 0) bench.SetVar(LabSealVarId.SignType, orbSign);
                    bench.SetVar(LabSealVarId.Tremor, 0f);
                    bench.Launch();
                    orbLaunched = bench.LastCastValid;
                    var orbPlan = bench.LastSpell.plan;
                    if (orbPlan != null)
                    {
                        var signNames = new StringBuilder();
                        foreach (var s in orbPlan.Signs) signNames.Append(s.Manifestation).Append(' ');
                        orbSigns = $"orb {orbPlan.Orb:F2}, signos [{signNames.ToString().Trim()}]";
                    }
                    for (float end = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < end;)
                    {
                        yield return null;
                        foreach (var orb in Object.FindObjectsByType<SpellSimulator.Output.WaterOrb>(FindObjectsSortMode.None))
                        {
                            if (orb == null || !orb.Floating) continue;
                            orbFloating = true;
                            orbRadius = orb.Radius;
                            if (orb.TryGetComponent(out MeshRenderer orbRend) && orbRend.enabled) orbVisible = true;
                        }
                        if (orbVisible) break;
                    }
                    world.ResetWorld();
                    { int wfEnd = Time.frameCount + 2; while (Time.frameCount < wfEnd) yield return null; } // cuadros de juego de verdad (smoke28)
                }
                bool orbGone = Object.FindObjectsByType<SpellSimulator.Output.WaterOrb>(FindObjectsSortMode.None).Length == 0;
                Check(orbRecipe && orbLaunched && orbFloating && orbVisible && orbRadius > 0.05f && orbGone,
                    $"agua: la receta water_orb hace flotar una masa de agua visible y el reinicio la borra (receta {orbRecipe}, lanzo {orbLaunched}, flota {orbFloating}, visible {orbVisible}, radio {orbRadius:F2} m, borrada {orbGone}, {orbSigns})");
                // agua29: el chorro sigue un arco segun el angulo (arriba corona, costado cae lejos, abajo cerca) y empuja donde pega.
                foreach (object agua29Step in HarnessWaterArc.Run(bench, world, Check)) yield return agua29Step;
                // fisica30: viento sobre cajas y puente, corriente de la cascada y lago que reacciona al agua.
                foreach (object fisica30Step in HarnessPhysicsWorld.Run(bench, world, Check)) yield return fisica30Step;
                bench.ResetSpec();
                world.ResetWorld();   // borra lo que dejaron los hechizos de prueba en la pista
                int recipesFrame = Time.frameCount;
                while (Time.frameCount < recipesFrame + 2) yield return null;
            }

            // --- KI-205: puente colgante sobre el arroyo. Asienta sin cortarse, cuelga al medio, una carga pesada lo corta y el reinicio lo rearma.
            {
                var bridgeGo = GameObject.Find("RopeBridge_Arroyo");
                var bridge = bridgeGo != null ? bridgeGo.GetComponent<RopeBridge>() : null;
                bool settled = false, hangs = false, cut = false, rebuilt = false;
                int planksN = 0, brokenAfterLoad = 0;
                float midDrop = float.NaN;
                if (bridge != null && world != null)
                {
                    Time.timeScale = SmokeSimSpeed;   // fisica8: misma simulacion, mas pasos por cuadro
                    world.ResetWorld();
                    for (float end = Time.time + 2f; Time.time < end;) yield return null;
                    planksN = bridge.PlankCount;
                    settled = bridge.Dynamic && planksN >= 10 && bridge.BrokenJoints == 0;
                    var midPlank = bridge.Plank(planksN / 2);
                    float anchorY = (bridge.AnchorA.y + bridge.AnchorB.y) * 0.5f;
                    midDrop = anchorY - midPlank.position.y;
                    hangs = midDrop > 0.05f && midDrop < 1.2f;
                    // Carga: una esfera de 400 kg soltada a 2,5 m sobre la tabla del medio (como una roca grande de tierra).
                    var load = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    load.name = "Smoke_BridgeLoad";
                    load.transform.position = midPlank.position + Vector3.up * 2.5f;
                    load.transform.localScale = Vector3.one * 0.8f;
                    var loadBody = load.AddComponent<Rigidbody>();
                    loadBody.mass = 400f;
                    for (float end = Time.time + 1.5f; Time.time < end;) yield return null;
                    brokenAfterLoad = bridge.BrokenJoints;
                    cut = brokenAfterLoad > 0;
                    Object.Destroy(load);
                    yield return null;   // fisica-t3fix: que la carga ya no este cuando se rearma
                    world.ResetWorld();
                    for (float end = Time.time + 0.5f; Time.time < end;) yield return null;
                    rebuilt = bridge.PlankCount == planksN && bridge.BrokenJoints == 0;
                }
                Time.timeScale = 1f;
                Check(settled && hangs && cut && rebuilt,
                    $"KI-205: el puente colgante del arroyo asienta, cuelga y se corta con 400 kg; el reinicio lo rearma (tablas {planksN}, asentado {settled}, caida al medio {midDrop:F2} m, cortes {brokenAfterLoad}, rearmado {rebuilt})");
            }
            // --- puente25: el tablero del puente del arroyo queda lejos del agua, tambien con el jugador encima, y el jugador lo cruza
            // caminando (en el piso todo el cruce: sin trabarse ni rebotar en las tablas).
            {
                var bridgeGo = GameObject.Find("RopeBridge_Arroyo");
                var bridge = bridgeGo != null ? bridgeGo.GetComponent<RopeBridge>() : null;
                var me = SpellSimulator.Core.PlayerRegistry.Local;
                var pBody = me != null && me.Root != null ? me.Root.GetComponent<Rigidbody>() : null;
                var pMove = me != null && me.Root != null ? me.Root.GetComponent<PlayerMovement>() : null;
                bool crossed = false, wasOn = false;
                int onFrames = 0, groundedFrames = 0;
                float minClear = float.PositiveInfinity, maxDip = 0f;
                string bridgeDiag = "";
                if (bridge != null && pBody != null && pMove != null && world != null)
                {
                    world.ResetWorld();
                    for (float end = Time.time + 0.5f; Time.time < end;) yield return null;
                    Vector3 home = pBody.position;
                    Vector3 a = bridge.AnchorA, b = bridge.AnchorB, along = b - a;
                    along.y = 0f;
                    along.Normalize();
                    // Parado sobre el escalon del lado A, mirando al puente; despues «camina» a 2,5 m/s hacia B (la velocidad horizontal
                    // se fija en cada paso de fisica; la vertical, el piso y los escalones los resuelve PlayerMovement como siempre).
                    Vector3 start = a - along * 0.6f + Vector3.up * (pMove.FeetOffset + 0.05f);
                    pBody.position = start; pBody.transform.position = start; pBody.linearVelocity = Vector3.zero;
                    for (float end = Time.time + 0.3f; Time.time < end;) yield return null;
                    // smoke29: la velocidad se fija en cada paso de fisica con HarnessSmokeWalker (un sistema del PlayerLoop; antes, una vez por tick del Editor, y el freno
                    // de reposo de PlayerMovement la anulaba: el jugador avanzaba 0,3 m en 9 s).
                    SpellSimulator.EditorTools.HarnessSmokeWalker.Start(pBody, along, 2.5f);
                    for (float end = Time.time + 9f; Time.time < end && !crossed;)
                    {
                        yield return null;
                        if (bridge.PlayerOn)
                        {
                            wasOn = true;
                            onFrames++;
                            if (pMove.IsGrounded) groundedFrames++;
                        }
                        minClear = Mathf.Min(minClear, bridge.LowestDeckY - SpellSimulator.World.Map.ValleyShape.WaterLevel);
                        maxDip = Mathf.Max(maxDip, bridge.Dip);
                        crossed = Vector3.Dot(pBody.position - b, along) > 0.4f;
                    }
                    SpellSimulator.EditorTools.HarnessSmokeWalker.Stop();
                    var blockSb = new StringBuilder();
                    foreach (var touch in Physics.OverlapSphere(pBody.position + along * 0.1f, 0.75f, ~0, QueryTriggerInteraction.Ignore))
                        if (touch.attachedRigidbody != pBody) blockSb.Append($" {touch.name}/{touch.transform.parent?.name}/{touch.GetType().Name} y{touch.bounds.min.y:F2}-{touch.bounds.max.y:F2}");
                    bridgeDiag = $"; pasos de fisica del caminante {SpellSimulator.EditorTools.HarnessSmokeWalker.Steps}, delante:{blockSb}; inicio {start}, fin {pBody.position}, A {a}, B {b}, vel {pBody.linearVelocity}, kinematic {pBody.isKinematic}, timeScale {Time.timeScale}, grounded {pMove.IsGrounded}";
                    pBody.position = home; pBody.transform.position = home; pBody.linearVelocity = Vector3.zero;
                    yield return null;
                }
                float groundedShare = onFrames > 0 ? groundedFrames / (float)onFrames : 0f;
                Check(bridge != null && minClear >= BridgeSwayMath.MinClearance && maxDip <= BridgeSwayMath.MaxDip + 1e-4f,
                    $"puente25: el tablero del puente del arroyo queda lejos del agua, también con el jugador encima (mínimo {minClear:F2} m sobre el agua, pide {BridgeSwayMath.MinClearance:F1}; hundimiento máx {maxDip:F3} m)");
                Check(crossed && wasOn && groundedShare >= 0.9f,
                    $"puente25: el jugador cruza el puente caminando sin trabarse (cruzó {crossed}, pisó el tablero {wasOn}, en el piso {groundedShare:P0} de {onFrames} pasos{bridgeDiag})");
            }
            // --- KI-203: bolos del taller de piedra. La roca del sello (tierra + Orbe) soltada sobre el papel de arriba rueda por la rampa y voltea los
            // bolos A (farolito prendido) y, siguiendo la linea recta, los B de atras; los bolos se paran solos a los 6 s (bolos30: sin muro ni rebote).
            {
                var bowl = GameObject.Find("Toy_Bowling")?.transform;
                var pinsA = GameObject.Find(SpellSimulator.EditorTools.Map.MapToys.PinsA)?.GetComponent<BowlingPins>();
                var pinsB = GameObject.Find(SpellSimulator.EditorTools.Map.MapToys.PinsB)?.GetComponent<BowlingPins>();
                bool aDone = false, bDone = false, stood = false;
                int aDown = 0, bDown = 0;
                var bowlCanvas = GameObject.Find(SpellSimulator.EditorTools.Map.MapToys.BowlCanvas)?.GetComponent<DrawingCanvas>();
                var bowlCaster = Object.FindFirstObjectByType<SpellSimulator.Casting.SpellCaster>();
                bool realRock = false;
                // Atril de info4 (BuildCustom): guia ocre del sigilo tierra, placa, farolito que prenden los bolos (MarkDone) y se apaga al reiniciar.
                var guideA = bowlCanvas != null ? bowlCanvas.GetComponent<TutorialPaperGuide>() : null;
                var stationA = GameObject.Find(SpellSimulator.EditorTools.Map.MapTutorialStations.StationPrefix + "earth_bowl");
                var glowA = stationA != null ? stationA.transform.Find("DoneGlow") : null;
                bool stationsOk = guideA != null && guideA.GuideSigil == "earth" && guideA.DoneExternally
                    && stationA != null && stationA.GetComponentInChildren<SealPlaque>(true) != null;
                bool lampLit = false, lampOff = false;
                string bowlDiag = "";
                if (bowl != null && pinsA != null && pinsB != null && bowlCanvas != null && bowlCaster != null && world != null)
                {
                    Time.timeScale = 4f;   // mismos pasos de fisica, menos tiempo real (fisica8)
                    world.ResetWorld();
                    yield return null;
                    // Sello de verdad: tierra + Orbe -> roca de 255 kg que rueda por la rampa.
                    HarnessSeals.Draw(bowlCanvas, "earth", ("orb", 0f));
                    var rockSpell = bowlCaster.Cast(bowlCanvas);
                    realRock = rockSpell.valid && rockSpell.element == SpellSimulator.Compiler.ElementType.Earth && rockSpell.plan != null && rockSpell.plan.Orb > 0f;
                    for (float end = Time.time + 9f; Time.time < end && !pinsA.Done;) yield return null;
                    aDone = pinsA.Done;
                    aDown = pinsA.Down;
                    lampLit = guideA != null && guideA.Done && glowA != null && glowA.gameObject.activeSelf;
                    // Sigue por la linea recta hasta los B.
                    for (float end = Time.time + 5f; Time.time < end && !pinsB.Done;) yield return null;
                    bDone = pinsB.Done;
                    bDown = pinsB.Down;
                    var diagSb = new StringBuilder($"A {aDown}/6, B {bDown}/6");
                    foreach (var rbDiag in Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
                        if (rbDiag.name == "Roca") diagSb.Append($"; Roca {rbDiag.position} v {rbDiag.linearVelocity.magnitude:F1}");
                    diagSb.Append($"; A {pinsA.transform.position}, B {pinsB.transform.position}");
                    bowlDiag = diagSb.ToString();
                    for (float end = Time.time + 8f; Time.time < end && pinsA.Resets == 0;) yield return null;
                    yield return null;
                    stood = pinsA.Resets > 0 && pinsA.Down == 0;
                    world.ResetWorld();
                    yield return null;
                    lampOff = guideA != null && !guideA.Done && glowA != null && !glowA.gameObject.activeSelf;
                }
                Time.timeScale = 1f;
                var orbHint = bowlCanvas != null ? bowlCanvas.GetComponent<SpellSimulator.Learning.GlyphHintSpot>() : null;
                Check(orbHint != null && orbHint.Glyph == "orb" && orbHint.Text == SpellSimulator.EditorTools.Map.MapToys.OrbHint,
                    $"bolos21b: pista de primeras veces del Orbe junto al ejercicio 1 (encontrada {orbHint != null})");
                Check(stationsOk && lampLit && lampOff,
                    $"KI-203: atril de los bolos (info4): guía ocre de tierra y placa ({stationsOk}), el farolito lo prenden los bolos ({lampLit}) y el reinicio lo apaga ({lampOff})");
                Check(realRock && aDone && bDone,
                    $"KI-203: bolos con el sello de verdad: la roca (tierra + Orbe) baja por la rampa y voltea los A ({realRock}/{aDone}, {aDown}/6) y sigue en línea a los B ({bDone}, {bDown}/6) [{bowlDiag}]");
                Check(stood, $"KI-203: los bolos se paran solos a los 6 s ({stood})");
            }
            // --- Fogata: prende con fuego, levanta un farolito de papel y el agua la apaga.
            {
                var fire = Object.FindFirstObjectByType<Campfire>();
                var lanternGo = GameObject.Find("Campfire_Lantern_0");
                var lantern = lanternGo != null ? lanternGo.GetComponent<Rigidbody>() : null;
                bool lit2 = false, floats = false, putOut = false;
                float rise = float.NaN;
                if (fire != null && lantern != null && world != null)
                {
                    Time.timeScale = SmokeSimSpeed;   // fisica8: misma simulacion, mas pasos por cuadro
                    world.ResetWorld();
                    yield return null;
                    var logs = fire.GetComponent<ElementReactive>();
                    for (float end = Time.time + 3f; Time.time < end && !logs.State.Burning;) { logs.AddExposure(new Exposure { Heat = 10f }, Time.deltaTime * MagicWorld.TickRate); yield return null; }
                    lit2 = fire.Burning;
                    // El farolito se suelta a 1 m sobre la fogata (arriba del calor fuerte): tiene que subir hasta flotar (~1,6 m).
                    Vector3 over = fire.transform.position + Vector3.up * 1.0f;
                    SpellSimulator.World.FarFreeze.Thaw(lantern);   // tutoext30: el farolito esta lejos del jugador y el congelado lo deja kinematico (subia 0,00 m)
                    lantern.position = over;
                    lantern.linearVelocity = Vector3.zero;
                    for (float end = Time.time + 1.5f; Time.time < end;) yield return null;
                    rise = lantern.position.y - over.y;
                    floats = lit2 && rise > 0.1f;
                    for (float end = Time.time + 3f; Time.time < end && logs.State.Burning;) { logs.AddExposure(new Exposure { Wet = 10f }, Time.deltaTime * MagicWorld.TickRate); yield return null; }
                    putOut = !fire.Burning;
                    world.ResetWorld();
                    yield return null;
                }
                Time.timeScale = 1f;
                Check(lit2 && floats && putOut, $"fogata: prende con calor, levanta un farolito ({rise:F2} m) y el agua la apaga (prendio {lit2}, sube {floats}, apagada {putOut})");
            }
            // --- Barquitos del lago: flotan derechos, el viento/agua los mueve (empuje directo de prueba) y el reinicio los devuelve.
            {
                var boatGo = GameObject.Find("Boat_0");
                var boat = boatGo != null ? boatGo.GetComponent<Rigidbody>() : null;
                bool afloat = false, upright = false, moved = false, back = false;
                float boatY = float.NaN, tilt = float.NaN, pushed = float.NaN;
                if (boat != null && world != null)
                {
                    Time.timeScale = SmokeSimSpeed;   // fisica-t3fix: tiempo simulado, mas pasos por cuadro
                    world.ResetWorld();
                    for (float end = Time.time + 2f; Time.time < end;) yield return null;
                    Vector3 home = boat.position;
                    boatY = home.y;
                    afloat = Mathf.Abs(boatY - SpellSimulator.World.Map.ValleyShape.WaterLevel) < 0.35f;
                    tilt = Vector3.Angle(boat.transform.up, Vector3.up);
                    upright = tilt < 20f;
                    // Empujon de costado (como una rafaga) y un vuelco: tiene que avanzar y volver a quedar derecho.
                    boat.AddForce(boat.transform.right * 6f, ForceMode.VelocityChange);
                    boat.AddTorque(boat.transform.forward * 6f, ForceMode.VelocityChange);
                    for (float end = Time.time + 3f; Time.time < end;) yield return null;
                    pushed = Vector3.Distance(new Vector3(boat.position.x, 0f, boat.position.z), new Vector3(home.x, 0f, home.z));
                    moved = pushed > 0.5f && Vector3.Angle(boat.transform.up, Vector3.up) < 30f;
                    world.ResetWorld();
                    yield return null;
                    back = Vector3.Distance(boat.position, home) < 0.6f;
                }
                Time.timeScale = 1f;
                Check(afloat && upright && moved && back,
                    $"barquitos: flotan derechos, un empujon los corre y se enderezan, y el reinicio los devuelve (altura {boatY:F2}, inclinacion {tilt:F0}°, corrido {pushed:F1} m, vuelve {back})");
            }
            // --- KI-204: el aro del campo de viento cuenta una pasada real y el reinicio lo pone en cero.
            {
                var counter = Object.FindFirstObjectByType<RingCounter>();
                bool counted = false, zeroed = false;
                int passes = -1;
                float probeTravel = -1f;
                if (counter != null && world != null)
                {
                    Time.timeScale = SmokeSimSpeed;   // fisica-t3fix: tiempo simulado, mas pasos por cuadro
                    world.ResetWorld();
                    yield return null;
                    var probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    probe.name = "Smoke_RingProbe";
                    probe.transform.localScale = Vector3.one * 0.3f;
                    probe.transform.position = counter.transform.position - counter.transform.forward * 1.2f;
                    var probeBody = probe.AddComponent<Rigidbody>();
                    probeBody.useGravity = false;
                    probeBody.linearVelocity = counter.transform.forward * 6f;
                    Vector3 probeStart = probe.transform.position;
                    for (float end = Time.time + 1f; Time.time < end;) yield return null;
                    passes = counter.Passes;
                    counted = passes == 1;
                    probeTravel = Vector3.Distance(probe.transform.position, probeStart);
                    Object.Destroy(probe);
                    world.ResetWorld();
                    yield return null;
                    zeroed = counter.Passes == 0;
                }
                Time.timeScale = 1f;
                Check(counted && zeroed, $"KI-204: el aro del campo de viento cuenta una pasada y el reinicio lo pone en cero (pasadas {passes}, cero {zeroed}, sonda {probeTravel:F1} m)");
            }

            // --- KI-204: el molino gira con viento (empuje sobre el rotor como el de un hechizo), sube el balde, y el reinicio lo baja.
            {
                var mill = Object.FindFirstObjectByType<Windmill>();
                var rotorGo = GameObject.Find("WindField_Windmill_Rotor");
                var rotor = rotorGo != null ? rotorGo.GetComponent<Rigidbody>() : null;
                bool spins = false, lifts = false, lowered = false;
                float speed = 0f, bucketUp = 0f;
                if (mill != null && rotor != null && world != null)
                {
                    Time.timeScale = SmokeSimSpeed;   // fisica-t3fix: tiempo simulado, mas pasos por cuadro
                    world.ResetWorld();
                    yield return null;
                    Vector3 windDir = -rotor.transform.forward;   // de frente, desde el centro del campo
                    for (float end = Time.time + 3f; Time.time < end;)
                    {
                        rotor.AddForce(windDir * (15f * Time.deltaTime), ForceMode.VelocityChange);   // fisica-t3fix: 15 m/s² por tiempo simulado, no por cuadro
                        speed = Mathf.Max(speed, Mathf.Abs(mill.RotorSpeed));
                        yield return null;
                    }
                    bucketUp = mill.BucketHeightNow;
                    spins = speed > 1f;
                    lifts = bucketUp > 0.3f;
                    world.ResetWorld();
                    yield return null;
                    lowered = mill.BucketHeightNow < 0.05f;
                }
                Time.timeScale = 1f;
                Check(spins && lifts && lowered, $"KI-204: el molino gira con viento y sube el balde; el reinicio lo baja (giro max {speed:F1} rad/s, balde {bucketUp:F2} m, bajado {lowered})");
            }
            // --- KI-205: dentro de la torre la campana suena al hamacarla y los faroles colgados quedan fijos (fisica-t3fix2: péndulo apagado).
            {
                var lampGo = GameObject.Find("Lantern_Wind");
                var bellGo = GameObject.Find("Tower_Bell");
                var bell = bellGo != null ? bellGo.GetComponent<Rigidbody>() : null;
                // smoke16: el badajo de ESTA campana. FindFirstObjectByType podia devolver el del carillón del jardín de viento (KI-204 tambien
                // le puso un BellRinger): se empujaba la campana de la torre y se contaban los toques del carillón.
                var ringer = bellGo != null ? bellGo.GetComponentInChildren<BellRinger>() : null;
                bool lampFixed = lampGo != null && lampGo.GetComponent<Rigidbody>() == null, rings = false;
                if (bell != null && ringer != null)
                {
                    Time.timeScale = SmokeSimSpeed;
                    int ringsBefore = ringer.Rings;
                    bell.AddForce(Vector3.forward * 2.5f, ForceMode.VelocityChange);
                    for (float end = Time.time + 3f; Time.time < end && ringer.Rings == ringsBefore;) yield return null;
                    rings = ringer.Rings > ringsBefore;
                }
                Time.timeScale = 1f;
                Check(lampFixed && rings, $"KI-205: en la torre la campana suena al hamacarla ({rings}) y los faroles colgados quedan fijos ({lampFixed})");
            }
            // --- colgantes30: dummy y banderin del jardin de viento (cuerpos con joint) se agarran del punto tocado: al arrastrarlos se inclinan
            // (la joint decide, no se les fuerza el giro), al soltarlos vuelven solos; y son Movable (tienen pista de agarre).
            {
                var swingMover = Object.FindFirstObjectByType<SpellSimulator.Player.ObjectMover>();
                var swingCam = Camera.main;
                var swingDummy = GameObject.Find("WindGarden_Dummy_A")?.GetComponent<Rigidbody>();
                var swingBanner = GameObject.Find("WindGarden_Banner_1")?.GetComponent<Rigidbody>();
                bool swingBuilt = swingDummy != null && swingBanner != null && swingDummy.GetComponent<Movable>() != null && swingBanner.GetComponent<Movable>() != null
                                  && SpellSimulator.Player.ObjectMover.IsSwing(swingDummy) && SpellSimulator.Player.ObjectMover.IsSwing(swingBanner)
                                  && SpellSimulator.Player.ObjectMover.PrefersRemote(swingDummy);
                float dummyDrag = 0f, dummyAfter = 99f, bannerDrag = 0f, bannerAfter = 99f;
                bool swingHeld = false;
                if (swingBuilt && swingMover != null && swingCam != null && world != null)
                {
                    Time.timeScale = 4f;
                    for (int w = 0; w < 2; w++)
                    {
                        Rigidbody body = w == 0 ? swingDummy : swingBanner;
                        world.ResetWorld();
                        for (int f = Time.frameCount + 20; Time.frameCount < f;) yield return null;
                        Quaternion rest = body.rotation;
                        Vector3 point = w == 0 ? body.transform.TransformPoint(new Vector3(0f, 1.2f, 0f)) : body.worldCenterOfMass;
                        Vector3 camStart = point - swingCam.transform.forward * 1.5f;
                        swingCam.transform.position = camStart;
                        swingHeld = swingMover.TryBegin(body, 1.5f, true, point);
                        float maxTilt = 0f;
                        for (float end = Time.time + 1.5f; Time.time < end;)
                        {
                            float k = Mathf.Clamp01(1f - (end - Time.time) / 1.2f);
                            swingCam.transform.position = camStart + swingCam.transform.right * (0.9f * k);
                            maxTilt = Mathf.Max(maxTilt, Quaternion.Angle(rest, body.rotation));
                            yield return null;
                        }
                        swingMover.End(false);
                        for (float end = Time.time + 5f; Time.time < end;) yield return null;
                        if (w == 0) { dummyDrag = maxTilt; dummyAfter = Quaternion.Angle(rest, body.rotation); }
                        else { bannerDrag = maxTilt; bannerAfter = Quaternion.Angle(rest, body.rotation); }
                    }
                    Time.timeScale = 1f;
                    world.ResetWorld();
                }
                Check(swingBuilt && swingHeld && dummyDrag > 6f && dummyAfter < 6f && bannerDrag > 6f && bannerAfter < 8f,
                    $"colgantes30: dummy y banderin con joint son agarrables del punto tocado: se inclinan al arrastrarlos ({dummyDrag:F0}°, {bannerDrag:F0}°) y vuelven al soltarlos ({dummyAfter:F1}°, {bannerAfter:F1}°) (armado {swingBuilt} [dummy {swingDummy != null}, banner {swingBanner != null}, movable {swingDummy != null && swingDummy.GetComponent<Movable>() != null}, joint {swingDummy != null && swingDummy.GetComponent<Joint>() != null}, kin {swingDummy != null && swingDummy.isKinematic}], agarre {swingHeld})");
            }
            // --- KI-204: jardín de viento del campo de aire. La brisa mueve los juguetes sin hechizo, una ráfaga del atril hace girar el
            // molinete del costado del chorro (a 1,3 m del eje: antes el viento no le llegaba), una piedra hamaca al muñeco y vuelve, y el
            // badajo del carillón suena al golpear los tubos.
            {
                var pin = GameObject.Find("WindGarden_Pinwheel_1")?.GetComponent<Rigidbody>();
                var dummy = GameObject.Find("WindGarden_Dummy_A")?.GetComponent<Rigidbody>();
                var clapperGo = GameObject.Find("WindGarden_Chime_Clapper");
                var clapper = clapperGo != null ? clapperGo.GetComponent<Rigidbody>() : null;
                var ringer = clapperGo != null ? clapperGo.GetComponent<BellRinger>() : null;
                var vane = GameObject.Find("WindField_Vane_1")?.transform;
                var gustGo = GameObject.Find(SpellSimulator.World.Map.TutorialChallenges.CanvasName("wind.gust"));
                var gustCanvas = gustGo != null ? gustGo.GetComponentInChildren<DrawingCanvas>() : null;
                var gustCaster = Object.FindFirstObjectByType<SpellSimulator.Casting.SpellCaster>();
                var windSite = GameObject.Find(SpellSimulator.World.Map.TutorialChallenges.WindSite)?.transform;
                int catchers = Object.FindObjectsByType<WindCatcher>(FindObjectsSortMode.None).Length;
                bool breezeMoves = false, gustValid = false, gustSpins = false, dummyBack = false, chimeRang = false;
                float breezeSpin = 0f, vaneTurn = 0f, gustSpin = 0f, dummyTilt = 0f, dummyRest = -1f;
                if (pin != null && dummy != null && clapper != null && ringer != null && vane != null && gustCanvas != null && gustCaster != null && windSite != null && world != null)
                {
                    WindCatcher.IgnoreDistance = true;
                    Time.timeScale = 4f;   // mismos pasos de fisica, menos tiempo real (fisica8)
                    world.ResetWorld();
                    yield return null;
                    // 1. Brisa: 3 s sin hechizos, la veleta o el molinete se mueven.
                    Quaternion vane0 = vane.rotation;
                    for (float end = Time.time + 3f; Time.time < end;)
                    {
                        breezeSpin += Mathf.Abs(Vector3.Dot(pin.angularVelocity, pin.transform.forward)) * Time.deltaTime;
                        vaneTurn = Mathf.Max(vaneTurn, Quaternion.Angle(vane0, vane.rotation));
                        yield return null;
                    }
                    breezeMoves = breezeSpin > 1f || vaneTurn > 5f;
                    // 2. Ráfaga desde el atril de «wind.gust», parado donde se para quien dibuja: el molinete del costado gira mucho más.
                    Transform head = SpellSimulator.Core.PlayerRegistry.Local != null ? SpellSimulator.Core.PlayerRegistry.Local.Head : null;
                    Vector3 headPos = head != null ? head.position : Vector3.zero;
                    Quaternion headRot = head != null ? head.rotation : Quaternion.identity;
                    if (head != null)
                    {
                        Vector3 eye = SpellSimulator.EditorTools.Map.MapTutorialStations.At(windSite, new Vector3(0.4f, 0f, 0.9f)) + Vector3.up * 1.6f;
                        head.SetPositionAndRotation(eye, Quaternion.LookRotation(gustCanvas.transform.position - eye));
                    }
                    HarnessSeals.Draw(gustCanvas, "wind-directs-air", ("column", 0f), ("column", 180f));
                    var gust = gustCaster.Cast(gustCanvas);
                    gustValid = gust.valid && gust.element == SpellSimulator.Compiler.ElementType.Wind;
                    float pinBreeze = breezeSpin / 3f;
                    for (float end = Time.time + 2f; Time.time < end;)
                    {
                        gustSpin += Mathf.Abs(Vector3.Dot(pin.angularVelocity, pin.transform.forward)) * Time.deltaTime;
                        yield return null;
                    }
                    gustSpins = gustValid && gustSpin / 2f > pinBreeze * 2f + 1f;
                    if (head != null) head.SetPositionAndRotation(headPos, headRot);
                    world.ResetWorld();
                    yield return null;
                    // 3. Piedra de 1,5 kg a 8 m/s contra el pecho del muñeco: se inclina y el resorte lo devuelve.
                    Quaternion up0 = dummy.rotation;
                    var rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    rock.name = "Smoke_GardenRock";
                    rock.transform.localScale = Vector3.one * 0.15f;
                    Vector3 chest = dummy.position + Vector3.up * 1.0f;
                    Vector3 from = chest - dummy.transform.forward * 1.2f;   // el pecho (blanco rojo) mira a -forward del muñeco, hacia el centro
                    rock.transform.position = from;
                    var rockBody = rock.AddComponent<Rigidbody>();
                    rockBody.mass = 1.5f;
                    rockBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                    rockBody.linearVelocity = (chest - from).normalized * 8f;
                    for (float end = Time.time + 1f; Time.time < end;) { dummyTilt = Mathf.Max(dummyTilt, Quaternion.Angle(up0, dummy.rotation)); yield return null; }
                    Object.Destroy(rock);
                    for (float end = Time.time + 3f; Time.time < end;) yield return null;
                    dummyRest = Quaternion.Angle(up0, dummy.rotation);
                    dummyBack = dummyTilt > 6f && dummyRest < 6f;
                    // 4. Carillón: un empujón al badajo lo hace pegar contra los tubos.
                    int rings0 = ringer.Rings;
                    clapper.linearVelocity = windSite.right * 1.8f;
                    for (float end = Time.time + 2f; Time.time < end && ringer.Rings == rings0;) yield return null;
                    chimeRang = ringer.Rings > rings0;
                    world.ResetWorld();
                    yield return null;
                }
                Time.timeScale = 1f;
                WindCatcher.IgnoreDistance = false;
                Check(catchers >= 25 && breezeMoves && gustSpins && dummyBack && chimeRang,
                    $"KI-204: jardín de viento: la brisa los mueve, la ráfaga gira el molinete del costado, una piedra hamaca al muñeco y el carillón suena (catchers {catchers}, brisa {breezeSpin:F1} rad / veleta {vaneTurn:F0}°, ráfaga valida {gustValid} {gustSpin:F1} rad en 2 s, muñeco {dummyTilt:F0}° → {dummyRest:F0}°, carillón {chimeRang})");
            }
            // --- fisica10: disco de vidrio del piso de la terraza. Pararse y caer de un salto encima no lo rompe; una piedra tirada
            // sí: salen esquirlas, el jugador que estaba encima cae al piso 2 sin perder vida y el reinicio lo deja entero.
            {
                var glass = Object.FindFirstObjectByType<ImpactBreakable>();
                var glassCol = glass != null ? glass.GetComponent<Collider>() : null;
                var me = SpellSimulator.Core.PlayerRegistry.Local;
                var pBody = me != null && me.Root != null ? me.Root.GetComponent<Rigidbody>() : null;
                var pMove = me != null && me.Root != null ? me.Root.GetComponent<PlayerMovement>() : null;
                var pHealth = me != null && me.Root != null ? me.Root.GetComponentInParent<SpellSimulator.Combat.Health>() : null;
                bool walkSafe = false, broke = false, restored = false;
                int shards = 0, riders = 0;
                float drop = 0f, hp0 = 0f, hp1 = 0f;
                // fisica21b: si pierde vida, cuando (s desde que se tira la piedra) y como estaba el jugador en ese momento.
                float hurtAt = -1f, hurtVy = 0f, hurtAmount = 0f;
                bool hurtGrounded = false;
                if (glass != null && glassCol != null && pBody != null && pMove != null && pHealth != null && world != null)
                {
                    Time.timeScale = 4f;   // mismos pasos de fisica, menos tiempo real (fisica8)
                    world.ResetWorld();
                    yield return null;
                    Vector3 home = pBody.position;
                    Bounds gb = glassCol.bounds;
                    Vector3 top = new Vector3(gb.center.x, gb.max.y, gb.center.z);
                    // 1. Parado en el medio 1 s y después cae de 1 m (un salto): sigue entero.
                    Vector3 stand = top + Vector3.up * (pMove.FeetOffset + 0.05f);
                    pBody.position = stand; pBody.transform.position = stand; pBody.linearVelocity = Vector3.zero;
                    for (float end = Time.time + 1f; Time.time < end;) yield return null;
                    pBody.position = stand + Vector3.up; pBody.transform.position = stand + Vector3.up; pBody.linearVelocity = Vector3.down * 2f;
                    for (float end = Time.time + 1f; Time.time < end;) yield return null;
                    walkSafe = !glass.Broken;
                    // 2. Piedra de 2 kg tirada hacia abajo a 8 m/s, a 1,8 m del jugador: se rompe y el jugador cae.
                    hp0 = pHealth.Current;
                    float stoneAt = Time.time;
                    System.Action<SpellSimulator.Combat.Health, float> onHurt = (h, amount) =>
                    {
                        if (hurtAt < 0f) { hurtAt = Time.time - stoneAt; hurtVy = pBody.linearVelocity.y; hurtGrounded = pMove.IsGrounded; }
                        hurtAmount += amount;
                    };
                    pHealth.Damaged += onHurt;
                    float y0 = pBody.position.y;
                    var stone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    stone.name = "Smoke_GlassStone";
                    stone.transform.localScale = Vector3.one * 0.15f;
                    stone.transform.position = top + glass.transform.right * 1.8f + Vector3.up * 1.2f;
                    var srb = stone.AddComponent<Rigidbody>();
                    srb.mass = 2f;
                    srb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                    srb.linearVelocity = Vector3.down * 8f;
                    for (float end = Time.time + 2.5f; Time.time < end;) yield return null;
                    broke = glass.Broken;
                    shards = glass.LastShards;
                    riders = glass.LastRiders;
                    drop = y0 - pBody.position.y;
                    hp1 = pHealth.Current;
                    pHealth.Damaged -= onHurt;
                    Object.Destroy(stone);
                    // 3. Reinicio: entero, sólido y el jugador ya no es invulnerable.
                    world.ResetWorld();
                    yield return null;
                    restored = !glass.Broken && glassCol.enabled && !pHealth.Invulnerable && !pHealth.Shielded;
                    pBody.position = home; pBody.transform.position = home; pBody.linearVelocity = Vector3.zero;
                    Time.timeScale = 1f;
                }
                Check(glass != null && walkSafe && broke && shards > 0 && riders > 0 && drop > 3f && hp1 >= hp0 - 0.01f && restored,
                    $"vidrio de la terraza: pisar y saltar no lo rompe, una piedra tirada sí, el de encima cae sin daño y vuelve con el reinicio (encontrado {glass != null}, pisar/saltar entero {walkSafe}, piedra rompe {broke}, esquirlas {shards}, jugadores encima {riders}, cayó {drop:F1} m, vida {hp0:F0}→{hp1:F0}, vuelve {restored})" +
                    (hurtAt >= 0f ? $" · daño {hurtAmount:F0} a los {hurtAt:F1} s de tirar la piedra (vy {hurtVy:F1} m/s, en el piso {hurtGrounded})" : ""));
            }

            // --- KI-183: un chorro de agua lanzado desde el lienzo del atril no hace volar al atril (antes se empujaba a si mismo).
            {
                var fieldEasel = Find("Easel_Field");
                var fieldBody = fieldEasel != null ? fieldEasel.GetComponent<Rigidbody>() : null;
                var fieldSlot = fieldEasel != null ? fieldEasel.GetComponent<SpellSimulator.World.CanvasEasel>()?.Occupant : null;
                var fieldCanvas = fieldSlot != null ? fieldSlot.GetComponentInChildren<DrawingCanvas>() : null;
                var fieldCaster = Object.FindFirstObjectByType<SpellSimulator.Casting.SpellCaster>();
                bool jetValid = false;
                float moved = -1f, turned = -1f;
                if (fieldBody != null && fieldCanvas != null && fieldCaster != null && world != null)
                {
                    world.ResetWorld();
                    yield return null;
                    Vector3 p0 = fieldBody.position;
                    Quaternion r0 = fieldBody.rotation;
                    // El lienzo del atril no es cuadrado: se dibuja en su cuadrado central (un solo interior se lee como sello normal).
                    HarnessSeals.DrawNested(fieldCanvas, 0.46f, ("water", new[] { ("column", 0f), ("column", 180f) }, Vector2.zero, 0.36f));
                    var jetSpell = fieldCaster.Cast(fieldCanvas);
                    jetValid = jetSpell.valid && jetSpell.element == SpellSimulator.Compiler.ElementType.Water;
                    for (float end = Time.realtimeSinceStartup + 2f; Time.realtimeSinceStartup < end;) yield return null;
                    moved = Vector3.Distance(fieldBody.position, p0);
                    turned = Quaternion.Angle(fieldBody.rotation, r0);
                    world.ResetWorld();
                    yield return null;
                }
                Check(jetValid && moved >= 0f && moved < 0.1f && turned < 5f,
                    $"KI-183: un chorro de agua desde el atril del campo no lo mueve (valido {jetValid}, se movio {moved:F3} m, giro {turned:F1}°)");
            }

            // --- Bajo el agua (Docs/AGUA_BAJO_AGUA_PROPUESTA.md): al sumergir la vista se prenden niebla, superficie de abajo, burbujas y
            // sonido apagado; al salir todo vuelve como estaba.
            {
                var underwater = UnderwaterView.Current;
                var lakeBody = Find("WaterVolume")?.GetComponent<WaterVolume>();
                bool uwIn = false, uwOut = false, uwFog = false, uwUnder = false, uwBubbles = false, uwSound = false;
                float fogBefore = RenderSettings.fogEndDistance;
                Color fogColorBefore = RenderSettings.fogColor;
                if (underwater != null && lakeBody != null)
                {
                    Vector3 c = lakeBody.Bounds.center;
                    UnderwaterView.ForceEye = new Vector3(c.x, lakeBody.SurfaceY - 1f, c.z);
                    for (float end = Time.realtimeSinceStartup + 0.8f; Time.realtimeSinceStartup < end;) yield return null;
                    uwIn = underwater.Blend >= 0.99f && underwater.Depth > 0.9f;
                    uwFog = RenderSettings.fog && RenderSettings.fogEndDistance < 30f;
                    uwUnder = underwater.UndersideVisible;
                    uwBubbles = underwater.Bubbles != null && underwater.Bubbles.particleCount > 0;
                    uwSound = underwater.LowPass != null && underwater.LowPass.enabled && underwater.LowPass.cutoffFrequency < 2000f;
                    UnderwaterView.ForceEye = new Vector3(c.x, lakeBody.SurfaceY + 0.5f, c.z);
                    for (float end = Time.realtimeSinceStartup + 0.6f; Time.realtimeSinceStartup < end;) yield return null;
                    uwOut = underwater.Blend <= 0f && !underwater.UndersideVisible
                            && Mathf.Approximately(RenderSettings.fogEndDistance, fogBefore) && RenderSettings.fogColor == fogColorBefore
                            && (underwater.LowPass == null || !underwater.LowPass.enabled);
                    UnderwaterView.ForceEye = null;
                }
                Check(uwIn && uwFog && uwUnder && uwBubbles && uwSound && uwOut,
                    $"bajo el agua: al sumergirse hay niebla, superficie de abajo, burbujas y sonido apagado, y al salir vuelve todo (adentro {uwIn}, niebla {uwFog}, superficie {uwUnder}, burbujas {uwBubbles}, sonido {uwSound}, afuera {uwOut})");
            }

            // --- Cascada (pedido de Tamara 2026-12-07): la cinta termina dentro del agua, en el pozo del pie (ValleyShape.FallFoot).
            {
                var ribbon = GameObject.Find("WaterfallRibbon");
                var ribbonMesh = ribbon != null ? ribbon.GetComponent<MeshFilter>().sharedMesh : null;
                bool fallOk = false, oldMap = false;
                float endY = float.NaN, endToFoot = float.NaN;
                if (ribbonMesh != null)
                {
                    Vector3[] rv = ribbonMesh.vertices;
                    Vector3 endPoint = ribbon.transform.TransformPoint((rv[rv.Length - 1] + rv[rv.Length - 2]) * 0.5f);
                    endY = endPoint.y;
                    var foot2 = SpellSimulator.World.Map.ValleyShape.FallFoot;
                    var oldBase = SpellSimulator.World.Map.ValleyShape.WaterfallBase;
                    endToFoot = Vector2.Distance(new Vector2(endPoint.x, endPoint.z), foot2);
                    oldMap = Vector2.Distance(new Vector2(endPoint.x, endPoint.z), oldBase) < 1f;
                    fallOk = endToFoot < 1f && endY <= SpellSimulator.World.Map.ValleyShape.WaterLevel - 0.1f;
                }
                // Hasta que la PC1 regenere el mapa (MapBuilder.Build) la escena trae la cascada vieja: se avisa sin fallar.
                Check(fallOk || oldMap,
                    oldMap ? "cascada: la escena trae la cascada vieja (necesita Build en PC1 para el pozo al pie)"
                           : $"cascada: la cinta termina bajo el agua en el pozo del pie (fin a {endY:F2} m, agua {SpellSimulator.World.Map.ValleyShape.WaterLevel:F2}, a {endToFoot:F2} m del pie)");
            }

            // --- Corte repartido en frames (FISICAS_PLAN F0, opcion para Quest): con Breakable.DeferColliderBake el collider del hueco se
            // cocina en un job y se asigna unos frames despues; el resultado tiene que ser el mismo collider cortado.
            {
                bool deferWas = Breakable.DeferColliderBake;
                Breakable.DeferColliderBake = true;
                int assignsBefore = PhysicsProbe.Get(PhysicsProbe.Kind.ColliderAssign).Count;
                int deferRemoved = MeshBreaker.Break(CabinWallPoint(), 1.5f, false);   // fisica-romper2: la cascara de la torre no recocina
                Breakable deferWall = null;
                foreach (var b in Breakable.All) if (b != null && b.BakePending) { deferWall = b; break; }
                bool pendingAtCut = deferWall != null;
                int waited = 0;
                while (deferWall != null && deferWall.BakePending && waited < 30) { waited++; yield return null; }
                Transform cutTf = deferWall != null ? deferWall.transform.Find("Corte") : null;
                MeshCollider deferCol = cutTf != null ? cutTf.GetComponent<MeshCollider>() : null;
                bool assigned = deferCol != null && deferCol.sharedMesh != null && deferCol.sharedMesh.name.EndsWith("_Corte");
                bool probed = PhysicsProbe.Get(PhysicsProbe.Kind.ColliderAssign).Count > assignsBefore;
                MeshBreaker.RestoreAll();
                Breakable.DeferColliderBake = deferWas;
                Check(deferRemoved > 0 && pendingAtCut && assigned && probed,
                    $"corte repartido en frames: el collider se cocina en un job y se asigna {waited} frames despues ({deferRemoved} triangulos, pendiente {pendingAtCut}, asignado {assigned}, medido {probed})");
            }

            // --- Fuego que no toca el piso (pedido 2026-12-06): el fueguito basico flota sobre la hoja y no prende el pasto.
            if (bench != null && bench.Canvas != null && new List<string>(bench.RecipeIds).Contains("small_flame"))
            {
                var grassFire = Object.FindFirstObjectByType<GrassFire>();
                bench.ResetSpec();
                bench.ApplyRecipe("small_flame");
                bench.SetVar(LabSealVarId.Tremor, 0f);
                bench.Launch();
                bool cast = bench.LastCastValid;
                for (float end = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < end;) yield return null;
                int burning = grassFire != null ? grassFire.BurningCells : 0;
                bench.ResetSpec();
                world.ResetWorld();
                int flameFrame = Time.frameCount;
                while (Time.frameCount < flameFrame + 2) yield return null;
                Check(cast && grassFire != null && burning == 0, $"el fueguito basico (small_flame) no prende el piso (lanzo {cast}, celdas ardiendo {burning})");
            }

            // --- Laboratorio v4: papel del campo en cada atajo y en pose libre, dibujo del atril vs. sello de los controles.
            if (bench != null && bench.Canvas != null)
            {
                int posesOk = 0, presets = LabSealSpec.PaperPoseCount - 1;
                for (int pose = 0; pose < presets; pose++)
                {
                    bench.ResetSpec();
                    bench.ApplyRecipe("gust");
                    bench.SetVar(LabSealVarId.Tremor, 0f);
                    bench.SetVar(LabSealVarId.PaperPose, pose);
                    bench.Launch();
                    if (bench.LastCastValid) posesOk++;
                    yield return null;
                }
                string poseReport = $"laboratorio v4: {posesOk}/{presets} atajos del papel lanzan valido";
                passed.Append(poseReport).Append("; ");
                Debug.Log("[PlaySmoke] " + poseReport);
                Check(posesOk >= 1, "laboratorio v4: al menos un atajo del papel lanza valido");

                // Pose libre: en el piso, de canto hacia la derecha; el atajo pasa a «Personalizada» y el papel no se entierra.
                bench.SetVar(LabSealVarId.PaperHeight, 0f);
                bench.SetVar(LabSealVarId.PaperYaw, 90f);
                bench.SetVar(LabSealVarId.PaperX, 2f);
                bench.Rebuild();
                float lift = bench.Canvas.WorldCenter.y - bench.PaperGroundWorld.y;
                Check(bench.Spec.paperPose == LabSealSpec.FreePaperPose && lift > 0.1f && lift < 0.4f,
                    $"laboratorio v4: pose libre en el piso (atajo personalizado, centro a {lift:0.00} m del suelo)");

                // Atril v5: lienzo normal (la lapicera lo ve, Tab abre su vista completa, nunca se lanza solo), vista previa de los
                // controles en el atril y en el papel del campo, el primer trazo a mano la limpia y «Borrar dibujo» la repone.
                var pad = bench.SketchPad;
                Check(pad != null && pad.Canvas != null, "laboratorio v5: atril de dibujo (LabSketchPad) con lienzo");
                if (pad != null && pad.Canvas != null)
                {
                    var padCol = pad.Canvas.GetComponent<Collider>();
                    var gate = pad.Canvas.GetComponentInParent<SpellSimulator.Interfaces.ISealGate>();
                    var penTool = Object.FindFirstObjectByType<PhysicalTool>();
                    bool penSees = false;
                    if (penTool != null)
                    {
                        Vector3 normal = pad.Canvas.FaceNormal;
                        penSees = penTool.TryShootRay(new Ray(pad.Canvas.WorldCenter + normal * 0.4f, -normal), 1f, out _, out var seen) && seen == pad.Canvas;
                    }
                    Check(padCol != null && padCol.enabled && !padCol.isTrigger && pad.Canvas.GetComponent<PhysicalCanvas>() == null
                          && gate != null && gate.SealBlocked && penSees,
                        $"laboratorio v5: el atril es un lienzo normal (collider solido, no se agarra, compuerta bloqueada, la lapicera lo ve: {penSees})");
                    var cam = Camera.main;
                    bool tabView = false;
                    if (cam != null)
                    {
                        tabView = SurfaceFocus.ShowCanvas(cam.transform, pad.Canvas) && SurfaceFocus.IsActive;
                        SurfaceFocus.Close();
                        int closeFrame = Time.frameCount;
                        while (Time.frameCount < closeFrame + 2) yield return null;
                    }
                    Check(tabView, "laboratorio v5: Tab (SurfaceFocus.ShowCanvas) abre la vista completa del atril");

                    bench.ResetSpec();
                    bench.ApplyRecipe("gust");
                    bench.SetVar(LabSealVarId.Tremor, 0f);
                    bench.SetVar(LabSealVarId.PaperPose, 0f);
                    pad.Clear();
                    bench.Rebuild();
                    int fieldStrokes = bench.Canvas.Session.Strokes.Count;
                    bool previewBoth = !pad.HandDrawn && fieldStrokes > 0 && pad.Canvas.Session.Strokes.Count == fieldStrokes
                                       && !LabSketchPreview.HasHandStroke(pad.Canvas.Session.Strokes);
                    Check(previewBoth, $"laboratorio v5: vista previa de los controles en el atril y en el papel del campo ({fieldStrokes} trazos)");

                    // Dibujo a mano (como la lapicera: trazos sin dueño de vista previa) = el sello sintetico copiado.
                    var copies = new List<SpellSimulator.Core.Stroke>(fieldStrokes);
                    foreach (var stroke in bench.Canvas.Session.Strokes)
                        copies.Add(new SpellSimulator.Core.Stroke(new List<Vector2>(stroke.Points)) { Width = stroke.Width, Ink = stroke.Ink });
                    foreach (var stroke in copies) pad.Canvas.Session.AddStroke(stroke);
                    bool handClears = pad.HasDrawing && pad.Canvas.Session.Strokes.Count == copies.Count;
                    Check(handClears, "laboratorio v5: el primer trazo a mano limpia la vista previa del atril");

                    // El atril nunca se lanza solo al cerrar el anillo (compuerta): el lanzador no compila nada.
                    var padCaster = Object.FindFirstObjectByType<SpellSimulator.Casting.SpellCaster>();
                    int autoCasts = 0;
                    System.Action<SpellSimulator.Compiler.SpellIR, SpellSimulator.Canvas.DrawingCanvas> onCast = (castSpell, castCanvas) => { if (castCanvas == pad.Canvas) autoCasts++; };
                    if (padCaster != null)
                    {
                        padCaster.SpellCompiled += onCast;
                        padCaster.OnStrokeFinished(pad.Canvas);
                        for (float end = Time.realtimeSinceStartup + 0.5f; Time.realtimeSinceStartup < end;) yield return null;
                        padCaster.SpellCompiled -= onCast;
                    }
                    Check(padCaster != null && autoCasts == 0 && !padCaster.IsCharging(pad.Canvas), "laboratorio v5: el atril no se lanza solo al cerrar el anillo");

                    bench.Launch();
                    bool fromDrawing = bench.LastLaunchFromDrawing, drawingValid = bench.LastCastValid;
                    pad.Clear();
                    bench.Launch();
                    bool fromControls = !bench.LastLaunchFromDrawing;
                    bool previewBack = !pad.HandDrawn && pad.Canvas.Session.Strokes.Count > 0;
                    Check(fromDrawing && fromControls && previewBack,
                        "laboratorio v5: LANZAR usa el dibujo a mano si lo hay; «Borrar dibujo» vuelve a la vista previa y a los controles");
                    string drawReport = $"laboratorio v5: el dibujo copiado del sello gust lanza {(drawingValid ? "valido" : "INVALIDO")}";
                    passed.Append(drawReport).Append("; ");
                    Debug.Log("[PlaySmoke] " + drawReport);
                }

                // Laboratorio v7 (E3): escritorios, atril alto, vista previa y paneles, sin paginas ni placas fijas de lentes;
                // los botones se aprietan por toque (LabPokeButton) y la flecha ▶ de un panel mueve su variable un paso.
                var pageSets = Object.FindObjectsByType<LabPageSet>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                bool noPages = pageSets.Length == 0 && GameObject.Find("LabLensResult") == null && GameObject.Find("LabLensPad") == null
                    && GameObject.Find("LabLensCounters") == null;
                var advancedPanel = GameObject.Find("LabPanel_Advanced");
                var environmentPanel = GameObject.Find("LabPanel_Environment");
                bool desksOk = GameObject.Find("LabDesk_Seal") != null && GameObject.Find("LabDesk_Field") != null
                    && GameObject.Find("LabEasel") != null && GameObject.Find("LabPreview") != null
                    && advancedPanel != null && environmentPanel != null
                    && advancedPanel.GetComponentsInChildren<LabControlBinding>(true).Length == 10
                    && environmentPanel.GetComponentsInChildren<LabControlBinding>(true).Length == 11;
                int pokes = Object.FindObjectsByType<LabPokeButton>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
                bool pokeOk = false;
                var windPlus = GameObject.Find("LabCtl_Env_WindSpeed_Plus");
                var envParams = LabParameters.Current;
                if (windPlus != null && envParams != null && windPlus.GetComponent<LabPokeButton>() != null)
                {
                    var windPoke = windPlus.GetComponent<LabPokeButton>();
                    float windBefore = envParams.Get(LabVariableId.WindSpeed);
                    windPoke.ProbeLocal(new Vector3(0f, 0.03f, 0f), 100f);       // la yema llega por delante
                    windPoke.ProbeLocal(new Vector3(0f, -0.015f, 0f), 100.1f);   // y hunde la tapa: un toque
                    pokeOk = envParams.Get(LabVariableId.WindSpeed) > windBefore + 1e-3f;
                    envParams.Set(LabVariableId.WindSpeed, windBefore);
                }
                Check(noPages && desksOk && pokes >= 40 && pokeOk,
                    $"laboratorio v7: escritorios, atril alto, vista previa y paneles (10 + 11 controles) {desksOk}, {pokes} botones por toque y ▶ por toque sube el viento ({pokeOk})");

                // Laboratorio 20 (L20a): todo en un arco al frente (LabArcLayout), nada a la espalda, y sin el foco que lavaba la vista previa.
                var labBench = GameObject.Find("LabBench");
                int behind = 0, total = 0;
                float widest = 0f;
                if (labBench != null)
                {
                    Transform bt = labBench.transform;
                    var stations = new List<Transform>();
                    foreach (var n in new[] { "LabDesk_Seal", "LabDesk_Field", "LabEasel", "LabPreview", "LabPanel_Advanced", "LabPanel_Environment" })
                    {
                        var st = GameObject.Find(n);
                        if (st != null) stations.Add(st.transform);
                    }
                    foreach (var p in labBench.GetComponentsInChildren<LabPokeButton>(true)) stations.Add(p.transform);
                    foreach (var st in stations)
                    {
                        Vector3 local = bt.InverseTransformPoint(st.position);
                        float bearing = Mathf.Abs(LabArcLayout.Bearing(local));
                        total++;
                        widest = Mathf.Max(widest, bearing);
                        if (local.z <= 0.05f || bearing > LabArcLayout.MaxDeg) behind++;
                    }
                }
                Check(labBench != null && total >= 46 && behind == 0 && GameObject.Find("LabLight_Screen") == null,
                    $"laboratorio 20 (L20a): {total} muebles y botones al frente, {behind} detras o fuera del arco (rumbo maximo {widest:F0}°), sin foco sobre la vista previa");

                // Laboratorio 20 (L20b): cada variable con − / + tiene su barra dibujada, la opción elegida queda con la tecla hundida y
                // LANZAR está listo (late) con su leyenda.
                var stepRows = Object.FindObjectsByType<LabStepperRow>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                int barsDrawn = 0;
                foreach (var r in stepRows) if (r.ShownFill >= 0f) barsDrawn++;
                var optionRows = Object.FindObjectsByType<LabOptionRow>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                int chosenRows = 0, latchedKeys = 0;
                foreach (var r in optionRows) if (r.Selected >= 0) chosenRows++;
                foreach (var p in Object.FindObjectsByType<LabPokeButton>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (p.Latched) latchedKeys++;
                var launchCue = Object.FindFirstObjectByType<LabLaunchCue>();
                bool launchReady = launchCue != null && launchCue.State == LabLaunchState.Ready;
                Transform plusCap = windPlus != null ? windPlus.transform.Find("Cap") : null;   // lab31: el ícono va en la malla de la tapa
                bool plusIcon = plusCap != null && plusCap.GetComponent<MeshFilter>().sharedMesh.name.StartsWith("Lab31_CapPlus");
                Check(stepRows.Length >= 23 && barsDrawn == stepRows.Length && chosenRows > 0 && latchedKeys == chosenRows && launchReady && plusIcon,
                    $"laboratorio 20 (L20b): {barsDrawn}/{stepRows.Length} barras, {latchedKeys}/{chosenRows} opciones elegidas con la tecla hundida, + con icono ({plusIcon}), LANZAR listo ({launchReady})");

                // lab31: marcos, placas y canales van en la malla de su mueble; cada fila tiene una sola marca y cada tablero una placa encendida.
                int loose = 0, hoverPlates = 0, rowMarks = 0;
                if (labBench != null)
                    foreach (var r in labBench.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (r.name == "Frame" || r.name == "Plate" || r.name == "Bar" || r.name == "Collar") loose++;
                        else if (r.name == "HoverPlate") hoverPlates++;
                        else if (r.name == "Mark") rowMarks++;
                    }
                Check(loose == 0 && hoverPlates == 2 && rowMarks == optionRows.Length,
                    $"lab31: {loose} piezas quietas sueltas, {hoverPlates}/2 placas encendidas, {rowMarks}/{optionRows.Length} marcas de elegido");

                // Laboratorio 20 (L20c): el tablero central refleja el lienzo del atril y tiene la guía de 3 pasos; los fantasmas del
                // campo siguen al viento (la flecha se alarga al subir la velocidad).
                var mirrorLink = Object.FindFirstObjectByType<LabCanvasMirror>();
                var stepGuide = Object.FindFirstObjectByType<LabStepGuide>();
                var ghosts = Object.FindFirstObjectByType<LabFieldGhosts>();
                bool ghostOk = false;
                if (ghosts != null && envParams != null)
                {
                    float speedBefore = envParams.Get(LabVariableId.WindSpeed);
                    envParams.Set(LabVariableId.WindSpeed, 2f);
                    ghosts.Apply();
                    float slow = ghosts.WindLength;
                    envParams.Set(LabVariableId.WindSpeed, 14f);
                    ghosts.Apply();
                    ghostOk = ghosts.WindLength > slow + 0.5f && ghosts.FireRadius > 0f;
                    envParams.Set(LabVariableId.WindSpeed, speedBefore);
                    ghosts.Apply();
                }
                Check(mirrorLink != null && mirrorLink.Linked && stepGuide != null && stepGuide.Current >= 1 && stepGuide.Current <= 3 && ghostOk,
                    $"laboratorio 20 (L20c): espejo del atril enlazado ({mirrorLink != null && mirrorLink.Linked}), guia en el paso {(stepGuide != null ? stepGuide.Current : 0)}, flecha del viento sigue la velocidad ({ghostOk})");

                // Laboratorio 20 (L20d): el botón del atril acopla el MISMO grimorio abierto en Glifos sobre el atril, y «Probar»
                // pone un sigilo en el sello del banco.
                var lectern = Object.FindFirstObjectByType<LabGrimoireLectern>();
                var book = SpellSimulator.Learning.Grimoire.Instance;
                var trialBench = LabSealBench.Current;
                bool docked = false, tried = false;
                if (lectern != null && book != null && trialBench != null && trialBench.SigilIds.Count > 1)
                {
                    lectern.OpenBook();
                    docked = book.IsOpenNear(lectern.Dock.position, 0.05f) && book.CurrentScreen == SpellSimulator.Learning.GrimoireScreen.GlyphIndex;
                    book.Close();
                    float sigilBefore = trialBench.GetVar(LabSealVarId.Sigil);
                    tried = lectern.TryGlyph(trialBench.SigilIds[1]) && Mathf.RoundToInt(trialBench.GetVar(LabSealVarId.Sigil)) == 1;
                    trialBench.SetVar(LabSealVarId.Sigil, sigilBefore);
                }
                Check(docked && tried, $"laboratorio 20 (L20d): grimorio acoplado en el atril en Glifos ({docked}), Probar pone el sigilo en el sello ({tried})");
                // mapa28: pizarra de hechizos recientes en el banco (a la izquierda, dentro del arco), con los ultimos 5 lanzamientos.
                {
                    var mp28_results = Object.FindFirstObjectByType<SpellSimulator.Lab.LabResultsBoard>(FindObjectsInactive.Include);
                    bool mp28_shows = false, mp28_cap = false;
                    if (mp28_results != null)
                    {
                        mp28_results.Clear();
                        bool mp28_empty = mp28_results.Text.Contains(SpellSimulator.Lab.LabResultsBoard.Title) && mp28_results.Text.Contains(SpellSimulator.Lab.LabResultsBoard.EmptyLine);
                        for (int i = 0; i < SpellSimulator.Lab.LabResultsBoard.Rows + 2; i++) mp28_results.Add("fuego · lanzado · " + i + ",0 m");
                        mp28_cap = mp28_results.Count == SpellSimulator.Lab.LabResultsBoard.Rows && !mp28_results.Text.Contains("· 0,0 m") && mp28_results.Text.Contains("· " + (SpellSimulator.Lab.LabResultsBoard.Rows + 1) + ",0 m");
                        mp28_shows = mp28_empty;
                        mp28_results.Clear();
                    }
                    Check(mp28_results != null && mp28_shows && mp28_cap, $"mapa28: pizarra de hechizos recientes en el laboratorio (existe {mp28_results != null}, vacia con titulo {mp28_shows}, tope de {SpellSimulator.Lab.LabResultsBoard.Rows} lineas {mp28_cap})");
                }

                // lab30: copia fija del grimorio en el atril del laboratorio (siempre abierta en Hechizos con TODOS los hechizos, «Cargar» al banco),
                // pizarra con los datos del compilador, mesita de herramientas y sin el boton «Receta» en el escritorio del sello.
                {
                    int lb_end = Time.frameCount + 30;
                    while (Time.frameCount < lb_end) yield return null;
                    var lb_book = SpellSimulator.Learning.Grimoire.LabCopy;
                    var lb_catalog = SpellSimulator.Learning.SpellCatalog.Shared;
                    bool lb_open = lb_book != null && lb_book.IsLabCopy && lb_book.LabReady && lb_book.IsOpen
                        && lb_book.CurrentScreen == SpellSimulator.Learning.GrimoireScreen.Spells && SpellSimulator.Learning.Grimoire.Instance != lb_book;
                    bool lb_all = lb_open && lb_catalog != null && lb_book.ListedSpellCount == lb_catalog.All.Count && lb_book.ListedSpellCount > 0;
                    lb_book?.Close(); // no se cierra
                    bool lb_stays = lb_book != null && lb_book.IsOpen;
                    // Cargar un hechizo con receta en el banco (no lanza: solo cambia el sello).
                    var lb_lectern = Object.FindFirstObjectByType<LabGrimoireLectern>();
                    string lb_id = null;
                    for (int i = 0; i < bench.RecipeIds.Count && lb_id == null; i++) if (bench.RecipeIds[i] != bench.Spec.recipeId && bench.RecipeIds[i] != "libre") lb_id = bench.RecipeIds[i];
                    bool lb_loaded = false;
                    int lb_launchesBefore = bench.LaunchCount;
                    if (lb_lectern != null && lb_catalog != null && lb_id != null)
                    {
                        SpellSimulator.Learning.SpellDef lb_def = null;
                        foreach (var d in lb_catalog.All) if (d.Id == lb_id) lb_def = d;
                        lb_loaded = lb_def != null && lb_lectern.LoadSpell(lb_def) && bench.Spec.recipeId == lb_id && lb_lectern.LastLoadedSpell == lb_id && bench.LaunchCount == lb_launchesBefore;
                    }
                    // La pizarra muestra los datos nuevos.
                    var lb_board = Object.FindFirstObjectByType<SpellSimulator.Lab.LabResultsBoard>(FindObjectsInactive.Include);
                    bool lb_data = false;
                    if (lb_board != null)
                    {
                        lb_board.Clear();
                        var lb_ir = new SpellSimulator.Compiler.SpellIR { valid = true, active = true, element = SpellSimulator.Compiler.ElementType.Fire, sigilId = "fire", strength = 0.63f, range = 0.55f, duration = 4f,
                            focus = 0.4f, spread = 0.2f, quality = 0.9f, primaryManifestation = SpellSimulator.Compiler.Manifestations.Directed, manifestations = new SpellSimulator.Compiler.ManifestationStrength[0] };
                        lb_board.Add(SpellSimulator.Lab.LabResultsBoard.DescribeSpell(lb_ir, new System.DateTime(2026, 12, 10, 14, 5, 9)));
                        string t = lb_board.Text;
                        lb_data = t.Contains("14:05:09") && t.Contains("fuego") && t.Contains("Potencia 63 %") && t.Contains("Alcance 55 %") && t.Contains("Duración 4,0 s") && t.Contains("Foco 40 %") && t.Contains("Glifos: fire");
                        lb_board.Clear();
                    }
                    bool lb_table = GameObject.Find("LabToolTable") != null;
                    var lb_seal = GameObject.Find("LabDesk_Seal");
                    bool lb_noRecipe = lb_seal != null && lb_seal.GetComponentsInChildren<LabStepperRow>(true).Length > 0;
                    if (lb_noRecipe)
                        foreach (var row in lb_seal.GetComponentsInChildren<LabStepperRow>(true))
                            if (row.Control == null && row.Variable == LabSealVarId.BaseRecipe) lb_noRecipe = false;
                    Check(lb_open && lb_all && lb_stays && lb_loaded && lb_data && lb_table && lb_noRecipe,
                        $"lab30: grimorio fijo abierto en Hechizos con todos ({lb_open}, {lb_all}: {(lb_book != null ? lb_book.ListedSpellCount : 0)}), no se cierra ({lb_stays}), Cargar lo pone en el banco sin lanzar ({lb_loaded}), pizarra con datos ({lb_data}), mesita ({lb_table}), sin Receta ({lb_noRecipe})");
                }

                // Cartel «Laboratorio» de la entrada: estetica de los carteles del mundo, de cara a la torre.
                var labSign = GameObject.Find("Sign_Lab");
                bool signFacesTower = false;
                if (labSign != null)
                {
                    Vector2 towerXZ = SpellSimulator.World.Map.ValleyShape.TowerCenter;
                    Vector3 toTower = new Vector3(towerXZ.x - labSign.transform.position.x, 0f, towerXZ.y - labSign.transform.position.z);
                    // CanvasDesigns.Sign: el texto se lee desde -Z.
                    signFacesTower = toTower.sqrMagnitude > 1f && Vector3.Dot(-labSign.transform.forward, toTower.normalized) > 0.9f;
                }
                Check(signFacesTower, "laboratorio v5: el cartel «Laboratorio» de la entrada mira hacia la torre");
                bench.ResetSpec();
                bench.SetVar(LabSealVarId.PaperPose, 0f);
                world.ResetWorld();
                int poseFrame = Time.frameCount;
                while (Time.frameCount < poseFrame + 2) yield return null;
            }

            // --- Laboratorio v4: objetos del campo (papel elegido de entrada, hasta 4 cajas, elegir y mover).
            var field = LabField.Current;
            Check(field != null && field.Selected == LabField.PaperSlot, "laboratorio v4: LabField con el papel elegido de entrada");
            if (field != null)
            {
                spawner.ClearAll();
                for (int i = 0; i < LabSpawner.MaxBoxCount + 1; i++)
                {
                    float boxAt = Time.time;
                    for (float end = Time.realtimeSinceStartup + 5f; Time.time - boxAt < 1.05f && Time.realtimeSinceStartup < end;) yield return null;
                    spawner.Materialize(LabSpawnKind.Box);
                    yield return null;
                }
                for (float end = Time.realtimeSinceStartup + 0.8f; Time.realtimeSinceStartup < end;) yield return null;
                Check(field.BoxCount == LabSpawner.MaxBoxCount && field.Selected == LabSpawner.MaxBoxCount,
                    $"laboratorio v4: {field.BoxCount} cajas en el campo (tope {LabSpawner.MaxBoxCount}) y la ultima elegida");
                field.Select(1);
                field.Set(LabFieldVar.X, 2f);
                field.Set(LabFieldVar.Distance, 4f);
                yield return null;
                Check(field.Selected == 1 && Mathf.Abs(field.Get(LabFieldVar.X) - 2f) < 0.25f && Mathf.Abs(field.Get(LabFieldVar.Distance) - 4f) < 0.25f,
                    "laboratorio v4: los controles mueven la caja elegida (X y distancia)");
                field.Select(LabField.PaperSlot);
                field.DeleteAll();
                yield return null;
                Check(field.BoxCount == 0 && field.Selected == LabField.PaperSlot, "laboratorio v4: Borrar todo deja solo el papel");
            }

            // --- Laboratorio v6: las placas fijas con lentes (resultado, atril, mediciones) ya no existen (B.3): son etiquetas por mirada
            // (Scripts/Lab/LabGazeTags, las comprueba su propio bloque). Aca solo se apagan las lentes.
            LabOverlay.Visible = false;
            for (float end = Time.realtimeSinceStartup + 0.3f; Time.realtimeSinceStartup < end;) yield return null;
            // --- Nexo y tutorial (paso N): el jugador puede empezar en la terraza o en el nexo, y reaparece en el nexo.
            var spawn = Object.FindFirstObjectByType<SpellSimulator.Player.PlayerSpawn>();
            bool spawnOk = spawn != null;
            if (spawn != null)
            {
                Vector3 spawnBack = spawn.transform.position;
                Quaternion spawnBackRot = spawn.transform.rotation;
                var spawnBody = spawn.GetComponent<Rigidbody>();
                spawn.Begin(false);
                Vector3 onTerrace = spawn.transform.position;
                bool terraceFloor = Physics.Raycast(onTerrace, Vector3.down, out RaycastHit terraceHit, 3f, ~0, QueryTriggerInteraction.Ignore)
                    && terraceHit.collider.GetComponentInParent<SpellSimulator.Player.PlayerSpawn>() == null;
                // Torre-tutorial (T1): la barrera se pone al empezar, la palanca saltea y la barrera se apaga.
                var tutorial = SpellSimulator.World.TowerTutorial.Instance;
                var lever = Object.FindFirstObjectByType<SpellSimulator.World.TutorialSkipLever>();
                bool barrierUp = tutorial != null && tutorial.IsActive && tutorial.BarrierUp && lever != null;
                // Un punto por fuera del muro, a la altura de la terraza: ahi solo esta la barrera.
                Vector3 outside = tutorial != null ? tutorial.transform.position + new Vector3(0f, 15f, -(SpellSimulator.World.Map.TutorialRules.BarrierRadius + 0.15f)) : Vector3.zero;
                bool caged = tutorial != null && Physics.CheckSphere(outside, 0.2f, ~0, QueryTriggerInteraction.Ignore);
                // Piso 2 (T2): la pila tapa el descanso, la baranda cierra el hueco y «Hacer el tutorial» otra vez rearma la pila.
                var pileRoot = tutorial != null ? tutorial.transform.Find(SpellSimulator.EditorTools.Map.MapTutorial.PropsName) : null;
                var pileBodies = pileRoot != null ? pileRoot.GetComponentsInChildren<Rigidbody>() : new Rigidbody[0];
                float floor2 = SpellSimulator.EditorTools.Map.TowerBuilder.FloorHeight * 2f;
                Vector3 towerAt = tutorial != null ? tutorial.transform.position : Vector3.zero;
                Vector3 landing = towerAt + SpellSimulator.EditorTools.Map.TowerBuilder.Polar(5.45f, SpellSimulator.EditorTools.Map.MapTutorial.PileAngle, floor2 + 0.5f);
                bool Piled() { foreach (var c in Physics.OverlapSphere(landing, 0.9f)) if (c.attachedRigidbody != null && c.transform.IsChildOf(pileRoot)) return true; return false; }
                bool piled = pileBodies.Length >= 5 && Piled();
                bool railed = Physics.Raycast(towerAt + SpellSimulator.EditorTools.Map.TowerBuilder.Polar(SpellSimulator.EditorTools.Map.TowerBuilder.RampInner - 0.6f, 100f, floor2 + 0.5f),
                    SpellSimulator.EditorTools.Map.TowerBuilder.Polar(1f, 100f, 0f), out RaycastHit railHit, 1.2f, ~0, QueryTriggerInteraction.Ignore) && railHit.collider.name.StartsWith("Tutorial_Rail");
                foreach (var body in pileBodies) { body.position += Vector3.up * 40f; body.transform.position = body.position; }
                Physics.SyncTransforms();
                bool cleared = pileBodies.Length > 0 && !Piled();
                spawn.Begin(false);
                Physics.SyncTransforms();
                bool rearmed = pileBodies.Length > 0 && Piled();
                Check(piled && railed && cleared && rearmed, $"tutorial piso 2: la pila tapa el descanso, hay baranda y se rearma (pila {piled}, baranda {railed}, despejada {cleared}, rearmada {rearmed})");
                // Geometria de la torre (rework 2026-11-17): rampa de media vuelta por el norte, hueco en el piso solo sobre ella y plaza sur con piso.
                bool GroundIs(float r, float a, float yFrom, string expected) =>
                    Physics.Raycast(towerAt + SpellSimulator.EditorTools.Map.TowerBuilder.Polar(r, a, yFrom), Vector3.down, out RaycastHit gh, 3f, ~0, QueryTriggerInteraction.Ignore) && gh.collider.name == expected;
                float midRing = (SpellSimulator.EditorTools.Map.TowerBuilder.RampInner + SpellSimulator.EditorTools.Map.TowerBuilder.RampOuter) * 0.5f;
                bool rampNorth = GroundIs(midRing, 90f, SpellSimulator.EditorTools.Map.TowerBuilder.RampY(0, 90f) + 1.2f, "TowerRamp_0");
                bool holeOverRamp = GroundIs(midRing, 120f, floor2 + 0.5f, "TowerRamp_1");
                bool plazaSouth = GroundIs(midRing, 270f, floor2 + 0.5f, "TowerFloor_2") && GroundIs(midRing, 225f, SpellSimulator.EditorTools.Map.TowerBuilder.FloorHeight + 0.5f, "TowerFloor_1");
                bool centerDisc = GroundIs(0f, 0f, floor2 + 0.5f, "TowerFloor_2");
                Check(rampNorth && holeOverRamp && plazaSouth && centerDisc, $"torre v2: rampa por el norte, hueco solo sobre la rampa, plaza sur y disco central con piso (rampa {rampNorth}, hueco {holeOverRamp}, plaza {plazaSouth}, disco {centerDisc})");
                // Terraza (v2): la reja de la bajada solo se apaga cuando se hicieron las dos acciones (agacharse y saltar) y el rearme la vuelve a poner.
                bool gateUp = tutorial != null && tutorial.TerraceGateUp && !tutorial.Crouched && !tutorial.JumpedWall;
                if (tutorial != null) tutorial.MarkTerraceDone(true, false);
                bool halfDone = tutorial != null && tutorial.TerraceGateUp && tutorial.Crouched;
                if (tutorial != null) tutorial.MarkTerraceDone(false, true);
                bool gateDown = tutorial != null && !tutorial.TerraceGateUp;
                spawn.Begin(false);
                bool gateBack = tutorial != null && tutorial.TerraceGateUp && !tutorial.Crouched && !tutorial.JumpedWall;
                Check(gateUp && halfDone && gateDown && gateBack, $"tutorial terraza: la reja de la bajada se apaga al agacharse y saltar, y se rearma (puesta {gateUp}, con una sola {halfDone}, apagada {gateDown}, rearmada {gateBack})");
                // torre23: ningun cartel de la terraza dentro del pasillo de juego (TerraceRules.LaneInner..LaneOuter); todos contra el parapeto.
                string inLane = "";
                int terraceCards = 0;
                if (tutorial != null)
                    foreach (var tr in tutorial.GetComponentsInChildren<Transform>(true))
                    {
                        if (!tr.name.StartsWith("Note_") || tr.GetComponent<BoxCollider>() == null) continue;
                        Vector3 local = tr.position - tutorial.transform.position;
                        if (local.y < SpellSimulator.World.Map.TerraceRules.TerraceY - 0.5f || local.y > SpellSimulator.World.Map.TerraceRules.TerraceY + 3f) continue;
                        terraceCards++;
                        float halfWidth = tr.GetComponent<BoxCollider>().size.x * 0.5f;
                        if (SpellSimulator.World.Map.TerraceRules.CardInLane(local, -tr.forward, halfWidth))
                            inLane += $"{tr.name}(r {SpellSimulator.World.Map.TerraceRules.CardInnerRadius(local, -tr.forward, halfWidth):F2}) ";
                    }
                Check(terraceCards >= 4 && inLane.Length == 0, $"tutorial terraza: carteles fuera del pasillo de juego, contra el parapeto ({terraceCards} carteles; en el pasillo: {inLane}) · si falla, correr MapBuilder.Build()");
                // Piso 2 (v2): 3 ejercicios opcionales (flotar, de canto, diana) que encienden su farol y el rearme los apaga; y el lienzo de practica existe.
                var exercises = tutorial != null ? tutorial.GetComponentsInChildren<SpellSimulator.World.TutorialExercise>(true) : new SpellSimulator.World.TutorialExercise[0];
                // Medido (smoke29): piso 2 = 5 (agarrar, flotar, de canto, diana y la pila); piso 1 = 7 (recargar, libro, tres calcos, borrar y lanzar), las 7
                // estaciones de la guia del piso 1. El 9 de antes era de cuando todavia no existian la pila, el libro ni el lanzamiento.
                int floor2Exercises = 0, floor1Exercises = 0;
                foreach (var ex in exercises)
                {
                    if (tutorial.transform.InverseTransformPoint(ex.transform.position).y > 9.5f) floor2Exercises++; else floor1Exercises++;
                }
                bool threeKinds = floor2Exercises == 5 && floor1Exercises == 7;
                bool noneDone = true, allDone = true, rearmedEx = true;
                foreach (var ex in exercises) noneDone &= !ex.Done;
                foreach (var ex in exercises) ex.Complete();
                foreach (var ex in exercises) allDone &= ex.Done;
                spawn.Begin(false);
                foreach (var ex in exercises) rearmedEx &= !ex.Done;
                Check(threeKinds && noneDone && allDone && rearmedEx, $"tutorial piso 2: ejercicios opcionales (5 en el piso 2 y 7 en el piso 1: {threeKinds} [{floor2Exercises}/{floor1Exercises}], apagados {noneDone}, se cumplen {allDone}, rearme {rearmedEx})");
                // Piso 1 (calcos): cada papel de pedestal tiene su plantilla; calcarla la completa (farol) y una diagonal no.
                int tracesOk = 0, tracesBad = 0, traceCount = 0;
                foreach (var trace in tutorial != null ? tutorial.GetComponentsInChildren<SpellSimulator.World.TutorialExercise>(true) : new SpellSimulator.World.TutorialExercise[0])
                    if (trace.Mode == SpellSimulator.World.TutorialExercise.Kind.Trace) traceCount++;
                foreach (var station in Object.FindObjectsByType<SpellSimulator.Lab.TutorialTraceStation>(FindObjectsSortMode.None))
                {
                    var tc = station.GetComponent<SpellSimulator.Canvas.DrawingCanvas>();
                    var tg = station.GetComponent<SpellSimulator.Lab.TutorialPaperGuide>();
                    var tpl = SpellSimulator.Lab.TutorialPaperGuide.GlyphStrokes(tg.GlyphId, 0.5f);
                    if (tpl == null) continue;
                    Vector2 tiso = tc.UvToIsotropic;
                    tc.Clear();
                    tc.Session.AddStroke(new SpellSimulator.Core.Stroke(new System.Collections.Generic.List<Vector2> { new Vector2(0.2f, 0.2f), new Vector2(0.8f, 0.7f) }));
                    if (!station.Check()) tracesBad++;
                    tc.Clear();
                    foreach (var tstroke in tpl)
                    {
                        var tpts = new System.Collections.Generic.List<Vector2>();
                        foreach (var tp in tstroke) tpts.Add(SpellSimulator.Lab.LabSealBenchMath.SquareToCanvasUv(tp, tiso));
                        tc.Session.AddStroke(new SpellSimulator.Core.Stroke(tpts));
                    }
                    if (station.Check()) tracesOk++;
                    tc.Clear();
                }
                Check(traceCount == 3 && tracesOk == 3 && tracesBad == 3, $"tutorial piso 1: tres calcos (estaciones {traceCount}, calcados bien {tracesOk}/3, diagonal rechazada {tracesBad}/3)");
                // --- E7 (info): el resplandor del tutorial (InteractHint) prende lo del paso actual del piso y se apaga sin tutorial.
                {
                    var hint = SpellSimulator.World.InteractHint.Instance;
                    int hintFloor1 = -1, hintFloor0 = -1;
                    bool hintOff = false;
                    if (hint != null && tutorial != null)
                    {
                        hint.Gather();
                        hint.Rearm();
                        SpellSimulator.World.InteractHint.DebugFloor = 1; hint.Refresh(true); hintFloor1 = hint.ShownCount;
                        SpellSimulator.World.InteractHint.DebugFloor = 0; hint.Refresh(true); hintFloor0 = hint.ShownCount;
                        hint.Refresh(false); hintOff = hint.ShownCount == 0;
                        SpellSimulator.World.InteractHint.DebugFloor = -1; hint.Refresh(tutorial.IsActive);
                    }
                    Check(hint != null && hintFloor1 > 0 && hintFloor0 > 0 && hintOff,
                        $"E7: en la torre brilla lo del paso actual (piso 1: {hintFloor1}, planta baja: {hintFloor0}) y se apaga sin tutorial ({hintOff})");
                }
                // Faroles de nivel: el del piso 1 y el de la planta baja solo se encienden al agarrar una pluma en su sala (no al llegar).
                {
                    Vector3 at = tutorial != null ? tutorial.transform.position : Vector3.zero;
                    float fh = SpellSimulator.EditorTools.Map.TowerBuilder.FloorHeight;
                    bool offAtStart = tutorial != null && !tutorial.LevelLampLit(1) && !tutorial.LevelLampLit(2);
                    bool outsideNo = tutorial != null && !tutorial.ToolPickedUpAt(at + new Vector3(9f, 0.9f, 0f));
                    bool lit1 = tutorial != null && tutorial.ToolPickedUpAt(at + new Vector3(1f, fh + 0.9f, 0f)) && tutorial.LevelLampLit(1) && !tutorial.LevelLampLit(2);
                    bool lit2 = tutorial != null && tutorial.ToolPickedUpAt(at + new Vector3(1f, 0.9f, 0f)) && tutorial.LevelLampLit(2);
                    spawn.Begin(false);
                    bool relit = tutorial != null && !tutorial.LevelLampLit(1) && !tutorial.LevelLampLit(2);
                    bool glowComp = tutorial != null && tutorial.GetComponentInChildren<SpellSimulator.World.TutorialLampGlow>(true) != null;
                    Check(offAtStart && outsideNo && lit1 && lit2 && relit && glowComp, $"tutorial faroles: se encienden al agarrar una pluma en su sala y el rearme los apaga (apagados {offAtStart}, afuera no {outsideNo}, piso 1 {lit1}, planta baja {lit2}, rearme {relit}, pulso {glowComp})");
                }
                // Piso 1 (pisos24): la puerta trabada tapa la bajada (un rayo tangente la toca); un golpe flojo, o fuerte pero de una caja chica, no
                // la destraba; el de la piedra si (la bisagra queda libre); el rearme la vuelve a trabar. El libro del atril 2 esta.
                var stoneDoor = pileRoot != null ? pileRoot.GetComponentInChildren<StoneDoor>(true) : null;
                float floor1 = SpellSimulator.EditorTools.Map.TowerBuilder.FloorHeight;
                Vector3 doorFrom = towerAt + SpellSimulator.EditorTools.Map.TowerBuilder.Polar(5.0f, SpellSimulator.EditorTools.Map.MapTutorial.StoneDoorAngle + 12f, floor1 + 1.2f);
                Vector3 doorDir = SpellSimulator.EditorTools.Map.TowerBuilder.Polar(1f, SpellSimulator.EditorTools.Map.MapTutorial.StoneDoorAngle - 90f, 0f);
                bool DoorBlocks() => Physics.Raycast(doorFrom, doorDir, out RaycastHit dh, 1.5f, ~0, QueryTriggerInteraction.Ignore) && dh.collider.GetComponentInParent<StoneDoor>() != null;
                bool latchedPlay = stoneDoor != null && stoneDoor.Latched && Mathf.Abs(stoneDoor.Limit - SpellSimulator.World.Map.StoneDoorRules.LatchedPlay) < 0.01f;
                bool hung = latchedPlay && DoorBlocks();
                bool windBook = false;
                foreach (var lb in Object.FindObjectsByType<SpellSimulator.Learning.LibraryBook>(FindObjectsSortMode.None)) if (lb.BookId == SpellSimulator.EditorTools.Map.MapTutorial.BasicsBookId) windBook = true;
                bool holds = stoneDoor != null && !stoneDoor.Hit(10f, 3f, 25f, false, doorFrom) && !stoneDoor.Hit(80f, 8f, 6f, false, doorFrom) && stoneDoor.Latched;
                bool freed = stoneDoor != null && stoneDoor.Hit(45f, 3f, 25f, false, doorFrom) && !stoneDoor.Latched && stoneDoor.Limit >= 90f;
                spawn.Begin(false);
                Physics.SyncTransforms();
                bool rehung = stoneDoor != null && stoneDoor.Latched && Mathf.Abs(stoneDoor.Limit - SpellSimulator.World.Map.StoneDoorRules.LatchedPlay) < 0.01f && DoorBlocks();
                Check(hung && windBook && holds && freed && rehung, $"tutorial piso 1: la puerta trabada tapa la bajada, esta el libro del atril, un golpe flojo o liviano no la abre, el de la piedra suelta la traba y se rearma " +
                    $"(trabada {hung}, libro {windBook}, aguanta {holds}, suelta {freed}, rearmada {rehung}) (necesita Build)");
                // Planta baja (T4): la puerta arranca trabada (E no la abre); el pestillo de viento la destraba; saltear la abre (sin piedra: arte-mapa4b).
                var towerDoor = Find("TowerDoor") != null ? Find("TowerDoor").GetComponent<TowerDoor>() : null;
                bool locked = towerDoor != null && towerDoor.Locked && !towerDoor.IsOpen;
                if (towerDoor != null) towerDoor.Press();
                bool pressIgnored = towerDoor != null && !towerDoor.IsOpen;
                bool noneYet = tutorial != null && !tutorial.DoorLatchReleased();
                var latchRoot = pileRoot != null ? pileRoot.Find(SpellSimulator.EditorTools.Map.MapTutorial.DoorLatchesName) : null;
                var latchBodies = latchRoot != null ? latchRoot.GetComponentsInChildren<SpellSimulator.World.TutorialCloth>(true) : new SpellSimulator.World.TutorialCloth[0];
                int latchesOk = 0;
                foreach (var l in latchBodies)
                {
                    l.ForceOpen();
                    if (tutorial.DoorLatchReleased()) latchesOk++;
                    spawn.Begin(false);
                }
                bool noStone = Find("TutorialDoorStone") == null;   // arte-mapa4b: la piedra de la puerta ya no se arma
                bool relocked = towerDoor != null && towerDoor.Locked && !tutorial.DoorLatchReleased();
                tutorial.Skip();
                bool skipOpens = towerDoor != null && !towerDoor.Locked && towerDoor.IsOpen;
                Check(locked && pressIgnored && noneYet && latchBodies.Length == 1 && latchesOk == 1 && noStone && relocked && skipOpens,
                    $"tutorial planta baja: la puerta arranca trabada y la destraba el pestillo de viento (trabada {locked}, E ignorada {pressIgnored}, sin soltar {noneYet}, trabas {latchBodies.Length}/{latchesOk}, sin piedra {noStone}, rearme {relocked}, salteo abre {skipOpens})");
                spawn.Begin(false);
                // palancas17: se saltea BAJANDO la palanca (arrastre de PC hasta el tope), no con E.
                var skipPull = lever != null ? lever.GetComponent<PullLever>() : null;
                bool skipPulled = false;
                if (skipPull != null) skipPulled = DragLever(skipPull, -400f) > 0.99f; else if (lever != null) lever.Skip(); else spawn.Begin(true);
                bool barrierDown = tutorial != null && !tutorial.IsActive && !tutorial.BarrierUp;
                barrierDown &= !Physics.CheckSphere(outside, 0.2f, ~0, QueryTriggerInteraction.Ignore);
                Check(barrierUp && caged && barrierDown, $"tutorial: la barrera encierra la torre y la palanca saltea (puesta {barrierUp}, encierra {caged}, apagada {barrierDown}, bajada hasta el tope {skipPulled})");
                Check(skipPulled, $"palancas17: la palanca de saltear tiene mango que se baja (PullLever {skipPull != null}, llego al tope {skipPulled})");
                // mapa28: palanca gemela «Volver al tutorial» afuera de la puerta (siempre presente, a un costado del camino, con cartel e ícono);
                // al bajarla hasta el tope vuelve a la terraza con el tutorial rearmado (TutorialRestart.Restart).
                {
                    var mp28_restartLever = Object.FindFirstObjectByType<SpellSimulator.World.TutorialRestartLever>(FindObjectsInactive.Include);
                    var mp28_restartPull = mp28_restartLever != null ? mp28_restartLever.GetComponent<PullLever>() : null;
                    var mp28_restartCard = GameObject.Find(SpellSimulator.EditorTools.Map.MapTutorial.RestartCardName);
                    Vector3 mp28_rl = mp28_restartLever != null && tutorial != null ? mp28_restartLever.transform.position - tutorial.transform.position : Vector3.zero;
                    float mp28_doorAxis = Mathf.Abs(mp28_rl.x);
                    bool mp28_placed = mp28_restartLever != null && Mathf.Abs(mp28_rl.z) > SpellSimulator.EditorTools.Map.TowerBuilder.OuterRadius + 0.6f && mp28_doorAxis > 1.2f && mp28_doorAxis < 3.5f
                        && tutorial != null && !mp28_restartLever.transform.IsChildOf(tutorial.transform.Find("TutorialActive"));
                    bool mp28_hasSign = mp28_restartCard != null && mp28_restartCard.transform.Find("Icon") != null;
                    bool mp28_restarted = mp28_restartPull != null && DragLever(mp28_restartPull, -400f) > 0.99f && tutorial != null && tutorial.IsActive;
                    Check(mp28_placed && mp28_restartPull != null && mp28_hasSign && mp28_restarted,
                        $"mapa28: palanca «Volver al tutorial» afuera de la puerta (existe {mp28_restartLever != null}, a un costado del camino {mp28_placed}, PullLever {mp28_restartPull != null}, cartel con ícono {mp28_hasSign}, al bajarla rearma el tutorial {mp28_restarted})");
                    spawn.Begin(true);   // de vuelta al nexo para lo que sigue
                }
                Vector3 atNexus = spawn.transform.position;
                spawnBody.position = new Vector3(0f, SpellSimulator.World.Map.SpawnRules.FallHeight - 5f, 60f);
                spawn.transform.position = spawnBody.position;
                Physics.SyncTransforms();
                for (float end = Time.realtimeSinceStartup + 3f; spawnBody.position.y < 0f && Time.realtimeSinceStartup < end;) yield return null;
                Vector3 respawned = spawnBody.position;
                Vector2 nexus = SpellSimulator.World.Map.ValleyShape.Spawn;
                spawnOk = terraceFloor && onTerrace.y > 12f
                    && Vector2.Distance(new Vector2(atNexus.x, atNexus.z), nexus) < 0.5f
                    && Vector2.Distance(new Vector2(respawned.x, respawned.z), nexus) < 1.5f;
                if (!spawnOk) Debug.LogWarning($"[Smoke] spawn: terraza {onTerrace} piso={terraceFloor}, nexo {atNexus}, reaparicion {respawned}");
                spawnBody.linearVelocity = Vector3.zero;
                spawnBody.position = spawnBack;
                spawn.transform.SetPositionAndRotation(spawnBack, spawnBackRot);
                Physics.SyncTransforms();
                // La camara sigue al jugador con suavizado: esperar a que se quede quieta antes de los chequeos que la miden.
                var settleCam = Camera.main;
                Vector3 settleLast = settleCam != null ? settleCam.transform.position : Vector3.zero;
                int settleStill = 0;
                for (float end = Time.realtimeSinceStartup + 4f; settleCam != null && settleStill < 10 && Time.realtimeSinceStartup < end;)
                {
                    yield return null;
                    settleStill = (settleCam.transform.position - settleLast).sqrMagnitude < 1e-8f ? settleStill + 1 : 0;
                    settleLast = settleCam.transform.position;
                }
            }
            Check(spawnOk, "nexo: el tutorial empieza en la terraza, el salteo deja en el nexo y una caida reaparece en el nexo");
            // Paso V (D28, D33): vida del jugador en Libre, reaparicion al morir y palanca «sin daño» del laboratorio.
            {
                var vitality = Object.FindFirstObjectByType<SpellSimulator.Player.PlayerVitality>();
                var noDamageLever = Object.FindFirstObjectByType<SpellSimulator.World.NoDamageLever>();
                bool hadUnlocked = SpellSimulator.Player.NoDamageSetting.Unlocked, hadOn = SpellSimulator.Player.NoDamageSetting.On;
                bool hurts = false, shielded = false, revived = false, barOnHit = false, faintOnDeath = false, barHidden = false;
                bool barHurtShown = false, barHurtGone = false; // KI-173
                bool pulledOn = false, pulledOff = false;   // palancas17: se baja (sin daño) y se sube (con daño) arrastrando hasta el tope
                var ndPull = noDamageLever != null ? noDamageLever.GetComponent<PullLever>() : null;
                if (vitality != null && vitality.Health != null && noDamageLever != null)
                {
                    var hp = vitality.Health;
                    var vBody = vitality.GetComponent<Rigidbody>();
                    Vector3 vBack = vBody.position;
                    Quaternion vBackRot = vBody.rotation;
                    SpellSimulator.Player.NoDamageSetting.Set(false);
                    hp.ResetHealth();
                    hp.Damage(30f);
                    hurts = Mathf.Approximately(hp.Current, hp.Max - 30f);
                    var vHud = Object.FindFirstObjectByType<SpellSimulator.UI.HudController>();
                    { int wfEnd = Time.frameCount + 2; while (Time.frameCount < wfEnd) yield return null; } // cuadros de juego de verdad (smoke28)
                    barOnHit = vHud != null && vHud.HealthBarVisible;
                    if (ndPull != null) pulledOn = DragLever(ndPull, -400f) > 0.99f && SpellSimulator.Player.NoDamageSetting.On;
                    else noDamageLever.Press(); // apagado -> la palanca lo enciende
                    float hpBefore = hp.Current;
                    hp.Damage(30f);
                    shielded = SpellSimulator.Player.NoDamageSetting.On && Mathf.Approximately(hp.Current, hpBefore);
                    if (ndPull != null) pulledOff = DragLever(ndPull, 400f) < 0.01f && !SpellSimulator.Player.NoDamageSetting.On;
                    else noDamageLever.Press();
                    vBody.position = new Vector3(5f, vBack.y, 40f);
                    vitality.transform.position = vBody.position;
                    Physics.SyncTransforms();
                    hp.Damage(hp.Max * 2f);
                    Vector3 afterDeath = vBody.position;
                    revived = !hp.IsDead && Mathf.Approximately(hp.Current, hp.Max)
                        && Vector2.Distance(new Vector2(afterDeath.x, afterDeath.z), SpellSimulator.World.Map.ValleyShape.Spawn) < 1.5f;
                    { int wfEnd = Time.frameCount + 1; while (Time.frameCount < wfEnd) yield return null; } // cuadros de juego de verdad (smoke28)
                    faintOnDeath = vHud != null && (vHud.FaintShown || SpellSimulator.Player.PlatformDetector.IsVR);
                    for (float barEnd = Time.realtimeSinceStartup + SpellSimulator.Player.VitalityRules.BarHold + 0.5f; Time.realtimeSinceStartup < barEnd;) yield return null;
                    barHidden = vHud != null && !vHud.HealthBarVisible;
                    // KI-173: con vida a medias (sin llegar a regenerar) la barra igual se apaga sola tras el golpe.
                    hp.Damage(20f);
                    { int wfEnd = Time.frameCount + 2; while (Time.frameCount < wfEnd) yield return null; } // cuadros de juego de verdad (smoke28)
                    barHurtShown = vHud != null && vHud.HealthBarVisible;
                    for (float barEnd = Time.realtimeSinceStartup + SpellSimulator.Player.VitalityRules.BarHold + 0.5f; Time.realtimeSinceStartup < barEnd;) yield return null;
                    barHurtGone = vHud != null && !vHud.HealthBarVisible && hp.Fraction < 0.999f;
                    hp.ResetHealth();
                    vBody.linearVelocity = Vector3.zero;
                    vBody.position = vBack;
                    vitality.transform.SetPositionAndRotation(vBack, vBackRot);
                    Physics.SyncTransforms();
                }
                if (hadUnlocked) SpellSimulator.Player.NoDamageSetting.Set(hadOn); else SpellSimulator.Player.NoDamageSetting.ResetForTests();
                Check(vitality != null && noDamageLever != null && hurts && shielded && revived,
                    $"vida en Libre: el daño resta, la palanca del laboratorio lo apaga y al morir reaparece en el nexo con vida llena (vitalidad {vitality != null}, palanca {noDamageLever != null}, daño {hurts}, sin daño {shielded}, reaparece {revived})");
                Check(pulledOn && pulledOff, $"palancas17: la palanca sin daño se baja hasta el tope (enciende {pulledOn}) y se sube (apaga {pulledOff}); PullLever {ndPull != null}");
                Check(barOnHit && faintOnDeath && barHidden,
                    $"barra de vida: aparece con el golpe, al morir hay desmayo y con la vida llena desaparece (barra {barOnHit}, desmayo {faintOnDeath}, se esconde {barHidden})");
                Check(barHurtShown && barHurtGone,
                    $"barra de vida (KI-173): aparece al recibir daño y se apaga sola aunque falte vida (aparece {barHurtShown}, se apaga {barHurtGone})");
            }
            // mapa-nexo20: hay varios tableros con el mapa; el del Nexo conserva el nombre «TowerMap».
            var towerMapGo = GameObject.Find(SpellSimulator.EditorTools.Map.MapTowerMap.RootName);
            var towerMap = towerMapGo != null ? towerMapGo.GetComponent<SpellSimulator.World.Map.TowerMap>() : null;
            Check(towerMap != null && Vector2.Distance(new Vector2(towerMap.transform.position.x, towerMap.transform.position.z),
                SpellSimulator.World.Map.ValleyShape.Spawn) < 8f, "nexo: el tablero del mapa esta junto al nexo");
            Check(towerMap != null && towerMap.ZoneCount > 0 && towerMap.MarkerCount == towerMap.ZoneCount,
                $"mapa de la torre: {(towerMap != null ? towerMap.MarkerCount : 0)} marcadores = zonas");
            // mapa-nexo20: los demás tableros (salida de la torre, lago, Archivo) están, completos y con su «Estás aquí» donde se lee.
            int boards = 0, boardsOk = 0;
            foreach (var site in SpellSimulator.World.Map.MapBoardSites.All)
            {
                var boardGo = GameObject.Find(site.ObjectName);
                if (boardGo == null) continue;
                boards++;
                var board = boardGo.GetComponent<SpellSimulator.World.Map.TowerMap>();
                var here = boardGo.transform.Find("Here");
                Vector2 hereAt = SpellSimulator.World.Map.MapProjection.WorldToTable(site.Viewer.x, site.Viewer.y);
                bool hereOk = here != null && Vector2.Distance(new Vector2(here.localPosition.x, here.localPosition.y), hereAt) < 0.002f;
                Vector2 at = new Vector2(boardGo.transform.position.x, boardGo.transform.position.z);
                if (board != null && board.MarkerCount == board.ZoneCount && board.PortalMarkerCount == board.PortalCount && hereOk
                    && Vector2.Distance(at, site.Position) < 0.5f) boardsOk++;
            }
            Check(boards == SpellSimulator.World.Map.MapBoardSites.All.Length && boardsOk == boards,
                $"mapa-nexo20: tableros del mapa {boardsOk}/{SpellSimulator.World.Map.MapBoardSites.All.Length} (en su lugar, completos, con «Estás aquí»)");
            // mapa-nexo20: en reposo la columna no tiene textos de ayuda, y los textos son Lora.
            var infoTmp = towerMap != null ? towerMap.transform.Find("Info")?.GetComponent<TMPro.TextMeshPro>() : null;
            bool calm = infoTmp != null && towerMap.Selected < 0 && string.IsNullOrEmpty(infoTmp.text);
            bool lora = infoTmp != null && infoTmp.font != null && infoTmp.font == SpellSimulator.UI.UiFonts.Book;
            Check(calm && lora, $"mapa-nexo20: sin ayuda en reposo ({calm}) y texto en Lora ({lora})");
            // mapa31: el dibujo va en una textura; cada tablero es una malla, la capa que se mueve y el texto de lo apuntado.
            int mapParts = towerMap != null ? towerMap.GetComponentsInChildren<MeshRenderer>(true).Length : 0;
            var mapLayer = towerMap != null ? towerMap.Overlay : null;
            var mapPaint = towerMap != null ? towerMap.GetComponent<MeshRenderer>().sharedMaterial : null;
            Check(mapParts == 3 && mapLayer != null && mapPaint != null && mapPaint.GetTexture("_UvTex") != null,
                $"mapa31: tablero en una malla con textura ({mapParts} renderers, capa {mapLayer != null})");
            // Mapa: los símbolos de portal son informacion (nadie se teletransporta) y Tab abre la vista completa del cuadro.
            var mapCam = Camera.main;
            Vector3 beforeMap = mapCam != null ? mapCam.transform.position : Vector3.zero;
            if (towerMap != null)
                for (int i = 0; i < towerMap.PortalMarkerCount; i++) towerMap.GetPortalMarker(i).Press();
            yield return null;
            bool noTeleport = mapCam != null && (mapCam.transform.position - beforeMap).sqrMagnitude < 1e-6f
                && towerMap != null && towerMap.PortalMarkerCount >= 5;
            Check(noTeleport, "mapa de la torre: presionar los símbolos de portal no teletransporta");
            // Paso 9 (D32): el tablero hace latir la etapa sugerida segun los libros leidos.
            var stageHl = towerMap != null ? towerMap.GetComponent<SpellSimulator.Learning.MapStageHighlighter>() : null;
            if (stageHl != null) stageHl.Refresh();
            int pulsing = 0;
            if (towerMap != null) for (int i = 0; i < towerMap.ZoneCount; i++) if (towerMap.IsSuggested(i)) pulsing++;
            yield return null;
            int layerTriangles = mapLayer != null ? mapLayer.TriangleCount : 0;
            Check(layerTriangles >= pulsing * 12 && layerTriangles <= 200, $"mapa31: la capa dibuja lo que late ({layerTriangles} triángulos)");
            Check(stageHl != null && stageHl.Shown != null && pulsing > 0, $"mapa de la torre: late la etapa sugerida ({(stageHl != null ? stageHl.Shown?.ToString() : "sin MapStageHighlighter")}, {pulsing} marcadores)");
            // Paso 9 (D31): postes con flechas en el Nexo y en el Archivo.
            int posts = 0, words = 0;
            foreach (string post in new[] { "Signpost_Nexus", "Signpost_Archive" })
            {
                var postGo = GameObject.Find(post);
                if (postGo == null) continue;
                posts++;
                words += postGo.GetComponentsInChildren<TMPro.TextMeshPro>().Length;
            }
            Check(posts == 2 && words == 20, $"postes con flechas: {posts}/2 postes y {words}/20 palabras (dos caras por flecha; sin «Entrenamiento» en el Nexo, con «Tiendas» en el Archivo)");
            // Paso 11 (D27): faroles de atril y estandartes de campo encendidos segun lo leido.
            var beacons = Object.FindObjectsByType<SpellSimulator.Learning.ReadBeacon>(FindObjectsSortMode.None);
            int banners = 0, beaconsOk = 0;
            var discovery = SpellSimulator.Learning.Discovery.Instance;
            foreach (var beacon in beacons)
            {
                if (beacon.name.StartsWith("FieldBanner_")) banners++;
                beacon.Refresh(false);
                if (discovery != null && beacon.IsLit == discovery.State.HasRead(beacon.BookId)) beaconsOk++;
            }
            Check(banners == 4 && beacons.Length >= 14 && beaconsOk == beacons.Length,
                $"el mundo responde: {beacons.Length} faroles/estandartes ({banners}/4 estandartes), {beaconsOk} coinciden con lo leido");
            bool tabOpens = false, tabClosed = false;
            if (towerMap != null && mapCam != null && !SpellSimulator.Player.PlatformDetector.IsVR
                && towerMap.TryGetFocusFrame(out Vector3 mapCenter, out Vector3 mapNormal, out Vector2 mapSize))
            {
                Vector3 camBefore = mapCam.transform.position;
                // Se mide en el mismo frame: despues el jugador del smoke mueve la camara antes del LateUpdate de SurfaceFocus.
                SpellSimulator.Player.SurfaceFocus.ShowPanel(mapCam.transform, mapCenter, mapNormal, mapSize.x, mapSize.y);
                tabOpens = SpellSimulator.Player.SurfaceFocus.IsActive && SpellSimulator.Player.SurfaceFocus.IsPanel
                    && Vector3.Distance(mapCam.transform.position, mapCenter) > 0.5f && Vector3.Dot(mapCam.transform.forward, mapNormal) < -0.99f;
                if (!tabOpens)
                    Debug.Log($"[Smoke] mapa Tab: activo {SpellSimulator.Player.SurfaceFocus.IsActive}, panel {SpellSimulator.Player.SurfaceFocus.IsPanel}, " +
                              $"distancia {Vector3.Distance(mapCam.transform.position, mapCenter):F2}, dot {Vector3.Dot(mapCam.transform.forward, mapNormal):F3}, tam {mapSize}");
                SpellSimulator.Player.SurfaceFocus.Close();
                yield return null;
                tabClosed = !SpellSimulator.Player.SurfaceFocus.IsActive && (mapCam.transform.position - camBefore).sqrMagnitude < 1e-4f;
            }
            Check(tabOpens && tabClosed, $"mapa de la torre: Tab abre la vista completa de frente (abrio {tabOpens}, cerro {tabClosed})");
            // Entrenamiento viejo quitado (2026-12-06): nada de su zona; lo que solo se conseguia ahi esta en el bazar del Archivo
            // (tienda de runas, sellos XL y XXL en el puesto de sellos, taller con las plantillas, el cinturon y los caballetes).
            string leftovers = "";
            foreach (string n in new[] { "TestProps", "Dummy_A", "Dummy_B", "StampTable", "ToolTable_B", "Study_Notebook_A", "Candle_Field_A", "Bench_Field_A" })
                if (GameObject.Find(n) != null) leftovers += n + " ";
            var templatePaper = GameObject.Find("PaperCanvas");
            Vector2 workshop = SpellSimulator.World.Map.WorkshopLayout.Origin;
            bool paperAtWorkshop = templatePaper != null
                && Vector2.Distance(new Vector2(templatePaper.transform.position.x, templatePaper.transform.position.z), workshop) < 4f;
            var runeShop = GameObject.Find("Tienda de runas");
            int runeStocks = runeShop != null ? runeShop.GetComponentsInChildren<SpellSimulator.World.DisplayStock>(true).Length : 0;
            var looseMetal = GameObject.Find("ImpactMetal_M");
            bool runesNearShop = runeShop != null && looseMetal != null && Vector3.Distance(runeShop.transform.position, looseMetal.transform.position) < 8f;
            var stampShop = GameObject.Find("Puesto de sellos");
            int stampStocks = stampShop != null ? stampShop.GetComponentsInChildren<SpellSimulator.World.DisplayStock>(true).Length : 0;
            // Bazar sur (Docs/MAPA_TIENDAS_PLAN.md): los cinco puestos y el taller quedan al sur del Archivo, a 15-21 m del centro.
            string offSouth = "";
            Vector2 archive = SpellSimulator.World.Map.ValleyShape.ArchiveCenter;
            foreach (string n in new[] { "Tienda de plumas", "Almacen de lienzos", "Puesto de tintas", "Puesto de sellos", "Tienda de runas", "ToolTable" })
            {
                var shop = GameObject.Find(n);
                Vector2 d = shop != null ? new Vector2(shop.transform.position.x, shop.transform.position.z) - archive : Vector2.zero;
                if (shop == null || d.y > -8f || d.magnitude < 15f || d.magnitude > 21f) offSouth += n + " ";
            }
            // KI-199 (Tamara): el portico «TIENDAS» del camino sur se saco; tiene que NO estar.
            Check(offSouth.Length == 0 && GameObject.Find("BazaarGate") == null, $"bazar sur: puestos y taller al sur del Archivo (fuera: {offSouth}) y sin portico «Tiendas» (KI-199)");
            Check(leftovers.Length == 0 && paperAtWorkshop && runeStocks == 3 && runesNearShop && stampStocks == 5,
                $"zona de entrenamiento vieja quitada (sobras: {leftovers}), taller del bazar ({paperAtWorkshop}), tienda de runas ({runeStocks}/3, runas al lado {runesNearShop}) y sellos hasta XXL ({stampStocks}/5)");

            // mapa28 (Tamara: «en la tienda de PLUMAS desaparecieron todas las que habia»): cada hueco de los lapiceros tiene su pluma agarrable
            // (DisplayStock la clona de la plantilla al arrancar; si la plantilla falta o esta mal, el hueco queda vacio).
            {
                var mp28_penShop = GameObject.Find("Tienda de plumas");
                int mp28_slots = 0, mp28_filled = 0;
                string mp28_why = "";
                if (mp28_penShop != null)
                    foreach (var mp28_stock in mp28_penShop.GetComponentsInChildren<SpellSimulator.World.DisplayStock>(true))
                    {
                        if (mp28_stock.Slots == null) { mp28_why += mp28_stock.name + ": sin huecos "; continue; }
                        foreach (var mp28_slot in mp28_stock.Slots)
                        {
                            mp28_slots++;
                            if (mp28_slot != null && mp28_slot.GetComponentInChildren<PhysicalTool>(false) != null) mp28_filled++;
                        }
                    }
                Check(mp28_slots >= 15 && mp28_filled == mp28_slots, $"mapa28: la tienda de plumas tiene una pluma en cada hueco de los lapiceros ({mp28_filled}/{mp28_slots}; {mp28_why}sala {SpellSimulator.Net.NetSession.InRoom})");
            }

            // Controles: todos enlazados y uno (velocidad del viento) cambia su variable por su delegado set (rueda = un paso).
            // Incluye las paginas ocultas de la consola v5 (se enlazan en el primer frame, con todo activo).
            var bindings = Object.FindObjectsByType<LabControlBinding>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int bound = 0;
            LabControlBinding speedBinding = null;
            foreach (var binding in bindings)
            {
                if (binding.Bound) bound++;
                if (binding.Source == LabControlSource.Environment && binding.Variable == (int)LabVariableId.WindSpeed) speedBinding = binding;
            }
            Check(bindings.Length >= 21 && bound == bindings.Length, $"laboratorio v2: {bound}/{bindings.Length} controles enlazados");
            bool controlMoved = false;
            if (speedBinding != null && speedBinding.Bound)
            {
                float speedBefore = parameters.Get(LabVariableId.WindSpeed);
                LabControl control = speedBinding.Control;
                control.BeginManipulation(default);
                control.UpdateManipulation(new SpellSimulator.Interfaces.ManipulationInput(Vector2.zero, Vector3.zero, 0f, Vector3.zero,
                    Vector3.forward, Vector3.right, 1f, false));
                control.EndManipulation();
                controlMoved = parameters.Get(LabVariableId.WindSpeed) > speedBefore + 0.5f;
            }
            Check(controlMoved, "laboratorio v2: un LabControl (velocidad del viento) cambia su variable");
            // Laboratorio v7: ya no hay perillas (flechas ◀ ▶ por toque): el chequeo de la muñeca (KI-175) se borra en E6.

            // Viento visible: tras materializar, LabWindVisual sigue la zona (enfriamiento de 1 s por boton, tiempo de juego).
            var windVisual = Object.FindFirstObjectByType<LabWindVisual>();
            float windAt = Time.time;
            for (float end = Time.realtimeSinceStartup + 5f; Time.time - windAt < 1.2f && Time.realtimeSinceStartup < end;) yield return null;
            var visibleWind = spawner.Materialize(LabSpawnKind.Wind);
            int windFrame = Time.frameCount;
            while (Time.frameCount < windFrame + 3) yield return null;
            Check(windVisual != null && visibleWind != null && windVisual.HasZone, "laboratorio v2: LabWindVisual sigue la zona de viento materializada");
            spawner.ClearAll();

            // --- Registro: se cierra (escribe la perilla pendiente y libera el archivo) y se cuentan las filas.
            for (float end = Time.realtimeSinceStartup + LabSessionLog.KnobGroupSeconds + 0.3f; Time.realtimeSinceStartup < end;) yield return null;
            logGo.SetActive(false);
            string[] lines = File.Exists(LabLogPath) ? File.ReadAllLines(LabLogPath) : new string[0];
            int rows = Mathf.Max(0, lines.Length - 1);
            string all = string.Join("\n", lines);
            Check(rows >= 4 && all.Contains(LabSessionLog.EventKnob) && all.Contains(LabSessionLog.EventMaterialize) && all.Contains(LabSessionLog.EventReset),
                $"laboratorio: el registro CSV en Logs/ tiene {rows} filas (perilla, materializar y reinicio)");
            // Columna «evento» exacta (el encabezado tiene «spec_sello»).
            string sealCell = LabCsv.Separator + LabSessionLog.EventSeal + LabCsv.Separator;
            Check(all.Contains(sealCell), "laboratorio v2: el registro CSV tiene el evento «sello»");

            Object.Destroy(logGo);
            spawner.ClearAll();
            parameters.ResetAll();
            if (bench != null) bench.ResetSpec();

            // --- buddy-escalera: el Brushbuddy baja caminando la rampa de la torre hasta el jugador (no se queda trabado arriba).
            if (PlayerPrefs.GetInt(SpellSimulator.World.Companion.BrushbuddySpawner.PrefKey, 1) != 0)
            {
                IEnumerator buddyStairs = HarnessBuddyStairs.Run(Check);
                while (buddyStairs.MoveNext()) yield return buddyStairs.Current;
            }

            // --- Modo espectador (video de entrega): antes de la torre en VR, que deja al jugador en VR.
            IEnumerator spectator = HarnessSpectator.Run(Check);
            while (spectator.MoveNext()) yield return spectator.Current;

            // --- Trailer regrabable: un actor dibuja, lanza y se borra (Docs/TRAILER_PLAN.md).
            IEnumerator trailer = SpellSimulator.EditorTools.Trailer.HarnessTrailer.Run(Check);
            while (trailer.MoveNext()) yield return trailer.Current;

            // --- KI-168/KI-171: entrar a la torre con el rig de VR simulado. Ultimo: deja al jugador en VR hasta salir de Play.
            IEnumerator vrTower = HarnessVrTower.Run(Check);
            while (vrTower.MoveNext()) yield return vrTower.Current;

            // --- Trailer, parte 5: entrada de VR grabada sobre el rig simulado (necesita el rig de VR que deja la torre).
            IEnumerator trailerVr = SpellSimulator.EditorTools.Trailer.HarnessTrailer.RunVr(Check);
            while (trailerVr.MoveNext()) yield return trailerVr.Current;
        }

        /// <summary>Elemento que deberia dar un sigilo (su entrada del diccionario); None si no se puede saber.</summary>
        private static SpellSimulator.Compiler.ElementType ExpectedElement(SpellSimulator.Glyphs.GlyphDictionary glyphs, string sigilId)
        {
            if (glyphs == null || string.IsNullOrEmpty(sigilId)) return SpellSimulator.Compiler.ElementType.None;
            var entry = glyphs.Get(sigilId);
            return entry != null ? SpellSimulator.Compiler.SpellIR.ParseElement(entry.Element) : SpellSimulator.Compiler.ElementType.None;
        }

        /// <summary>
        /// Un punto sobre la cara este de la cascara de la torre (fisica-romper2: TowerShell, planta baja, a 3 m; el muro de adentro ya no se
        /// rompe). Sin cascara (mapa sin regenerar) devuelve cero y los chequeos de corte fallan avisando.
        /// </summary>
        internal static Vector3 TowerWallPoint()
        {
            var tower = GameObject.Find("Tower");
            if (tower == null || tower.transform.Find("TowerShell") == null) return Vector3.zero;
            return tower.transform.position + SpellSimulator.EditorTools.Map.TowerBuilder.Polar(SpellSimulator.EditorTools.Map.TowerBuilder.OuterRadius - 0.05f, 0f, 3f);
        }

        /// <summary>Un punto en la pared este de Struct_Cabin_1 (estructura con collider propio: para el corte repartido en frames).</summary>
        internal static Vector3 CabinWallPoint()
        {
            var cabin = GameObject.Find("Struct_Cabin_1");
            var breakable = cabin != null ? cabin.GetComponent<Breakable>() : null;
            if (breakable == null) return Vector3.zero;
            Bounds b = breakable.Bounds;
            return new Vector3(b.max.x - 0.1f, b.min.y + 1.2f, b.center.z);
        }

        private static SpellSimulator.Compiler.SignReading SmokeSign(string manifestation, float bearingDeg) => new SpellSimulator.Compiler.SignReading
        {
            Id = manifestation, Manifestation = manifestation,
            At = SpellSimulator.Core.GeometryUtils.VectorFromAngleDeg(bearingDeg) * 0.8f, Length = 1f,
            Facing = SpellSimulator.Core.GeometryUtils.VectorFromAngleDeg(bearingDeg + 180f), FacingTrust = 0.9f
        };
    }
}
