// archivo26: lámpara de la luz visible y con tiempo; «región» completa su tutorial.
import fs from 'fs';
const root = process.argv[2] + '/Assets/_Project/';
let file, s;
function open(p) { file = root + p; s = fs.readFileSync(file, 'utf8'); }
function save() { fs.writeFileSync(file, s); console.log('ok', file.slice(root.length)); }
function rep(a, b) { if (!s.includes(a)) throw new Error(file + ' no está: ' + a.slice(0, 100)); if (s.split(a).length > 2) throw new Error('repetido: ' + a.slice(0, 80)); s = s.replace(a, b); }

// ---------------------------------------------------------------- lámpara
open('Scripts/World/LightCatchLamp.cs');
const a = s.indexOf('    /// <summary>\n    /// Lampara que se prende');
const b = s.indexOf('    /// <summary>Clave de progreso de una lampara');
if (a < 0 || b < 0) throw new Error('no encuentro la clase de la lámpara');
s = s.slice(0, a) + String.raw`    /// <summary>
    /// Lampara que se prende con un hechizo de luz apuntado a ella (Archivo, rincon de las variantes; Docs/TUTORIALES_PLAN.md). No es una
    /// reaccion fisica: escucha <see cref="SpellCaster.SpellCompiled"/> y decide con <see cref="LightCatchRules"/>.
    /// archivo26 (Tamara 2026-12-09): queda prendida <see cref="LampGlowMath.LitSeconds"/> s (unos 2,5 min) y se apaga suave; otra luz la
    /// vuelve a prender desde cero. El foco prendido cuelga DEBAJO de la pantalla de la lampara de pie (antes quedaba adentro de la pantalla
    /// opaca y no se veia nada) y da una luz puntual chica, sin sombras, como la luz del cristal (CrystalLight). Haberla prendido una vez
    /// queda en el progreso (<see cref="Discovery.Mark"/>), pero ya no la deja prendida al cargar.
    /// </summary>
    public class LightCatchLamp : MonoBehaviour
    {
        [SerializeField, Tooltip("Lo que se ve prendido (pantalla emisiva); empieza apagado.")] private GameObject litVisual;
        [SerializeField, Tooltip("Lo que se ve apagado (opcional).")] private GameObject unlitVisual;

        private static readonly Color LightColor = new Color(1f, 0.86f, 0.58f);

        private SpellCaster caster;
        private Camera cam;
        private Light glow;
        private Vector3 bulbScale = Vector3.one;
        private bool placed, lit;
        private float litAt = -1f;

        public bool IsLit => lit;

        /// <summary>Marca del progreso de esta lampara (por nombre: la escena no guarda nada nuevo).</summary>
        public string ProgressKey => LampProgress.Key(name);

        public void Configure(GameObject lit, GameObject unlit)
        {
            litVisual = lit;
            unlitVisual = unlit;
        }

        private void Awake()
        {
            PlaceBulb();
            var go = new GameObject("LuzLampara");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * LampGlowMath.BulbDrop;
            glow = go.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = LightColor;
            glow.shadows = LightShadows.None;
            glow.range = LampGlowMath.Range(PlatformDetector.IsVR);
            glow.intensity = 0f;
            glow.enabled = false;
        }

        /// <summary>El foco del mapa (una caja de 0,2 m en la pantalla) se baja y se agranda un poco: asoma debajo de la pantalla.</summary>
        private void PlaceBulb()
        {
            if (placed || litVisual == null) return;
            placed = true;
            Transform bulb = litVisual.transform;
            bulb.localPosition += Vector3.up * LampGlowMath.BulbDrop;
            bulb.localScale *= LampGlowMath.BulbScale;
            bulbScale = bulb.localScale;
        }

        private void OnEnable()
        {
            caster = FindFirstObjectByType<SpellCaster>();
            if (caster != null) caster.SpellCompiled += OnCompiled;
            Reactions.MagicWorld.WorldReset += TurnOff;
            Show(0f);
        }

        private void OnDisable()
        {
            if (caster != null) caster.SpellCompiled -= OnCompiled;
            Reactions.MagicWorld.WorldReset -= TurnOff;
        }

        private void OnCompiled(SpellIR ir, DrawingCanvas canvas)
        {
            if (!LampGlowMath.Lights(ir) || canvas == null) return;
            if (cam == null) cam = Camera.main;
            Vector3 from = canvas.WorldCenter;
            Vector3 viewer = cam != null ? cam.transform.position : from - canvas.transform.forward;
            if (!LightCatchRules.Hits(from, canvas.EmissionNormal(viewer), transform.position)) return;
            litAt = Time.time;
            Show(1f);
            LampSound.Play(transform.position);   // audio21
            Discovery.Instance?.Mark(ProgressKey);
        }

        private void Update()
        {
            if (litAt < 0f) return;
            float level = LampGlowMath.Level(Time.time - litAt);
            if (level <= 0f) { TurnOff(); return; }
            Show(level);
        }

        private void TurnOff()
        {
            litAt = -1f;
            Show(0f);
        }

        /// <summary>0 = apagada, 1 = prendida; en el medio, el foco se achica y la luz baja (el apagado suave).</summary>
        private void Show(float level)
        {
            lit = level > 0f;
            if (litVisual != null)
            {
                litVisual.SetActive(lit);
                if (lit) litVisual.transform.localScale = bulbScale * Mathf.Lerp(0.35f, 1f, level);
            }
            if (unlitVisual != null) unlitVisual.SetActive(!lit);
            if (glow != null)
            {
                glow.enabled = lit;
                glow.intensity = LampGlowMath.Intensity * level;
            }
        }
    }

    /// <summary>
    /// archivo26: cuanto dura prendida la lampara de la luz y como se apaga, que hechizo la prende y donde va el foco (logica pura, test
    /// LampGlowMathTests).
    /// </summary>
    public static class LampGlowMath
    {
        /// <summary>Segundos prendida a pleno (Tamara: «2 o 3 minutos»).</summary>
        public const float LitSeconds = 150f;
        /// <summary>Segundos del apagado suave al final.</summary>
        public const float FadeSeconds = 4f;
        /// <summary>Cuanto baja el foco (m, local a la lampara): la pantalla de la lampara de pie empieza 9 cm abajo del centro del foco.</summary>
        public const float BulbDrop = -0.2f;
        /// <summary>Escala del foco (la caja del mapa mide 0,2 m).</summary>
        public const float BulbScale = 1.1f;
        /// <summary>Intensidad de la luz puntual a pleno.</summary>
        public const float Intensity = 1.6f;

        /// <summary>Alcance (m) de la luz: mas corto en VR (presupuesto de Quest, como CrystalGlowMath).</summary>
        public static float Range(bool vr) => vr ? 1.8f : 3.2f;

        /// <summary>Brillo 0..1 a <paramref name="sinceLit"/> segundos de prenderse: 1 durante <see cref="LitSeconds"/>, despues baja suave a 0.</summary>
        public static float Level(float sinceLit)
        {
            if (sinceLit < 0f) return 0f;
            if (sinceLit <= LitSeconds) return 1f;
            float k = 1f - Mathf.Clamp01((sinceLit - LitSeconds) / FadeSeconds);
            return k * k * (3f - 2f * k);
        }

        /// <summary>El hechizo que la prende: de luz, valido y que salio (anillo cerrado).</summary>
        public static bool Lights(in SpellIR ir) => ir.valid && ir.active && ir.element == ElementType.Light;
    }

` + s.slice(b);
s = s.replace('using SpellSimulator.Learning;\n', 'using SpellSimulator.Learning;\nusing SpellSimulator.Player;\n');
save();

