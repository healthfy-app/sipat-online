using System.Net;
using System.Text.Json;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Tenancy.Companies;

/// <summary>
/// Who still reads what once the term ended: each person their certificates, the administrator the overview, the
/// operation everything, until it reopens.
/// </summary>
public sealed class ClosedCompanyAccessTests : ClosedCompanyScene
{
    private const string Password = "SenhaInicial123";

    [DockerFact]
    public async Task Collaborator_keeps_only_the_certificates()
    {
        await using var aurora = await Aurora.StartAsync();
        using var ana = await aurora.SignInAsync("aurora-ana", Password);
        await aurora.CloseAsync();

        // the session answers and says the last open day; the certificates are still theirs
        var session = await ReadAsync(await ana.GetAsync("/api/identity/session"));
        Assert.Equal(HttpStatusCode.OK, session.Status);
        Assert.Equal(Yesterday, session.Json.GetProperty("closedUntil").GetString());
        Assert.Equal(HttpStatusCode.OK, (await ana.GetAsync("/api/learning/certificates")).StatusCode);

        // the trainings closed, with the date
        var refusal = await ReadAsync(await ana.GetAsync("/api/learning/home"));
        AssertClosed(refusal);
        Assert.Equal(Yesterday, refusal.Json.GetProperty("accessUntil").GetString());
        Assert.Equal("Empresa Aurora", refusal.Json.GetProperty("company").GetString());
        AssertClosed(await ReadAsync(await ana.GetAsync("/api/learning/tracks")));

        // the position of a video being watched at midnight is refused the same way, and leaving still works
        AssertClosed(await SendAsync(ana, HttpMethod.Put, $"/api/learning/tracks/{Guid.NewGuid()}/lessons/{Guid.NewGuid()}/position", new { positionMilliseconds = 1000 }));
        // the closed page still wears the company's look, and its error reports still go in
        Assert.Equal(HttpStatusCode.OK, (await ana.GetAsync("/api/tenant/branding")).StatusCode);
        AssertNotClosed(await SendAsync(ana, HttpMethod.Post, "/api/client-errors", new { message = "teste" }));
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(ana, HttpMethod.Post, "/api/identity/logout", new { })).Status);

        // the right password still comes in, for the certificates
        using var again = aurora.Client();
        var login = await SendAsync(again, HttpMethod.Post, "/api/identity/login", new LoginRequest("aurora-ana", Password));
        Assert.Equal(HttpStatusCode.NoContent, login.Status);
        Assert.Equal(HttpStatusCode.OK, (await again.GetAsync("/api/identity/session")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await again.GetAsync("/api/learning/certificates")).StatusCode);

        // the wrong password hears what it always heard, from someone not signed in
        using var visitor = aurora.Client();
        var wrong = await SendAsync(visitor, HttpMethod.Post, "/api/identity/login", new LoginRequest("aurora-ana", "SenhaErrada123"));
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.Status);
    }

    [DockerFact]
    public async Task Coordinator_keeps_only_the_certificates_like_a_collaborator()
    {
        await using var aurora = await Aurora.StartAsync();
        using var bruno = await aurora.SignInAsync("aurora-bruno", Password);
        await aurora.CloseAsync();

        Assert.Equal(HttpStatusCode.OK, (await bruno.GetAsync("/api/identity/session")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await bruno.GetAsync("/api/learning/certificates")).StatusCode);
        // the panel of the units is closed to them, the certificates of the others included
        AssertClosed(await ReadAsync(await bruno.GetAsync("/api/admin/learning/participation")));
        AssertClosed(await ReadAsync(await bruno.GetAsync("/api/admin/learning/certificates")));
        using var again = aurora.Client();
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(again, HttpMethod.Post, "/api/identity/login", new LoginRequest("aurora-bruno", Password))).Status);
    }

    [DockerFact]
    public async Task Administrator_reads_overview_certificates_and_zip()
    {
        await using var aurora = await Aurora.StartAsync();
        await aurora.CloseAsync();
        using var admin = await aurora.SignInAsync("client-admin", AdminPassword);

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/identity/session")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/learning/participation")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/learning/certificates")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/learning/certificates/people")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/users/participants")).StatusCode);
        // no certificate was given yet: the ZIP answers past the door that there is nothing to put in it
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/admin/learning/certificates/zip")).StatusCode);

        var capabilities = (await ReadAsync(await admin.GetAsync("/api/admin/capabilities"))).Json;
        Assert.True(capabilities.GetProperty("closed").GetBoolean());
        Assert.Equal(Yesterday, capabilities.GetProperty("accessUntil").GetString());
    }

    [DockerFact]
    public async Task Operator_inside_the_company_passes()
    {
        await using var aurora = await Aurora.StartAsync();
        await aurora.CloseAsync();
        using var operation = await aurora.Host.OperationAsync();

        var answer = await SendAsync(operation, HttpMethod.Post, "/api/admin/sipats",
            new { title = "Da operação", startsAt = DateTimeOffset.UtcNow, endsAt = DateTimeOffset.UtcNow.AddDays(1) },
            ("X-Sipat-Company", aurora.Company.TenantId.ToString("D")));

        AssertNotClosed(answer);
    }

    [DockerFact]
    public async Task Reopening_by_the_operation_counts_as_a_renewal()
    {
        await using var aurora = await Aurora.StartAsync();
        await aurora.CloseAsync();
        using var operation = await aurora.Host.OperationAsync();
        var until = Brasilia.Today(TimeProvider.System).AddDays(30).ToString("yyyy-MM-dd");

        await TrainingAudienceScenario.SendAs(operation, HttpMethod.Put, $"/api/platform/companies/{aurora.Company.TenantId:D}/access",
            new { accessUntil = until, reason = "Pedido da Aurora" });

        var dashboard = (await ReadAsync(await operation.GetAsync("/api/platform/dashboard"))).Json;
        var listed = Assert.Single(dashboard.EnumerateArray(), item => item.GetProperty("id").GetGuid() == aurora.Company.TenantId);
        Assert.Equal(1, listed.GetProperty("renewals").GetInt32());
        // asked for alone, it is the same company: its term and its renewals too
        var alone = (await ReadAsync(await operation.GetAsync($"/api/platform/companies/{aurora.Company.TenantId:D}"))).Json;
        Assert.Equal(listed.GetRawText(), alone.GetRawText());
        var renewals = (await ReadAsync(await operation.GetAsync($"/api/platform/companies/{aurora.Company.TenantId:D}/renewals"))).Json;
        var renewal = Assert.Single(renewals.GetProperty("renewals").EnumerateArray());
        Assert.Equal(("operation", until), (renewal.GetProperty("origin").GetString(), renewal.GetProperty("until").GetString()));
        var change = renewals.GetProperty("changes")[0];
        Assert.Equal(("Pedido da Aurora · reabertura", until), (change.GetProperty("origin").GetString(), change.GetProperty("after").GetString()));
    }

    [DockerFact]
    public async Task Company_without_term_is_untouched()
    {
        await using var aurora = await Aurora.StartAsync();
        using var ana = await aurora.SignInAsync("aurora-ana", Password);

        Assert.Equal(HttpStatusCode.OK, (await ana.GetAsync("/api/identity/session")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ana.GetAsync("/api/learning/tracks")).StatusCode);
        await aurora.Company.CreateAsync("Treinamento novo", new { targets = Array.Empty<object>() });
        var capabilities = (await ReadAsync(await aurora.Company.Admin.GetAsync("/api/admin/capabilities"))).Json;
        Assert.False(capabilities.GetProperty("closed").GetBoolean());
        Assert.Equal(JsonValueKind.Null, capabilities.GetProperty("accessUntil").ValueKind);
    }

    [DockerFact]
    public async Task Inactive_company_is_still_not_found()
    {
        await using var aurora = await Aurora.StartAsync();
        await aurora.CloseAsync();
        using var operation = await aurora.Host.OperationAsync();
        await TrainingAudienceScenario.SendAs(operation, HttpMethod.Put, $"/api/platform/companies/{aurora.Company.TenantId:D}/status", new { isActive = false });

        Assert.Equal(HttpStatusCode.NotFound, (await aurora.Company.Admin.GetAsync("/api/identity/session")).StatusCode);
        using var visitor = aurora.Client();
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync("/api/signup/available")).StatusCode);
    }
}
