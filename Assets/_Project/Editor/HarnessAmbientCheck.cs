using UnityEngine;
using SpellSimulator.World.Ambient;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Chequeo del ambiente vivo para HarnessPlaySmoke: el viento natural y las capas de particulas existen, el pasto y las
    /// copas tienen el material con vaiven, el tope de particulas se respeta (tambien el de VR/Quest, probado forzandolo) y
    /// los papeles y libros que flotan son decorado (sin fisica) con el efecto de FloatVisual.
    /// Devuelve null si todo esta bien o el motivo de la falla.
    /// </summary>
    public static class HarnessAmbientCheck
    {
        /// <summary>
        /// banderas25: los estandartes de la torre cuelgan pegados al muro, asi que tienen que haber medido la pared (aire detras &lt; libre)
        /// y su material tiene que llevar ese limite; ninguna tela queda con menos aire que el minimo.
        /// </summary>
        private static string ClothWallCheck()
        {
            foreach (var cloth in Object.FindObjectsByType<AmbientCloth>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var r = cloth.GetComponent<MeshRenderer>();
                if (r == null || r.sharedMaterial == null || !r.sharedMaterial.HasProperty("_ClothGapBack")) continue;
                float back = r.sharedMaterial.GetFloat("_ClothGapBack"), front = r.sharedMaterial.GetFloat("_ClothGapFront");
                if (Mathf.Abs(back - cloth.GapBack) > 1e-4f || Mathf.Abs(front - cloth.GapFront) > 1e-4f) return "tela " + cloth.name + " sin el aire de su pared en el material";
                if (Mathf.Min(back, front) < ClothWallMath.MinGap - 0.011f) return "tela " + cloth.name + " pegada al muro (aire " + Mathf.Min(back, front).ToString("0.00") + " m)";
                if (!cloth.name.StartsWith("TowerBanner")) continue;
                if (back >= ClothWallMath.FreeGap) return "estandarte " + cloth.name + " no encontro el muro detras";
            }
            return null;
        }

        public static string Run()
        {
            var wind = AmbientWind.Current;
            if (wind == null) return "no hay AmbientWind en la escena";
            if (!wind.GroundReady) return "sin grilla de alturas del suelo";
            if (wind.SwayRenderers <= 0) return "ningun pasto ni copa con vaiven";
            int clothMarks = Object.FindObjectsByType<AmbientCloth>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            if (clothMarks > 0 && wind.ClothRenderers < clothMarks) return "telas con flameo " + wind.ClothRenderers + "/" + clothMarks;
            string wall = ClothWallCheck();
            if (wall != null) return wall;
            Vector4 g = Shader.GetGlobalVector("_AmbientWind");
            if (new Vector2(g.x, g.z).sqrMagnitude < 0.5f) return "_AmbientWind sin direccion";
            var motes = AmbientMotes.Current;
            if (motes == null) return "no hay AmbientMotes";
            if (motes.BuiltLayers < 5) return "capas armadas " + motes.BuiltLayers + "/5 (falta material de polen u hojas)";
            int cap = AmbientMotes.CapNow;
            if (motes.TotalMaxParticles > cap) return "tope " + motes.TotalMaxParticles + " > " + cap;
            motes.ApplyCap(AmbientWindMath.CapVr);
            int vr = motes.TotalMaxParticles;
            motes.ApplyCap(cap);
            if (vr > AmbientWindMath.CapVr) return "tope VR " + vr + " > " + AmbientWindMath.CapVr;
            var floaters = AmbientFloaters.Current;
            if (floaters == null) return "no hay AmbientFloaters";
            if (floaters.Papers < 1 || floaters.Papers > 3) return "papeles de decorado " + floaters.Papers + " (1-3, los del bazar)";
            string archive = ArchivePapersCheck();
            if (archive != null) return archive;
            if (floaters.Books < 2 || floaters.Books > 4) return "libros " + floaters.Books + " (2-4)";
            foreach (Transform child in floaters.transform)
            {
                // Solo los papeles y libros (tienen malla): en el mismo objeto cuelgan los sistemas de particulas (Pollen, TileMotes...).
                if (!child.gameObject.activeSelf || child.GetComponent<MeshFilter>() == null) continue;
                if (child.GetComponent<SpellSimulator.World.FloatVisual>() == null) return child.name + " sin FloatVisual";
                if (child.GetComponent<Collider>() != null || child.GetComponent<Rigidbody>() != null) return child.name + " con fisica (debe ser decorado)";
            }
            var tileMotes = AmbientTileMotes.Current;
            if (tileMotes == null) return "no hay AmbientTileMotes";
            if (tileMotes.Tiles > 0)
            {
                if (!tileMotes.Built) return "motitas de baldosas sin armar (falta VFX/LightOrb)";
                if (tileMotes.MaxParticles > AmbientTileMotes.CapNow) return "tope baldosas " + tileMotes.MaxParticles + " > " + AmbientTileMotes.CapNow;
                tileMotes.ApplyCap(AmbientTileMath.CapVr);
                int tvr = tileMotes.MaxParticles;
                tileMotes.ApplyCap(AmbientTileMotes.CapNow);
                if (tvr > AmbientTileMath.CapVr) return "tope VR baldosas " + tvr + " > " + AmbientTileMath.CapVr;
            }
            return null;
        }

        /// <summary>
        /// Papeles reales del Archivo (ambiente 6): estan los tres, se agarran (Movable con Rigidbody y collider), flotan fijos
        /// (PinnedBody, con fisica desde flotar-fisico) y tienen lo que los hace volver (Respawnable, StartsFloating) y la marca WindUnpins.
        /// </summary>
        private static string ArchivePapersCheck()
        {
            int found = 0;
            for (int i = 0; i < 3; i++)
            {
                var go = GameObject.Find("ArchivePaper_" + i);
                if (go == null) continue;
                found++;
                if (go.GetComponent<SpellSimulator.World.Movable>() == null || go.GetComponent<Collider>() == null) return go.name + " no se puede agarrar";
                if (go.GetComponent<SpellSimulator.World.Respawnable>() == null || go.GetComponent<SpellSimulator.World.StartsFloating>() == null) return go.name + " sin Respawnable/StartsFloating";
                if (go.GetComponent<SpellSimulator.World.WindUnpins>() == null) return go.name + " sin WindUnpins";
                var rb = go.GetComponent<Rigidbody>();
                bool held = SpellSimulator.Player.PlayerHeld.IsAttachedToAnyPlayer(go.transform);
                if (!held && !SpellSimulator.World.PinnedBody.IsFloating(rb)) return go.name + " no esta flotando (PinnedBody)";
            }
            return found == 3 ? null : "papeles del Archivo " + found + "/3 (correr crear-papeles-archivo.cs o el Build)";
        }

        /// <summary>Resumen para el log del smoke.</summary>
        public static string Summary()
        {
            var wind = AmbientWind.Current;
            var motes = AmbientMotes.Current;
            return $"vaiven {(wind != null ? wind.SwayRenderers : 0)} renderers, telas {(wind != null ? wind.ClothRenderers : 0)}, capas {(motes != null ? motes.BuiltLayers : 0)}, " +
                   $"tope {(motes != null ? motes.TotalMaxParticles : 0)}/{AmbientMotes.CapNow} (VR {AmbientWindMath.CapVr}), " +
                   $"papeles {(AmbientFloaters.Current != null ? AmbientFloaters.Current.Papers : 0)} + 3 del Archivo, libros {(AmbientFloaters.Current != null ? AmbientFloaters.Current.Books : 0)}, baldosas {(AmbientTileMotes.Current != null ? AmbientTileMotes.Current.Tiles : 0)} (tope {(AmbientTileMotes.Current != null ? AmbientTileMotes.Current.MaxParticles : 0)})";
        }
    }
}