// ---------------------------------------------------------------- región: el signo se manifiesta como «directed»
open('Scripts/World/TutorialSealMatch.cs');
rep(String.raw`            if (!ir.valid || string.IsNullOrEmpty(sigil) || ir.sigilId != sigil) return false;
            bool any = false, found = false;`, String.raw`            if (!ir.valid || string.IsNullOrEmpty(sigil) || ir.sigilId != sigil) return false;
            string wanted = ManifestationOf(signId);
            bool any = false, found = false;`);
rep(String.raw`                    if (m.Id == signId) found = true;`, String.raw`                    if (m.Id == wanted) found = true;`);
rep(String.raw`            return string.IsNullOrEmpty(signId) ? !any : found;
        }`, String.raw`            return string.IsNullOrEmpty(signId) ? !any : found;
        }

        /// <summary>
        /// archivo26: la manifestacion que deja un signo en el hechizo. Casi siempre es el mismo id, pero «region» se manifiesta como
        /// «directed» (Data/Dictionary/signs/07-region.json): por eso el tutorial del Archivo con region nunca se daba por hecho. El test
        /// TutorialChallengesTests compara esta tabla con el diccionario.
        /// </summary>
        public static string ManifestationOf(string signId) => signId == "region" ? Manifestations.Directed : signId;`);
