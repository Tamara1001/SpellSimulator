using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using SpellSimulator.EditorTools;

// Tanda hud-glifos11: chequeo puntual + 2 capturas, para la PC1. Correr en EDIT (escena Pradera abierta, después del Build), sin Play.
// 1) Recorre TODOS los textos TMP de la escena (también los inactivos): cuenta los que siguen con overflow Ellipsis y los caracteres
//    que no tiene su fuente ni sus fuentes de respaldo (lo que saldría como □). Tiene que dar «elipsis=0 faltan=0».
// 2) Captura los dos tableros de pie del laboratorio (su texto de ayuda decía «◀ ▶»; ahora «las flechas»):
//    Docs/Capturas/hud/glifos11_panel_avanzado.png y glifos11_panel_entorno.png. Rutas relativas, sin reflexión.
// Log: "[GlifosTmp] textos=N elipsis=E faltan=F | <objeto>: <caracteres> | …".
internal class CommandScript : IRunCommand
{
    const string Dir = "Docs/Capturas/hud/";
    static readonly Regex Tags = new Regex("<[^>]*>");

    public void Execute(ExecutionResult result)
    {
        var report = new StringBuilder();
        int total = 0, ellipsis = 0, missingCount = 0;
        foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            total++;
            if (t.overflowMode == TextOverflowModes.Ellipsis)
            {
                ellipsis++;
                if (ellipsis <= 5) report.Append(" | elipsis: ").Append(Path(t.transform));
            }
            TMP_FontAsset font = t.font != null ? t.font : TMP_Settings.defaultFontAsset;
            string text = t.text;
            if (font == null || string.IsNullOrEmpty(text)) continue;
            string plain = Tags.Replace(text, "").Replace("\n", "").Replace("\r", "").Replace("\t", "");
            if (plain.Length == 0) continue;
            if (!font.HasCharacters(plain, out uint[] missing, true, false) && missing != null && missing.Length > 0)
            {
                missingCount++;
                if (missingCount <= 10)
                {
                    report.Append(" | ").Append(Path(t.transform)).Append(" [").Append(font.name).Append("]: ");
                    foreach (uint c in missing) report.Append(char.ConvertFromUtf32((int)c)).Append(" U+").Append(c.ToString("X4")).Append(' ');
                }
            }
        }

        System.IO.Directory.CreateDirectory(Dir);
        string shots = Shot("LabPanel_Advanced", Dir + "glifos11_panel_avanzado.png") + Shot("LabPanel_Environment", Dir + "glifos11_panel_entorno.png");
        string line = "[GlifosTmp] textos=" + total + " elipsis=" + ellipsis + " faltan=" + missingCount + report + shots;
        if (ellipsis == 0 && missingCount == 0) result.Log(line); else result.LogError(line);
    }

    // Encuadra el tablero de frente, a 0,9 m, mirando su centro, del lado que da al banco (su padre): ahí está quien lo lee.
    static string Shot(string name, string path)
    {
        GameObject go = GameObject.Find(name);
        if (go == null) return " | no está " + name;
        Bounds b = new Bounds(go.transform.position, Vector3.zero);
        foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        Vector3 forward = go.transform.forward;
        Vector3 reader = go.transform.parent != null ? go.transform.parent.position : b.center - forward;
        Vector3 a = b.center + forward * 0.9f, c = b.center - forward * 0.9f;
        Vector3 from = (a - reader).sqrMagnitude < (c - reader).sqrMagnitude ? a : c;
        HarnessCapture.Capture(path, from + Vector3.up * 0.05f, b.center, 1280, 960, 60f);
        return " | captura " + path;
    }

    static string Path(Transform t) => t.parent != null ? t.parent.name + "/" + t.name : t.name;
}
