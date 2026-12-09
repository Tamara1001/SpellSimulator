using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Flores de sprite de Lucio para la ambientación hecha con LowPolyMesh (piedras-flores14): las macetas y macetones de la torre y
    /// las jardineras de las cabañas tenían la flor vieja (un conito o un cubito de color). Ahora el tallo y las hojas siguen siendo de
    /// la malla, y la cabeza es una tarjeta del atlas de flores (<see cref="FoliageCards.BuildFlowerPatch"/>), del grupo de color de la
    /// flor de antes. Material: StylizedFoliage_Flowers, el mismo de las flores del pasto.
    /// </summary>
    public static class FlowerSprites
    {
        /// <summary>Los tres colores de las flores viejas (rosa, amarilla, violeta) → grupos del atlas (rosas/rojas, blancas, azules).</summary>
        public static readonly int[][] ByColor = { FoliagePrototype.PinkRedFlowers, FoliagePrototype.WhiteFlowers, FoliagePrototype.BlueFlowers };

        /// <summary>
        /// Cabezas de flor en <paramref name="heads"/> (en el espacio de <paramref name="position"/>/<paramref name="rotation"/>, como la
        /// malla que las tenía) bajo <paramref name="parent"/>, en un objeto <paramref name="name"/> (lo rehace). Devuelve los tris.
        /// </summary>
        public static int Place(Transform parent, string name, List<Vector3> heads, List<int[]> groups, int seed, Vector3 position, Quaternion rotation)
        {
            var old = parent.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            if (heads.Count == 0 || !FoliagePrototype.EnsureMaterials(out FoliagePrototype.FoliageMaterials mats)) return 0;
            var mesh = FoliagePrototype.SaveMesh(FoliageCards.BuildFlowerPatch(heads, seed, name, minSize: 0.1f, maxSize: 0.14f, maxTiltDegrees: 25f, groups: groups));
            var go = MapBuilder.Place(name, parent, mesh, mats.Flower, position, rotation);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            go.isStatic = true;
            return heads.Count * 2;
        }

        /// <summary>Forma de los racimos de las macetas: tarjetas densas y casi redondas (un arbustito chico).</summary>
        public static FoliageCards.CrownShape PotLeaves => new FoliageCards.CrownShape { CardsPerBlob = 12, CardScale = 1.15f, Shell = 0.6f, Squash = 0.85f };

        /// <summary>
        /// Follaje de maceta (torre17): tarjetas del atlas de hojas de los arbustos de Lucio (StylizedFoliage_BushLeaf, el material de los
        /// arbustos del mapa) sobre los racimos <paramref name="blobs"/> (centro xyz, radio w, en el espacio de
        /// <paramref name="position"/>/<paramref name="rotation"/>), en un objeto <paramref name="name"/> (lo rehace). Sin sombras ni
        /// collider (la maceta tiene el suyo). Devuelve los tris.
        /// </summary>
        public static int PlaceLeaves(Transform parent, string name, List<Vector4> blobs, int seed, Vector3 position, Quaternion rotation)
        {
            var old = parent.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            if (blobs.Count == 0 || !FoliagePrototype.EnsureMaterials(out FoliagePrototype.FoliageMaterials mats)) return 0;
            var mesh = FoliagePrototype.SaveMesh(FoliageCards.BuildCrown(blobs.ToArray(), seed, name, PotLeaves));
            var go = MapBuilder.Place(name, parent, mesh, mats.BushLeaf, position, rotation);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            go.isStatic = true;
            return blobs.Count * PotLeaves.CardsPerBlob * 2;
        }
    }
}
