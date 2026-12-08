using UnityEngine;
using UnityEngine.SceneManagement;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Sol y nubes del mapa (ambiente 4, pedido de Tamara 2026-12-07). Lo usa <see cref="MapBuilder.SetupLighting"/>.
    /// Sol: viene del norte-noroeste y pega hacia el Archivo (sur): desde el Nexo y la torre se ve la cara iluminada del Archivo,
    /// y el lado oscuro queda del otro lado de la torre respecto de antes (antes venia del sudeste, rumbo -35).
    /// Nubes: las franjas de AnimeSky asoman por detras de las crestas que se ven desde el centro del valle (arte-mapa6c:
    /// SkyLayoutMath.CloudBand), medidas sobre la geometria que haya en la escena (si cambian las montañas, alcanza con volver a
    /// correr Map > Apply Lighting).
    /// </summary>
    public static class MapSky
    {
        /// <summary>Altura del sol (grados) y rumbo hacia donde viaja la luz (0 = +Z/norte, 180 = hacia el sur, el Archivo).</summary>
        public const float SunPitch = 42f, SunYaw = 160f;

        public static Quaternion SunRotation => Quaternion.Euler(SunPitch, SunYaw, 0f);

        /// <summary>Desde donde se miden las crestas: el punto de aparicion, a la altura de los ojos.</summary>
        public static Vector3 Eye => new Vector3(ValleyShape.Spawn.x, ValleyShape.Height(ValleyShape.Spawn.x, ValleyShape.Spawn.y) + 1.7f, ValleyShape.Spawn.y);

        /// <summary>
        /// Seno de la altura de las crestas (percentil 85 por rumbo) medido sobre los vertices de todas las mallas de la escena que
        /// quedan fuera de la zona jugable (montañas, bosque del pie, cordon lejano). 0 si no hay escena armada.
        /// </summary>
        public static float MeasureRidgeSine()
        {
            Vector3 eye = Eye;
            var bins = new float[SkyLayoutMath.AzimuthBins];
            for (int i = 0; i < bins.Length; i++) bins[i] = float.MinValue;
            float min2 = (ValleyShape.PlayableRadius - 8f) * (ValleyShape.PlayableRadius - 8f);
            var scene = SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var mf in root.GetComponentsInChildren<MeshFilter>(false))
                {
                    var mesh = mf.sharedMesh;
                    var r = mf.GetComponent<MeshRenderer>();
                    if (mesh == null || r == null || !r.enabled) continue;
                    // Rapido: si la caja entera esta adentro de la zona jugable, no puede ser cresta.
                    Bounds b = r.bounds;
                    float fx = Mathf.Max(Mathf.Abs(b.min.x - eye.x), Mathf.Abs(b.max.x - eye.x));
                    float fz = Mathf.Max(Mathf.Abs(b.min.z - eye.z), Mathf.Abs(b.max.z - eye.z));
                    if (fx * fx + fz * fz < min2) continue;
                    var m = mf.transform.localToWorldMatrix;
                    var verts = mesh.vertices;
                    for (int v = 0; v < verts.Length; v++)
                    {
                        Vector3 p = m.MultiplyPoint3x4(verts[v]);
                        float dx = p.x - eye.x, dz = p.z - eye.z;
                        if (dx * dx + dz * dz < min2) continue;
                        SkyLayoutMath.AddSample(bins, eye, p);
                    }
                }
            }
            return SkyLayoutMath.RidgeSine(bins, SkyLayoutMath.RidgePercentile);
        }

        /// <summary>_CloudBand para el Sky.mat segun las crestas de la escena actual.</summary>
        public static Vector4 CloudBand() => SkyLayoutMath.CloudBand(MeasureRidgeSine());
    }
}
