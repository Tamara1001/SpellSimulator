using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Visual temporal del hechizo de cristal: la esfera de alcance (se desvanece) o la placa de piso (dura y se achica al final).
    /// Se destruye sola y tambien al reiniciar el mundo.
    /// </summary>
    public class CrystalTimedVisual : MonoBehaviour
    {
        public enum Mode { FadeOut, ShrinkAtEnd }

        private const float ShrinkSeconds = 0.6f;

        private Mode mode;
        private float life;
        private float elapsed;
        private Vector3 baseScale;
        private Material material;
        private Color baseColor;
        // Material compartido: el color va por MaterialPropertyBlock en este renderer (no se crea ni se destruye material).
        private Renderer tinted;
        private MaterialPropertyBlock block;
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        /// <summary>Configura el visual. <paramref name="mat"/> es una instancia propia (se destruye con el objeto) o null.</summary>
        public void Setup(Mode visualMode, float seconds, Material mat)
        {
            mode = visualMode;
            life = Mathf.Max(0.05f, seconds);
            baseScale = transform.localScale;
            material = mat;
            if (material != null) baseColor = material.color;
            if (mode == Mode.ShrinkAtEnd && !plates.Contains(this)) plates.Add(this);
        }

        /// <summary>
        /// Configura el visual con un material COMPARTIDO en <paramref name="renderer"/>: el color (y su desvanecido) va por
        /// MaterialPropertyBlock (_Color), asi no se crea un material por cast. El material no se destruye con el objeto.
        /// </summary>
        public void Setup(Mode visualMode, float seconds, Renderer renderer, Color color)
        {
            Setup(visualMode, seconds, null);
            tinted = renderer;
            baseColor = color;
            block ??= new MaterialPropertyBlock();
            ApplyTint(color);
        }

        private void ApplyTint(Color c)
        {
            if (tinted == null) return;
            tinted.GetPropertyBlock(block);
            block.SetColor(ColorId, c);
            tinted.SetPropertyBlock(block);
        }

        /// <summary>Placas de piso vivas, de la más vieja a la más nueva (el tope lo pide CrystalSpell con CrystalMath.MaxPlates, fase B).</summary>
        private static readonly System.Collections.Generic.List<CrystalTimedVisual> plates = new System.Collections.Generic.List<CrystalTimedVisual>();

        /// <summary>Placas que todavía no empezaron a achicarse.</summary>
        public static int LivePlateCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < plates.Count; i++) if (plates[i] != null && !plates[i].Ending) n++;
                return n;
            }
        }

        private bool Ending => mode == Mode.ShrinkAtEnd && life - elapsed <= ShrinkSeconds;

        /// <summary>Hace lugar para una placa nueva: las más viejas que sobran del tope empiezan a achicarse ya.</summary>
        public static void MakeRoomForPlate(int maxPlates)
        {
            int live = LivePlateCount;
            for (int i = 0; i < plates.Count && live >= maxPlates; i++)
            {
                var p = plates[i];
                if (p == null || p.Ending) continue;
                p.elapsed = Mathf.Max(p.elapsed, p.life - ShrinkSeconds);
                live--;
            }
        }

        private void OnEnable() => Reactions.MagicWorld.WorldReset += OnWorldReset;
        private void OnDisable() => Reactions.MagicWorld.WorldReset -= OnWorldReset;
        private void OnWorldReset() => Destroy(gameObject);

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= life) { Destroy(gameObject); return; }
            if (mode == Mode.FadeOut)
            {
                if (material == null && tinted == null) return;
                Color c = baseColor;
                c.a = baseColor.a * (1f - elapsed / life);
                if (material != null) material.color = c;
                else ApplyTint(c);
            }
            else
            {
                float left = life - elapsed;
                if (left < ShrinkSeconds)
                {
                    float k = left / ShrinkSeconds;
                    transform.localScale = new Vector3(baseScale.x * k, baseScale.y, baseScale.z * k);
                }
            }
        }

        private void OnDestroy()
        {
            plates.Remove(this);
            if (material != null) Destroy(material);
        }
    }
}
