using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Endpoints.Platform;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Learning.Participation;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Platform;

/// <summary>
/// The operation makes a company and lists its people with what each one completed, scoped to it, across trainings.
/// </summary>
public sealed class PlatformCompanyDirectoryApiTests
{
    [DockerFact]
    public async Task Only_the_operation_lists_the_people_of_a_company_and_a_page_at_a_time()
    {
        await using var acme = await AcmeCompany.StartAsync();
        using var nobody = acme.Visitor("ops.localhost");
        foreach (var path in new[] { "/api/platform/companies", $"/api/platform/companies/{Guid.Empty:D}/employees" })
        {
            using var refused = await nobody.GetAsync(path);
            Assert.Equal(HttpStatusCode.Unauthorized, refused.StatusCode);
        }

        // the page is checked before the company is looked for
        foreach (var wrong in new[] { "limit=0", "limit=101", "offset=-1", $"search={new string('a', 129)}" })
            Assert.Equal(HttpStatusCode.BadRequest, await acme.StatusAsync($"/api/platform/companies/{Guid.Empty:D}/employees?{wrong}"));
        Assert.Equal(HttpStatusCode.NotFound, await acme.StatusAsync($"/api/platform/companies/{Guid.NewGuid():D}/employees"));
        Assert.Empty((await acme.EmployeesAsync($"limit=100&search={new string('a', 128)}")).Items);
    }

    [DockerFact]
    public async Task The_people_of_every_company_are_found_by_company_name_and_profile()
    {
        await using var acme = await AcmeCompany.StartAsync();
        const string Everyone = "/api/platform/users?offset=0&limit=100";
        Assert.DoesNotContain("passwordHash", await acme.Operation.GetStringAsync(Everyone), StringComparison.OrdinalIgnoreCase);
        var users = (await acme.UsersAsync("offset=0&limit=100")).Items;
        var administrator = Assert.Single(users, user => user.LoginIdentifier == "admin-root");
        Assert.Equal("integration-test", administrator.TenantKey);
        Assert.Contains("ClientAdmin", administrator.Roles);
        Assert.DoesNotContain(users, user => user.LoginIdentifier == "platform-operator");

        foreach (var wrong in new[] { $"search={new string('a', 129)}", "role=PlatformOperator" })
            Assert.Equal(HttpStatusCode.BadRequest, await acme.StatusAsync($"/api/platform/users?{wrong}"));

        var first = await acme.UsersAsync($"offset=0&limit=1&tenantId={acme.Id:D}");
        Assert.Equal((3, "acme-admin"), (first.TotalCount, Assert.Single(first.Items).LoginIdentifier));
        var second = await acme.UsersAsync($"offset=1&limit=1&tenantId={acme.Id:D}");
        Assert.Equal((3, "acme-participant"), (second.TotalCount, Assert.Single(second.Items).LoginIdentifier));
        var found = await acme.UsersAsync($"offset=0&limit=50&tenantId={acme.Id:D}&search=acme-participant&role=participant");
        Assert.Equal((1, "acme-participant"), (found.TotalCount, Assert.Single(found.Items).LoginIdentifier));
    }

    [DockerFact]
    public async Task A_new_company_opens_at_its_address_with_its_administrator()
    {
        await using var acme = await AcmeCompany.StartAsync();
        var companies = await acme.Operation.GetFromJsonAsync<JsonElement>("/api/platform/companies");
        var addresses = companies.EnumerateArray().Select(company => company.GetProperty("key").GetString()).ToArray();
        Assert.Contains("acme-health", addresses);
        Assert.Contains("integration-test", addresses);

        using var visitor = acme.Visitor();
        using var branding = await visitor.GetAsync("/api/tenant/branding");
        Assert.Equal(HttpStatusCode.OK, branding.StatusCode);
        using var administrator = await acme.SignInAsync("acme-admin", "ClientAdminPass123");
        using var session = await administrator.GetAsync("/api/identity/session");
        Assert.Equal(HttpStatusCode.OK, session.StatusCode);

        await using var scope = acme.Api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        Assert.True((await db.Users.SingleAsync(user => user.TenantId == acme.Id && user.EmployeeIdentifier == "acme-admin")).IsActive);
        var participantId = acme.ParticipantId.ToString("D");
        var provisioned = await db.AuditEntries.SingleAsync(audit => audit.Action == "identity.platform_user.provisioned" && audit.SubjectId == participantId);
        Assert.Equal(acme.Id, provisioned.TenantId);
    }

    /// <summary>The profiles that left, the one that is derived, and the operation's own: none of them is given to an account.</summary>
    [DockerFact]
    public async Task Only_the_profiles_of_a_company_are_given()
    {
        await using var acme = await AcmeCompany.StartAsync();
        foreach (var role in new[] { "SuperAdmin", "Supervisor", "Coordinator", "PlatformOperator" })
            await acme.SendAsync(HttpMethod.Post, "/api/platform/users",
                new CreatePlatformUserRequest(acme.Id, "acme-elevated", "Tentativa de elevação", "DemoParticipantPass123", role), HttpStatusCode.BadRequest);
    }

