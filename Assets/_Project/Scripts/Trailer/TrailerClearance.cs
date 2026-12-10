using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Player;
using SpellSimulator.World.Companion;

namespace SpellSimulator.Trailer
{
    /// <summary>
    /// Reglas puras del chequeo de «nada choca con la cámara» del trailer (Tamara, 2026-12-10: «la cámara choca con una lámpara, fijate de
    /// que nada choque con la cámara»). La sonda (<see cref="TrailerClearanceProbe"/>) las aplica cada pocos cuadros mientras se graba.
    /// </summary>
    public static class TrailerClearance
    {
        /// <summary>Distancia mínima de la cámara a cualquier cosa de la escena (m).</summary>
        public const float Radius = 0.6f;
        /// <summary>
        /// Renderers sin collider que se miden por su caja: solo los chicos (lámparas, cables, telas, faroles). Una caja más grande que esto
        /// (muros, suelo, pasto) contiene a la cámara sin tocarla; esos tienen collider y los ve el OverlapSphere.
        /// </summary>
        public const float MaxPropSize = 3f;
        /// <summary>Se chequea uno de cada tantos cuadros grabados.</summary>
        public const int EveryFrames = 2;

        /// <summary>¿El renderer se mide por su caja? (su lado mayor no pasa de <see cref="MaxPropSize"/>).</summary>
        public static bool IsSmallProp(Vector3 boundsSize) =>
            Mathf.Max(boundsSize.x, Mathf.Max(boundsSize.y, boundsSize.z)) <= MaxPropSize;

        /// <summary>¿La caja queda a menos de <paramref name="radius"/> del punto (o lo contiene)?</summary>
        public static bool Touches(Bounds b, Vector3 point, float radius) => b.SqrDistance(point) < radius * radius;
    }

    /// <summary>
    /// Sonda de la cámara de una toma: junta al empezar los renderers chicos de la escena y, cada <see cref="TrailerClearance.EveryFrames"/>
    /// cuadros, mira si algo (collider o caja de un renderer chico) queda a menos de <see cref="TrailerClearance.Radius"/>. Ignora lo que
    /// arma la toma (actores, lienzos y plumas clonados, bajo el director), al jugador, a los Brushbuddies, los efectos (partículas, estelas,
    /// líneas) y lo que se mueve con física. Se queda con el primer choque, para el log del grabador. Sin allocations por cuadro.
    /// </summary>
    public sealed class TrailerClearanceProbe
    {
        private readonly Collider[] hits = new Collider[32];
        private readonly List<Renderer> props = new List<Renderer>(1024);
        private Transform ignoreRoot;
        private int ignoredLayers, frame;

        /// <summary>Primer choque («objeto a X s»), o null si la cámara nunca tocó nada.</summary>
        public string Hit { get; private set; }

        public void Begin(Transform directorRoot)
        {
            ignoreRoot = directorRoot;
            ignoredLayers = LayerMask.GetMask("Player", "LocalAvatar", "FirstPersonArms", "Debris");
            Hit = null;
            frame = 0;
            props.Clear();
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (!r.enabled || !r.gameObject.activeInHierarchy || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;
                if (!TrailerClearance.IsSmallProp(r.bounds.size) || Ignored(r.transform)) continue;
                props.Add(r);
            }
        }

        /// <summary>Un cuadro grabado: chequea la cámara en <paramref name="position"/>.</summary>
        public void Tick(Vector3 position, float shotTime)
        {
            if (Hit != null || (frame++ % TrailerClearance.EveryFrames) != 0) return;
            int n = Physics.OverlapSphereNonAlloc(position, TrailerClearance.Radius, hits, ~ignoredLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = hits[i];
                if (c == null || (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic) || Ignored(c.transform)) continue;
                Report(c.transform, shotTime);
                return;
            }
            for (int i = 0; i < props.Count; i++)
            {
                Renderer r = props[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!TrailerClearance.Touches(r.bounds, position, TrailerClearance.Radius)) continue;
                Report(r.transform, shotTime);
                return;
            }
        }

        private void Report(Transform t, float shotTime)
        {
            string path = t.name;
            if (t.parent != null) path = t.parent.name + "/" + path;
            Hit = $"{path} a {shotTime:0.0} s";
        }

        private bool Ignored(Transform t)
        {
            if ((ignoredLayers & (1 << t.gameObject.layer)) != 0) return true;
            if (ignoreRoot != null && t.IsChildOf(ignoreRoot)) return true;
            return t.GetComponentInParent<PlayerMovement>() != null || t.GetComponentInParent<BrushbuddyPuppet>() != null
                || t.GetComponentInParent<TrailerActor>() != null;
        }
    }
}
