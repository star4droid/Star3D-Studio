var c = new Lab.Compiler(Directory.GetFiles(args[0], "*.dll").Select(File.ReadAllBytes)); int bad = 0; void Ok(string n, bool b) { Console.WriteLine((b ? "ok   " : "FAIL ") + n); if (!b) bad++; }
var r = c.Run(Lab.Compiler.Sample); Console.WriteLine(r); Ok("sample runs, coroutine waits 1 s", r.Contains("(0, 10, 0)") && r.Contains("start") && r.Contains("after 1 second"));
Ok("error has line", c.Run("using Star3D;\npublic class A : MonoBehaviour {\n void Update() { int x = \"a\"; }\n}").StartsWith("line 3:"));
Ok("runtime error is caught", c.Run("using Star3D; public class A : MonoBehaviour { void Update() { int[] a = new int[1]; a[3] = 1; } }").StartsWith("runtime error"));
List<string> At(string s) { int i = s.IndexOf('|'); return c.Complete(s.Remove(i, 1), i, out _); }
string W(string b) => "using Star3D; public class P : MonoBehaviour { Rigidbody rb; void Update() { " + b + " } }";
Ok("transform.", At(W("transform.|")).Contains("position")); Ok("transform.pos prefix", At(W("transform.pos|")).SequenceEqual(["position"])); Ok("chained", At(W("transform.position.|")).Contains("magnitude")); Ok("static only", At(W("Vector3.|")) is var v && v.Contains("up") && !v.Contains("x")); Ok("next line after dot", At(W("transform.|\n transform.Translate(Vector3.up);")).Contains("position")); Ok("identifier", At(W("trans|")).Contains("transform")); Ok("field method", At(W("rb.Add|")).Contains("AddForce")); Ok("empty file", At("|") != null);
c.Measure((k, val) => Console.WriteLine($"{k} = {val}")); Console.WriteLine(bad == 0 ? "ALL OK" : bad + " FAILED"); return bad;
