using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Follaje de tarjetas de Lucio dentro del Build (follaje-lucio, 2026-12-08). Antes eran menús que se corrían sobre una escena
    /// ya armada y dependían de los robles modelo puestos a mano; un Build los borraba. Orden (cada paso es idempotente y rehace lo suyo):
    /// <list type="number">
    /// <item>materiales StylizedFoliage (con las texturas del proyecto; no reimporta el arte del artista);</item>
    /// <item>robles con copa de hojas desde los datos de los robles modelo, el roble extra de Lucio, el abedul de prueba y los demás
    /// abedules (<see cref="FoliageRollout.BuildFromData"/>); y desde follaje-todos también los CC0 Lite y los pinos
    /// (<see cref="FoliageAllTrees"/>), los de la ladera combinados por cuadrante;</item>
    /// <item>arbustos, grupos de arbustos, manchones de flores y cabezas de flor de sprite en los GrassChunks
    /// (<see cref="FoliagePrototype.BushesAndFlowers"/>).</item>
    /// </list>
    /// Lo inflamable (arbustos que arden, copas que se ennegrecen) lo pone después <c>FlammableSetup.Apply</c>, que ya llama a SetupFoliage.
    /// Va después de todo lo que tiene colisión: los arbustos esquivan troncos, rocas, carteles y estaciones.
    /// </summary>
    public static class MapFoliage
    {
        public static string Build(Transform map)
        {
            if (map == null) return "sin Map";
            if (!FoliagePrototype.EnsureMaterials(out FoliagePrototype.FoliageMaterials mats)) return "faltan texturas del follaje: no se arma";
            Physics.SyncTransforms();
            string trees = FoliageRollout.BuildFromData(map.Find("Trees"));
            trees += " " + FoliageAllTrees.MountainCrowns(map);
            string ground = FoliagePrototype.BushesAndFlowers(map, mats).Replace("\n", " ");
            return $"{trees} {ground}";
        }
    }
}
