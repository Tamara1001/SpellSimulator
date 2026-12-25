// Programa de Tools/Offline/mapa_textura.mjs: arma las zonas desde un .tsv y llama al pintor del proyecto.
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Reflection;
using UnityEngine; using SpellSimulator.EditorTools.Map; using SpellSimulator.World.Map;
static class Program {
  static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
  static int Main(string[] a) {
    AppDomain.CurrentDomain.AssemblyResolve += (s, e) => { foreach (var d in new[] { a[3], a[4] }) { var p = Path.Combine(d, new AssemblyName(e.Name).Name + ".dll"); if (File.Exists(p)) return Assembly.LoadFrom(p); } return null; };
    Run(a); return 0; }
  static void Run(string[] a) {
    var zones = new List<MapBoardPaint.Entry>(); var portals = new List<MapBoardPaint.Entry>();
    foreach (var line in File.ReadAllLines(a[0])) {
      var c = line.Split('\t');
      if (c[0] == "glyph") {
        var strokes = new List<List<Vector2>>();
        for (int i = 1; i < c.Length; i++) { var s = new List<Vector2>(); foreach (var p in c[i].Split(' ')) { var q = p.Split(','); s.Add(new Vector2(F(q[0]), F(q[1]))); } strokes.Add(s); }
        portals[portals.Count - 1].Code.Add(strokes); continue; }
      int rgb = int.Parse(c[4].Substring(1), NumberStyles.HexNumber);
      (c[0] == "zones" ? zones : portals).Add(new MapBoardPaint.Entry { Name = c[1], World = new Vector2(F(c[2]), F(c[3])), Color = new Color((rgb >> 16) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f) }); }
    var clock = System.Diagnostics.Stopwatch.StartNew();
    var image = MapBoardPaint.Render(zones.ToArray(), portals.ToArray(), MapBoardSites.All, SdfFontSheet.Parse(File.ReadAllText(a[1])));
    var png = FlatPainter.EncodePng(image, MapBoardAtlas.Size); File.WriteAllBytes(a[2], png);
    var meta = a[2] + ".meta"; if (File.Exists(meta)) File.WriteAllText(meta, System.Text.RegularExpressions.Regex.Replace(File.ReadAllText(meta), "(?m)^  userData:.*$",
      "  userData: " + MapBoardPaint.Signature(zones.ToArray(), portals.ToArray(), MapBoardSites.All, a[5])));
    Console.WriteLine($"{a[2]}: {zones.Count} zonas, {portals.Count} portales, {png.Length / 1024} KB, {clock.ElapsedMilliseconds} ms"); } }
