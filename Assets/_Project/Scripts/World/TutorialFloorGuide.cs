using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Compiler;
using SpellSimulator.Core;
using SpellSimulator.Interfaces;
using SpellSimulator.Learning;
using SpellSimulator.Player;
using SpellSimulator.World.Map;
using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// pisos22 (Tamara, 2026-12-09): guia de los pisos 1 (dibujo) y 2 (agarrar) de la torre; el piso 2 usa solo los faroles (sin cuerdas,
    /// avisos ni puerta) y su estacion 1 se cumple al agarrar algo. Las estaciones van en orden y cada una abre la siguiente:
    /// <list type="bullet">
    /// <item>la cuerda baja que va despues de cada estacion cae al terminarla (se puede saltar);</item>
    /// <item>la estacion que sigue tiene su farol prendido, las hechas lo dejan prendido (pisos24) y las que faltan quedan en sombra;</item>
    /// <item>si el jugador llega a una estacion con otra anterior sin hacer, sobre esa estacion aparece «Te salteaste el paso N» y el farol de
    /// la que falta late;</item>
    /// <item>la estacion del libro se cumple al leerlo y la ultima al lanzar un hechizo desde su atril; la piedra que sale abre la puerta de la
    /// bajada a golpes (pisos24, <see cref="StoneDoor"/>: fisica pura, la guia no la abre).</item>
    /// </list>
    /// Fuera del tutorial (salteado o terminado) no hay cuerdas ni faroles y la puerta queda destrabada y abierta. Reglas en <see cref="FloorGuideRules"/>.
    /// Sin allocations por cuadro.
    /// </summary>
    public class TutorialFloorGuide : MonoBehaviour
    {
        private const float CheckPeriod = 0.2f;

        [SerializeField, Tooltip("Ejercicios de las estaciones, en el orden del recorrido.")] private TutorialExercise[] steps = new TutorialExercise[0];
        [SerializeField, Tooltip("Donde se para quien usa cada estacion (mundo, XZ).")] private Vector2[] stands = new Vector2[0];
        [SerializeField, Tooltip("Farol (luz) de cada estacion: la que sigue y las hechas estan prendidas.")] private Light[] guides = new Light[0];
        [SerializeField, Tooltip("Cuerda que va despues de cada estacion (cae al terminarla).")] private GameObject[] ropes = new GameObject[0];
        [SerializeField, Tooltip("Cuerdas fijas que cierran los atajos (solo durante el tutorial).")] private GameObject[] shortcutRopes = new GameObject[0];
        [SerializeField, Tooltip("Cartel de aviso de cada estacion («Te salteaste el paso N»), apagado.")] private GameObject[] skipSigns = new GameObject[0];
        [SerializeField, Tooltip("Puerta de la bajada (pisos24): la destraba el golpe de la piedra; fuera del tutorial queda abierta.")] private StoneDoor door;
        [SerializeField, Tooltip("Lienzo del atril final: un hechizo lanzado desde el cumple la ultima estacion.")] private DrawingCanvas finalCanvas;
        [SerializeField, Tooltip("Libro que cumple la estacion del libro al leerlo, y su indice.")] private string bookId = "basics";
        [SerializeField] private int bookStep = 1;
        [SerializeField, Tooltip("Objetos que cumplen la estacion de agarrar al tenerlos en la mano (piso 2), y su indice (-1: no hay).")] private Transform[] grabTargets = new Transform[0];
        [SerializeField] private int grabStep = -1;

        private bool[] done = new bool[0];
        private string[] skipTexts = new string[0];
        private TMPro.TextMeshPro[] skipLabels = new TMPro.TextMeshPro[0];
        private float[] baseIntensity = new float[0];
        private SpellCaster caster;
        private float checkTimer;
        private int next = -1, shownAt = -1, missing = -1;
        private bool active;

        /// <summary>Estacion que sigue (la primera sin hacer); la cantidad de estaciones si estan todas.</summary>
        public int Next => next;
        /// <summary>Estacion donde se muestra el aviso de salteo (-1 si ninguna) y estacion que falta.</summary>
        public int SkipShownAt => shownAt;
        public int Missing => missing;
        public int StepCount => steps.Length;
        /// <summary>Puerta de la bajada (piso 1, pisos24); null en el piso 2.</summary>
        public StoneDoor Door => door;

        /// <summary>Carteles de aviso que existen y estan apagados (para el smoke).</summary>
        public int HiddenSkipSigns
        {
            get
            {
                int n = 0;
                for (int i = 0; i < skipSigns.Length; i++) if (skipSigns[i] != null && !skipSigns[i].activeSelf) n++;
                return n;
            }
        }

        /// <summary>¿Esta puesta la cuerda que va despues de la estacion i?</summary>
        public bool RopeUp(int i) => i >= 0 && i < ropes.Length && ropes[i] != null && ropes[i].activeSelf && (i >= dropTime.Length || dropTime[i] < 0f);
        /// <summary>¿Esta prendido el farol de la estacion i?</summary>
        public bool GuideOn(int i) => i >= 0 && i < guides.Length && guides[i] != null && guides[i].enabled;

        /// <summary>Lo llama el generador del mapa (MapTutorial).</summary>
        public void Configure(TutorialExercise[] stepList, Vector2[] standPoints, Light[] guideLights, GameObject[] ropeList, GameObject[] shortcuts,
            GameObject[] skipList, StoneDoor stoneDoor, DrawingCanvas lastCanvas, string book, int bookIndex)
        {
            steps = stepList;
            stands = standPoints;
            guides = guideLights;
            ropes = ropeList;
            shortcutRopes = shortcuts;
            skipSigns = skipList;
            door = stoneDoor;
            finalCanvas = lastCanvas;
            bookId = book;
            bookStep = bookIndex;
        }

        /// <summary>Piso 2: la estacion <paramref name="step"/> se cumple al agarrar cualquiera de <paramref name="targets"/>.</summary>
        public void ConfigureGrab(Transform[] targets, int step)
        {
            grabTargets = targets;
            grabStep = step;
        }

        private void Awake()
        {
            done = new bool[steps.Length];
            skipTexts = new string[steps.Length];
            for (int i = 0; i < skipTexts.Length; i++) skipTexts[i] = $"Te salteaste el paso {i + 1}\nVolvé a la estación que brilla";
            skipLabels = new TMPro.TextMeshPro[skipSigns.Length];
            for (int i = 0; i < skipSigns.Length; i++)
                if (skipSigns[i] != null) skipLabels[i] = skipSigns[i].GetComponentInChildren<TMPro.TextMeshPro>(true);
            baseIntensity = new float[guides.Length];
            for (int i = 0; i < guides.Length; i++) if (guides[i] != null) baseIntensity[i] = guides[i].intensity;
        }

        private void OnEnable()
        {
            caster = FindFirstObjectByType<SpellCaster>();
            if (caster != null) caster.SpellCompiled += OnCompiled;
        }

        private void OnDisable()
        {
            if (caster != null) caster.SpellCompiled -= OnCompiled;
            caster = null;
        }

        private void OnCompiled(SpellIR spell, DrawingCanvas canvas)
        {
            if (finalCanvas == null || canvas != finalCanvas || steps.Length == 0) return;
            var last = steps[steps.Length - 1];
            if (last != null && !last.Done)
            {
                last.Complete();
                Debug.Log("[Tutorial] primer hechizo lanzado en el atril final: ahora la piedra abre la puerta", this);
            }
            checkTimer = CheckPeriod;   // faroles y cuerdas en el proximo cuadro
        }

        private void Update()
        {
            if (dropping > 0) TickDrops(Time.deltaTime);
            checkTimer += Time.deltaTime;
            if (checkTimer >= CheckPeriod)
            {
                checkTimer = 0f;
                Refresh();
            }
            // El farol de la estacion que falta late mientras se muestra el aviso.
            if (missing >= 0 && missing < guides.Length && guides[missing] != null)
                guides[missing].intensity = baseIntensity[missing] * FloorGuideRules.Pulse(Time.time);
        }

        /// <summary>Recalcula cuerdas, faroles, aviso y puerta (lo usa tambien el smoke para no esperar).</summary>
        public void Refresh()
        {
            var tutorial = TowerTutorial.Instance;
            active = tutorial != null && tutorial.IsActive;
            for (int i = 0; i < steps.Length; i++) done[i] = steps[i] == null || steps[i].Done;

            if (active && bookStep >= 0 && bookStep < steps.Length && !done[bookStep] && steps[bookStep] != null)
            {
                var discovery = Discovery.Instance;
                if (discovery != null && discovery.State != null && discovery.State.HasRead(bookId))
                {
                    steps[bookStep].Complete();
                    done[bookStep] = true;
                }
            }

            if (active && grabStep >= 0 && grabStep < steps.Length && !done[grabStep] && steps[grabStep] != null)
                for (int i = 0; i < grabTargets.Length; i++)
                    if (PlayerHeld.IsHeld(grabTargets[i]))
                    {
                        steps[grabStep].Complete();
                        done[grabStep] = true;
                        break;
                    }

            // pisos24: la puerta la destraba solo el golpe de la piedra (StoneDoor); fuera del tutorial queda destrabada y abierta.
            // mpbarrido25: en red la puerta de piedra queda abierta (no se sincroniza: el golpe de la piedra en el cliente, cinemática, no la
            // destrababa y el cliente quedaba encerrado en el piso de dibujo).
            if (door != null && door.Latched && (!active || Net.NetSession.InRoom)) door.ReleaseOpen();

            next = active ? FloorGuideRules.Next(done) : steps.Length;
            EnsureRopeState();
            for (int i = 0; i < ropes.Length; i++) SetRope(i, active && !FloorGuideRules.RopeOpen(i, done), active);
            for (int i = 0; i < shortcutRopes.Length; i++) SetActive(shortcutRopes[i], active);

            int at = active ? FloorGuideRules.Nearest(PlayerXZ(), stands) : -1;
            int skipped = FloorGuideRules.Skipped(at, done);
            int prevMissing = missing;
            missing = active ? skipped : -1;
            if (prevMissing >= 0 && prevMissing != missing && prevMissing < guides.Length && guides[prevMissing] != null)
                guides[prevMissing].intensity = baseIntensity[prevMissing];
            shownAt = missing >= 0 ? at : -1;
            for (int i = 0; i < skipSigns.Length; i++)
            {
                bool show = i == shownAt;
                if (show && skipLabels[i] != null && missing < skipTexts.Length && !ReferenceEquals(skipLabels[i].text, skipTexts[missing]))
                    skipLabels[i].text = skipTexts[missing];
                SetActive(skipSigns[i], show);
            }
            for (int i = 0; i < guides.Length; i++)
            {
                if (guides[i] == null) continue;
                bool lit = active && FloorGuideRules.GuideLit(i, done);
                if (guides[i].enabled != lit) guides[i].enabled = lit;
            }
        }

        private Vector2 PlayerXZ()
        {
            IPlayerContext local = PlayerRegistry.Local;
            if (local == null || local.Root == null) return new Vector2(1e6f, 1e6f);
            Vector3 p = local.Root.position;
            return new Vector2(p.x, p.z);
        }

        // torre24 (Tamara: las sogas desaparecian de golpe): al cumplirse la estacion la soga se hunde en el piso (postes incluidos, como si se
        // recogiera) en DropSeconds, sin collider desde el primer cuadro. Fuera del tutorial (salteado/terminado) se apagan de una.
        private const float DropSeconds = 0.8f, DropDepth = 1.4f;
        private float[] dropTime = new float[0];          // < 0: sin animacion
        private Vector3[] ropeHome = new Vector3[0];
        private Collider[][] ropeColliders = new Collider[0][];
        private int dropping;

        private void EnsureRopeState()
        {
            if (dropTime.Length == ropes.Length) return;
            dropTime = new float[ropes.Length];
            ropeHome = new Vector3[ropes.Length];
            ropeColliders = new Collider[ropes.Length][];
            for (int i = 0; i < ropes.Length; i++)
            {
                dropTime[i] = -1f;
                if (ropes[i] == null) continue;
                ropeHome[i] = ropes[i].transform.position;
                ropeColliders[i] = ropes[i].GetComponentsInChildren<Collider>(true);
            }
            dropping = 0;
        }

        private void SetRope(int i, bool want, bool tutorialActive)
        {
            var rope = ropes[i];
            if (rope == null) return;
            if (want)
            {
                if (dropTime[i] >= 0f) { dropTime[i] = -1f; dropping--; }
                rope.transform.position = ropeHome[i];
                SetColliders(i, true);
                SetActive(rope, true);
                return;
            }
            if (!rope.activeSelf || dropTime[i] >= 0f) return;
            if (!tutorialActive || !Application.isPlaying) { SetActive(rope, false); return; }
            dropTime[i] = 0f;
            dropping++;
            SetColliders(i, false);
        }

        private void SetColliders(int i, bool on)
        {
            var list = ropeColliders[i];
            if (list == null) return;
            for (int k = 0; k < list.Length; k++) if (list[k] != null) list[k].enabled = on;
        }

        private void TickDrops(float dt)
        {
            for (int i = 0; i < dropTime.Length; i++)
            {
                if (dropTime[i] < 0f || ropes[i] == null) continue;
                dropTime[i] += dt;
                float t = Mathf.Clamp01(dropTime[i] / DropSeconds);
                ropes[i].transform.position = ropeHome[i] + Vector3.down * (DropDepth * t * t);
                if (t < 1f) continue;
                dropTime[i] = -1f;
                dropping--;
                ropes[i].SetActive(false);
                ropes[i].transform.position = ropeHome[i];
            }
        }

        private static void SetActive(GameObject go, bool on)
        {
            if (go != null && go.activeSelf != on) go.SetActive(on);
        }
    }
}
