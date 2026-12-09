using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using SpellSimulator.Reactions;

namespace SpellSimulator.World
{
    /// <summary>
    /// Estructuras que se rompen de un golpe (destrucción D, fisica-romper1): una roca pesada o una piedra grande tirada que pega con impulso ≥
    /// <see cref="StructureBreakMath.MinImpulse"/> contra una cabaña, un peñasco, el círculo de piedras, el santuario o un puesto del bazar abre
    /// un hueco en el lugar del golpe (<see cref="MeshBreaker"/>: el mismo corte del crush, con su red, su regeneración y su reinicio) y saltan
    /// tablas o piedras del <see cref="DebrisPool"/>. Protecciones: solo esas estructuras, nunca una cara de piso, nada si hay otra rompible que
    /// no es blanco dentro del hueco (torre, tutoriales, altar), nada al lado del jugador ni de los huecos de un exhibidor (DisplayStock) y
    /// nunca a menos de 1,6 m de un libro o portal (MeshBreaker). En red decide el anfitrión.
    /// <para>Al cargar la escena (sin Build): les pone <see cref="Breakable"/> a las mallas de los puestos del bazar y
    /// <see cref="GroundImpact"/> a las piedras sueltas de 30 kg o más.</para>
    /// </summary>
    public static class StructureBreak
    {
        private static readonly List<DisplayStock> stocks = new List<DisplayStock>(16);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Setup();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Setup();

        /// <summary>Puestos del bazar rompibles, exhibidores a cuidar y piedras sueltas que golpean.</summary>
        public static void Setup()
        {
            stocks.Clear();
            stocks.AddRange(Object.FindObjectsByType<DisplayStock>(FindObjectsSortMode.None));
            var bazaar = GameObject.Find(StructureBreakMath.BazaarRoot);
            if (bazaar != null)
            {
                for (int i = 0; i < bazaar.transform.childCount; i++)
                {
                    Transform frame = bazaar.transform.GetChild(i).Find(StructureBreakMath.StallFrame);
                    if (frame == null || frame.GetComponent<Breakable>() != null) continue;
                    var mf = frame.GetComponent<MeshFilter>();
                    var mr = frame.GetComponent<MeshRenderer>();
                    // Con batching estático la malla no se puede leer en juego: ese puesto no se rompe.
                    if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable || mr == null || mr.isPartOfStaticBatch) continue;
                    frame.gameObject.AddComponent<Breakable>();
                }
            }
            foreach (var reactive in Object.FindObjectsByType<ElementReactive>(FindObjectsSortMode.None))
            {
                if (reactive.Profile == null || reactive.Profile.name != "Piedra") continue;
                var rb = reactive.GetComponent<Rigidbody>();
                if (rb == null || rb.mass < StructureBreakMath.MinThrownMass || reactive.GetComponent<GroundImpact>() != null) continue;
                reactive.gameObject.AddComponent<GroundImpact>();
            }
        }

        /// <summary>La rompible que corresponde al collider golpeado (la del puesto es hermana de sus colliders).</summary>
        public static Breakable Find(Collider hit)
        {
            if (hit == null) return null;
            var b = hit.GetComponentInParent<Breakable>();
            if (b != null) return b;
            // fisica-romper2: la cascara de la torre no choca (solo se ve); lo golpeado es el muro (TowerWall o sus cajas macizas).
            if (hit.name.StartsWith("TowerWall"))
            {
                Transform t = hit.transform;
                for (int i = 0; i < 3 && t != null; i++, t = t.parent)
                    if (t.name == StructureBreakMath.TowerRoot)
                    {
                        Transform shell = t.Find(StructureBreakMath.TowerShell);
                        return shell != null ? shell.GetComponent<Breakable>() : null;
                    }
                return null;
            }
            Transform parent = hit.transform.parent;
            Transform frame = parent != null ? parent.Find(StructureBreakMath.StallFrame) : null;
            return frame != null ? frame.GetComponent<Breakable>() : null;
        }

        public static bool IsTarget(Breakable b)
        {
            if (b == null) return false;
            Transform p = b.transform.parent, g = p != null ? p.parent : null;
            return StructureBreakMath.IsTarget(b.name, p != null ? p.name : null, g != null ? g.name : null);
        }

        public static StructureBreakMath.Debris DebrisFor(Breakable b)
        {
            if (b == null) return StructureBreakMath.Debris.Default;
            Transform p = b.transform.parent, g = p != null ? p.parent : null;
            return StructureBreakMath.DebrisFor(b.name, p != null ? p.name : null, g != null ? g.name : null);
        }

        /// <summary>¿Algún hueco de un exhibidor (o lo que tiene) queda dentro de la esfera, con margen? Entonces no se corta.</summary>
        public static bool StockNear(Vector3 center, float radius)
        {
            for (int i = 0; i < stocks.Count; i++)
            {
                DisplayStock s = stocks[i];
                if (s == null) continue;
                var slots = s.Slots;
                if (slots == null) continue;
                for (int k = 0; k < slots.Count; k++)
                    if (slots[k] != null && StructureBreakMath.TouchesStock(center, radius, slots[k].position)) return true;
            }
            return false;
        }

        /// <summary>
        /// Intenta romper por un golpe en <paramref name="point"/> (cara con normal <paramref name="normal"/>). Devuelve true si abrió un hueco.
        /// <paramref name="checkPlayer"/> = false solo para el smoke.
        /// </summary>
        public static bool TryImpact(Collider hit, Vector3 point, Vector3 normal, float impulse, bool checkPlayer = true)
        {
            if (Net.NetCast.IsClientOnly || impulse < StructureBreakMath.MinImpulse) return false;
            if (!Core.DestructibleWorld.On) return false; // destruible22: mundo no destruible
            Breakable target = Find(hit);
            if (!IsTarget(target)) return false;
            // Cascara y techo de la torre (fisica-romper2): solo se corta lo que se ve, asi que no hace falta cuidar pisos ni al jugador;
            // la cascara, solo desde afuera.
            bool visual = target.VisualOnly;
            if (visual && target.name == StructureBreakMath.TowerShell && target.transform.parent != null
                && !StructureBreakMath.OutsideTowerHit(target.transform.parent.position, point, normal)) return false;
            if (!visual && StructureBreakMath.FloorFace(normal)) return false;
            float radius = StructureBreakMath.RadiusFor(impulse);
            var all = Breakable.All;
            for (int i = 0; i < all.Count; i++)
            {
                Breakable other = all[i];
                if (other == null || other == target || other.Bounds.SqrDistance(point) > radius * radius) continue;
                if (!IsTarget(other)) return false;   // la torre, un tutorial o el altar dentro del hueco: no se rompe nada
            }
            if (StockNear(point, radius)) return false;
            if (checkPlayer && !visual)
            {
                // El jugador al lado, arriba o debajo del golpe (en planta): no se rompe lo que lo sostiene o tiene encima.
                Camera cam = Camera.main;
                float reach = radius + StructureBreakMath.PlayerClearance;
                if (cam != null)
                {
                    Vector2 d = new Vector2(cam.transform.position.x - point.x, cam.transform.position.z - point.z);
                    if (d.sqrMagnitude < reach * reach) return false;
                }
            }
            return MeshBreaker.Break(point, radius) > 0;
        }
    }
}
