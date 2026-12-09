using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Compiler;

namespace SpellSimulator.Output
{
    /// <summary>
    /// Reserva de objetos de efecto RECIEN CREADOS (GameObject + ParticleSystem, o GameObject + Light) para que el cuadro del
    /// lanzamiento no pague <c>new GameObject</c> + <c>AddComponent</c> por cada pista. Los objetos no se reciclan: se entregan
    /// intactos (con los valores por defecto de Unity, como uno nuevo) y el que los pide los configura igual que siempre, asi el
    /// aspecto de los hechizos no cambia. Al terminar el hechizo se destruyen como antes y la reserva se rellena sola, de a pocos
    /// por cuadro, y mas rapido mientras un sello carga (<see cref="Prepare"/>). Si la reserva esta vacia (o fuera de Play), se
    /// crea en el momento, como antes.
    /// </summary>
    public static class VfxPool
    {
        /// <summary>Reserva minima de sistemas de particulas (alcanza para un hechizo simple con su floritura).</summary>
        public const int BaseParticleStock = 16;
        /// <summary>Tope de la reserva (un hechizo con muchos signos usa unas 30 pistas).</summary>
        public const int MaxParticleStock = 48;
        /// <summary>Margen sobre lo que uso el ultimo hechizo de ese elemento.</summary>
        public const int StockMargin = 4;
        public const int LightStock = 2;
        /// <summary>Objetos creados por cuadro sin carga (barato, ~0,1 ms) y mientras un sello carga (0,5-2 s de margen).</summary>
        public const int IdleRefillPerFrame = 1;
        public const int ChargeRefillPerFrame = 4;
        /// <summary>Segundos que dura el relleno rapido despues de <see cref="Prepare"/> (lo mas largo de una carga compuesta).</summary>
        public const float BoostSeconds = 4f;

        private static readonly Stack<ParticleSystem> particles = new Stack<ParticleSystem>(MaxParticleStock);
        private static readonly Stack<Light> lights = new Stack<Light>(LightStock);
        private static readonly int[] learned = new int[System.Enum.GetValues(typeof(ElementType)).Length];
        private static int particleTarget = BaseParticleStock;
        private static float boostUntil;
        private static Transform stock;

        /// <summary>Objetos entregados desde la reserva (contador para medir y para el harness).</summary>
        public static int Served { get; private set; }
        /// <summary>Objetos que se pidieron con la reserva vacia y se crearon en el momento.</summary>
        public static int Missed { get; private set; }
        /// <summary>Total entregado (de la reserva o creado en el momento): la diferencia antes/despues es lo que uso un hechizo.</summary>
        public static int Taken => Served + Missed;
        public static int ParticlesInStock => particles.Count;
        public static int ParticleTarget => particleTarget;

        // Con Enter Play Mode sin recarga de dominio el estado estatico sobreviviria entre sesiones de Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            particles.Clear();
            lights.Clear();
            System.Array.Clear(learned, 0, learned.Length);
            particleTarget = BaseParticleStock;
            boostUntil = 0f;
            stock = null;
            Served = Missed = 0;
        }

        /// <summary>Arranca la reserva (crea el objeto que la rellena). Idempotente; fuera de Play no hace nada.</summary>
        public static void Ensure()
        {
            if (!Application.isPlaying || stock != null) return;
            var runner = new GameObject("VfxPool");
            Object.DontDestroyOnLoad(runner);
            runner.AddComponent<VfxPoolRunner>();
            // Contenedor apagado: lo que vive aca no se ve, no simula y no ejecuta Awake hasta que se entrega.
            var holder = new GameObject("Reserva");
            holder.SetActive(false);
            holder.transform.SetParent(runner.transform, false);
            stock = holder.transform;
        }

        /// <summary>
        /// Un sello de <paramref name="element"/> empezo a cargar: la reserva se agranda a lo que uso el ultimo hechizo de ese
        /// elemento (mas un margen) y se rellena mas rapido durante la carga.
        /// </summary>
        public static void Prepare(ElementType element)
        {
            Ensure();
            int index = (int)element;
            int need = index >= 0 && index < learned.Length ? learned[index] + StockMargin : BaseParticleStock;
            particleTarget = Mathf.Clamp(Mathf.Max(particleTarget, need), BaseParticleStock, MaxParticleStock);
            boostUntil = Time.unscaledTime + BoostSeconds;
        }

