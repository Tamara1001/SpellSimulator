using SpellSimulator.Canvas;
using UnityEngine;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Laboratorio 20 (L20c): espejo del lienzo del atril alto en el centro, frente al jugador. Muestra lo que se dibuja o el sello
    /// que arman los controles (la vista previa del atril) sin girar la cabeza. Usa la MISMA instancia de material del lienzo (con su
    /// RenderTexture): no copia píxeles ni crea texturas. Se enlaza en cuanto el lienzo creó su textura.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    public class LabCanvasMirror : MonoBehaviour
    {
        [SerializeField, Tooltip("Lienzo del atril que se refleja.")]
        private DrawingCanvas source;

        private MeshRenderer target;

        /// <summary>¿Ya muestra el lienzo? (para el harness)</summary>
        public bool Linked { get; private set; }

        /// <summary>Lo llama el generador de escena (Editor) después de AddComponent.</summary>
        public void Configure(DrawingCanvas source) => this.source = source;

        private void Awake() => target = GetComponent<MeshRenderer>();

        private void Update()
        {
            if (Linked || source == null || target == null) { if (Linked) enabled = false; return; }
            if (source.GetRenderTexture() == null) return;
            var sourceRenderer = source.GetComponent<Renderer>();
            if (sourceRenderer == null) return;
            target.sharedMaterial = sourceRenderer.sharedMaterial;   // la instancia que ya tiene la RenderTexture
            Linked = true;
            enabled = false;
        }
    }
}