    [DockerFact]
    public async Task The_people_of_a_company_come_with_what_each_one_received()
    {
        await using var acme = await AcmeCompany.StartAsync();
        await acme.DeliverTwoDaysAsync();

        // the administrator comes first, by name: a collaborator of the company like any other
        var second = await acme.EmployeesAsync("offset=1&limit=1");
        Assert.Equal(("Acme Health", 3), (second.CompanyName, second.TotalCount));
        var participant = Assert.Single(second.Items);
        Assert.Equal(("acme-participant", 0, 0, 2),
            (participant.LoginIdentifier, participant.ProgressPercentage, participant.CompletedLessonCount, participant.LessonCount));
        var withoutTraining = Assert.Single((await acme.EmployeesAsync("offset=2&limit=1")).Items);
        Assert.Equal(("acme-unassigned", 0, 0), (withoutTraining.LoginIdentifier, withoutTraining.ProgressPercentage, withoutTraining.LessonCount));
        Assert.Equal("acme-unassigned", Assert.Single((await acme.EmployeesAsync("search=Sem%20treinamento")).Items).LoginIdentifier);
    }

    [DockerFact]
    public async Task Who_is_deactivated_leaves_the_list_until_asked_for()
    {
        await using var acme = await AcmeCompany.StartAsync();
        var status = $"/api/platform/companies/{acme.Id:D}/employees/status";

        // several people in one request; the one who is not of the company does not count
        var deactivated = await acme.SendAsync(HttpMethod.Put, status, new ChangeEmployeesStatusRequest([acme.ParticipantId, Guid.NewGuid()], false));
        Assert.Equal(new PlatformEmployeeStatusChange(2, 1), deactivated.Deserialize<PlatformEmployeeStatusChange>(JsonSerializerOptions.Web));
        Assert.Equal(2, (await acme.EmployeesAsync()).TotalCount);
        Assert.Equal(3, (await acme.EmployeesAsync("includeInactive=true")).TotalCount);

        var reactivated = await acme.SendAsync(HttpMethod.Put, status, new ChangeEmployeesStatusRequest([acme.ParticipantId], true));
        Assert.Equal(new PlatformEmployeeStatusChange(1, 1), reactivated.Deserialize<PlatformEmployeeStatusChange>(JsonSerializerOptions.Web));
        await acme.SendAsync(HttpMethod.Put, status, new ChangeEmployeesStatusRequest([], false), HttpStatusCode.BadRequest);
    }

    [DockerFact]
    public async Task Completion_counts_every_day_received_also_for_who_left()
    {
        await using var acme = await AcmeCompany.StartAsync();
        var firstDay = (await acme.DeliverTwoDaysAsync())[0];
        using var participant = await acme.SignInAsync("acme-participant", "DemoParticipantPass123");
        var days = (await participant.GetFromJsonAsync<JsonElement>("/api/learning/tracks")).EnumerateArray().ToArray();
        Assert.Equal(2, days.Length);
        var opened = Assert.Single(days, day => day.GetProperty("title").GetString() == "Dia 1");
        Assert.Equal(0, opened.GetProperty("progressPercentage").GetInt32());
        var lesson = Assert.Single((await participant.GetFromJsonAsync<JsonElement>($"/api/learning/tracks/{firstDay:D}")).GetProperty("lessons").EnumerateArray());

        await CompleteAndLeaveAsync(acme, firstDay, lesson.GetProperty("id").GetGuid());

        var active = await acme.EmployeesAsync();
        Assert.Equal(2, active.TotalCount);
        var remaining = Assert.Single(active.Items, person => person.LoginIdentifier != "acme-admin");
        Assert.Equal(("acme-unassigned", 0, 0), (remaining.LoginIdentifier, remaining.ProgressPercentage, remaining.LessonCount));
        var left = Assert.Single((await acme.EmployeesAsync("search=ACME-PARTICIPANT&includeInactive=true&offset=0&limit=1")).Items);
        Assert.False(left.IsActive);
        Assert.Equal((50, 1, 2), (left.ProgressPercentage, left.CompletedLessonCount, left.LessonCount));
    }

    /// <summary>The participant watched the only video of the day to the end, and the account was then closed.</summary>
    private static async Task CompleteAndLeaveAsync(AcmeCompany acme, Guid trackId, Guid lessonId)
    {
        await using var scope = acme.Api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var now = DateTimeOffset.UtcNow;
        db.LearningProgress.Add(new LearningProgressEntity
        {
            Id = Guid.NewGuid(),
            TenantId = acme.Id,
            ParticipantId = acme.ParticipantId,
            TrackId = trackId,
            RevisionId = (await db.LearningTracks.SingleAsync(track => track.Id == trackId)).CurrentRevisionId!.Value,
            LessonId = lessonId,
            DurationMilliseconds = 5055,
            CompletionThresholdPercent = 80,
            LastPlaybackPositionMilliseconds = 5055,
            WatchedRangesJson = "[]",
            FirstStartedAt = now,
            LastAccessedAt = now,
            CompletedAt = now
        });
        (await db.Users.SingleAsync(user => user.Id == acme.ParticipantId)).IsActive = false;
        await db.SaveChangesAsync();
    }
}
