using System;
using System.Text;
using TMPro;
using UnityEngine;
using SpellSimulator.Audio;
using SpellSimulator.Casting;
using SpellSimulator.Compiler;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Textos del banco (Laboratorio v4, puntos 5, 8 y 10; v5, punto A.4):
    /// - pantalla «Vas a lanzar» sobre el atril (se ve siempre): el hechizo grande y debajo 4 datos
    ///   (<see cref="LabSealSummary.ScreenRows"/>) con el rotulo en el color de su grupo (<see cref="LabSealSummary.BuildRow"/>),
    ///   rearmada solo cuando cambia una variable o el dibujo del atril;
    /// - datos de reconocimiento SOLO CON LENTES (los oculta/muestra <see cref="LabLensGate"/>, aca solo se escribe el texto):
    ///   lectura del atril de dibujo (trazos y si el anillo esta cerrado). La banda de resultado se fue (B8): no la armaba nadie y
    ///   el resultado ya lo dice la etiqueta del papel (LabGazeTagPresenter);
    /// - flecha emisiva que acompaña al papel del campo hacia donde sale el hechizo.
    /// Sin allocations por frame: textos solo al cambiar, pose de la flecha a <see cref="PollHz"/>.
    /// </summary>
    public class LabBenchDisplay : MonoBehaviour
    {
        /// <summary>Veces por segundo que se mira la pose del papel (el banco la cambia como mucho a 10 Hz).</summary>
        public const float PollHz = 10f;
        /// <summary>Sonido al recibir un resultado (cue de la biblioteca de audio; si no existe, no suena).</summary>
        private const string ResultCue = "ui_select";


        [Header("Dependencias")]
        [SerializeField, Tooltip("Banco de sellos (vacio = LabSealBench.Current).")]
        private LabSealBench bench;

        [Header("Pantalla «Vas a lanzar»")]
        [SerializeField, Tooltip("Nombre del hechizo, grande (fila RowRecipe).")]
        private TMP_Text spellText;
        [SerializeField, Tooltip("Una fila por dato de LabSealSummary.ScreenRows, de arriba hacia abajo.")]
        private TMP_Text[] rowTexts;

        [Header("Solo con lentes")]
        [SerializeField, Tooltip("Lectura del atril de dibujo (trazos, anillo).")]
        private TMP_Text padInfoText;
        [SerializeField, Tooltip("Lanzador (para saber si el anillo del dibujo cierra). Vacio = el de la escena.")]
        private SpellCaster caster;

        [Header("Flecha del papel")]
        [SerializeField, Tooltip("Flecha emisiva que acompaña al papel (+Z = punta).")]
        private Transform paperArrow;
        [SerializeField, Tooltip("Distancia (m) del centro del papel al comienzo de la flecha.")]
        private float paperArrowOffset = 0.05f;

        private readonly StringBuilder sb = new StringBuilder(256);
        private readonly StringBuilder row = new StringBuilder(96);
        private Func<string, string> nameOf;
        private bool subscribed;
        private LabSketchPad subscribedPad;
        private bool summaryDirty = true, padDirty = true;
        private float nextPoll;
        private Vector3 shownEmission, shownPaperPosition;
        private string[] rowPrefixes;

        private void Awake()
        {
            nameOf = NameOf;
            // Rotulo de cada fila de la pantalla en el color oscuro de su grupo (se arma una vez).
            int[] screen = LabSealSummary.ScreenRows;
            rowPrefixes = new string[screen.Length];
            for (int i = 0; i < rowPrefixes.Length; i++)
                rowPrefixes[i] = "<b><color=#" + ColorUtility.ToHtmlStringRGB(LabPalette.Dark(LabPalette.Group(LabSealSummary.RowGroup(screen[i])))) + ">"
                                 + LabSealSummary.RowLabel(screen[i]) + "</color></b>   ";
        }

        private void OnEnable() => Subscribe();

        private void Start()
        {
            Subscribe();
            if (caster == null) caster = FindFirstObjectByType<SpellCaster>();
            summaryDirty = padDirty = true;
        }

        private void OnDisable() => Unsubscribe();

        private void OnDestroy() => Unsubscribe();

        private void Update()
        {
            if (bench == null) return;
            if (summaryDirty) RefreshSummary();
            if (padDirty) RefreshPad();
            if (Time.unscaledTime < nextPoll) return;
            nextPoll = Time.unscaledTime + 1f / PollHz;
            RefreshArrow();
        }

        // ---------------------------------------------------------------- eventos

        private void Subscribe()
        {
            if (subscribed) return;
            if (bench == null) bench = LabSealBench.Current;
            if (bench == null) return;
            bench.VarChanged += OnVarChanged;
            bench.Launched += OnLaunched;
            subscribedPad = bench.SketchPad;
            if (subscribedPad != null) subscribedPad.Changed += OnPadChanged;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed || bench == null) return;
            bench.VarChanged -= OnVarChanged;
            bench.Launched -= OnLaunched;
            if (subscribedPad != null) subscribedPad.Changed -= OnPadChanged;
            subscribedPad = null;
            subscribed = false;
        }

        private void OnVarChanged(LabSealVarId id, float previous, float next)
        {
            summaryDirty = true;
            nextPoll = 0f;
        }

        private void OnPadChanged()
        {
            summaryDirty = true;
            padDirty = true;
        }

        private void OnLaunched(SpellIR spell)
        {
            AudioDirector director = AudioDirector.Instance;
            if (director != null) director.Play(ResultCue, transform.position, 0.8f);
        }

        // ---------------------------------------------------------------- cartel

        private void RefreshSummary()
        {
            summaryDirty = false;
            LabSealSpec spec = bench.Spec;
            bool drawing = bench.UsesDrawing;
            if (spellText != null)
            {
                // Con dibujo a mano el hechizo lo decide el dibujo: el nombre de la receta no aplica.
                if (drawing) spellText.SetText("Tu dibujo del atril");
                else
                {
                    LabSealSummary.BuildRow(spec, LabSealSummary.RowRecipe, row, nameOf, false);
                    spellText.SetText(row);
                }
                SpellSimulator.World.WorldTextFit.Fit(spellText);
            }
            if (rowTexts == null) return;
            int[] screen = LabSealSummary.ScreenRows;
            for (int i = 0; i < rowTexts.Length && i < screen.Length; i++)
            {
                if (rowTexts[i] == null) continue;
                LabSealSummary.BuildRow(spec, screen[i], row, nameOf, drawing);
                // Con dibujo a mano los controles no describen lo que se lanza: sigilo y signos los decide el dibujo, la tinta la lapicera.
                if (drawing && screen[i] != LabSealSummary.RowSource)
                {
                    row.Clear();
                    row.Append(screen[i] == LabSealSummary.RowInk ? "la de tu lapicera" : "los de tu dibujo");
                }
                sb.Clear();
                sb.Append(rowPrefixes[i]).Append(row);
                rowTexts[i].SetText(sb);
                SpellSimulator.World.WorldTextFit.Fit(rowTexts[i]);
            }
        }

        // ---------------------------------------------------------------- solo con lentes

        private void RefreshPad()
        {
            padDirty = false;
            if (padInfoText == null) return;
            LabSketchPad pad = bench.SketchPad;
            sb.Clear();
            if (pad == null || !pad.HasDrawing) sb.Append("Atril vacío · LANZAR usa los controles");
            else
            {
                int strokes = pad.Canvas.Session.Strokes.Count;
                bool closed = caster != null && caster.IsRingClosed(pad.Canvas.Session, pad.Canvas.WorldSize);
                sb.Append(strokes).Append(strokes == 1 ? " trazo" : " trazos").Append(" · anillo ").Append(closed ? "cerrado" : "abierto");
            }
            padInfoText.SetText(sb);
            SpellSimulator.World.WorldTextFit.Fit(padInfoText);
        }

        /// <summary>Nombre visible de una receta, un sigilo o un signo (solo al rearmar el cartel, no por frame).</summary>
        private string NameOf(string id)
        {
            var recipes = bench.RecipeIds;
            for (int i = 0; i < recipes.Count; i++)
                if (recipes[i] == id) return bench.FormatVar(LabSealVarId.BaseRecipe, i);
            return bench.GlyphDisplayName(id);
        }

        // ---------------------------------------------------------------- flecha

        private void RefreshArrow()
        {
            if (paperArrow == null) return;
            Transform paper = bench.PaperTransform;
            if (paper == null) return;
            Vector3 emission = bench.PaperEmissionWorld;
            Vector3 at = bench.Canvas.WorldCenter + emission * paperArrowOffset;
            if (emission == shownEmission && at == shownPaperPosition) return;
            paperArrow.SetPositionAndRotation(at, Look(emission));
            shownEmission = emission;
            shownPaperPosition = at;
        }

        private static Quaternion Look(Vector3 direction)
        {
            if (direction.sqrMagnitude < 1e-6f) return Quaternion.identity;
            Vector3 up = Mathf.Abs(Vector3.Dot(direction.normalized, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up;
            return Quaternion.LookRotation(direction, up);
        }
    }
}
