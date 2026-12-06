using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Player;

namespace SpellSimulator.World
{
    /// <summary>
    /// Baldosa que se ilumina cuando el jugador la pisa (Witch Hat Atelier, Docs/WHA_MODELOS.md). Va en la baldosa con un
    /// BoxCollider trigger encima; el brillo se aplica como tinte de <c>_BaseColor</c> (StylizedLit) por
    /// MaterialPropertyBlock y sigue <see cref="GlowTileMath"/>. Solo corre Update mientras brilla (cero allocations).
    /// Es solo visual y local: no se sincroniza en red.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GlowTile : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Renderer target;
        [SerializeField, Tooltip("Tinte (HDR) a brillo máximo; en reposo el tinte es blanco.")]
        private Color litTint = new Color(2.2f, 1.5f, 0.7f, 1f);

        private MaterialPropertyBlock block;
        private float steppedAt = -1f;

        /// <summary>Brillo actual 0-1.</summary>
        public float Level { get; private set; }

        /// <summary>Lo llama el generador del mapa.</summary>
        public void Configure(Renderer tileRenderer) => target = tileRenderer;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            enabled = false;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerMovement>() != null) Step();
        }

        /// <summary>La pisaron (también para el harness): vuelve a brillar desde el principio.</summary>
        public void Step()
        {
            if (block == null) block = new MaterialPropertyBlock();
            steppedAt = GameClock.Time;
            enabled = true;
            Apply(GlowTileMath.RiseSeconds);   // reacción inmediata, sin esperar al próximo frame
        }

        private void Update()
        {
            float since = GameClock.Time - steppedAt;
            if (GlowTileMath.Done(since))
            {
                Level = 0f;
                if (target != null) target.SetPropertyBlock(null);
                enabled = false;
                return;
            }
            Apply(since);
        }

        private void Apply(float since)
        {
            Level = GlowTileMath.Glow(since);
            if (target == null) return;
            block.SetColor(BaseColorId, Color.LerpUnclamped(Color.white, litTint, Level));
            target.SetPropertyBlock(block);
        }
    }
}
