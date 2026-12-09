using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Core;
using SpellSimulator.Interfaces;
using SpellSimulator.World;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Mini tutorial de BORRAR (piso 1 de la torre): el papel del pedestal ya trae un dibujo (un glifo) con dos rayas de mas en las
    /// esquinas. Cuando las dos rayas desaparecen (goma, o deshacer: son los ultimos trazos del papel) y el dibujo sigue ahi, completa
    /// el <see cref="TutorialExercise"/> de la estacion (farolito de «hecho»). Si el papel queda vacio (trapo, reinicio del mundo) o se
    /// borra tambien el dibujo, lo vuelve a armar; al rearmarse el tutorial, tambien. El sello nunca se lanza.
    /// </summary>
    [RequireComponent(typeof(DrawingCanvas))]
    public class TutorialEraseStation : MonoBehaviour, ISealGate
    {
        [SerializeField, Tooltip("Ejercicio (farolito) que se completa al borrar las rayas de mas.")] private TutorialExercise exercise;
        [SerializeField, Tooltip("Glifo del diccionario (o «ring») que se deja dibujado y NO hay que borrar.")] private string glyphId = "earth";
        [SerializeField, Range(0.2f, 0.7f), Tooltip("Lado del glifo, como fraccion del papel.")] private float glyphSize = 0.5f;

        /// <summary>
        /// Rayas de mas, en el cuadrado unidad del papel: en dos esquinas opuestas, lejos del glifo (que ocupa el centro, de 0,25 a 0,75 con el
        /// tamaño por defecto) para que la goma (radio 2,5 cm, unos 0,05 del papel de 0,5 m) las saque sin tocar el dibujo.
        /// </summary>
        public static readonly Vector2[][] ExtraStrokes =
        {
            new[] { new Vector2(0.05f, 0.07f), new Vector2(0.11f, 0.12f), new Vector2(0.17f, 0.14f) },
            new[] { new Vector2(0.83f, 0.86f), new Vector2(0.89f, 0.88f), new Vector2(0.95f, 0.93f) },
        };

        private const float CheckPeriod = 0.2f;

        private DrawingCanvas canvas;
        private readonly List<Stroke> keep = new List<Stroke>(8);
        private readonly List<Stroke> extras = new List<Stroke>(2);
        private bool wasDone;
        private float timer;

        /// <summary>
        /// torre23 (Tamara: «la tinta de ejemplo esta demasiado gruesa»): el glifo y las rayas de mas se dibujan con el ancho de la pluma media
        /// del catalogo (8 mm), como un trazo real; antes salian con el pincel por defecto del lienzo, mucho mas grueso.
        /// </summary>
        public const float SeedInkWidth = 0.008f;

        public void Configure(TutorialExercise target) => exercise = target;

        /// <summary>Ejercicio de la estacion (para el harness).</summary>
        public TutorialExercise Exercise => exercise;

        /// <summary>Este papel es solo para practicar borrar: el sello nunca se lanza.</summary>
        public bool SealBlocked => true;

        /// <summary>Rayas de mas que siguen en el papel (para el harness).</summary>
        public int ExtrasLeft => canvas != null ? TutorialExerciseRules.CountPresent(canvas.Session.Strokes, extras) : 0;

        /// <summary>Trazos del dibujo que hay que conservar y siguen en el papel (para el harness).</summary>
        public int KeepLeft => canvas != null ? TutorialExerciseRules.CountPresent(canvas.Session.Strokes, keep) : 0;

        private void Awake() => canvas = GetComponent<DrawingCanvas>();

        private void Start() => Seed();

        private void Update()
        {
            if (canvas == null || exercise == null) return;
            timer += Time.deltaTime;
            if (timer < CheckPeriod) return;
            timer = 0f;
            Step();
        }

        /// <summary>Un paso de la logica (lo llama Update cada <see cref="CheckPeriod"/>; publico para que el harness no tenga que esperar).</summary>
        public void Step()
        {
            if (canvas == null || exercise == null) return;
            // mpbarrido25: el papel es un lienzo compartido. En un cliente no se siembra ni se evalúa: si las dos máquinas resembraban, cada una
            // borraba los trazos de la otra y se rearmaba sin parar. Lo arma el anfitrión y los trazos les llegan a todos.
            if (Net.NetCast.IsClientOnly) return;
            // Reinicio del tutorial: el ejercicio se rearma y el papel vuelve a traer las rayas.
            if (wasDone && !exercise.Done) { wasDone = false; Seed(); return; }
            if (exercise.Done) { wasDone = true; return; }
            switch (TutorialExerciseRules.EraseProgress(canvas.Session.Strokes, keep, extras))
            {
                case TutorialExerciseRules.EraseState.Done:
                    wasDone = true;
                    exercise.Complete();
                    break;
                case TutorialExerciseRules.EraseState.Reseed:
                    Seed();
                    break;
            }
        }

        /// <summary>Limpia el papel y dibuja el ejercicio: el glifo y, al final (asi deshacer las saca primero), las dos rayas de mas.</summary>
        public void Seed()
        {
            if (canvas == null) canvas = GetComponent<DrawingCanvas>();
            keep.Clear();
            extras.Clear();
            canvas.Clear();
            Vector2 iso = canvas.UvToIsotropic;
            List<List<Vector2>> glyph = TutorialPaperGuide.GlyphStrokes(glyphId, glyphSize);
            if (glyph == null) glyph = TutorialPaperGuide.GlyphStrokes(TutorialPaperGuide.RingId, glyphSize);
            if (glyph != null)
                foreach (List<Vector2> s in glyph)
                    if (s != null && s.Count >= 2) keep.Add(Add(s, iso));
            foreach (Vector2[] e in ExtraStrokes) extras.Add(Add(e, iso));
            canvas.Redraw();
        }

        private Stroke Add(IReadOnlyList<Vector2> square, Vector2 iso)
        {
            var points = new List<Vector2>(square.Count);
            for (int i = 0; i < square.Count; i++) points.Add(LabSealBenchMath.SquareToCanvasUv(square[i], iso));
            var stroke = new Stroke(points) { Width = SeedInkWidth };
            canvas.Session.AddStroke(stroke);
            return stroke;
        }
    }
}
