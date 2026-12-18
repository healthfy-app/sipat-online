using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Endpoints.Sessions;

namespace SipatOnline.IntegrationTests;

/// <summary>
/// Boreal, open for ten days more, with a training that ended yesterday: the ended one stays as it was for the company,
/// "Duplicar" still copies from it, no training ends after Boreal's last day, and the operation passes.
/// </summary>
public sealed class TrainingWindowApiTests
{
    private const string EndedCode = "sipat.training_ended";
    private const string AfterAccessCode = "sipat.training_after_access";

    private static DateOnly Today => Brasilia.Today(TimeProvider.System);

    // its last day was yesterday in Brasília: the panel saves the UTC midnight of today, and it is over since the Brasília midnight
    private static DateTimeOffset EndedAt => new(Today.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

    [DockerFact]
    public async Task Ended_training_is_frozen_for_the_company()
    {
        await using var boreal = await Boreal.StartAsync(withTerm: true);
        var ended = boreal.EndedId;

        Assert.Equal(EndedCode, Code(await boreal.Company.Send(HttpMethod.Put, $"/api/admin/sipats/{ended}", Data("Outro nome"), HttpStatusCode.Forbidden)));
        Assert.Equal(EndedCode, Code(await boreal.Company.Send(HttpMethod.Post, $"/api/admin/sipats/{ended}/reactivate", new { }, HttpStatusCode.Forbidden)));
        Assert.Equal(EndedCode, Code(await boreal.Company.Send(HttpMethod.Post, $"/api/admin/sipats/{ended}/cancel", new { }, HttpStatusCode.Forbidden)));
        Assert.Equal(EndedCode, Code(await boreal.Company.Send(HttpMethod.Delete, $"/api/admin/sipats/{ended}", new { }, HttpStatusCode.Forbidden)));
        Assert.Equal(EndedCode, Code(await boreal.Company.Send(HttpMethod.Put, $"/api/admin/sipats/{ended}/plan", new { days = Array.Empty<object>() }, HttpStatusCode.Forbidden)));
        Assert.Equal(EndedCode, Code(await boreal.Company.Send(HttpMethod.Put, $"/api/admin/sipats/{ended}/audience", new { targets = Array.Empty<object>() }, HttpStatusCode.Forbidden)));
        Assert.Equal(EndedCode, Code(await boreal.Company.Send(HttpMethod.Put, $"/api/admin/training-editor/courses/{boreal.EndedCourseId}/cover", new { }, HttpStatusCode.Forbidden)));
        // the older day by day of the panel goes through the same door
        Assert.Equal(EndedCode, Code(await boreal.Company.Send(HttpMethod.Post, $"/api/admin/learning/tracks/{boreal.EndedTrackId}/publish", new { }, HttpStatusCode.Forbidden)));

        // it is still seen, as it was
        var seen = await boreal.Company.Get($"/api/admin/sipats/{ended}");
        Assert.Equal("SIPAT encerrada", seen.GetProperty("title").GetString());
        await boreal.Company.Get($"/api/admin/sipats/{ended}/plan");
        await boreal.Company.Get($"/api/admin/training-editor/sipats/{ended}");
    }

    [DockerFact]
    public async Task Copying_from_an_ended_training_still_works()
    {
        await using var boreal = await Boreal.StartAsync(withTerm: true);
        var fresh = (await boreal.Company.CreateAsync("SIPAT nova", new { targets = Array.Empty<object>() })).GetProperty("id").GetGuid();

        var copied = await boreal.Company.Send(HttpMethod.Post, $"/api/admin/sipats/{fresh}/plan/copy-from/{boreal.EndedId}", new { });

        Assert.Equal(2, copied.GetArrayLength());
    }

    [DockerFact]
    public async Task No_training_ends_after_the_company_s_last_day()
    {
        await using var boreal = await Boreal.StartAsync(withTerm: true);
        var start = new DateTimeOffset(DateTime.UtcNow.Date, TimeSpan.Zero);

        var refused = await boreal.Company.Send(HttpMethod.Post, "/api/admin/sipats",
            new { title = "Longa demais", description = (string?)null, startsAt = start, endsAt = start.AddDays(20), targets = Array.Empty<object>() },
            HttpStatusCode.Conflict);

        Assert.Equal(AfterAccessCode, Code(refused));
        Assert.Contains(Today.AddDays(10).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), refused.GetProperty("detail").GetString());
        // ending on the last day itself is fine
        await boreal.Company.Send(HttpMethod.Post, "/api/admin/sipats",
            new { title = "No limite", description = (string?)null, startsAt = start, endsAt = new DateTimeOffset(Today.AddDays(11).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero), targets = Array.Empty<object>() },
            HttpStatusCode.Created);
    }

