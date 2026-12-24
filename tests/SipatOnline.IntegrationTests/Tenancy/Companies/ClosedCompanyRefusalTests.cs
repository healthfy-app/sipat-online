using System.Net;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Tenancy.Companies;

/// <summary>
/// Every write route of a closed company is refused, except the few written down with their reason.
/// </summary>
public sealed class ClosedCompanyRefusalTests : ClosedCompanyScene
{
    /// <summary>The writes an administrator of a closed company still makes, each with why. A new one is a decision.</summary>
    private static readonly string[] AdministratorWrites =
    [
        // leaving
        "POST /api/identity/logout",
        // the chat; it sends nothing before its notice is accepted
        "POST /api/chat/messages",
        "POST /api/chat/read",
        "POST /api/chat/accept",
        // asking SIPAT Online for help, and going on with what was asked
        "POST /api/admin/help/support",
        "POST /api/admin/help/support/{id:long}/messages",
        "POST /api/admin/help/support/{id:long}/read",
        "POST /api/admin/help/support/{id:long}/close",
        // asking for another SIPAT
        "POST /api/admin/renewals",
    ];

    /// <summary>The writes that answer anyone, signed in or not, as to someone who never signed in: the page's own reports.</summary>
    private static readonly string[] EveryoneWrites =
    [
        "POST /api/client-errors",
        "POST /api/client-errors/csp",
        "POST /api/client-vitals",
    ];

    /// <summary>What is not of a company: the operation's panel and the public site, which no company's door stands in front of.</summary>
    private static readonly string[] OutsideTheCompany = ["/api/platform", "/api/site"];

    private static readonly string[] Writes = ["POST", "PUT", "PATCH", "DELETE"];

    [DockerFact]
    public async Task Administrator_writes_are_refused()
    {
        await using var aurora = await Aurora.StartAsync();
        await aurora.CloseAsync();
        using var admin = await aurora.SignInAsync("client-admin", AdminPassword);

        var refusal = await SendAsync(admin, HttpMethod.Post, "/api/admin/sipats", new { title = "Outro", startsAt = DateTimeOffset.UtcNow, endsAt = DateTimeOffset.UtcNow.AddDays(1) });

        AssertClosed(refusal);
        Assert.Equal(Yesterday, refusal.Json.GetProperty("accessUntil").GetString());
    }

    [DockerFact]
    public async Task Administrator_cannot_play_videos()
    {
        await using var aurora = await Aurora.StartAsync();
        await aurora.CloseAsync();
        using var admin = await aurora.SignInAsync("client-admin", AdminPassword);

        // the door refuses by the address, before the training is looked for
        var (track, lesson) = (Guid.NewGuid(), Guid.NewGuid());
        AssertClosed(await SendAsync(admin, HttpMethod.Post, $"/api/learning/tracks/{track}/lessons/{lesson}/playback", new { }));
        AssertClosed(await ReadAsync(await admin.GetAsync("/api/learning/tracks")));
        AssertClosed(await ReadAsync(await admin.GetAsync("/api/learning/home")));
        AssertClosed(await ReadAsync(await admin.GetAsync($"/api/learning/lessons/{lesson}/media")));
    }

    [DockerFact]
    public async Task Administrator_may_log_out_and_chat()
    {
        await using var aurora = await Aurora.StartAsync();
        await aurora.CloseAsync();
        using var admin = await aurora.SignInAsync("client-admin", AdminPassword);

        // whatever the chat answers (it may be off for the company), it is not the door that answers
        AssertNotClosed(await SendAsync(admin, HttpMethod.Post, "/api/chat/accept", new { }));
        AssertNotClosed(await SendAsync(admin, HttpMethod.Post, "/api/chat/messages", new { text = "Bom dia", group = (string?)null }));
        AssertNotClosed(await SendAsync(admin, HttpMethod.Post, "/api/chat/read", new { group = (string?)null, messageId = 1 }));
        AssertNotClosed(await SendAsync(admin, HttpMethod.Post, "/api/admin/help/support", new { subject = "Outra SIPAT", text = "Queremos renovar." }));
        AssertNotClosed(await SendAsync(admin, HttpMethod.Post, "/api/admin/help/support/1/messages", new { text = "Bom dia" }));
        // answering the people's own requests is not of a closed company: they are out
        AssertClosed(await SendAsync(admin, HttpMethod.Post, "/api/admin/help/requests/1/messages", new { text = "Bom dia" }));
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(admin, HttpMethod.Post, "/api/identity/logout", new { })).Status);
    }

    [DockerFact]
    public async Task Signup_and_invites_stop()
    {
        await using var aurora = await Aurora.StartAsync();
        await aurora.CloseAsync();
        using var visitor = aurora.Client();

        AssertClosed(await SendAsync(visitor, HttpMethod.Post, "/api/signup/register", new { }));
        AssertClosed(await SendAsync(visitor, HttpMethod.Post, "/api/signup/open", new { }));
        AssertClosed(await ReadAsync(await visitor.GetAsync("/api/signup/available")));
        // the login page still loads, for the administrators
        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync("/api/tenant/branding")).StatusCode);
    }

    [DockerFact]
    public async Task Every_company_write_route_is_refused_when_closed()
    {
        await using var aurora = await Aurora.StartAsync();
        await aurora.CloseAsync();
        using var admin = await aurora.SignInAsync("client-admin", AdminPassword);

        var asked = 0;
        var passed = new List<string>();
        foreach (var endpoint in aurora.Host.Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>())
        {
            // every route of the API, the company's own and the shared ones (/api/tenant, /api/help, /api/identity...), but the
            // operation's and the site's
            var pattern = "/" + endpoint.RoutePattern.RawText?.TrimStart('/');
            if (!pattern.StartsWith("/api/", StringComparison.OrdinalIgnoreCase) ||
                OutsideTheCompany.Any(prefix => pattern.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase) || pattern.Equals(prefix, StringComparison.OrdinalIgnoreCase)))
                continue;
            foreach (var method in (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? []).Intersect(Writes))
            {
                // a route written with a slash at the end (MapPost("") in a group) is the same address without it
                var line = $"{method} {pattern.TrimEnd('/')}";
                if (AdministratorWrites.Contains(line) || EveryoneWrites.Contains(line)) continue;
                var path = pattern;
                foreach (var parameter in endpoint.RoutePattern.Parameters)
                    path = path.Replace($"{{{Text(parameter)}}}", parameter.ParameterPolicies.Any(policy => policy.Content is "int" or "long") ? "1" : Guid.NewGuid().ToString("D"));

                var answer = await SendAsync(admin, new HttpMethod(method), path, new { });
                if (answer.Status != HttpStatusCode.Forbidden || Code(answer.Json) != ClosedCode) passed.Add($"{method} {pattern}: {answer.Status}");
                asked++;
            }
        }

        if (passed.Count > 0) Assert.Fail("A closed company let these writes through:\n" + string.Join('\n', passed));
        Assert.True(asked > 100, $"only {asked} writes were asked for");
        // the administrator is still signed in after all of it, and reads
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/identity/session")).StatusCode);

        static string Text(Microsoft.AspNetCore.Routing.Patterns.RoutePatternParameterPart part) =>
            part.Name + string.Concat(part.ParameterPolicies.Select(policy => ":" + policy.Content));
    }
}
