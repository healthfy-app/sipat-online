using System.Reflection;
using System.Text.RegularExpressions;
using SipatOnline.ArchitectureTests.Scoreboard;

namespace SipatOnline.ArchitectureTests;

/// <summary>
/// The pilot module keeps the pattern: no allowance on the scoreboard, namespaces that follow the folders, errors in
/// their catalogs, and use cases that are sealed and do one thing.
/// </summary>
public sealed class TenancyPatternTests
{
    private const string Module = "src/Modules/Tenancy/";
    private const string UseCaseContract = "SipatOnline.BuildingBlocks.Application.IUseCase`2";

    private static readonly Regex Namespace = new(@"^namespace ([A-Za-z0-9_.]+);", RegexOptions.Multiline);

    [Fact]
    public void Tenancy_has_no_allowance_on_the_scoreboard()
    {
        var allowances = RepositoryFiles.Read(ScoreboardFile.BaselinePath).Split('\n')
            .Select(line => line.TrimEnd('\r').Split('\t'))
            .Where(fields => fields.Length == 3 &&
                (fields[1].StartsWith(Module, StringComparison.Ordinal) || fields[1].StartsWith("SipatOnline.Tenancy.", StringComparison.Ordinal)))
            .Select(fields => string.Join(' ', fields));

        Assert.Empty(allowances);
    }

    [Fact]
    public void Tenancy_namespaces_follow_the_folders()
    {
        var wrong = TenancyFiles()
            .Select(path => (Path: path, Expected: ExpectedNamespace(path), Actual: Namespace.Match(RepositoryFiles.Read(path)).Groups[1].Value))
            .Where(file => file.Expected != file.Actual)
            .Select(file => $"{file.Path}: {file.Actual}, devia ser {file.Expected}");

        Assert.Empty(wrong);
    }

    [Fact]
    public void Tenancy_errors_live_in_their_catalogs()
    {
        var loose = TenancyFiles()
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

    private static IEnumerable<string> TenancyFiles() =>
        RepositoryFiles.Source(".cs").Where(path => path.StartsWith(Module, StringComparison.Ordinal));

    // src/Modules/Tenancy/<layer>/<project>/<folders>/<file>.cs → <project>.<folders>
    private static string ExpectedNamespace(string path)
    {
        var parts = path.Split('/');
        return string.Join('.', parts[4..^1]);
    }

    private static bool IsUseCase(Type contract) =>
        contract.IsGenericType && contract.GetGenericTypeDefinition().FullName == UseCaseContract;

    private static string[] PublicMethods(Type type) =>
        type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(method => !method.IsSpecialName)
            .Select(method => method.Name)
            .ToArray();
}
