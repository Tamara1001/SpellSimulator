using UnityEditor;
using UnityEngine;
using SpellSimulator.Reactions;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Vidrio rompible (fisica10): perfil de material «Vidrio» y el armado de un objeto de vidrio que se rompe de un golpe
    /// (<see cref="ImpactBreakable"/>). Lo llama el armado del mapa (disco del piso de la terraza, arte-mapa) con el objeto ya hecho:
    /// malla en el propio objeto, collider solido en el propio objeto y, si quiere, hijos sin collider (el grabado).
    /// </summary>
    public static class MapGlass
    {
        public const string ProfilePath = "Assets/_Project/Data/Materials/Vidrio.asset";

        /// <summary>
        /// Perfil «Vidrio» (lo crea si falta): no arde ni se moja, se hunde en el agua. No es <c>fracturable</c> por exposicion:
        /// el golpe lo maneja <see cref="ImpactBreakable"/> (la grilla de cubos de <c>Shatter</c> quedaria en losas gigantes).
        /// </summary>
        public static MaterialProfile Profile()
        {
            var glass = AssetDatabase.LoadAssetAtPath<MaterialProfile>(ProfilePath);
            if (glass != null) return glass;
            glass = ScriptableObject.CreateInstance<MaterialProfile>();
            glass.displayName = "Vidrio";
            glass.parameters = new MaterialParams
            {
                flammable = false, ignitionHeat = 1f, burnSeconds = 1f, burnDestroys = false, coolingPerSecond = 0.6f,
                wetAbsorb = 0f, dryingPerSecond = 0.5f, fracturable = false, strength = 0.5f, spreadHeatPerSecond = 0f,
            };
            glass.element = Compiler.ElementType.None;
            glass.buoyancy = 0.4f;
            glass.wetDarkening = 0f;
            glass.windTorque = 0f;
            glass.dustWhenBurntAndHit = false;
            glass.progressiveBurn = false;
            glass.fragmentsPerAxis = 1;
            AssetDatabase.CreateAsset(glass, ProfilePath);
            AssetDatabase.SaveAssets();
            return glass;
        }

        /// <summary>
        /// Vuelve rompible a <paramref name="glass"/>: ElementReactive con el perfil Vidrio, ImpactBreakable y una fuente de sonido 3D
        /// con los golpes de vidrio de Kenney. Idempotente (si ya lo tiene, lo reconfigura).
        /// </summary>
        public const string ShatterClipPath = "Assets/_Project/Audio/Equipo/glass_shatter.mp3";

        public static ImpactBreakable MakeBreakable(GameObject glass)
        {
            var reactive = glass.GetComponent<ElementReactive>();
            if (reactive == null) reactive = glass.AddComponent<ElementReactive>();
            var so = new SerializedObject(reactive);
            so.FindProperty("profile").objectReferenceValue = Profile();
            // El vidrio no se quema ni se moja: sin tinte. Si no, el MaterialPropertyBlock pinta _BaseColor en TODAS las submallas
            // (el grabado dorado del disco de la terraza quedaria del color transparente del cristal).
            so.FindProperty("tintRenderer").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            var source = glass.GetComponent<AudioSource>();
            if (source == null) source = glass.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.minDistance = 4f;
            source.maxDistance = 40f;

            // audio21: el vidrio roto del equipo (antes golpes de vidrio de Kenney); ImpactBreakable le varía el pitch.
            var clips = new[] { AssetDatabase.LoadAssetAtPath<AudioClip>(ShatterClipPath) };

            var breakable = glass.GetComponent<ImpactBreakable>();
            if (breakable == null) breakable = glass.AddComponent<ImpactBreakable>();
            breakable.Configure(source, clips);
            EditorUtility.SetDirty(breakable);
            return breakable;
        }
    }
}
