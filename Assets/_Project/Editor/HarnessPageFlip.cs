using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Player;
using SpellSimulator.World;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Chequeo del smoke para hojear un cuaderno con la otra mano (hojear18, <see cref="VrPageFlip"/>), sin visor: toma un cuaderno de
    /// la escena con 2 hojas o mas y simula agarrar el borde y soltar antes y despues de la mitad, hacia adelante y hacia atras.
    /// Revisa que el cuaderno quede en la pagina que corresponde, que la hoja doblada se vea mientras se arrastra y que al terminar
    /// se esconda. En PC el componente no existe (lo agrega el interactor en VR): se crea uno de prueba y se destruye al final.
    /// </summary>
    public static class HarnessPageFlip
    {
        /// <summary>Devuelve null si pasa o el motivo del fallo; <paramref name="report"/> trae lo que se probo.</summary>
        public static string Run(out string report)
        {
            report = "";
            NotebookPages notebook = null;
            foreach (NotebookPages n in Object.FindObjectsByType<NotebookPages>(FindObjectsSortMode.None))
                if (n.PageCount >= 2 && n.GetComponent<DrawingCanvas>() != null && n.GetComponent<DrawingCanvas>().GetRenderTexture() != null) { notebook = n; break; }
            if (notebook == null) return "hojear: no hay un cuaderno con 2 hojas o mas";

            var interactor = Object.FindFirstObjectByType<PlayerInteractor>();
            var reader = Object.FindFirstObjectByType<PlayerInputReader>();
            if (interactor == null || reader == null) return "hojear: no hay jugador";

            VrPageFlip flip = VrPageFlip.Instance;
            GameObject temp = null;
            if (flip == null)
            {
                temp = new GameObject("HojearDePrueba");
                flip = temp.AddComponent<VrPageFlip>();
                flip.Init(interactor, reader);
            }
            int startPage = notebook.Page;
            try
            {
                while (notebook.Page > 0) notebook.Turn(-1);
                GameObject go = notebook.gameObject;

                // Adelante, soltar a 60 grados: vuelve a la primera.
                bool began = flip.HarnessBegin(go, true);
                bool underNext = notebook.Page == 1; // mientras se arrastra, el cuaderno ya muestra la siguiente debajo
                Transform leaf = temp != null ? temp.transform.Find("HojaDeCuaderno") : flip.transform.Find("HojaDeCuaderno");
                if (leaf == null) leaf = go.transform.Find("HojaDeCuaderno");
                bool leafShown = leaf != null && leaf.gameObject.activeInHierarchy;
                flip.HarnessReleaseAt(60f);
                bool nextHeld = began && notebook.Page == 0;
                bool leafHidden = leaf == null || !leaf.gameObject.activeInHierarchy;

                // Adelante, soltar a 130: pasa a la segunda.
                bool nextDone = flip.HarnessBegin(go, true);
                flip.HarnessReleaseAt(130f);
                nextDone &= notebook.Page == 1;

                // Atras, soltar a 120: se queda en la segunda; soltar a 30: vuelve a la primera.
                bool backHeld = flip.HarnessBegin(go, false);
                flip.HarnessReleaseAt(120f);
                backHeld &= notebook.Page == 1;
                bool backDone = flip.HarnessBegin(go, false);
                flip.HarnessReleaseAt(30f);
                backDone &= notebook.Page == 0;

                // En la primera hoja no hay anterior.
                bool noPrevious = !flip.HarnessBegin(go, false);

                // Pestañas de colores (hojear18b): una por hoja; el rayo que apunta a la última la elige y saltar la deja en esa hoja.
                var tabs = go.GetComponent<NotebookTabs>();
                int last = notebook.PageCount - 1;
                bool tabPicked = false, tabJumped = false;
                if (tabs != null)
                {
                    Vector3 s = go.transform.localScale;
                    NotebookTabsMath.Layout(last, notebook.PageCount, s.x, s.y * 0.5f, tabs.Round, out float tx, out float ty, out _);
                    Vector3 target = go.transform.TransformPoint(new Vector3(tx / s.x, (ty + 0.008f) / s.y, NotebookTabs.TabZ / Mathf.Max(1e-4f, s.z)));
                    var ray = new Ray(target - go.transform.forward * 0.3f, go.transform.forward);
                    tabPicked = NotebookTabs.Pick(ray, 1f, out NotebookTabs picked, out int pickedIndex, out _) && picked == tabs && pickedIndex == last;
                    tabs.Jump(last, false);
                    tabJumped = notebook.Page == last;
                    tabs.Jump(0, false);
                }

                report = $"cuaderno «{go.name}» ({notebook.PageCount} hojas): adelante sin pasar {nextHeld}, adelante {nextDone}, atras sin pasar {backHeld}, " +
                         $"atras {backDone}, hoja visible {leafShown} y escondida {leafHidden}, debajo la siguiente {underNext}, pestañas {tabs != null} (apuntar {tabPicked}, saltar {tabJumped})";
                if (!began || !underNext) return "hojear: no empezo a pasar la hoja (o el cuaderno no mostro la siguiente debajo)";
                if (!leafShown || !leafHidden) return $"hojear: la hoja doblada (visible al arrastrar {leafShown}, escondida al terminar {leafHidden})";
                if (!nextHeld || !nextDone) return $"hojear: hacia adelante (sin pasar vuelve {nextHeld}, pasada la mitad pasa {nextDone})";
                if (!backHeld || !backDone) return $"hojear: hacia atras (sin pasar vuelve {backHeld}, pasada la mitad pasa {backDone})";
                if (!noPrevious) return "hojear: en la primera hoja dejo traer una anterior";
                if (tabs == null || !tabPicked || !tabJumped) return $"pestañas del cuaderno (hay {tabs != null}, el rayo elige la ultima {tabPicked}, salta a esa hoja {tabJumped})";
                return null;
            }
            finally
            {
                if (VrPageFlip.Busy) flip.HarnessReleaseAt(0f);
                while (notebook.Page < startPage) notebook.Turn(1);
                while (notebook.Page > startPage) notebook.Turn(-1);
                if (temp != null) Object.Destroy(temp);
            }
        }
    }
}
