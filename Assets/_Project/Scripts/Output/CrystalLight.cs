using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Output
{
    /// <summary>
    /// La luz del hechizo de cristal (cristales18): UNA sola para todo el mundo. Cada cristal nuevo la mueve a su sello y la vuelve a
    /// encender; con dos cristales a la vez ilumina el ultimo. Puntual, celeste, sin sombras, con tope de rango e intensidad
    /// (<see cref="CrystalGlowMath"/>, mas bajo en VR). Se apaga sola y con el reinicio del mundo. Sin allocations por cuadro.
    /// </summary>
    public class CrystalLight : MonoBehaviour
    {
        private static CrystalLight current;
        private Light lamp;
        private float elapsed, life;
        private bool vr;

        /// <summary>Enciende la luz en <paramref name="position"/> durante <paramref name="seconds"/> (lo que dura el cristal).</summary>
        public static void Show(Vector3 position, float radius, float seconds)
        {
            if (current == null)
            {
                var go = new GameObject("CristalLuz");
                current = go.AddComponent<CrystalLight>();
                current.lamp = go.AddComponent<Light>();
                current.lamp.type = LightType.Point;
                current.lamp.shadows = LightShadows.None;
                current.lamp.color = CrystalGlowMath.LightColor;
            }
            current.vr = PlatformDetector.IsVR;
            current.transform.position = position;
            current.lamp.range = CrystalGlowMath.Range(radius, current.vr);
            current.elapsed = 0f;
            current.life = Mathf.Max(CrystalGlowMath.FlashSeconds + CrystalGlowMath.FadeSeconds, seconds);
            current.lamp.intensity = 0f;
            current.lamp.enabled = true;
            current.enabled = true;
        }

        private void OnEnable() => Reactions.MagicWorld.WorldReset += Off;
        private void OnDisable() => Reactions.MagicWorld.WorldReset -= Off;
        private void OnDestroy() { if (current == this) current = null; }

        private void Off()
        {
            if (lamp != null) lamp.enabled = false;
            enabled = false;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= life) { Off(); return; }
            lamp.intensity = CrystalGlowMath.Intensity(elapsed, life, vr);
        }
    }
}
