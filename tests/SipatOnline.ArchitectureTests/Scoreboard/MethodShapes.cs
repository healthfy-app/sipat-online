using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SipatOnline.ArchitectureTests.Scoreboard;

/// <summary>
/// Reads the methods of the product's C#: methods, constructors and the properties that work something out. The decisions are
/// counted as the .NET rule for complex methods (CA1502) does: one for the method, and one for each if, loop, case, ?:, ??, ?.,
/// &amp;&amp; and ||. A switch that only answers a value for each case is a table, and so is the value a property is born with.
/// </summary>
internal static class MethodShapes
{
    public const int MaxLines = 60;
    public const int MaxParameters = 7;
    public const int MaxDecisions = 15;
    public const int MaxDepth = 3;

    private static readonly Lazy<IReadOnlyList<(string Path, MethodShape Method)>> Product = new(() =>
        [.. RepositoryFiles.Source(".cs").Where(path => !path.Contains("/Migrations/", StringComparison.Ordinal))
            .AsParallel().SelectMany(path => In(RepositoryFiles.Read(path)).Select(method => (path, method)))]);

    /// <summary>The methods of the product above the limit, by file and name; the highest of the ones with the same name.</summary>
    public static IReadOnlyDictionary<string, int> Above(int limit, Func<MethodShape, int> measure) => Product.Value
        .Where(found => measure(found.Method) > limit)
        .GroupBy(found => $"{found.Path} {found.Method.Name}")
        .ToDictionary(methods => methods.Key, methods => methods.Max(found => measure(found.Method)));

    public static IReadOnlyList<MethodShape> In(string code) =>
        [.. CSharpSyntaxTree.ParseText(code).GetRoot().DescendantNodes().OfType<MemberDeclarationSyntax>().Select(Shape).OfType<MethodShape>()];

    private static MethodShape? Shape(MemberDeclarationSyntax member) => member switch
    {
        MethodDeclarationSyntax method => Of(method.Identifier, method, method.ParameterList),
        ConstructorDeclarationSyntax constructor => Of(constructor.Identifier, constructor, constructor.ParameterList),
        PropertyDeclarationSyntax { Initializer: null } property => Of(property.Identifier, property, asked: null),
        _ => null
    };

    private static MethodShape Of(SyntaxToken name, MemberDeclarationSyntax member, ParameterListSyntax? asked)
    {
        // what is written above a method (its comment, its attributes) is not the method
        var first = member.SyntaxTree.GetLineSpan(name.Span).StartLinePosition.Line;
        var last = member.SyntaxTree.GetLineSpan(member.Span).EndLinePosition.Line;
        return new MethodShape(name.ValueText, last - first + 1, asked?.Parameters.Count ?? 0, 1 + member.DescendantNodes().Count(Decides), DepthOf(member));
    }

    private static bool Decides(SyntaxNode node) => node.Kind() is SyntaxKind.IfStatement or SyntaxKind.ConditionalExpression
        or SyntaxKind.ForStatement or SyntaxKind.ForEachStatement or SyntaxKind.ForEachVariableStatement
        or SyntaxKind.WhileStatement or SyntaxKind.DoStatement
        or SyntaxKind.CaseSwitchLabel or SyntaxKind.CasePatternSwitchLabel
        or SyntaxKind.CoalesceExpression or SyntaxKind.CoalesceAssignmentExpression or SyntaxKind.ConditionalAccessExpression
        or SyntaxKind.LogicalAndExpression or SyntaxKind.LogicalOrExpression;

    private static int DepthOf(SyntaxNode member) => member.DescendantNodes().OfType<BlockSyntax>()
        .Select(block => block.Ancestors().TakeWhile(node => node != member).Count(node => node is BlockSyntax))
        .DefaultIfEmpty(0).Max();
}