save();

// ---------------------------------------------------------------- tests
open('Tests/EditMode/TutorialChallengesTests.cs');
rep(String.raw`            var invalid = Ir("earth", "column"); invalid.valid = false;
            Assert.IsFalse(TutorialSealMatch.Matches(invalid, "earth", "column"), "invalido");
        }`, String.raw`            var invalid = Ir("earth", "column"); invalid.valid = false;
            Assert.IsFalse(TutorialSealMatch.Matches(invalid, "earth", "column"), "invalido");
            // archivo26: «region» deja la manifestacion «directed» (antes archive.region no se daba nunca por hecho).
            Assert.IsTrue(TutorialSealMatch.Matches(Ir("earth", Manifestations.Directed), "earth", "region"), "region = directed");
            Assert.IsFalse(TutorialSealMatch.Matches(Ir("earth", "crush"), "earth", "region"), "crush no es region");
        }

        /// <summary>archivo26: cada signo que pide un ejercicio se reconoce por la manifestacion que le da el diccionario.</summary>
        [Test]
        public void SelloPedido_SignoSeReconocePorSuManifestacionDelDiccionario()
        {
            string dir = Path.Combine(Application.dataPath, "_Project/Data/Dictionary/signs");
            var manifestation = new Dictionary<string, string>();
            foreach (string f in Directory.GetFiles(dir, "*.json"))
            {
                string json = File.ReadAllText(f);
                var id = System.Text.RegularExpressions.Regex.Match(json, "\"id\"\\s*:\\s*\"([^\"]+)\"");
                var man = System.Text.RegularExpressions.Regex.Match(json, "\"manifestation\"\\s*:\\s*\"([^\"]+)\"");
                if (id.Success) manifestation[id.Groups[1].Value] = man.Success ? man.Groups[1].Value : id.Groups[1].Value;
            }
            foreach (var c in TutorialChallenges.All)
            {
                if (string.IsNullOrEmpty(c.SignId)) continue;
                Assert.IsTrue(manifestation.ContainsKey(c.SignId), c.Id + ": el signo " + c.SignId + " no esta en el diccionario");
                Assert.AreEqual(manifestation[c.SignId], TutorialSealMatch.ManifestationOf(c.SignId), c.Id + ": manifestacion de " + c.SignId);
            }
        }

        /// <summary>archivo26: los tutoriales del Archivo ofrecidos piden sellos que existen y un objetivo que se puede cumplir.</summary>
        [Test]
        public void Archivo_CadaTutorialOfrecidoTieneSelloYObjetivo()
        {
            var ids = new List<string>();
            foreach (var c in TutorialChallenges.All)
            {
                if (c.Site != TutorialChallenges.ArchiveSite || !c.Offered) continue;
                ids.Add(c.Id);
                Assert.IsFalse(string.IsNullOrEmpty(c.Sigil), c.Id);
                Assert.IsTrue(c.Guided, c.Id + ": el Archivo lleva la plantilla dibujada");
                if (c.Goal == ChallengeGoal.LampLit)
                {
                    Vector3 from = c.CanvasAt, to = c.AimPoint;
                    Assert.IsTrue(LightCatchRules.Hits(from, c.Aim, to), c.Id + ": el papel apunta a la lampara");
                }
                if (c.Goal == ChallengeGoal.TargetsMoved || c.Goal == ChallengeGoal.TargetsLifted || c.Goal == ChallengeGoal.WallBroken)
                    Assert.Greater(c.Targets.Length, 0, c.Id + ": necesita blancos");
            }
            CollectionAssert.AreEquivalent(new[] { "archive.light", "archive.levitate", "archive.disperse", "archive.spike", "archive.crush", "archive.region" }, ids);
        }`);