        /// <summary>Anota cuantos objetos uso un hechizo de ese elemento (la proxima carga del mismo elemento reserva eso).</summary>
        public static void Learn(ElementType element, int used)
        {
            int index = (int)element;
            if (index < 0 || index >= learned.Length || used <= learned[index]) return;
            learned[index] = Mathf.Min(used, MaxParticleStock);
        }

        /// <summary>
        /// Un sistema de particulas nuevo, con nombre, hijo de <paramref name="parent"/> (sin conservar la posicion de mundo), en
        /// <paramref name="position"/>/<paramref name="rotation"/> de mundo y activo. Equivale a <c>new GameObject(name)</c> +
        /// <c>SetParent(parent, false)</c> + <c>SetPositionAndRotation</c> + <c>AddComponent&lt;ParticleSystem&gt;()</c>.
        /// </summary>
        public static ParticleSystem TakeParticleSystem(string name, Transform parent, Vector3 position, Quaternion rotation)
        {
            ParticleSystem ps = PopParticles();
            if (ps == null)
            {
                Missed++;
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(position, rotation);
                return Rendering.FrameBudget.Tracked(go.AddComponent<ParticleSystem>());
            }
            Served++;
            Activate(ps.gameObject, name, parent);
            ps.transform.SetPositionAndRotation(position, rotation);
            ps.gameObject.SetActive(true);
            return Rendering.FrameBudget.Tracked(ps);
        }

        /// <summary>Igual que el anterior, sin tocar la posicion local (queda en el origen del padre).</summary>
        public static ParticleSystem TakeParticleSystem(string name, Transform parent)
        {
            ParticleSystem ps = PopParticles();
            if (ps == null)
            {
                Missed++;
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                return Rendering.FrameBudget.Tracked(go.AddComponent<ParticleSystem>());
            }
            Served++;
            Activate(ps.gameObject, name, parent);
            ps.gameObject.SetActive(true);
            return Rendering.FrameBudget.Tracked(ps);
        }

        /// <summary>Una luz nueva (valores por defecto de Unity), hija de <paramref name="parent"/> y activa.</summary>
        public static Light TakeLight(string name, Transform parent)
        {
            Light light = null;
            while (lights.Count > 0 && light == null) light = lights.Pop();
            if (light == null)
            {
                Missed++;
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                return go.AddComponent<Light>();
            }
            Served++;
            Activate(light.gameObject, name, parent);
            light.gameObject.SetActive(true);
            return light;
        }

        /// <summary>Crea objetos para la reserva (lo llama el runner cada cuadro).</summary>
        internal static void Refill()
        {
            if (stock == null) return;
            int budget = Time.unscaledTime < boostUntil ? ChargeRefillPerFrame : IdleRefillPerFrame;
            while (budget > 0 && particles.Count < particleTarget)
            {
                particles.Push(NewInStock<ParticleSystem>("VfxReserva"));
                budget--;
            }
            if (budget > 0 && lights.Count < LightStock) lights.Push(NewInStock<Light>("LuzReserva"));
        }

        private static ParticleSystem PopParticles()
        {
            if (!Application.isPlaying) return null;
            Ensure();
            ParticleSystem ps = null;
            // Un cambio de escena no destruye la reserva (DontDestroyOnLoad), pero se descarta cualquier objeto ya destruido.
            while (particles.Count > 0 && ps == null) ps = particles.Pop();
            return ps;
        }

        private static T NewInStock<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.transform.SetParent(stock, false);
            return go.AddComponent<T>();
        }

        /// <summary>Saca el objeto de la reserva con su nombre y padre definitivos (sigue apagado: lo prende quien lo entrega).</summary>
        private static void Activate(GameObject go, string name, Transform parent)
        {
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
        }
    }
}
