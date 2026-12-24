using System.Text.RegularExpressions;
using SipatOnline.IntegrationTests.Baselines;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Platform;

/// <summary>
/// Every route keeps its method, path, access rules, limits and inputs while the code moves between projects. Needs no
/// database: the route table is built when the host starts.
/// </summary>
public sealed class RouteContractTests
{
    [Fact]
    public async Task Every_route_keeps_its_method_path_access_and_inputs()
    {
        await using var factory = new SipatOnlineApiFactory();

        var lines = RouteContract.Lines(factory.Services);

        Assert.Equal(lines, RouteContract.Lines(factory.Services));
        Assert.Equal(lines.Order(StringComparer.Ordinal), lines);
        Assert.True(lines.Count >= 300, $"Só {lines.Count} rotas: a leitura dos endpoints está errada.");
        Assert.True(lines.Count(line => line.EndsWith("| in=?", StringComparison.Ordinal)) < lines.Count / 10,
            "A maioria das rotas saiu sem entradas: o casamento com o ApiExplorer está errado.");
        Assert.Contains(lines, line => line.Contains("rate=identity-auth", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains("auth=policy:ManagePlatform", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains("limits=body:", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains("form.multipartBodyLengthLimit:", StringComparison.Ordinal)
            && !line.Contains("form.keyLengthLimit:", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains(":Body:{", StringComparison.Ordinal));
        Snapshot.Match("tests/SipatOnline.IntegrationTests/Baselines/route-contract.txt", lines);
    }

    /// <summary>A route that says nothing still lets the administrators read: forgotten here, they would watch the trainings again.</summary>
    [Fact]
    public async Task What_a_participant_watches_and_answers_closes_with_the_company()
    {
        await using var factory = new SipatOnlineApiFactory();

        var training = RouteContract.Lines(factory.Services)
            .Where(line => Regex.IsMatch(line, "^[A-Z]+ /api/learning/(home|lessons|tracks)[ /]"))
            .ToArray();

        Assert.NotEmpty(training);
        Assert.All(training, line => Assert.Contains("AnswersWhenClosed { Who = NoOne }", line, StringComparison.Ordinal));
    }
}
