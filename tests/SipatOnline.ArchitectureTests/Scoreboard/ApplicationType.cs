using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SipatOnline.ArchitectureTests.Scoreboard;

/// <summary>A type of a module's Application: what it names and how much it decides.</summary>
/// <param name="Decisions">Beyond one per member: a type of plain members decides nothing.</param>
internal sealed record ApplicationType(string Name, string File, int Decisions, IReadOnlySet<string> Names, bool IsPort, bool UsesPackages)
{
    /// <summary>What only the Application has: work that waits, and what is set from outside.</summary>
    private static readonly string[] Hosted = ["Task", "ValueTask", "CancellationToken", "IOptions", "ILogger", "Lock", "Interlocked", "Volatile"];

    public static IEnumerable<ApplicationType> In(string file, string code)
    {
        var unit = CSharpSyntaxTree.ParseText(code).GetCompilationUnitRoot();
        var packages = unit.Usings.Select(use => use.Name?.ToString() ?? string.Empty)
            .Any(name => !name.StartsWith("System", StringComparison.Ordinal) && !name.StartsWith("SipatOnline", StringComparison.Ordinal));
        foreach (var type in unit.DescendantNodes().OfType<BaseTypeDeclarationSyntax>().Where(type => type.Parent is not TypeDeclarationSyntax))
        {
            var names = type.DescendantTokens().Where(token => token.IsKind(SyntaxKind.IdentifierToken)).Select(token => token.ValueText)
                .Where(name => name != type.Identifier.ValueText).ToHashSet(StringComparer.Ordinal);
            var decisions = MethodShapes.In(type.ToFullString()).Sum(method => method.Decisions - 1);
            yield return new ApplicationType(type.Identifier.ValueText, file, decisions, names, type is InterfaceDeclarationSyntax, packages);
        }
    }

    /// <summary>Whether something it names, by itself, keeps it out of the Domain.</summary>
    /// <param name="outside">The types a Domain does not see: the shared Application's and the contracts of the modules.</param>
    public bool IsHeld(IReadOnlySet<string> outside) => IsPort || UsesPackages || Names.Overlaps(Hosted) || Names.Overlaps(outside);
}
