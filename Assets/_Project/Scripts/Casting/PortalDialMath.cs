using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Casting
{
    /// <summary>
    /// Anillos de un portal (Windowway): cada portal tiene N anillos concéntricos que giran. El de afuera lleva todos los
    /// sigilos de portals.json y cada uno de los de adentro todos los signos. El símbolo que queda arriba (bajo la marca) es el
    /// elegido. Si la combinación es la identidad de OTRO portal, la ruta se abre. Lógica pura: la usan el builder del mapa
    /// (dónde grabar cada símbolo) y <c>PortalDials</c> (qué está elegido).
    /// Convención de ángulos: grados en el plano local XY del anillo visto de frente, antihorario desde +X. La ranura k queda
    /// en <c>90 - k·paso</c> con el anillo en 0, y girar el anillo +θ (antihorario) sube a la marca la ranura <c>θ/paso</c>.
    /// </summary>
    public static class PortalDialMath
    {
        /// <summary>Ángulo de la marca (arriba).</summary>
        public const float TopDeg = 90f;

        /// <summary>Símbolos de cada anillo: [0] = sigilos, [1..] = signos (todos los anillos de signos son iguales).</summary>
        public readonly struct DialLayout
        {
            public readonly string[] Sigils;
            public readonly string[] Signs;
            /// <summary>1 anillo de sigilos + tantos de signos como la identidad más larga.</summary>
            public readonly int RingCount;

            public DialLayout(string[] sigils, string[] signs, int ringCount)
            {
                Sigils = sigils;
                Signs = signs;
                RingCount = ringCount;
            }

            /// <summary>Símbolos del anillo <paramref name="ring"/> (0 = sigilos).</summary>
            public string[] Slots(int ring) => ring == 0 ? Sigils : Signs;
        }

        /// <summary>
        /// Arma los anillos a partir de las identidades: sigilos y signos sin repetir, en orden de aparición (estable mientras no
        /// cambie portals.json, así el builder y el juego coinciden).
        /// </summary>
        public static DialLayout Layout(IReadOnlyList<PortalIdentity> identities)
        {
            var sigils = new List<string>(8);
            var signs = new List<string>(16);
            int maxSigns = 0;
            if (identities != null)
            {
                for (int i = 0; i < identities.Count; i++)
                {
                    PortalIdentity id = identities[i];
                    if (!id.IsValid) continue;
                    if (!sigils.Contains(id.Sigil)) sigils.Add(id.Sigil);
                    for (int s = 0; s < id.Signs.Length; s++)
                        if (!signs.Contains(id.Signs[s])) signs.Add(id.Signs[s]);
                    if (id.Signs.Length > maxSigns) maxSigns = id.Signs.Length;
                }
            }
            return new DialLayout(sigils.ToArray(), signs.ToArray(), sigils.Count > 0 ? 1 + maxSigns : 0);
        }

        /// <summary>Grados entre ranuras de un anillo de <paramref name="slots"/> símbolos.</summary>
        public static float Step(int slots) => slots > 0 ? 360f / slots : 360f;

        /// <summary>Ángulo (anillo en reposo) donde se graba la ranura <paramref name="slot"/>.</summary>
        public static float SlotAngle(int slot, int slots) => TopDeg - slot * Step(slots);

        /// <summary>Ranura que queda bajo la marca con el anillo girado <paramref name="ringDeg"/> grados.</summary>
        public static int SelectedSlot(float ringDeg, int slots)
        {
            if (slots <= 0) return -1;
            int k = Mathf.RoundToInt(ringDeg / Step(slots));
            return ((k % slots) + slots) % slots;
        }

        /// <summary>Giro del anillo que deja la ranura <paramref name="slot"/> bajo la marca (en [0, 360)).</summary>
        public static float AngleFor(int slot, int slots) => slots > 0 ? Mathf.Repeat(slot * Step(slots), 360f) : 0f;

        /// <summary>Ángulo encajado más cercano (múltiplo del paso), sin dar vueltas de más.</summary>
        public static float Snap(float ringDeg, int slots)
        {
            float step = Step(slots);
            return Mathf.Round(ringDeg / step) * step;
        }

        /// <summary>
        /// Giro equivalente a <paramref name="targetDeg"/> más cercano a <paramref name="fromDeg"/> (para animar por el camino
        /// corto al volver al código).
        /// </summary>
        public static float Nearest(float fromDeg, float targetDeg) => fromDeg + Mathf.DeltaAngle(fromDeg, targetDeg);

        /// <summary>
        /// Ranuras por defecto de un portal (su propia identidad): [0] = su sigilo, [1..] = sus signos en orden. -1 si falta.
        /// <paramref name="result"/> debe tener <see cref="DialLayout.RingCount"/> lugares.
        /// </summary>
        public static bool DefaultSlots(in DialLayout layout, PortalIdentity identity, int[] result)
        {
            if (result == null || result.Length < layout.RingCount || !identity.IsValid) return false;
            result[0] = System.Array.IndexOf(layout.Sigils, identity.Sigil);
            for (int r = 1; r < layout.RingCount; r++)
                result[r] = r - 1 < identity.Signs.Length ? System.Array.IndexOf(layout.Signs, identity.Signs[r - 1]) : -1;
            return result[0] >= 0;
        }

        /// <summary>
        /// Índice (en <paramref name="identities"/>) del portal cuya identidad forman las ranuras elegidas, o -1. Los signos no
        /// importan en qué anillo estén (la identidad es un conjunto); los anillos de signos que sobran deben quedar en un signo
        /// que no repita. No aloca.
        /// </summary>
        public static int Match(in DialLayout layout, int[] selected, IReadOnlyList<PortalIdentity> identities)
        {
            if (selected == null || identities == null || layout.RingCount == 0 || selected.Length < layout.RingCount) return -1;
            if (selected[0] < 0 || selected[0] >= layout.Sigils.Length) return -1;
            string sigil = layout.Sigils[selected[0]];
            for (int i = 0; i < identities.Count; i++)
            {
                PortalIdentity id = identities[i];
                if (!id.IsValid || id.Sigil != sigil || id.Signs.Length != layout.RingCount - 1) continue;
                if (SignsMatch(layout, selected, id.Signs)) return i;
            }
            return -1;
        }

        private static bool SignsMatch(in DialLayout layout, int[] selected, string[] signs)
        {
            // Cada signo de la identidad tiene que estar en algún anillo, y cada anillo en algún signo (sin repetir anillo).
            for (int r = 1; r < layout.RingCount; r++)
            {
                int slot = selected[r];
                if (slot < 0 || slot >= layout.Signs.Length) return false;
                string s = layout.Signs[slot];
                int need = 0, have = 0;
                for (int j = 0; j < signs.Length; j++) if (signs[j] == s) need++;
                for (int q = 1; q < layout.RingCount; q++) if (selected[q] == slot) have++;
                if (need != have) return false;
            }
            return true;
        }
    }
}
