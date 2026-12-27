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
    public static CSharpCompilation Prepare(CSharpCompilation c) { foreach (var t in c.SyntaxTrees.ToArray()) { var r = t.GetRoot(); if (Any(r)) c = c.ReplaceSyntaxTree(t, t.WithRootAndOptions(new Calls().Visit(r), t.Options)); } return c; }
}
