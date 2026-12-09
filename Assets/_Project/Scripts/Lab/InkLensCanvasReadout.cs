using System;
using System.Text;
using TMPro;
using UnityEngine;
using SpellSimulator.Casting;
using SpellSimulator.Compiler;
using SpellSimulator.Learning;
using DrawingCanvas = SpellSimulator.Canvas.DrawingCanvas;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Lentes de tinta, placa de lienzo (lentes22): con las lentes puestas (<see cref="LabOverlay.Visible"/>), cada lienzo ya leido
    /// muestra al costado lo que se detecto: sigilo y confianza, elemento, signos, forma, potencia y que hechizo sale. Hasta
    /// <see cref="MaxShown"/> lienzos, los mas cerca de la mirada (<see cref="LabGazeTags"/>, 4 m).
    /// Solo por eventos de <see cref="SpellCaster"/> (SealAnalyzed, que publica junto con SpellCompiled; SealPhaseChanged y
    /// NestedCompiled), sin llamadas a otros modulos: el texto se arma en el evento y LateUpdate solo ubica las placas (10 Hz, sin
    /// allocations). Escucha aunque las lentes esten sacadas, para tener la ultima lectura al ponerselas.
    /// </summary>
    public sealed class InkLensCanvasReadout : MonoBehaviour
    {
        /// <summary>Lienzos recordados (los mas viejos se olvidan).</summary>
        public const int Capacity = 8;
        /// <summary>Placas a la vez.</summary>
        public const int MaxShown = 3;
        private const float PollSeconds = 0.1f;
        /// <summary>Placa en metros y tamano TMP (≈ 3 cm por linea, ~40 caracteres por linea).</summary>
        private static readonly Vector2 PlateSize = new Vector2(0.64f, 0.29f);
        private const float TextSize = 0.28f;
        /// <summary>Separacion entre el borde del lienzo y la placa (m).</summary>
        private const float SideGap = 0.05f;
        /// <summary>De esta distancia en adelante la placa crece con la distancia, hasta el doble (se sigue leyendo de lejos).</summary>
        private const float ScaleFromDistance = 1.5f, MaxScale = 2f;

        private sealed class Entry
        {
            public DrawingCanvas Canvas;
            public string Body;
            public SealPhase Phase;
            public bool Valid, Active;
            public int Nested;
            public float ReadAt;
            public bool Dirty;
            public int Plate = -1;
        }

        private readonly Entry[] entries = new Entry[Capacity];
        private readonly Vector3[] positions = new Vector3[Capacity];
        private readonly bool[] wasVisible = new bool[Capacity];
        private readonly bool[] picked = new bool[Capacity];
        private readonly int[] selected = new int[LabGazeTags.MaxVisible];
        private readonly float[] scores = new float[LabGazeTags.MaxVisible];
        private readonly InkLensPlate[] plates = new InkLensPlate[MaxShown];
        private readonly int[] plateEntry = new int[MaxShown];
        private readonly StringBuilder body = new StringBuilder(512);
        private readonly StringBuilder compose = new StringBuilder(640);
        private Func<string, string> nameOf;
        private SpellCaster caster;
        private Camera cameraCache;
        private Material borderMaterial, faceMaterial;
        private float nextPoll;

        /// <summary>Placas a la vista ahora (pruebas).</summary>
        public int ShownCount { get; private set; }

        private void Awake()
        {
            nameOf = NameOf;
            for (int i = 0; i < Capacity; i++) entries[i] = new Entry();
            borderMaterial = InkLensPlate.NewMaterial(InkLensPlate.BorderColor);
            faceMaterial = InkLensPlate.NewMaterial(InkLensPlate.FaceColor);
            for (int i = 0; i < MaxShown; i++)
            {
                plates[i] = new InkLensPlate(transform, "InkLensCanvasPlate", PlateSize, TextSize, TextAlignmentOptions.TopLeft, borderMaterial, faceMaterial);
                plateEntry[i] = -1;
            }
        }

        private void OnEnable()
        {
            if (caster == null) caster = FindFirstObjectByType<SpellCaster>();
            if (caster == null) return;
            caster.SealAnalyzed += OnSealAnalyzed;
            caster.SealPhaseChanged += OnPhase;
            caster.NestedCompiled += OnNested;
        }

        private void OnDisable()
        {
            if (caster == null) return;
            caster.SealAnalyzed -= OnSealAnalyzed;
            caster.SealPhaseChanged -= OnPhase;
            caster.NestedCompiled -= OnNested;
        }

        private void OnDestroy()
        {
            if (borderMaterial != null) Destroy(borderMaterial);
            if (faceMaterial != null) Destroy(faceMaterial);
        }

        // ------------------------------------------------------------------ eventos (aca si se arma texto)

        private void OnSealAnalyzed(GlyphAST ast, SpellIR spell, DrawingCanvas canvas)
        {
            if (canvas == null) return;
            Entry entry = Find(canvas) ?? Take(canvas);
            InkLensText.BuildCanvasBody(ast, spell, nameOf, body);
            entry.Body = body.ToString();
            entry.Valid = spell.valid;
            entry.Active = spell.active;
            // Lectura de un solo circulo: el aviso de sello compuesto llega despues (NestedCompiled) y lo vuelve a poner.
            if (Time.unscaledTime - entry.ReadAt > 0.01f) entry.Nested = 1;
            entry.ReadAt = Time.unscaledTime;
            entry.Phase = caster != null ? caster.GetPhase(canvas) : SealPhase.Spent;
            // Mientras se lanza la fase todavia es la anterior: lo leido manda hasta que llegue el cambio de fase.
            if (entry.Phase == SealPhase.Drawing || entry.Phase == SealPhase.Prepared) entry.Phase = SealPhase.Spent;
            entry.Dirty = true;
        }

        private void OnPhase(DrawingCanvas canvas, SealPhase phase)
        {
            Entry entry = Find(canvas);
            if (entry == null || entry.Phase == phase) return;
            entry.Phase = phase;
            entry.Dirty = true;
        }

        private void OnNested(DrawingCanvas canvas, int count)
        {
            Entry entry = Find(canvas);
            if (entry == null) return;
            entry.Nested = count;
            entry.Dirty = true;
        }

        private Entry Find(DrawingCanvas canvas)
        {
            if (canvas == null) return null;
            for (int i = 0; i < Capacity; i++) if (entries[i].Canvas == canvas) return entries[i];
            return null;
        }

        /// <summary>Un lugar libre (lienzo destruido o nunca usado) o el de la lectura mas vieja.</summary>
        private Entry Take(DrawingCanvas canvas)
        {
            int best = 0;
            for (int i = 0; i < Capacity; i++)
            {
                if (entries[i].Canvas == null) { best = i; break; }
                if (entries[i].ReadAt < entries[best].ReadAt) best = i;
            }
            Entry entry = entries[best];
            entry.Canvas = canvas;
            entry.Nested = 1;
            entry.ReadAt = -1f;
            wasVisible[best] = false;
            return entry;
        }

        private static string NameOf(string id)
        {
            Discovery discovery = Discovery.Instance;
            GlyphLore lore = discovery != null ? discovery.Lore : null;
            return lore != null ? lore.Name(id) : LabSealSummary.ElementLabel(id);
        }

        // ------------------------------------------------------------------ placas (sin allocations)

        private void LateUpdate()
        {
            if (Time.unscaledTime < nextPoll) return;
            nextPoll = Time.unscaledTime + PollSeconds;
            if (!LabOverlay.Visible || !LabLensGate.TryGetViewer(ref cameraCache, out Vector3 eye, out Vector3 forward)) { HideAll(); return; }

            for (int i = 0; i < Capacity; i++)
            {
                Entry e = entries[i];
                positions[i] = e.Canvas != null && e.Body != null ? e.Canvas.WorldCenter : new Vector3(1e4f, 1e4f, 1e4f);
            }
            int count = LabGazeTags.Select(eye, forward, positions, Capacity, wasVisible, selected, scores, MaxShown);
            for (int i = 0; i < Capacity; i++) picked[i] = false;
            for (int i = 0; i < count; i++) picked[selected[i]] = true;
            for (int i = 0; i < Capacity; i++) wasVisible[i] = picked[i];

            // Suelta las placas de lienzos que salieron de la mirada y da placa a los que entraron.
            for (int p = 0; p < MaxShown; p++)
            {
                int e = plateEntry[p];
                if (e >= 0 && picked[e]) continue;
                if (e >= 0) entries[e].Plate = -1;
                plateEntry[p] = -1;
                plates[p].Show(false);
            }
            for (int i = 0; i < count; i++)
            {
                Entry e = entries[selected[i]];
                if (e.Plate >= 0) continue;
                for (int p = 0; p < MaxShown; p++)
                {
                    if (plateEntry[p] >= 0) continue;
                    plateEntry[p] = selected[i];
                    e.Plate = p;
                    e.Dirty = true;
                    break;
                }
            }

            ShownCount = 0;
            for (int p = 0; p < MaxShown; p++)
            {
                int index = plateEntry[p];
                if (index < 0) continue;
                Entry e = entries[index];
                if (e.Dirty)
                {
                    InkLensText.ComposeCanvas(compose, e.Phase, e.Valid, e.Active, e.Nested, e.Body);
                    plates[p].SetText(compose);
                    e.Dirty = false;
                }
                Place(plates[p], e.Canvas, eye);
                plates[p].Show(true);
                ShownCount++;
            }
        }

        /// <summary>Al costado derecho del lienzo, visto desde el ojo, a la altura de su centro.</summary>
        private static void Place(InkLensPlate plate, DrawingCanvas canvas, Vector3 eye)
        {
            Vector3 center = canvas.WorldCenter;
            Vector3 to = center - eye;
            to.y = 0f;
            Vector3 right = to.sqrMagnitude > 1e-6f ? Vector3.Cross(Vector3.up, to).normalized : Vector3.right;
            Vector2 size = canvas.WorldSize;
            float distance = Vector3.Distance(center, eye);
            float scale = Mathf.Clamp(distance / ScaleFromDistance, 1f, MaxScale);
            float half = Mathf.Max(size.x, size.y) * 0.5f;
            Vector3 position = center + right * (half + SideGap + PlateSize.x * 0.5f * scale);
            plate.Place(position, eye);
            plate.Transform.localScale = new Vector3(scale, scale, 1f);
        }

        private void HideAll()
        {
            ShownCount = 0;
            for (int p = 0; p < MaxShown; p++)
            {
                if (plateEntry[p] >= 0) entries[plateEntry[p]].Plate = -1;
                plateEntry[p] = -1;
                if (plates[p] != null) plates[p].Show(false);
            }
            for (int i = 0; i < Capacity; i++) wasVisible[i] = false;
        }
    }
}