save();

open('Tests/EditMode/LampProgressTests.cs');
rep(String.raw`    /// <summary>La lampara de la luz del Archivo queda prendida para siempre: marca en el progreso (pedido de Tamara, 2026-12-07).</summary>`,
String.raw`    /// <summary>
    /// La lampara de la luz del Archivo deja una marca en el progreso (pedido de Tamara, 2026-12-07). archivo26: ya no queda prendida para
    /// siempre; dura <see cref="LampGlowMath.LitSeconds"/> s y se apaga suave (LampGlowMath, abajo).
    /// </summary>`);
s = s.replace(/\n\}\s*$/, String.raw`

    /// <summary>archivo26 (Tamara 2026-12-09): la lampara de la luz queda prendida 2 a 3 minutos y se apaga suave.</summary>
    public class LampGlowMathTests
    {
        [Test]
        public void Prendida_DosMinutosYMedioYApagadoSuave()
        {
            Assert.AreEqual(0f, LampGlowMath.Level(-1f), "sin prender");
            Assert.AreEqual(1f, LampGlowMath.Level(0f));
            Assert.AreEqual(1f, LampGlowMath.Level(LampGlowMath.LitSeconds));
            Assert.That(LampGlowMath.LitSeconds, Is.InRange(120f, 180f), "«2 o 3 minutos»");
            float mid = LampGlowMath.Level(LampGlowMath.LitSeconds + LampGlowMath.FadeSeconds * 0.5f);
            Assert.That(mid, Is.InRange(0.2f, 0.8f), "a mitad del apagado");
            Assert.Greater(LampGlowMath.Level(LampGlowMath.LitSeconds + 1f), LampGlowMath.Level(LampGlowMath.LitSeconds + 2f), "baja de a poco");
            Assert.AreEqual(0f, LampGlowMath.Level(LampGlowMath.LitSeconds + LampGlowMath.FadeSeconds + 0.01f));
        }

        [Test]
        public void LaPrende_SoloLuzValidaQueSalio()
        {
            var ir = new SpellSimulator.Compiler.SpellIR { valid = true, active = true, element = SpellSimulator.Compiler.ElementType.Light };
            Assert.IsTrue(LampGlowMath.Lights(ir));
            ir.active = false;
            Assert.IsFalse(LampGlowMath.Lights(ir), "anillo abierto: no sale");
            ir.active = true; ir.element = SpellSimulator.Compiler.ElementType.Fire;
            Assert.IsFalse(LampGlowMath.Lights(ir), "fuego");
        }

        [Test]
        public void Foco_AsomaDebajoDeLaPantalla()
        {
            // La pantalla de la lampara de pie del Archivo empieza 6 a 9 cm debajo del punto de la lampara (1,30 contra 1,36 del catalogo y 1,39 en la escena)
            // y el foco del mapa es una caja de 0,2 m: con la bajada, su borde de arriba queda debajo del borde de la pantalla.
            float top = LampGlowMath.BulbDrop + 0.1f * LampGlowMath.BulbScale;
            Assert.LessOrEqual(top, -0.06f + 0.01f);
            Assert.Less(LampGlowMath.Range(true), LampGlowMath.Range(false), "en VR, menos alcance");
        }
    }
}
`);
save();