    [DockerFact]
    public async Task Operator_inside_the_company_passes()
    {
        await using var boreal = await Boreal.StartAsync(withTerm: true);
        using var operation = await boreal.Host.OperationAsync();
        var company = boreal.Company.TenantId;

        var renamed = await AsOperation(operation, company, HttpMethod.Put, $"/api/admin/sipats/{boreal.EndedId}", Data("Corrigido pela operação"));
        await AsOperation(operation, company, HttpMethod.Post, "/api/admin/sipats",
            new { title = "Da operação", description = (string?)null, startsAt = EndedAt, endsAt = EndedAt.AddDays(30), targets = Array.Empty<object>() },
            HttpStatusCode.Created);

        Assert.Equal("Corrigido pela operação", renamed.GetProperty("title").GetString());
    }

    [DockerFact]
    public async Task Company_without_term_is_untouched()
    {
        await using var boreal = await Boreal.StartAsync(withTerm: false);

        var renamed = await boreal.Company.Send(HttpMethod.Put, $"/api/admin/sipats/{boreal.EndedId}", Data("Outro nome"));
        await boreal.Company.Send(HttpMethod.Post, "/api/admin/sipats",
            new { title = "Longa", description = (string?)null, startsAt = EndedAt, endsAt = EndedAt.AddDays(90), targets = Array.Empty<object>() },
            HttpStatusCode.Created);

        Assert.Equal("Outro nome", renamed.GetProperty("title").GetString());
    }

    /// <summary>A write of the operation inside the company: the company header goes on the write only, never on the antiforgery read.</summary>
    private static async Task<JsonElement> AsOperation(HttpClient operation, Guid company, HttpMethod method, string path, object body, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var token = (await operation.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token);
        request.Headers.Add("X-Sipat-Company", company.ToString("D"));
        using var response = await operation.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{method} {path}: expected {expected}, received {response.StatusCode}: {text}");
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }

    /// <summary>The ended training's name and dates, as the page sends them.</summary>
    private static object Data(string title) =>
        new { title, description = (string?)null, startsAt = EndedAt.AddDays(-3), endsAt = EndedAt };

    private static string? Code(JsonElement json) =>
        json.ValueKind == JsonValueKind.Object && json.TryGetProperty("code", out var code) ? code.GetString() : null;

    /// <summary>Boreal on the test server, with a training of two days that ended yesterday and, if asked, ten days left.</summary>
    private sealed class Boreal : IAsyncDisposable
    {
        private Boreal(TrainingAudienceScenario host, TrainingAudienceScenario company, Guid endedId, Guid endedCourseId, Guid endedTrackId)
        {
            Host = host;
            Company = company;
            EndedId = endedId;
            EndedCourseId = endedCourseId;
            EndedTrackId = endedTrackId;
        }

        /// <summary>The company the server starts with; it owns the server and the database.</summary>
        public TrainingAudienceScenario Host { get; }

        /// <summary>Boreal, with its administrator signed in.</summary>
        public TrainingAudienceScenario Company { get; }

        public Guid EndedId { get; }

        public Guid EndedCourseId { get; }

        public Guid EndedTrackId { get; }

        public static async Task<Boreal> StartAsync(bool withTerm)
        {
            var host = await TrainingAudienceScenario.StartAsync();
            var company = await host.OtherCompanyAsync("boreal", "Empresa Boreal");
            // made while Boreal has no term, then moved to have ended yesterday
            var ended = await company.TrainingAsync("SIPAT encerrada");
            await company.Send(HttpMethod.Put, $"/api/admin/sipats/{ended}",
                new { title = "SIPAT encerrada", description = (string?)null, startsAt = EndedAt.AddDays(-3), endsAt = EndedAt });
            var course = (await company.Get($"/api/admin/training-editor/sipats/{ended}")).GetProperty("course").GetProperty("id").GetGuid();
            var track = (await company.Send(HttpMethod.Post, $"/api/admin/sipats/{ended}/tracks", new { title = "Dia avulso", description = (string?)null }, HttpStatusCode.Created)).GetProperty("id").GetGuid();
            if (withTerm)
            {
                using var operation = await host.OperationAsync();
                await TrainingAudienceScenario.SendAs(operation, HttpMethod.Put, $"/api/platform/companies/{company.TenantId:D}/access",
                    new { accessUntil = Today.AddDays(10).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), reason = "teste" });
            }

            return new Boreal(host, company, ended, course, track);
        }

        public async ValueTask DisposeAsync()
        {
            await Company.DisposeAsync();
            await Host.DisposeAsync();
        }
    }
}
