using System.Text.RegularExpressions;
using SipatOnline.ArchitectureTests.Scoreboard;

namespace SipatOnline.ArchitectureTests;

/// <summary>
/// P12: a rule that needs nothing but the Domain lives in it. The Application keeps the use cases, the ports, and what is
/// only about asking and answering: the shapes of the screens, the sentences, the options, the refusals of a use case.
/// </summary>
public sealed partial class DomainRuleTests
{
    /// <summary>With fewer decisions than this a type only arranges what it is given.</summary>
    private const int Rule = 3;

    /// <summary>What decides something, could be in the Domain, and is about the answer all the same.</summary>
    private static readonly string[] Answers =
    [
        // adds up the sales in the year as the screen shows it, month by month
        "FinanceReportBuilder",
        // the folders and the file name of a PDF in the storage
        "CertificateArchivePath",
        // the top of the ranking's screen: what it shows, and what this person may choose there
        "RankingHead",
    ];

    [Fact]
    public void A_rule_that_needs_only_the_Domain_lives_in_it()
    {
        var found = RulesOutside().ToArray();

        Assert.True(found.Except(Answers).Order(StringComparer.Ordinal).ToArray() is [],
            "Estes tipos decidem alguma coisa e só usam o Domain. Leve cada um para o Domain do módulo: "
            + string.Join(", ", found.Except(Answers).Order(StringComparer.Ordinal)));
        Assert.True(Answers.Except(found).ToArray() is [], "Saia da lista de respostas: " + string.Join(", ", Answers.Except(found)));
    }

    [Theory]
    [InlineData("public static class Pace { public static int Of(int a) => a > 1 ? a > 5 ? 3 : 2 : a < 0 ? 1 : 0; }", 3, false)]
    [InlineData("public sealed record Row(int A) { public int B => A; public int C => A; }", 0, false)]
    [InlineData("public interface IPace { int Of(int a); }", 0, true)]
    [InlineData("public sealed class Pace { public Task RunAsync(CancellationToken token) => Task.CompletedTask; }", 0, true)]
    public void Reads_what_a_type_decides_and_what_holds_it(string code, int decisions, bool held)
    {
        var type = Assert.Single(ApplicationType.In("Pace.cs", code));

        Assert.Equal((decisions, held), (type.Decisions, type.IsHeld(new HashSet<string>())));
    }

    /// <summary>The roles the Application keeps, said by how a type's name ends.</summary>
    [GeneratedRegex("(Command|Query|Errors|Words|Names|Letter|Options|Exception|View|Views|Report|Reports|Row|Card|Page|Line|Sheets?|Address|Addresses|Actions)$")]
    private static partial Regex Role();

    private static IEnumerable<string> RulesOutside()
    {
        var outside = Declared(path => path.StartsWith("src/BuildingBlocks/Application/", StringComparison.Ordinal) || path.Contains("/Contracts/", StringComparison.Ordinal));
        foreach (var module in RepositoryFiles.Source(".cs").Where(path => path.Contains("/Application/", StringComparison.Ordinal) && path.StartsWith("src/Modules/", StringComparison.Ordinal))
            .GroupBy(path => path.Split('/')[2]))
        {
            var types = module.AsParallel().SelectMany(path => ApplicationType.In(path, RepositoryFiles.Read(path))).ToLookup(type => type.Name);
            var free = types.Where(same => same.All(type => !type.IsHeld(outside))).Select(same => same.Key).ToHashSet(StringComparer.Ordinal);
            // what names a type that stays, stays too: until nothing else leaves
            while (free.RemoveWhere(name => types[name].Any(type => type.Names.Any(other => types.Contains(other) && !free.Contains(other)))) > 0) { }

            foreach (var name in free.Where(name => !Role().IsMatch(name) && types[name].Sum(type => type.Decisions) >= Rule)) yield return name;
        }
    }

    private static HashSet<string> Declared(Func<string, bool> where) => RepositoryFiles.Source(".cs").Where(where)
        .AsParallel().SelectMany(path => ApplicationType.In(path, RepositoryFiles.Read(path))).Select(type => type.Name).ToHashSet(StringComparer.Ordinal);
}
