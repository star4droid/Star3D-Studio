using System; using System.Linq; using Microsoft.CodeAnalysis; using Microsoft.CodeAnalysis.CSharp; using Microsoft.CodeAnalysis.CSharp.Syntax;
namespace Star3D.Scripting;
/// Puts a line at the start of every networked method that sends the call instead of running it. Lines keep their numbers.
sealed class Calls : CSharpSyntaxRewriter {
    static bool Is(string n) => (n = n[(n.LastIndexOf('.') + 1)..]) is "ServerRpc" or "ClientRpc" or "Rpc" or "ServerRpcAttribute" or "ClientRpcAttribute" or "RpcAttribute";
    public static bool Any(SyntaxNode r) => r.DescendantNodes().OfType<AttributeSyntax>().Any(a => Is(a.Name.ToString()) && a.Parent?.Parent is MethodDeclarationSyntax);
    static uint Hash(string s) { uint h = 2166136261; foreach (char c in s) h = (h ^ c) * 16777619; return h == 0 ? 1 : h; }
    public override SyntaxNode VisitMethodDeclaration(MethodDeclarationSyntax m) {
        if (!m.AttributeLists.SelectMany(l => l.Attributes).Any(a => Is(a.Name.ToString())) || m.Body == null && m.ExpressionBody == null || m.Modifiers.Any(SyntaxKind.StaticKeyword)) return m;
        var where = string.Join(".", m.Ancestors().OfType<BaseTypeDeclarationSyntax>().Reverse().Select(t => t.Identifier.ValueText)); uint n = Hash(where + "." + m.Identifier.ValueText + "(" + string.Join(",", m.ParameterList.Parameters.Select(p => p.Type?.ToString().Replace(" ", ""))) + ")");
        var first = SyntaxFactory.ParseStatement($"if (!SendCall({n}u, new object[] {{ {string.Join(", ", m.ParameterList.Parameters.Select(p => p.Identifier.Text))} }})) return;"); BlockSyntax b;
        if (m.Body != null) b = m.Body.WithStatements(m.Body.Statements.Insert(0, first.WithTrailingTrivia(SyntaxFactory.Space)));
        else { var e = m.ExpressionBody; b = SyntaxFactory.Block(first, SyntaxFactory.ExpressionStatement(e.Expression).WithLeadingTrivia(e.ArrowToken.TrailingTrivia.Insert(0, SyntaxFactory.Space))).WithTrailingTrivia(m.SemicolonToken.TrailingTrivia); if (b.OpenBraceToken.TrailingTrivia.ToFullString().Contains('\n')) b = b.WithOpenBraceToken(SyntaxFactory.Token(SyntaxKind.OpenBraceToken)); }
        var list = SyntaxFactory.AttributeList(SyntaxFactory.SingletonSeparatedList(SyntaxFactory.Attribute(SyntaxFactory.ParseName("global::Unity.Netcode.RpcNumber"), SyntaxFactory.AttributeArgumentList(SyntaxFactory.SingletonSeparatedList(SyntaxFactory.AttributeArgument(SyntaxFactory.ParseExpression(n + "u")))))));
        var lead = m.GetLeadingTrivia(); m = m.WithLeadingTrivia(SyntaxFactory.Space); return m.WithAttributeLists(m.AttributeLists.Insert(0, list)).WithExpressionBody(null).WithSemicolonToken(default).WithBody(b).WithLeadingTrivia(lead);
    }
    /// A struct that is an IJobEntity gets the loop over its entities, written from the parameters of its Execute.
    public override SyntaxNode VisitStructDeclaration(StructDeclarationSyntax s) {
        var o = (StructDeclarationSyntax)base.VisitStructDeclaration(s); if (!Job(s)) return o; var e = s.Members.OfType<MethodDeclarationSyntax>().FirstOrDefault(m => m.Identifier.ValueText == "Execute"); if (e == null) return o; var ask = ""; var cols = ""; var args = new System.Collections.Generic.List<string>(); int n = 0;
        foreach (var p in e.ParameterList.Parameters) { var t = p.Type.ToString(); bool Has(string a) => p.AttributeLists.SelectMany(l => l.Attributes).Any(x => x.Name.ToString() is var y && (y == a || y == a + "Attribute" || y.EndsWith("." + a))); bool r = p.Modifiers.Any(SyntaxKind.RefKeyword), i = p.Modifiers.Any(SyntaxKind.InKeyword); if (Has("EntityIndexInQuery")) args.Add("c__.First + n__"); else if (Has("ChunkIndexInQuery")) args.Add("c__.ChunkIndex"); else if (Has("EntityIndexInChunk")) args.Add("i__"); else if (t is "Entity" || t.EndsWith(".Entity")) args.Add("c__.Entity(i__)"); else { ask += $"a__.Part<{t}>({(r ? "true" : "false")}); "; cols += $"int k{n}__ = c__.Col<{t}>({(r ? "true" : "false")}); "; args.Add(r ? $"ref c__.At<{t}>(k{n}__, i__)" : i ? $"in c__.At<{t}>(k{n}__, i__)" : $"c__.Get<{t}>(k{n}__, i__)"); n++; } }
        const string I = "global::Unity.Entities.IJobEntityCode"; MemberDeclarationSyntax M(string x) => SyntaxFactory.ParseMemberDeclaration(x); var each = M($"void {I}.Each(ref global::Unity.Entities.EachChunk c__) {{ {cols}for (int i__ = 0, n__ = 0; i__ < c__.Count; i__++) if (c__.On(i__)) {{ Execute({string.Join(", ", args)}); n__++; }} }} "); var need = M($"void {I}.Ask(global::Unity.Entities.EachAsk a__) {{ {ask}}} ");
        return o.WithBaseList(o.BaseList.AddTypes(SyntaxFactory.SimpleBaseType(SyntaxFactory.ParseTypeName(I))).WithTrailingTrivia(o.BaseList.GetTrailingTrivia())).AddMembers(each, need);
    }
    static bool Job(StructDeclarationSyntax s) => s.BaseList?.Types.Any(t => t.Type.ToString() is "IJobEntity" or "Unity.Entities.IJobEntity") == true;
    public static CSharpCompilation Prepare(CSharpCompilation c) { foreach (var t in c.SyntaxTrees.ToArray()) { var r = t.GetRoot(); if (Any(r) || r.DescendantNodes().OfType<StructDeclarationSyntax>().Any(Job)) c = c.ReplaceSyntaxTree(t, t.WithRootAndOptions(new Calls().Visit(r), t.Options)); } return c; }
}
