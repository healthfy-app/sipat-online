using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>
/// Every address of the administration says whose it is, and what is of the company or of the operation is closed to
/// the coordinator.
/// </summary>
public sealed class CoordinatorDoorListTests : CoordinatorFence
{
    private const string Platform = "ManagePlatform", Company = "ManageCompany", Units = "ManageUnits", Chat = "ReadCompanyChat";

    /// <summary>What they make or send, which is of nobody else and reaches nobody else's. A draw is of the units they
    /// reach: one of another unit is not found.</summary>
    private static readonly string[] Makes =
    [
        "DELETE /api/admin/draws/schedule/{drawId:guid}",
        "POST /api/admin/company-videos",
        "POST /api/admin/company-videos/external",
        "POST /api/admin/company-videos/uploads",
        "POST /api/admin/company-videos/uploads/chunked",
        "POST /api/admin/company-videos/uploads/{videoId:guid}/abort",
        "POST /api/admin/company-videos/uploads/{videoId:guid}/complete",
        "POST /api/admin/company-videos/uploads/{videoId:guid}/finish",
        "POST /api/admin/company-videos/uploads/{videoId:guid}/parts",
        "POST /api/admin/company-videos/uploads/{videoId:guid}/parts/list",
        "POST /api/admin/draws",
        "POST /api/admin/draws/schedule",
        "POST /api/admin/draws/{drawId:guid}/cancel",
        "POST /api/admin/draws/{drawId:guid}/publish",
        "POST /api/admin/draws/{drawId:guid}/rounds/{round:int}/pick",
        "POST /api/admin/draws/{drawId:guid}/rounds/{round:int}/skip",
        "POST /api/admin/training-editor/game-images",
        "POST /api/admin/training-editor/modules",
        "POST /api/admin/training-editor/modules/{moduleId:guid}/duplicate",
    ];

    [DockerFact]
    public async Task EveryAddressOfTheAdministrationSaysWhoseItIs()
    {
        await using var company = await TrainingAudienceScenario.StartAsync();
        var found = Doors(company.Factory).ToArray();

        var without = found.Where(door => door.Policy is null).Select(door => door.Name).ToArray();
        if (without.Length > 0) Assert.Fail("Without a door:\n" + string.Join('\n', without));
        var reads = found.Where(door => door.Policy == Units && door.Method == "GET").Select(door => door.Name).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(Reads.Order(StringComparer.Ordinal), reads);
        // each address they may write to is either tried below against the other unit, or is on the list of what they make
        var writes = found.Where(door => door.Policy == Units && door.Method != "GET").Select(door => door.Name).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(Tries(null).Select(item => item.Address).Concat(Makes).Distinct().Order(StringComparer.Ordinal), writes);
    }

    [DockerFact]
    public async Task WhatIsOfTheCompanyOrOfTheOperationIsClosed()
    {
        await using var scenario = await CoordinatorScenario.StartAsync();
        var asked = 0;
        foreach (var door in Doors(scenario.Factory).Where(door => door.Policy is Company or Platform))
        {
            var path = Fill(door.Pattern, scenario);
            using var answer = door.Method == "GET" ? await scenario.Cida.GetAsync(path) : await CoordinatorScenario.RespondAsync(scenario.Cida, new HttpMethod(door.Method), path, new { });
            Assert.True(answer.StatusCode == HttpStatusCode.Forbidden, $"{door.Name} answered {answer.StatusCode}");
            asked++;
        }

        Assert.True(asked > 40, $"only {asked} addresses were asked for");
    }

    private sealed record Door(string Method, string Pattern, string? Policy)
    {
        public string Name => $"{Method} {Pattern}";
    }

    /// <summary>The addresses of the administration, each with the narrowest of its doors; the ones open to anyone are the other test's.</summary>
    private static IEnumerable<Door> Doors(SipatOnlineApiFactory factory)
    {
        foreach (var endpoint in factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>())
        {
            var pattern = "/" + endpoint.RoutePattern.RawText?.Trim('/');
            if (!pattern.StartsWith("/api/admin", StringComparison.Ordinal) && !pattern.StartsWith("/api/tenant/", StringComparison.Ordinal)) continue;
            if (endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null) continue;
            var policies = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(data => data.Policy).ToArray();
            // a company's chat from outside it is the operation's door too: the partner's manager reads it, a coordinator never
            var narrowest = new[] { Platform, Company, Units, Chat }.FirstOrDefault(policies.Contains);
            var policy = narrowest == Chat ? Platform : narrowest;
            foreach (var method in endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["ANY"])
                yield return new Door(method, pattern, policy);
        }
    }
}
