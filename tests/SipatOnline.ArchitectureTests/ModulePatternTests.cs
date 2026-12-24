using System.Reflection;
using System.Text.RegularExpressions;
using SipatOnline.ArchitectureTests.Scoreboard;

namespace SipatOnline.ArchitectureTests;

/// <summary>
/// A module in the pattern keeps it: no allowance on the scoreboard, namespaces that follow the folders, errors in their
/// catalogs, and use cases that are sealed and do one thing. A module joins the list when its phase ends.
/// </summary>
public sealed class ModulePatternTests
{
    private const string UseCaseContract = "SipatOnline.BuildingBlocks.Application.IUseCase`2";

    private static readonly Regex Namespace = new(@"^namespace ([A-Za-z0-9_.]+)", RegexOptions.Multiline);

    public static TheoryData<string> Modules => ["Tenancy", "Sipats", "Identity", "Engagement", "Learning"];

    /// <summary>
    /// Identity keeps its company filters written by hand: the accounts table is out of the global filter (a sign-in looks the
    /// person up before it knows the company) and the operation reads one company with no company of its own.
    /// </summary>
    public static TheoryData<string> ModulesWithoutAllowance => ["Tenancy", "Sipats"];

    [Theory]
    [MemberData(nameof(ModulesWithoutAllowance))]
    public void A_module_in_the_pattern_has_no_allowance_on_the_scoreboard(string module)
    {
        var allowances = RepositoryFiles.Read(ScoreboardFile.BaselinePath).Split('\n')
            .Select(line => line.TrimEnd('\r').Split('\t'))
            .Where(fields => fields.Length == 3 &&
                (fields[1].StartsWith(Folder(module), StringComparison.Ordinal) ||
                    fields[1].StartsWith($"SipatOnline.{module}.", StringComparison.Ordinal)))
            .Select(fields => string.Join(' ', fields));

        Assert.Empty(allowances);
    }

    /// <summary>Everywhere, the entities of each module in the shared Infrastructure included: the folder says whose a table is.</summary>
    [Fact]
    public void Namespaces_follow_the_folders()
    {
        var wrong = RepositoryFiles.Source(".cs")
            .Where(path => path.StartsWith("src/", StringComparison.Ordinal) && path != "src/Api/SipatOnline.Api/Program.cs")
            .Select(path => (Path: path, Expected: ExpectedNamespace(path), Actual: Namespace.Match(RepositoryFiles.Read(path)).Groups[1].Value))
            .Where(file => file.Expected != file.Actual)
            .Select(file => $"{file.Path}: {file.Actual}, devia ser {file.Expected}");

        Assert.Empty(wrong);
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void A_module_s_errors_live_in_its_catalogs(string module)
    {
        var loose = Files(module)
            .Where(path => !Path.GetFileName(path).EndsWith("Errors.cs", StringComparison.Ordinal))
            .Where(path => RepositoryFiles.Read(path).Contains("new DomainError(", StringComparison.Ordinal));

        Assert.Empty(loose);
    }

    [Fact]
    public void Use_cases_are_sealed_and_do_one_thing()
    {
        var useCases = TypeShape.ProductTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && type.GetInterfaces().Any(IsUseCase))
            .ToList();

        Assert.NotEmpty(useCases);
        Assert.Empty(useCases
            .Where(type => !type.IsSealed || PublicMethods(type) is not ["HandleAsync"])
            .Select(type => $"{type.FullName}: {(type.IsSealed ? "sealed" : "não é sealed")}, métodos públicos {string.Join(", ", PublicMethods(type))}"));
    }

    private static string Folder(string module) => $"src/Modules/{module}/";

    private static IEnumerable<string> Files(string module) =>
        RepositoryFiles.Source(".cs").Where(path => path.StartsWith(Folder(module), StringComparison.Ordinal));

    // src/…/<project>/<folders>/<file>.cs → <project>.<folders>
    private static string ExpectedNamespace(string path) =>
        string.Join('.', path.Split('/')[..^1].SkipWhile(part => !part.StartsWith("SipatOnline.", StringComparison.Ordinal)));

    private static bool IsUseCase(Type contract) =>
        contract.IsGenericType && contract.GetGenericTypeDefinition().FullName == UseCaseContract;

    private static string[] PublicMethods(Type type) =>
        type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(method => !method.IsSpecialName)
            .Select(method => method.Name)
            .ToArray();
}
