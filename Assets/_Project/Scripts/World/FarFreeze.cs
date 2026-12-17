using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using SpellSimulator.Output;
using SpellSimulator.Reactions;

namespace SpellSimulator.World
{
    /// <summary>
    /// optim27a (F1, aprobado por Tamara): los objetos que se mueven (<see cref="Movable"/>) que están dormidos y a más de 40 m de todo
    /// jugador pasan a cinemáticos, y vuelven a ser dinámicos cuando alguien se acerca (35 m) o les llega un hechizo. Así la física del
    /// Quest no paga cuerpos que nadie ve: un cuerpo lejano ya no se despierta por un vecino que se acomoda ni entra al solver.
    /// <para>Qué no se congela nunca (reglas en <see cref="FarFreezeMath"/>): lo agarrado, lo que arde o se calienta, lo que ya era
    /// cinemático por otro motivo, lo que maneja la red (NetBody fuera de «simulado»), lienzos, atriles y lo fijado en el aire. En red
    /// solo corre en el anfitrión (o sin red): un cliente no simula los cuerpos compartidos; al pasar a cliente se suelta todo.</para>
    /// <para>Los que guardan el «era cinemático» de un cuerpo para devolvérselo después (NetBody, el agarre, el cristal, la rotura) llaman
    /// antes a <see cref="Thaw"/>, para no guardar un cinemático que es solo nuestro. Los hechizos (<c>MagicField</c>) también: un chorro
    /// largo que llega desde más de 40 m mueve lo que toca. El reinicio del mundo suelta todo (<see cref="ThawAll"/>).</para>
    /// Sin allocations por cuadro: revisa <see cref="BatchPerFrame"/> cuerpos por cuadro, en ronda.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class FarFreeze : MonoBehaviour
    {
        /// <summary>Cuerpos revisados por cuadro (la ronda entera de ~200 tarda unos 8 cuadros).</summary>
        public const int BatchPerFrame = 24;
        /// <summary>Cada cuánto se miran los congelados contra los hechizos vivos (s).</summary>
        public const float SpellCheckPeriod = 0.1f;

        /// <summary>Apagado: no congela nada (y suelta lo congelado). Para pruebas y para medir con y sin.</summary>
        public static bool Enabled = true;

        private static readonly List<Rigidbody> frozen = new List<Rigidbody>(256);
        private static readonly HashSet<Rigidbody> frozenSet = new HashSet<Rigidbody>();
        private static FarFreeze instance;

        private int cursor;
        private float nextSpellCheck;
        private Transform viewer;

        /// <summary>Cuántos cuerpos están congelados ahora.</summary>
        public static int FrozenCount => frozen.Count;

        /// <summary>¿Este cuerpo está congelado por lejanía?</summary>
        public static bool IsFrozen(Rigidbody rb) => rb != null && frozenSet.Contains(rb);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            frozen.Clear();
            frozenSet.Clear();
            instance = null;
            Enabled = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("FarFreeze") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<FarFreeze>();
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private static void OnSceneUnloaded(Scene scene) => PruneDestroyed();

        /// <summary>
        /// Si el cuerpo estaba congelado por lejanía, lo devuelve a dinámico (y lo despierta). Devuelve true si lo soltó. Llamarlo antes de
        /// leer <c>isKinematic</c> para guardarlo, o antes de empujar un cuerpo que podría estar lejos.
        /// </summary>
        public static bool Thaw(Rigidbody rb)
        {
            if (rb == null || !frozenSet.Remove(rb)) return false;
            int i = frozen.IndexOf(rb);
            if (i >= 0) RemoveAtSwap(i);
            rb.isKinematic = false;
            rb.WakeUp();
            return true;
        }

        /// <summary>Suelta todo lo congelado (reinicio del mundo, al pasar a cliente, al apagarlo).</summary>
        public static void ThawAll()
        {
            for (int i = frozen.Count - 1; i >= 0; i--)
            {
                var rb = frozen[i];
                if (rb != null) rb.isKinematic = false;
            }
            frozen.Clear();
            frozenSet.Clear();
        }

        private static void RemoveAtSwap(int i)
        {
            int last = frozen.Count - 1;
            frozen[i] = frozen[last];
            frozen.RemoveAt(last);
        }

        private static void PruneDestroyed()
        {
            for (int i = frozen.Count - 1; i >= 0; i--)
            {
                if (frozen[i] != null) continue;
                RemoveAtSwap(i);
            }
            frozenSet.RemoveWhere(IsDestroyed);
        }

        private static bool IsDestroyed(Rigidbody rb) => rb == null;

        private void Update() => Tick(BatchPerFrame, false);

        /// <summary>
        /// Solo para el smoke: una pasada entera ya (suelta lo que corresponda y mira todos los Movable). Devuelve cuántos quedaron
        /// congelados; -1 si no hay sistema (escena sin arrancar).
        /// </summary>
        public static int ScanNow()
        {
            if (instance == null) return -1;
            instance.Tick(int.MaxValue, true);
            return frozen.Count;
        }

        private void Tick(int maxBatch, bool forceSpellCheck)
        {
            // En un cliente los cuerpos compartidos los simula el anfitrión.
            if (!Enabled || Net.NetCast.IsClientOnly)
            {
                if (frozen.Count > 0) ThawAll();
                return;
            }
            float nearestFallback = ViewerSqrFallback(out bool hasViewer);

            if (forceSpellCheck || Time.unscaledTime >= nextSpellCheck)
            {
                nextSpellCheck = Time.unscaledTime + SpellCheckPeriod;
                ThawByRules(nearestFallback, hasViewer);
            }

            var all = Movable.All;
            int n = all.Count;
            if (n == 0) return;
            int batch = Mathf.Min(maxBatch, n);
            for (int k = 0; k < batch; k++)
            {
                if (cursor >= all.Count) cursor = 0;
                var m = all[cursor++];
                if (m == null) continue;
                var rb = m.Body;
                if (rb == null || frozenSet.Contains(rb)) continue;
                if (!rb.IsSleeping()) continue; // ShouldFreeze exige dormido: se evita Describe (7 TryGetComponent y la distancia)
                var b = Describe(rb, nearestFallback, hasViewer);
                if (!FarFreezeMath.ShouldFreeze(b)) continue;
                rb.isKinematic = true;   // dormido: la velocidad ya es ~0
                frozenSet.Add(rb);
                frozen.Add(rb);
            }
        }

        /// <summary>Mira todos los congelados contra los jugadores, los hechizos y lo que les pasó (los agarraron, se prendieron…).</summary>
        private void ThawByRules(float nearestFallback, bool hasViewer)
        {
            for (int i = frozen.Count - 1; i >= 0; i--)
            {
                var rb = frozen[i];
                if (rb == null) { frozenSet.Remove(rb); RemoveAtSwap(i); continue; }
                // Otro sistema ya le devolvió la física (NetBody.BecomeSimulated, un reinicio): deja de ser nuestro, sin tocarlo.
                if (!rb.isKinematic) { frozenSet.Remove(rb); RemoveAtSwap(i); continue; }
                var b = Describe(rb, nearestFallback, hasViewer);
                if (!FarFreezeMath.ShouldThaw(b)) continue;
                frozenSet.Remove(rb);
                RemoveAtSwap(i);
                // Lo tomó la red (un cliente lo agarró y el anfitrión lo maneja cinemático): ya no es nuestro, no se le cambia la física.
                if (b.NetDriven) continue;
                rb.isKinematic = false;
                rb.WakeUp();
            }
        }

        /// <summary>Distancia² a la cámara, para cuando no hay jugadores registrados (menú, pruebas). Negativa si no hay cámara.</summary>
        private float ViewerSqrFallback(out bool hasViewer)
        {
            hasViewer = false;
            if (Core.PlayerRegistry.Count > 0) return -1f;
            if (viewer == null && Camera.main != null) viewer = Camera.main.transform;
            hasViewer = viewer != null;
            return -1f;
        }

        private FarFreezeMath.Body Describe(Rigidbody rb, float nearestFallback, bool hasViewer)
        {
            Vector3 p = rb.position;
            float nearest = nearestFallback;
            if (Core.PlayerRegistry.Count > 0) Core.PlayerRegistry.Closest(p, out nearest);
            else if (hasViewer) nearest = (viewer.position - p).sqrMagnitude;

            var b = new FarFreezeMath.Body
            {
                NearestSqr = nearest,
                Sleeping = rb.IsSleeping(),
                KinematicByOthers = rb.isKinematic && !frozenSet.Contains(rb),
                InSpell = InAnySpell(p),
                Excluded = rb.TryGetComponent(out PhysicalCanvas _) || rb.TryGetComponent(out CanvasEasel _) || rb.TryGetComponent(out PinnedBody _)
            };
            if (rb.TryGetComponent(out Holdable holdable)) b.Held = holdable.IsHeld;
            if (rb.TryGetComponent(out ElementReactive reactive))
            {
                ReactiveState s = reactive.State;
                b.Reacting = s.Burning || s.Broken || s.Heat > FarFreezeMath.ReactiveHeat || reactive.Crystallized;
            }
            if (rb.TryGetComponent(out Net.NetBody net)) b.NetDriven = net.CurrentMode != Net.NetBody.Mode.Simulated || net.HeldBy != Holdable.NoOwner;
            return b;
        }

        private static bool InAnySpell(Vector3 p)
        {
            var fields = MagicField.Active;
            for (int i = 0; i < fields.Count; i++)
            {
                var f = fields[i];
                if (f == null) continue;
                Vector3 o = f.Frame.Origin;
                float reach = Mathf.Max(f.ReachRadius, f.JetReach); // agua29: el arco del agua llega mas lejos que el cono
                if (FarFreezeMath.InReach(p.x - o.x, p.y - o.y, p.z - o.z, reach)) return true;
            }
            return false;
        }

        private void OnDestroy()
        {
            if (instance == this) { ThawAll(); instance = null; }
        }
    }
}
