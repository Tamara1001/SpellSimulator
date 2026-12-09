using UnityEngine;
using SpellSimulator.Learning;
using SpellSimulator.Player;
using SpellSimulator.UI;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Chequeo del smoke para el libro abierto en la mano (VR, <see cref="VrHeldBook"/>), sin visor: abre un libro real de la escena
    /// en una mano de prueba delante de la camara (a la distancia de lectura) y revisa que el libro del atril se oculte, que pasar la
    /// hoja cambie el texto, que la letra del cuerpo ocupe al menos <see cref="HeldBookMath.MinCapDegrees"/>, que en la ultima hoja
    /// aparezca «Aprender» y llame a su accion (una de prueba: no aprende de verdad), que «Ver en panel» lo pase al lector de siempre
    /// y que al cerrar el libro vuelva a su lugar.
    /// </summary>
    public static class HarnessHeldBook
    {
        /// <summary>Distancia (m) de los ojos al libro en la mano (brazo doblado, leyendo).</summary>
        public const float ReadingDistance = 0.4f;

        /// <summary>
        /// En Play: abre un libro real en una mano de prueba frente a la camara y guarda cuatro capturas en <paramref name="dir"/>
        /// (portada, hoja con glifo, hoja a mitad de camino y ultima hoja con «Aprender»). Es sincronico: renderiza con una camara propia
        /// (<see cref="HarnessCapture"/>), asi que no depende de la Game View ni de que el Editor tenga el foco. Devuelve el informe.
        /// </summary>
        public static string CaptureAll(string dir)
        {
            if (!Application.isPlaying) { Debug.LogWarning("[LibroVR] CaptureAll va en Play."); return "no esta en Play"; }
            Debug.Log("[LibroVR] capturas: empezando en " + dir);
            LibraryBook book = null;
            foreach (LibraryBook b in Object.FindObjectsByType<LibraryBook>(FindObjectsSortMode.None))
            {
                if (b.HarnessPages() == null) continue;
                book = b;
                if (b.BookId == "wind-primer") break;
            }
            Camera cam = Camera.main;
            if (book == null || cam == null) { Debug.LogWarning("[LibroVR] sin libro o sin camara"); return "sin libro o sin camara"; }

            var hand = new GameObject("ManoDeCaptura").transform;
            try
            {
                hand.position = cam.transform.position + cam.transform.forward * ReadingDistance - Vector3.up * (VrHeldBook.PageHeight / 2f + 0.035f);
                if (!VrHeldBook.Open(book.gameObject, "Captura", new Color(0.45f, 0.3f, 0.6f), book.HarnessPages(), () => { }, hand, false))
                    return "no abrio";
                VrHeldBook held = VrHeldBook.Current;
                Vector3 eye = cam.transform.position;

                Shot(dir, "portada", eye, held);
                held.Turn(1);
                held.FinishTurnNow();
                Shot(dir, "glifo", eye, held);
                string report = $"mayusculas {held.MeasureCapHeight() * 1000f:F1} mm";
                held.Turn(1);
                held.HoldLeafForHarness(110f);
                Shot(dir, "pasando", eye, held);
                held.FinishTurnNow();
                for (int i = 0; i < 40 && held.Spread < held.SpreadCount - 1; i++) { held.Turn(1); held.FinishTurnNow(); }
                Shot(dir, "aprender", eye, held);
                Debug.Log($"[LibroVR] capturas listas en {dir} ({report})");
                return report;
            }
            finally
            {
                if (VrHeldBook.IsReading) VrHeldBook.Current.Close();
                Object.Destroy(hand.gameObject);
            }
        }

        private static void Shot(string dir, string name, Vector3 eye, VrHeldBook held)
        {
            // HarnessCapture usa el plano cercano por defecto (0,3 m) y la hoja levantada se acerca a los ojos: se captura desde 1,6 veces
            // la distancia de lectura, con menos campo de vision para que el libro ocupe lo mismo en la imagen.
            Vector3 from = held.Root.position + (eye - held.Root.position) * 1.6f;
            HarnessCapture.Capture(System.IO.Path.Combine(dir, $"libro_vr_{name}.png"), from, held.Root.position, 960, 720, 36f);
        }

        /// <summary>Devuelve null si pasa o el motivo del fallo; <paramref name="report"/> trae lo medido.</summary>
        public static string Run(out string report)
        {
            report = "";
            LibraryBook book = null;
            foreach (LibraryBook b in Object.FindObjectsByType<LibraryBook>(FindObjectsSortMode.None))
            {
                if (b.HarnessPages() == null) continue;
                book = b;
                if (b.BookId == "wind-primer") break;   // libro con glifos: ilustracion a la izquierda
            }
            if (book == null) return "libro en la mano: no hay ningun LibraryBook con paginas";
            Camera cam = Camera.main;
            if (cam == null) return "libro en la mano: no hay camara";

            // Libros abiertos en los atriles (libros23): cada libro sin Rigidbody tiene el suyo, abierto en la primera doble pagina,
            // acostado sobre la tabla; pasa la hoja con el stick y con el barrido.
            string lecternFail = null;
            int lecternCount = 0;
            foreach (LibraryBook b in Object.FindObjectsByType<LibraryBook>(FindObjectsSortMode.None))
            {
                if (b.HarnessPages() == null || b.TryGetComponent<Rigidbody>(out _)) continue;
                VrHeldBook view = b.LecternView;
                if (view == null) { lecternFail = $"el libro {b.BookId} del atril no esta abierto"; break; }
                lecternCount++;
                Renderer closed = b.GetComponent<Renderer>();
                bool closedHidden = closed == null || !closed.enabled;
                bool lying = view.Root.forward.y < -0.3f && Vector3.Distance(view.Root.position, b.transform.position) < 0.06f;
                bool first = view.Spread == 0 && view.Root.gameObject.activeInHierarchy;
                view.Turn(1);
                view.FinishTurnNow();
                bool stick = view.SpreadCount < 2 || view.Spread == 1;
                bool swipeBack = view.SpreadCount < 2 || (view.HarnessSwipe(false) == -1 && view.Spread == 0);
                bool swipeNext = view.SpreadCount < 2 || (view.HarnessSwipe(true) == 1 && view.Spread == 1);
                view.Turn(-1);
                view.FinishTurnNow();
                if (!closedHidden || !lying || !first || !stick || !swipeBack || !swipeNext)
                {
                    lecternFail = $"libro {b.BookId} en el atril (cerrado oculto {closedHidden}, acostado en la tabla {lying}, primera hoja {first}, " +
                                  $"stick {stick}, barrido atras {swipeBack}, barrido adelante {swipeNext})";
                    break;
                }
            }
            if (lecternFail != null) return "libros en los atriles: " + lecternFail;
            if (lecternCount == 0) return "libros en los atriles: no hay ninguno abierto";

            var hand = new GameObject("ManoDePrueba").transform;
            try
            {
                // La mano bajo el libro, de modo que el centro de las hojas quede a la distancia de lectura frente a los ojos.
                hand.position = cam.transform.position + cam.transform.forward * ReadingDistance - Vector3.up * (VrHeldBook.PageHeight / 2f + 0.035f);
                bool learnCalled = false;
                var pages = book.HarnessPages();
                if (!VrHeldBook.Open(book.gameObject, "Libro de prueba", Color.red, pages, () => learnCalled = true, hand, false))
                    return "libro en la mano: no abrio";
                VrHeldBook held = VrHeldBook.Current;
                if (held == null) return "libro en la mano: abrio pero no esta en la mano";
                Renderer bookRenderer = book.GetComponent<Renderer>();
                VrHeldBook lecternView = book.LecternView;
                // Con libro de atril (libros23) el cerrado ya no se ve nunca: lo que se esconde y vuelve es el abierto del atril.
                bool hidden = (bookRenderer == null || !bookRenderer.enabled) && (lecternView == null || lecternView.LecternAway);
                bool inHand = held.Root != null && held.Root.parent == hand;

                string firstText = held.BodyText;
                int firstSub = held.BodySubPage;
                held.Turn(1);
                held.FinishTurnNow();
                bool turned = held.Spread == 1 && (held.BodyText != firstText || held.BodySubPage != firstSub);

                // Hojear con la otra mano (hojear18): agarrar el borde y soltar antes de la mitad = vuelve; pasada la mitad = pasa.
                bool backHeld = held.HarnessDragTo(false, 0f, 120f) && held.Spread == 1;
                bool backDone = held.HarnessDragTo(false, 1f, 30f) && held.Spread == 0;
                bool nextHeld = held.HarnessDragTo(true, -1f, 60f) && held.Spread == 0;
                bool nextDone = held.HarnessDragTo(true, -1f, 130f) && held.Spread == 1;
                bool dragged = backHeld && backDone && nextHeld && nextDone;

                float cap = held.MeasureCapHeight();
                float distance = Vector3.Distance(cam.transform.position, held.Root.position);
                float degrees = HeldBookMath.VisualDegrees(cap, distance);

                while (held.Spread < held.SpreadCount - 1)
                {
                    int before = held.Spread;
                    held.Turn(1);
                    held.FinishTurnNow();
                    if (held.Spread == before) break;
                }
                bool learnShown = held.LearnVisible;
                held.PressLearn();
                bool learnHidden = !held.LearnVisible;

                held.Turn(-1);
                held.FinishTurnNow();
                held.ShowAsPanel();
                bool panel = !VrHeldBook.IsReading && BookReaderUI.IsOpen;
                BookReaderUI.CloseReader();
                bool restored = lecternView != null ? !lecternView.LecternAway : bookRenderer == null || bookRenderer.enabled;

                report = $"{lecternCount} libros abiertos en atriles; {held.SpreadCount} dobles paginas ({pages.Count} del lector), mayusculas {cap * 1000f:F1} mm a {distance:F2} m = {degrees:F2} grados";
                if (!hidden || !inHand) return $"libro en la mano: el libro del atril no se oculto o no quedo en la mano (oculto {hidden}, en la mano {inHand})";
                if (!turned) return "libro en la mano: pasar la hoja no cambio el texto";
                if (!dragged) return $"libro en la mano: arrastrar la hoja (atras sin pasar {backHeld}, atras {backDone}, adelante sin pasar {nextHeld}, adelante {nextDone})";
                if (degrees < HeldBookMath.MinCapDegrees) return $"libro en la mano: letra chica ({degrees:F2} grados, minimo {HeldBookMath.MinCapDegrees})";
                if (!learnShown || !learnCalled || !learnHidden) return $"libro en la mano: «Aprender» (visible {learnShown}, llamo {learnCalled}, se oculto {learnHidden})";
                if (!panel) return "libro en la mano: «Ver en panel» no abrio el lector";
                if (!restored) return "libro en la mano: al cerrar, el libro del atril no volvio";
                return null;
            }
            finally
            {
                if (VrHeldBook.IsReading) VrHeldBook.Current.Close();
                if (BookReaderUI.IsOpen) BookReaderUI.CloseReader();
                Object.Destroy(hand.gameObject);
            }
        }
    }
}
