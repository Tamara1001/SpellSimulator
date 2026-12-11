using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Hojita «el sello» clavada al caballete de un atril de practica de las zonas (Docs/TRAZA_UNIFICADA_PLAN.md, opcion a): dibuja el sello de
    /// la pagina actual con la MISMA tinta guia que el lienzo (color del sigilo y grosor de <see cref="TutorialPaperGuide"/>), sacado (<see cref="TutorialPaperGuide.PageStrokes"/>, los mismos trazos que la solucion probada) para copiarlo a mano.
    /// La cara dibujada es -Z local, como la de los lienzos; el cuadrado unidad ocupa <see cref="size"/> metros.
    /// </summary>
    public class SealPlaque : MonoBehaviour
    {
        [SerializeField] private TutorialPaperGuide guide;
        [SerializeField] private float size = 0.26f;

        /// <summary>Separacion (m) del dibujo delante de la cara del papel (-Z), lo justo para no parpadear.</summary>
        public const float InkOffset = -0.004f;
        /// <summary>Ancho minimo (m) del trazo de la hojita y factor sobre el ancho guia de un papel de su tamaño (tutoext30).</summary>
        public const float PlaqueMinWidth = 0.0016f, PlaqueInkFactor = 0.7f;

        private Material lineMaterial;
        private Transform drawing;

        public void Configure(TutorialPaperGuide target, float side)
        {
            guide = target;
            size = side;
        }

        private void Start()
        {
            if (guide != null) guide.Changed += Rebuild;
            Rebuild();
        }

        private void OnDestroy()
        {
            if (guide != null) guide.Changed -= Rebuild;
            if (lineMaterial != null) Destroy(lineMaterial);
        }

        private void Rebuild()
        {
            if (drawing != null) Destroy(drawing.gameObject);
            if (guide == null || guide.PageCount == 0) return;
            var bench = FindFirstObjectByType<LabSealBench>();
            List<List<Vector2>> strokes = TutorialPaperGuide.PageStrokes(bench, guide.CurrentPage);
            if (strokes == null) return;
            var ro = new List<IReadOnlyList<Vector2>>(strokes.Count);
            foreach (var s in strokes) ro.Add(s);
            strokes = SpellSimulator.World.TutorialTraceRules.WithVisibleDots(ro, size, guide.GhostWidth);
            if (lineMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) return;
                lineMaterial = new Material(shader);
            }
            drawing = new GameObject("Seal").transform;
            drawing.SetParent(transform, false);
            // Mismo color y grosor que la tinta guia del lienzo: un solo sistema de «trazá este hechizo».
            Color ink = guide.GuideColor;
            // tutoext30: el ancho del lienzo (0,55 m, ~4 mm) sobre una hojita de 26 cm tapaba los detalles: proporcional a la hojita.
            float width = Mathf.Max(PlaqueMinWidth, SpellSimulator.World.TutorialTraceRules.GuideWidth(new Vector2(size, size)) * PlaqueInkFactor)
                / Mathf.Max(1e-4f, Mathf.Abs(transform.lossyScale.x));
            for (int k = 0; k < strokes.Count; k++)
            {
                List<Vector2> pts = strokes[k];
                if (pts == null || pts.Count < 2) continue;
                var go = new GameObject("Stroke" + k);
                go.transform.SetParent(drawing, false);
                var line = go.AddComponent<LineRenderer>();
                line.useWorldSpace = false;
                line.positionCount = pts.Count;
                line.widthMultiplier = width;
                line.numCapVertices = 2;
                line.sharedMaterial = lineMaterial;
                line.startColor = line.endColor = ink;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // Cuadrado unidad (0..1, y hacia arriba) -> plano local XY, un poco delante de la cara (-Z). Visto desde -Z (Unity, mano izquierda) +X queda a la
                // DERECHA: sin espejar (tutoext30: antes se espejaba y el sigilo se veia al reves).
                for (int i = 0; i < pts.Count; i++)
                    line.SetPosition(i, new Vector3((pts[i].x - 0.5f) * size, (pts[i].y - 0.5f) * size, InkOffset));
            }
        }
    }
}
