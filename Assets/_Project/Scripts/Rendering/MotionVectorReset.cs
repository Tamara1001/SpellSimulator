using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// spacewarp (KI-253): algo que salta de lugar (reaparece, se teletransporta, se pega a la mano) no debe aportar el salto como
    /// movimiento: Application SpaceWarp lo estiraría en el cuadro inventado (una estela). <see cref="Reset"/> deja sus renderers en
    /// <see cref="MotionVectorGenerationMode.ForceNoMotion"/> el cuadro del salto y el siguiente (el pase XRMotionVectors usa entonces la
    /// matriz actual como anterior: queda solo el movimiento de la cámara) y después vuelve al modo que tenían. Solo con SpaceWarp
    /// corriendo; si no, no hace nada (en PC el motion blur sigue como siempre). No se llama por cuadro: solo en los saltos.
    /// </summary>
    public static class MotionVectorReset
    {
        private struct Entry
        {
            public Renderer Renderer;
            public MotionVectorGenerationMode Mode;
            public int Until;
        }

        private static readonly List<Entry> Entries = new List<Entry>(32);
        private static readonly List<Renderer> Scratch = new List<Renderer>(32);

        /// <summary>El objeto (y sus hijos) saltó este cuadro.</summary>
        public static void Reset(GameObject go)
        {
            if (go == null || !AppSpaceWarp.Active) return;
            go.GetComponentsInChildren(false, Scratch);
            int until = Time.frameCount + AppSpaceWarpMath.CutFrames;
            for (int i = 0; i < Scratch.Count; i++)
            {
                Renderer r = Scratch[i];
                int k = IndexOf(r);
                if (k >= 0)
                {
                    Entry e = Entries[k];
                    e.Until = until;
                    Entries[k] = e;
                    continue;
                }
                Entries.Add(new Entry { Renderer = r, Mode = r.motionVectorGenerationMode, Until = until });
                r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            }
            Scratch.Clear();
        }

        /// <summary>Vuelve al modo de antes lo que ya cumplió sus cuadros (lo llama <see cref="AppSpaceWarp"/> en LateUpdate).</summary>
        internal static void Tick()
        {
            int frame = Time.frameCount;
            for (int i = Entries.Count - 1; i >= 0; i--)
            {
                Entry e = Entries[i];
                if (e.Renderer != null && frame < e.Until) continue;
                if (e.Renderer != null) e.Renderer.motionVectorGenerationMode = e.Mode;
                Entries.RemoveAt(i);
            }
        }

        private static int IndexOf(Renderer r)
        {
            for (int i = 0; i < Entries.Count; i++) if (Entries[i].Renderer == r) return i;
            return -1;
        }
    }
}
