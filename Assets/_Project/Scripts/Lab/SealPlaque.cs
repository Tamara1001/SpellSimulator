using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Plaquita «el sello» junto a un atril de practica de las zonas (Docs/TUTORIALES_PLAN.md): dibuja en tinta oscura el sello de la pagina
    /// actual del lienzo (<see cref="TutorialPaperGuide.PageStrokes"/>, los mismos trazos que la solucion probada) para copiarlo a mano.
    /// La cara dibujada es -Z local, como la de los lienzos; el cuadrado unidad ocupa <see cref="size"/> metros.
    /// </summary>
    public class SealPlaque : MonoBehaviour
    {
        [SerializeField] private TutorialPaperGuide guide;
        [SerializeField] private float size = 0.26f;
        [SerializeField] private Color ink = new Color(0.12f, 0.1f, 0.14f, 1f);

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
            if (lineMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) return;
                lineMaterial = new Material(shader);
            }
            drawing = new GameObject("Seal").transform;
            drawing.SetParent(transform, false);
            float width = 0.006f / Mathf.Max(1e-4f, Mathf.Abs(transform.lossyScale.x));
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
                // Cuadrado unidad (0..1, y hacia arriba) -> plano local XY, un poco delante de la cara (-Z). Visto desde -Z, +X queda a la
                // izquierda: se espeja X para que el sello se lea igual que en el lienzo.
                for (int i = 0; i < pts.Count; i++)
                    line.SetPosition(i, new Vector3((0.5f - pts[i].x) * size, (pts[i].y - 0.5f) * size, -0.012f));
            }
        }
    }
}
