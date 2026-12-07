#pragma warning disable CS0618 // BuildReport.packedAssets puede figurar como obsoleto segun la version del Editor.
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace SpellSimulator.EditorTools.Quest
{
    /// <summary>
    /// Escribe el desglose de peso de una build (KI-166): archivos mas grandes del paquete, peso por tipo de asset y los
    /// assets mas pesados. Se llama desde <see cref="QuestBuild"/> y deja <c>Logs/build-size.txt</c>.
    /// Solo lee el <see cref="BuildReport"/>; no toca ningun asset.
    /// </summary>
    public static class BuildSizeReport
    {
        private const int TopFiles = 25;
        private const int TopAssets = 80;

        public static void Write(BuildReport report, string path)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"total={report.summary.totalSize / (1024.0 * 1024.0):0.0} MB resultado={report.summary.result}");

            sb.AppendLine();
            sb.AppendLine($"== Archivos mas grandes del paquete (top {TopFiles}) ==");
            foreach (var f in report.GetFiles().OrderByDescending(x => x.size).Take(TopFiles))
                sb.AppendLine($"{Mb(f.size),9:0.0} MB  {f.role,-24} {f.path}");

            var rows = report.packedAssets
                .SelectMany(p => p.contents)
                .Select(c => (type: c.type != null ? c.type.Name : "?", size: c.packedSize, path: c.sourceAssetPath))
                .ToList();

            sb.AppendLine();
            sb.AppendLine("== Peso por tipo de asset ==");
            foreach (var g in rows.GroupBy(r => r.type).OrderByDescending(g => g.Sum(r => (long)r.size)))
                sb.AppendLine($"{Mb((ulong)g.Sum(r => (long)r.size)),9:0.0} MB  {g.Count(),6} objetos  {g.Key}");

            sb.AppendLine();
            sb.AppendLine("== Peso por carpeta de origen (2 niveles) ==");
            foreach (var g in rows.GroupBy(r => Folder(r.path)).OrderByDescending(g => g.Sum(r => (long)r.size)).Take(40))
                sb.AppendLine($"{Mb((ulong)g.Sum(r => (long)r.size)),9:0.0} MB  {g.Key}");

            sb.AppendLine();
            sb.AppendLine($"== Assets mas pesados (top {TopAssets}) ==");
            foreach (var g in rows.Where(r => !string.IsNullOrEmpty(r.path))
                                  .GroupBy(r => r.path)
                                  .OrderByDescending(g => g.Sum(r => (long)r.size)).Take(TopAssets))
                sb.AppendLine($"{Mb((ulong)g.Sum(r => (long)r.size)),9:0.0} MB  {g.Key}");

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, sb.ToString());
        }

        private static double Mb(ulong bytes) => bytes / (1024.0 * 1024.0);

        private static string Folder(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return "(sin origen: shaders compilados, recursos internos)";
            var parts = assetPath.Split('/');
            return parts.Length <= 2 ? assetPath : parts[0] + "/" + parts[1] + (parts.Length > 3 ? "/" + parts[2] : "");
        }
    }
}
