// Vuelca a JSON la malla del farol (WhaProps.CocoLanternInto) desde los dll de Tools/Offline/compilar.mjs, sin abrir Unity.
// Lo compila y lo corre lamina.sh. Args: <carpeta de dll> <UnityEngine> <salida.json>
using System; using System.Collections; using System.Globalization; using System.IO; using System.Linq; using System.Reflection; using System.Text;
class VolcarFarol {
  static int Main(string[] a) {
    AppDomain.CurrentDomain.AssemblyResolve += (s, e) => { var n = new AssemblyName(e.Name).Name; foreach (var d in new[] { a[0], a[1] }) { var p = Path.Combine(d, n + ".dll"); if (File.Exists(p)) return Assembly.LoadFrom(p); } return null; };
    var ed = Assembly.LoadFrom(Path.Combine(a[0], "SpellSimulator.Editor.dll")); var ue = Assembly.LoadFrom(Path.Combine(a[1], "UnityEngine.CoreModule.dll"));
    Type mesh = ed.GetType("SpellSimulator.EditorTools.Map.LowPolyMesh"), props = ed.GetType("SpellSimulator.EditorTools.Map.WhaProps"), V = ue.GetType("UnityEngine.Vector3"), C = ue.GetType("UnityEngine.Color");
    object lit = Activator.CreateInstance(C, 2.4f, 1.6f, 0.7f, 1f), zero = Activator.CreateInstance(V);
    var sb = new StringBuilder("{"); var ci = CultureInfo.InvariantCulture;
    foreach (var (name, h, chain) in new[] { ("apoyado", 0.2f, 0f), ("colgado", 0.3f, 0.12f) }) {
      object b = Activator.CreateInstance(mesh); props.GetMethod("CocoLanternInto").Invoke(null, new[] { b, zero, h, lit, (object)chain });
      Func<string, IEnumerable> f = n => (IEnumerable)mesh.GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(b);
      Func<object, string, string> c = (o, k) => ((float)o.GetType().GetField(k).GetValue(o)).ToString("R", ci);
      var P = f("vertices").Cast<object>().SelectMany(v => new[] { c(v, "x"), c(v, "y"), c(v, "z") });
      var K = f("colors").Cast<object>().SelectMany(v => new[] { c(v, "r"), c(v, "g"), c(v, "b") });
      sb.Append((sb.Length > 1 ? "," : "") + "\"" + name + "\":{\"P\":[" + string.Join(",", P) + "],\"C\":[" + string.Join(",", K) + "],\"T\":[["
        + string.Join(",", f("triangles").Cast<object>()) + "],[" + string.Join(",", f("glassTriangles").Cast<object>()) + "]]}");
    }
    File.WriteAllText(a[2], sb + "}"); return 0;
  }
}
