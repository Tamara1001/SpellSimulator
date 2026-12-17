using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// auditoria-quickwins (#4): detección de choques continua solo para lo chico. Antes <see cref="Respawnable"/> ponía
    /// <c>ContinuousDynamic</c> a los ~277 cuerpos (lienzos, cajas, herramientas) y cada uno en movimiento pagaba barridos de CCD. Lo
    /// grande no atraviesa el piso a las velocidades del juego; lo chico y rápido (lápiz, piedra) sí. En el visor se usa la especulativa,
    /// más barata. Lo que ya venía con CCD de la escena (18 cuerpos) se respeta.
    /// </summary>
    public static class CcdPolicy
    {
        /// <summary>Diagonal (m) de la caja de colliders por debajo de la cual el cuerpo cuenta como chico.</summary>
        public const float SmallSize = 0.35f;

        /// <summary>
        /// Modo para un cuerpo con modo <paramref name="current"/> y diagonal de colliders <paramref name="size"/> (0 = desconocido: se trata
        /// como chico, que es lo que pasaba antes). Pura (la fija un test).
        /// </summary>
        public static CollisionDetectionMode For(CollisionDetectionMode current, float size, bool vr)
        {
            if (current != CollisionDetectionMode.Discrete) return current;
            if (size >= SmallSize) return CollisionDetectionMode.Discrete;
            return vr ? CollisionDetectionMode.ContinuousSpeculative : CollisionDetectionMode.ContinuousDynamic;
        }

        private static readonly List<Collider> colliders = new List<Collider>(8);

        /// <summary>Diagonal (m) de la caja que envuelve los colliders sólidos y prendidos del objeto; 0 si no tiene. Para Awake, no por cuadro.</summary>
        public static float SizeOf(GameObject go)
        {
            go.GetComponentsInChildren(false, colliders);
            bool any = false;
            Bounds bounds = default;
            for (int i = 0; i < colliders.Count; i++)
            {
                Collider c = colliders[i];
                if (c == null || !c.enabled || c.isTrigger) continue;
                if (!any) { bounds = c.bounds; any = true; }
                else bounds.Encapsulate(c.bounds);
            }
            colliders.Clear();
            return any ? bounds.size.magnitude : 0f;
        }
    }
}
