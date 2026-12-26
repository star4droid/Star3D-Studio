using System.Collections.Immutable; using System.Diagnostics; using System.Reflection; using System.Runtime.Loader; using System.Text;
using Microsoft.CodeAnalysis; using Microsoft.CodeAnalysis.CSharp; using Microsoft.CodeAnalysis.CSharp.Syntax; using Microsoft.CodeAnalysis.Emit; using Star3D;
using Debug = Star3D.Debug;
namespace Lab;
/// Compiles, checks and completes C# on the device itself. No network, no server.
public sealed class Compiler {
    readonly ImmutableArray<MetadataReference> refs; int n;
    public Compiler(IEnumerable<byte[]> references) => refs = references.Select(b => (MetadataReference)MetadataReference.CreateFromImage(b)).ToImmutableArray();
    static readonly CSharpParseOptions Parse = new(LanguageVersion.Latest);
    CSharpCompilation Make(IEnumerable<SyntaxTree> t, OptimizationLevel o) => CSharpCompilation.Create("game" + ++n, t, refs, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, optimizationLevel: o, concurrentBuild: true));
    static SyntaxTree Tree(string s, string path) => CSharpSyntaxTree.ParseText(s, Parse, path, Encoding.UTF8);

    public string Run(string code) {
        var sw = Stopwatch.StartNew(); var c = Make([Tree(code, "Player.cs")], OptimizationLevel.Release); using var ms = new MemoryStream(); var r = c.Emit(ms); double t = sw.Elapsed.TotalMilliseconds;
        if (!r.Success) return string.Join("\n", r.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Take(6).Select(d => $"line {d.Location.GetLineSpan().StartLinePosition.Line + 1}: {d.GetMessage()}"));
        var log = new StringBuilder(); Debug.sink = s => { if (log.Length < 4000) log.AppendLine(s); }; ms.Position = 0; var alc = new AssemblyLoadContext("game", true);
        try { var type = alc.LoadFromStream(ms).GetTypes().FirstOrDefault(x => typeof(MonoBehaviour).IsAssignableFrom(x)); if (type == null) return "No class derives from MonoBehaviour"; var o = (MonoBehaviour)Activator.CreateInstance(type);
            const BindingFlags f = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic; void Call(string m) => type.GetMethod(m, f, Type.EmptyTypes)?.Invoke(o, null); Time.time = 0; Call("Awake"); Call("Start"); for (int i = 0; i < 120; i++) { Call("Update"); o.TickCoroutines(); Time.time += Time.deltaTime; }
            return $"compiled in {t:0} ms, ran 120 frames\nposition = {o.transform.position}\n{log}";
        } catch (TargetInvocationException e) { return "runtime error: " + e.InnerException?.Message; } finally { alc.Unload(); }
    }
    public List<string> Complete(string code, int caret, out double ms) {
        var sw = Stopwatch.StartNew(); caret = Math.Clamp(caret, 0, code.Length); int s = caret; while (s > 0 && (char.IsLetterOrDigit(code[s - 1]) || code[s - 1] == '_')) s--; string word = code[s..caret]; bool dot = s > 0 && code[s - 1] == '.';
        var tree = Tree(code, "Player.cs"); var model = Make([tree], OptimizationLevel.Debug).GetSemanticModel(tree); IEnumerable<ISymbol> found;
        if (dot) { var ex = tree.GetRoot().FindToken(s - 1).Parent?.AncestorsAndSelf().OfType<MemberAccessExpressionSyntax>().FirstOrDefault()?.Expression; var sym = ex == null ? null : model.GetSymbolInfo(ex).Symbol; ITypeSymbol ty = sym as ITypeSymbol ?? (ex == null ? null : model.GetTypeInfo(ex).Type);
            if (ty == null && tree.GetRoot().FindToken(s - 1).Parent is QualifiedNameSyntax q) { var l = model.GetSpeculativeSymbolInfo(s - 1, SyntaxFactory.ParseExpression(q.Left.ToString()), SpeculativeBindingOption.BindAsExpression).Symbol; sym = l; ty = l as ITypeSymbol ?? (l as IPropertySymbol)?.Type ?? (l as IFieldSymbol)?.Type ?? (l as ILocalSymbol)?.Type; }
            bool stat = sym is ITypeSymbol; found = ty == null ? [] : model.LookupSymbols(s, ty).Where(x => x.IsStatic == stat && x.Kind != SymbolKind.NamedType); }
        else found = model.LookupSymbols(s).Where(x => !x.IsImplicitlyDeclared);
        var list = found.Where(x => x.CanBeReferencedByName && x.Name.StartsWith(word, StringComparison.OrdinalIgnoreCase)).OrderBy(x => x.ContainingType?.SpecialType == SpecialType.System_Object).ThenBy(x => x.ContainingAssembly?.Name.StartsWith("System") ?? true).ThenBy(x => x.Name).Select(x => x.Name).Distinct().Take(60).ToList();
        ms = sw.Elapsed.TotalMilliseconds; return list;
    }
    static string Script(int i) { var b = new StringBuilder($$"""
        using Star3D; using System.Collections;
        public class S{{i}} : MonoBehaviour {
          public float speed = 5f; Vector3 velocity = new Vector3(1,0,0); Rigidbody rb;
          void Awake(){ rb = GetComponent<Rigidbody>(); }
          void Update(){ var dir = velocity + Vector3.up*2f - new Vector3(0,1,0); transform.position += dir*speed*Time.deltaTime; if (transform.position.y>3f) velocity *= 0.5f; }
          IEnumerator Blink(){ yield return new WaitForSeconds(1f); speed += 1; }

        """); for (int k = 0; k < 12; k++) b.AppendLine($"public float F{k}(float a, Vector3 p){{ float s=0; for(int i=0;i<10;i++){{ var q=p*a+Vector3.up*i; if(q.x>s) s+=q.y; else s-=q.z; }} return s; }}"); return b.Append('}').ToString(); }

    /// 200 scripts, then one changed method; the same project as the desktop measurement.
    public void Measure(Action<string, string> row) {
        var src = Enumerable.Range(0, 200).Select(Script).ToArray(); double first = 0, best = double.MaxValue; CSharpCompilation c = null; SyntaxTree[] trees = null; byte[] image = null;
        for (int r = 0; r < 4; r++) { var sw = Stopwatch.StartNew(); trees = src.Select((s, i) => Tree(s, i + ".cs")).ToArray(); c = Make(trees, OptimizationLevel.Debug); using var pe = new MemoryStream(); using var pdb = new MemoryStream(); var e = c.Emit(pe, pdb, options: new EmitOptions(debugInformationFormat: DebugInformationFormat.PortablePdb)); if (!e.Success) throw new Exception(e.Diagnostics[0].ToString()); double t = sw.Elapsed.TotalMilliseconds; if (r == 0) first = t; best = Math.Min(best, t); image = pe.ToArray(); }
        row("compile200first", $"{first:0} ms"); row("compile200", $"{best:0} ms");
        var baseline = EmitBaseline.CreateInitialBaseline(c, ModuleMetadata.CreateFromImage(image), _ => default, _ => default, true); double h = double.MaxValue; byte[] md = null, il = null, pd = null;
        for (int r = 0; r < 5; r++) { var sw = Stopwatch.StartNew(); var nt = Tree(src[7].Replace("*= 0.5f", $"*= 0.{r + 3}f"), "7.cs"); var c2 = c.ReplaceSyntaxTree(trees[7], nt); ISymbol M(Compilation x) => x.GetTypeByMetadataName("S7").GetMembers("Update")[0]; using var a = new MemoryStream(); using var b = new MemoryStream(); using var p = new MemoryStream(); var d = c2.EmitDifference(baseline, [new SemanticEdit(SemanticEditKind.Update, M(c), M(c2))], _ => false, a, b, p); if (!d.Success) throw new Exception(d.Diagnostics[0].ToString()); h = Math.Min(h, sw.Elapsed.TotalMilliseconds); md = a.ToArray(); il = b.ToArray(); pd = p.ToArray(); }
        row("editOne", $"{h:0.0} ms");
        string live; try { if (!System.Reflection.Metadata.MetadataUpdater.IsSupported) live = "no"; else { var asm = AssemblyLoadContext.Default.LoadFromStream(new MemoryStream(image)); System.Reflection.Metadata.MetadataUpdater.ApplyUpdate(asm, md, il, pd); live = "yes"; } } catch (Exception e) { live = "no: " + e.Message; } row("hotReload", live);
        const string code = "using Star3D; public class P : MonoBehaviour { void Update() { transform. } }"; double cm = double.MaxValue; int count = 0; for (int r = 0; r < 6; r++) { count = Complete(code, code.IndexOf("transform.") + 10, out var t).Count; cm = Math.Min(cm, t); } row("completion", $"{cm:0.0} ms ({count})");
        double m = double.MaxValue; for (int r = 0; r < 6; r++) { var sw = Stopwatch.StartNew(); Spin(20_000_000); m = Math.Min(m, sw.Elapsed.TotalMilliseconds); } row("math", $"{m:0} ms");
    }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining | System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
    static float Spin(int n) { var t = new Transform(); for (int i = 0; i < n; i++) t.position += (new Vector3(1, i & 3, 0) * .5f + Vector3.up) * .016f; return t.position.x; }
    public const string Sample = """
        using Star3D;
        using System.Collections;

        public class Player : MonoBehaviour {
            public float speed = 5f;

            void Start() {
                StartCoroutine(Hello());
            }

            void Update() {
                transform.position += Vector3.up * speed * Time.deltaTime;
            }

            IEnumerator Hello() {
                Debug.Log("start");
                yield return new WaitForSeconds(1f);
                Debug.Log("after 1 second: " + transform.position);
            }
        }
        """;
}
