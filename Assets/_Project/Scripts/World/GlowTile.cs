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
        // Tinte a brillo máximo (en reposo, blanco). KI-195: antes (2.2; 1.5; 0.7) dejaba la baldosa naranja-amarilla saturada;
        // ahora es un amarillo clarito que aclara la piedra sin taparla (multiplica el color de vértice: la textura se sigue viendo).
        // arte-mapa3: en el Quest se veía apenas (Tamara): sube a (1,85; 1,74; 1,3), el mismo amarillo tenue pero más claro.
        // No es [SerializeField] a propósito: el valor viejo quedó serializado en Pradera.unity y así no hace falta regenerar el mapa.
        private static readonly Color LitTint = new Color(1.85f, 1.74f, 1.3f, 1f);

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
            block.SetColor(BaseColorId, Color.LerpUnclamped(Color.white, LitTint, Level));
            target.SetPropertyBlock(block);
        }
    }
}
