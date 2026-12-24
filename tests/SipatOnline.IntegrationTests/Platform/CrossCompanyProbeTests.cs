using System.Net;
using SipatOnline.Api.Middleware;
using SipatOnline.IntegrationTests.Baselines;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Platform;

/// <summary>
/// Company B fills itself (<see cref="CrossCompanySample"/>), all named with "sonda-b". Every GET route is then asked with B's ids in the path and
/// the query, by company A's administrator and by the operation working inside A. A leak is B's marker in the answer, or
/// an answer to B's ids that differs from the answer to ids no company has: a redirect, a file or a 409 where a missing
/// id gets a 404; a route open to anyone (OpenDoorsTests lists them) answers any id by design and is checked only for
/// the marker. The paths where B itself sees its marker are kept in a baseline, so the reach cannot shrink unseen.
/// Where B has no data at all (chat, help, comments, likes, games) only the second kind of leak can show.
/// </summary>
public sealed class CrossCompanyProbeTests
{
    private const string Marker = "sonda-b";
    private const string ReachBaseline = "tests/SipatOnline.IntegrationTests/Baselines/cross-company-reach.txt";

    /// <summary>A guid with a new name says here which id of B it takes, or why it takes none.</summary>
    [Fact]
    public async Task Every_guid_a_route_takes_is_known()
    {
        await using var factory = new SipatOnlineApiFactory();

        var unknown = CrossCompanyProbe.Unknown(factory.Services, name => name == "id" || CrossCompanyIds.Knows(name));
        var undecided = unknown.Where(taken => !CrossCompanyIds.LeftOut.ContainsKey(taken.Split(": ")[1])).ToList();

        Assert.Empty(undecided);
        Assert.Equal(CrossCompanyIds.LeftOut.Keys.Order(StringComparer.Ordinal), unknown.Select(taken => taken.Split(": ")[1]).Distinct().Order(StringComparer.Ordinal));
    }

    [DockerFact]
    public async Task No_company_sees_anything_of_another()
    {
        await using var a = await TrainingAudienceScenario.StartAsync();
        // The key is the company's address, public on purpose (GET /api/training-links gives it for a published training):
        // the marker goes only in what is B's own.
        await using var b = await a.OtherCompanyAsync("empresa-b", "SONDA-B Empresa");
        await CrossCompanySample.TurnDrawsOnAsync(a);
        var ids = await CrossCompanySample.FillAsync(b);
        var routes = CrossCompanyProbe.GetRoutes(a.Factory.Services);
        var paths = routes.SelectMany(ids.Expand).ToList();
        var open = CrossCompanyProbe.OpenRoutes(a.Factory.Services).SelectMany(ids.Expand).ToHashSet(StringComparer.Ordinal);
        Assert.True(routes.Count >= 50, $"Só {routes.Count} rotas GET para sondar.");
        var (seenByB, openedByB) = await OfItsOwnAsync(b.Admin, paths);
        // asked only where B itself is refused, an id would prove nothing
        Assert.Empty(ids.NotIn(openedByB).Except([CrossCompanyIds.Company]));

        using var operation = await a.OperationAsync();
        Assert.Contains(Marker, await InCompanyAsync(operation, b.TenantId, $"/api/admin/sipats/{ids[CrossCompanyIds.Training]:D}"), StringComparison.OrdinalIgnoreCase);
        operation.DefaultRequestHeaders.Add(PlatformCompanyContextMiddleware.HeaderName, a.TenantId.ToString("D"));
        var leaks = (await LeaksAsync(a.Admin, paths, ids, open)).Select(leak => $"administrador da A: {leak}").ToList();
        leaks.AddRange((await LeaksAsync(operation, paths.Where(OperatorActsInCompany), ids, open)).Select(leak => $"operação dentro da A: {leak}"));

        Assert.True(leaks.Count == 0, "Dados da empresa B apareceram para a A:\n" + string.Join('\n', leaks));
        Snapshot.Match(ReachBaseline, seenByB.Select(ids.Named).Distinct().Order(StringComparer.Ordinal).ToList());
    }

    // The operation reaches a company's data only on the paths where the company header is accepted.
    private static bool OperatorActsInCompany(string path) =>
        path.StartsWith("/api/admin/", StringComparison.Ordinal)
        || path.StartsWith("/api/tenant/branding", StringComparison.Ordinal)
        || path.StartsWith("/api/tenant/certificate-template", StringComparison.Ordinal);

    /// <summary>What B sees of its own: the paths that bring its marker, and all the ones that open.</summary>
    private static async Task<(List<string> Marked, List<string> Opened)> OfItsOwnAsync(HttpClient client, IEnumerable<string> paths)
    {
        var (marked, opened) = (new List<string>(), new List<string>());
        foreach (var path in paths)
        {
            var (status, body) = await GetAsync(client, path);
            if (status == HttpStatusCode.OK) opened.Add(path);
            if (body.Contains(Marker, StringComparison.OrdinalIgnoreCase)) marked.Add(path);
        }

        return (marked, opened);
    }

    // A route open to anyone answers B's ids by design; it is checked only for the marker.
    private static async Task<List<string>> LeaksAsync(HttpClient client, IEnumerable<string> paths, CrossCompanyIds ids, IReadOnlySet<string> open)
    {
        var leaks = new List<string>();
        foreach (var path in paths)
        {
            var (status, body) = await GetAsync(client, path);
            if (body.Contains(Marker, StringComparison.OrdinalIgnoreCase))
            {
                leaks.Add($"GET {path} trouxe o marcador da B");
                continue;
            }

            if (!ids.Carries(path) || open.Contains(path)) continue;
            var absent = (await GetAsync(client, ids.Absent(path))).Status;
            if (absent != status) leaks.Add($"GET {path} respondeu {(int)status}, e {(int)absent} para ids que nenhuma empresa tem");
        }

        return leaks;
    }

    private static async Task<(HttpStatusCode Status, string Body)> GetAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    private static async Task<string> InCompanyAsync(HttpClient operation, Guid companyId, string path)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add(PlatformCompanyContextMiddleware.HeaderName, companyId.ToString("D"));
        using var response = await operation.SendAsync(request);
        return await response.Content.ReadAsStringAsync();
    }
}
