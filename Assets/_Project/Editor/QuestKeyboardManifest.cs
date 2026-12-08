using System.IO;
using UnityEditor.Android;
using UnityEngine;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Teclado del sistema del Quest (multijugador: nombre y código de sala). El paquete OpenXR ya prende el overlay en la boot config
    /// (<c>xr-keyboard-overlay-enabled</c>), pero el sistema solo muestra el teclado si el manifest declara
    /// <c>oculus.software.overlay_keyboard</c>. Este paso lo agrega al manifest que genera Gradle (no se edita ningún .xml del proyecto).
    /// En builds que no son de Android no corre. <c>required="false"</c>: el APK se sigue instalando aunque el visor no lo tenga.
    /// </summary>
    public sealed class QuestKeyboardManifest : IPostGenerateGradleAndroidProject
    {
        public const string Feature = "<uses-feature android:name=\"oculus.software.overlay_keyboard\" android:required=\"false\" />";

        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string manifest = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifest)) { Debug.LogWarning("[Quest] No encuentro el manifest para el teclado del sistema: " + manifest); return; }
            string xml = File.ReadAllText(manifest);
            string patched = Inject(xml);
            if (patched == xml) return;
            File.WriteAllText(manifest, patched);
            Debug.Log("[Quest] Manifest: teclado del sistema habilitado (oculus.software.overlay_keyboard).");
        }

        /// <summary>Agrega la línea después de la etiqueta de apertura de &lt;manifest&gt; si falta (puro, con test).</summary>
        public static string Inject(string xml)
        {
            if (string.IsNullOrEmpty(xml) || xml.Contains("oculus.software.overlay_keyboard")) return xml;
            int open = xml.IndexOf("<manifest", System.StringComparison.Ordinal);
            if (open < 0) return xml;
            int end = xml.IndexOf('>', open);
            if (end < 0) return xml;
            return xml.Substring(0, end + 1) + "\n  " + Feature + xml.Substring(end + 1);
        }
    }
}
