using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Learning;
using SpellSimulator.UI;

// Capturas de KI-208 (sellos en los libros) y KI-209 (grimorio): correr EN PLAY, con Unity_RunCommand (Title «Capturas KI-208/209»).
// Va sacando capturas de pantalla con EditorApplication.update durante ~40 s; al final escribe «[KI208] listo» en la consola.
// Lee dos libros para tener glifos ralos y hechizos de cristal, y al terminar devuelve descubrimientos.json como estaba
// (el estado en memoria queda cambiado hasta salir de Play).
internal class CommandScript : IRunCommand
{
    const string Dir = "Docs/Capturas/informacion/";

    public void Execute(ExecutionResult result)
    {
        var discovery = Discovery.Instance;
        if (discovery == null || Grimoire.Instance == null) { result.LogError("Falta Discovery o Grimoire: ¿está en Play?"); return; }
        string save = Discovery.SavePath;
        string backup = File.Exists(save) ? File.ReadAllText(save) : null;

        var steps = new List<(float wait, Action act)>();
        void Book(string bookId, int turns, string file)
        {
            steps.Add((0.2f, () =>
            {
                Grimoire.Instance.Close();
                LibraryBook book = Array.Find(UnityEngine.Object.FindObjectsByType<LibraryBook>(FindObjectsInactive.Include, FindObjectsSortMode.None), b => b.BookId == bookId);
                if (book == null) { Debug.LogWarning("[KI208] no está el libro " + bookId); return; }
                book.Press(); // en PC abre el lector (HarnessPages es internal y RunCommand no lo ve)
            }));
            // De a una hoja: mientras gira, el lector ignora otra vuelta.
            for (int i = 0; i < turns; i++) steps.Add((0.8f, () => BookReaderUI.Instance.Turn(1)));
            steps.Add((2.5f, () => ScreenCapture.CaptureScreenshot(Dir + file)));
            steps.Add((0.5f, () => BookReaderUI.CloseReader()));
        }
        void Page(GrimoireScreen screen, int sheet, string file)
        {
            steps.Add((0.2f, () => { if (!Grimoire.Instance.IsOpen) Grimoire.Instance.OpenFullscreen(); Grimoire.Instance.ShowScreen(screen, sheet); }));
            steps.Add((5.5f, () => ScreenCapture.CaptureScreenshot(Dir + file)));
        }

        // Libros: primera página de hechizo, primer camino y una página de glifo (cristal) para comparar.
        Book("spells-fire", 1, "KI208_libro_hechizo_fuego.png");
        Book("spells-wind", 1, "KI208_libro_hechizo_viento.png");
        Book("portals-valley", 1, "KI208_libro_camino.png");
        Book("variants", 2, "KI208_libro_glifo_cristal.png");

        // Grimoire: aprender los libros de variantes y de cristal (glifos ralos y sellos con cristal).
        steps.Add((0.2f, () =>
        {
            discovery.Read(discovery.Lore.Book("variants"));
            discovery.Read(discovery.Lore.Book("spells-crystal"));
        }));
        Page(GrimoireScreen.GlyphDetail, 0, "KI209_grimorio_glifo.png");
        for (int i = 0; i < 4; i++) Page(GrimoireScreen.SpellDetail, i, $"KI209_grimorio_hechizo_{i}.png");
        steps.Add((0.5f, () =>
        {
            Grimoire.Instance.Close();
            if (backup != null) File.WriteAllText(save, backup); else if (File.Exists(save)) File.Delete(save);
            Debug.Log("[KI208] listo: capturas en " + Dir + " (descubrimientos.json restaurado)");
        }));

        int index = 0;
        double next = EditorApplication.timeSinceStartup + steps[0].wait;
        EditorApplication.CallbackFunction tick = null;
        tick = () =>
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= tick; return; }
            if (EditorApplication.timeSinceStartup < next) return;
            try { steps[index].act(); } catch (Exception e) { Debug.LogException(e); }
            index++;
            if (index >= steps.Count) { EditorApplication.update -= tick; return; }
            next = EditorApplication.timeSinceStartup + steps[index].wait;
        };
        EditorApplication.update += tick;
        result.Log($"[KI208] {steps.Count} pasos en marcha (~40 s)");
    }
}
