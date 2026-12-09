using SipatOnline.Api;
using Xunit.Abstractions;

namespace SipatOnline.IntegrationTests;

/// <summary>
/// Company B fills its registry, a launched training with days and a person who started watching, all named with
/// "sonda-b". Every GET route is then asked with B's ids in the path and the query, by company A's administrator and
/// by the operation working inside A: the marker never comes back.
/// </summary>
public sealed class CrossCompanyProbeTests(ITestOutputHelper output)
{
    private const string Marker = "sonda-b";

    [DockerFact]
    public async Task No_company_sees_anything_of_another()
    {
        await using var a = await TrainingAudienceScenario.StartAsync();
        // The key is the company's address, public on purpose (GET /api/training-links gives it for a published training):
        // the marker goes only in what is B's own.
        await using var b = await a.OtherCompanyAsync("empresa-b", "SONDA-B Empresa");
        var ids = await FillAsync(b);
        var routes = CrossCompanyProbe.GetRoutes(a.Factory.Services);
        var paths = routes.SelectMany(ids.Expand).ToList();

        Assert.True(routes.Count >= 50, $"Só {routes.Count} rotas GET para sondar.");
        var seenByB = await WithMarkerAsync(b.Admin, paths);
        Assert.Contains($"/api/admin/sipats/{ids.Training:D}", seenByB);
        Assert.True(seenByB.Count >= 5, $"A própria B só vê o marcador em {seenByB.Count} caminhos: a sonda não chega aos dados.");
        output.WriteLine($"{routes.Count} rotas GET, {paths.Count} caminhos; a B vê o próprio marcador em {seenByB.Count}:");
        foreach (var path in seenByB)
            output.WriteLine("  " + path);

        var leaks = (await WithMarkerAsync(a.Admin, paths)).Select(path => $"administrador da A: GET {path}").ToList();
        using var operation = await a.OperationAsync();
        operation.DefaultRequestHeaders.Add(PlatformCompanyContextMiddleware.HeaderName, a.TenantId.ToString("D"));
        leaks.AddRange((await WithMarkerAsync(operation, paths.Where(OperatorActsInCompany))).Select(path => $"operação dentro da A: GET {path}"));

        Assert.True(leaks.Count == 0, "Dados da empresa B apareceram para a A:\n" + string.Join('\n', leaks));
    }

    private static async Task<CrossCompanyIds> FillAsync(TrainingAudienceScenario b)
    {
        var unit = await b.UnitAsync("SONDA-B Unidade");
        var sector = await b.SectorAsync("SONDA-B Setor");
        var person = await b.PersonAsync("sonda-b-pessoa", unit, sector);
        var training = (await b.CreateAsync("SONDA-B Treinamento", new { targets = TrainingAudienceScenario.Targets([(unit, sector)]) }))
            .GetProperty("id").GetGuid();
        await b.PlanAsync(training, 2, "SONDA-B Dia");
        await b.LaunchAsync(training);
        await b.StartWatchingAsync("sonda-b-pessoa", training);
        var (track, lesson) = await b.FirstLessonAsync(training);
        return new CrossCompanyIds(b.TenantId, unit, sector, person, training, track, lesson);
    }

    // The operation reaches a company's data only on the paths where the company header is accepted.
    private static bool OperatorActsInCompany(string path) =>
        path.StartsWith("/api/admin/", StringComparison.Ordinal)
        || path.StartsWith("/api/tenant/branding", StringComparison.Ordinal)
        || path.StartsWith("/api/tenant/certificate-template", StringComparison.Ordinal);

    private static async Task<List<string>> WithMarkerAsync(HttpClient client, IEnumerable<string> paths)
    {
        var found = new List<string>();
        foreach (var path in paths)
        {
            using var response = await client.GetAsync(path);
            if ((await response.Content.ReadAsStringAsync()).Contains(Marker, StringComparison.OrdinalIgnoreCase)) found.Add(path);
        }

        return found;
    }
}
