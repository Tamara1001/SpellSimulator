using System; using System.Linq; using System.Reflection;
class Runner { static int Main(string[] a) {
  AppDomain.CurrentDomain.AssemblyResolve += (s, e) => { var n = new AssemblyName(e.Name).Name; foreach (var d in a.Skip(1)) { var p = System.IO.Path.Combine(d, n + ".dll"); if (System.IO.File.Exists(p)) return Assembly.LoadFrom(p); } return null; };
  var asm = Assembly.LoadFrom(a[0]); int fail = 0, ok = 0;
  var t = asm.GetTypes().First(x => x.Name == Environment.GetEnvironmentVariable("TESTCLASS"));
  foreach (var m in t.GetMethods().Where(m => m.GetCustomAttributes().Any(x => x.GetType().Name == "TestAttribute"))) {
    try { m.Invoke(Activator.CreateInstance(t), null); ok++; Console.WriteLine("OK   " + m.Name); }
    catch (TargetInvocationException e) { fail++; Console.WriteLine("FAIL " + m.Name + ": " + e.InnerException.GetType().Name + " " + e.InnerException.Message); }
  }
  Console.WriteLine(ok + " ok, " + fail + " fallan"); return fail; } }
