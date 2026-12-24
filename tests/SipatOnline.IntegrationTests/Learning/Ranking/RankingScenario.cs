using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Identity.Profile;
using SipatOnline.Infrastructure.Persistence.Learning.Games;
using SipatOnline.IntegrationTests.Support;
using static SipatOnline.IntegrationTests.Support.CatalogCalls;

namespace SipatOnline.IntegrationTests.Learning.Ranking;

/// <summary>
/// A company whose people played: Ana and Bia in Norte, Caio in Sul, Davi with no unit, and ten colleagues ahead of them,
/// one every ten points. One of the games counts for the ranking and the other does not.
/// </summary>
internal sealed class RankingScenario : IAsyncDisposable
{
    public const string AnaLook = "capacete", BiaPicture = "7";

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private RankingScenario(TrainingAudienceScenario company, HttpClient operation) => (Company, Operation) = (company, operation);

    public TrainingAudienceScenario Company { get; }

    public HttpClient Operation { get; }

    public Guid North { get; private set; }

    public Guid South { get; private set; }

    public Guid Welding { get; private set; }

    public Guid Painting { get; private set; }

    public Guid Ana { get; private set; }

    public Guid Bia { get; private set; }

    public Guid Caio { get; private set; }

    /// <summary>Has no unit, and what they made was in a training that was republished since.</summary>
    public Guid Davi { get; private set; }

    /// <summary>The one that counts.</summary>
    public Guid Game { get; private set; }

    public Guid Loose { get; private set; }

    public static async Task<RankingScenario> StartAsync()
    {
        var company = await TrainingAudienceScenario.StartAsync();
        var scenario = new RankingScenario(company, await company.OperationAsync());
        await scenario.PeopleAsync();
        await scenario.GamesAsync();
        return scenario;
    }

    public async Task<HttpClient> SignInAsync(string login)
    {
        var client = Company.Factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://integration-test.localhost"), AllowAutoRedirect = false });
        await CoordinatorScenario.SendAsync(client, HttpMethod.Post, "/api/identity/login", new LoginRequest(login, CoordinatorScenario.Password), HttpStatusCode.NoContent);
        return client;
    }

    /// <summary>The answer has these fields, in this order and with these values, and no other.</summary>
    public static void AssertSame(object expected, JsonElement actual) =>
        Assert.Equal(JsonSerializer.SerializeToNode(expected, Web)!.ToJsonString(), JsonSerializer.SerializeToNode(actual)!.ToJsonString());

    public async ValueTask DisposeAsync()
    {
        Operation.Dispose();
        await Company.DisposeAsync();
    }

    private async Task PeopleAsync()
    {
        (North, South) = (await Company.UnitAsync("Norte"), await Company.UnitAsync("Sul"));
        (Welding, Painting) = (await Company.SectorAsync("Solda"), await Company.SectorAsync("Pintura"));
        Ana = await Company.PersonAsync("ana", North, Welding);
        Bia = await Company.PersonAsync("bia", North, Painting);
        Caio = await Company.PersonAsync("caio", South, Welding);
        Davi = await Company.PersonAsync("davi");
        await QueryAsync(Company, async db =>
        {
            foreach (var (id, name) in new[] { (Ana, "Ana Lima"), (Bia, "Bia Souza"), (Caio, "Caio Reis"), (Davi, "Davi Melo") })
                await db.Users.Where(user => user.Id == id).ExecuteUpdateAsync(update => update.SetProperty(user => user.DisplayName, name));
            var now = DateTimeOffset.UtcNow;
            db.UserAvatars.Add(new UserAvatarEntity { UserId = Ana, TenantId = Company.TenantId, Look = AnaLook, UpdatedAt = now });
            db.UserPictures.Add(new UserPictureEntity { UserId = Bia, TenantId = Company.TenantId, Data = [1], Version = BiaPicture, UpdatedAt = now });
            return await db.SaveChangesAsync();
        });
    }

    private async Task GamesAsync()
    {
        Game = Id(await Send(Operation, HttpMethod.Post, "modules", CoordinatorScenario.Quiz("Capacetes"), HttpStatusCode.Created));
        Loose = Id(await Send(Operation, HttpMethod.Post, "modules", CoordinatorScenario.Quiz("Botas"), HttpStatusCode.Created));
        await Send(Operation, HttpMethod.Put, "modules/ranking", new { ids = new[] { Game }, counts = true });
        var (current, republished) = (await RevisionAsync("SIPAT 2026"), await RevisionAsync("SIPAT 2025"));
        await QueryAsync(Company, async db =>
        {
            await db.LearningTracks.Where(track => track.CurrentRevisionId == republished)
                .ExecuteUpdateAsync(update => update.SetProperty(track => track.CurrentRevisionId, (Guid?)null));
            var role = await db.Roles.Where(item => item.NormalizedName == PlatformRoles.Participant.ToUpperInvariant()).Select(item => item.Id).SingleAsync();
            foreach (var number in Enumerable.Range(1, 10))
            {
                var colleague = Colleague(number);
                db.Users.Add(colleague);
                db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = colleague.Id, RoleId = role });
                db.LearningActivityOutcomes.Add(Played(colleague.Id, current, Game, 200 + (number * 10), 3));
            }

            db.LearningActivityOutcomes.AddRange(
                Played(Ana, current, Game, 100, 3, liked: true),
                Played(Ana, current, Loose, 999, 3),
                Played(Bia, current, Game, 50, 2, liked: false, daysAgo: 10),
                Played(Caio, current, Game, 80, 3),
                Played(Davi, republished, Game, 500, 3));
            db.GameQuestionAnswers.AddRange(Answered(Ana, 0), Answered(Bia, 1), Answered(Caio, 0));
            return await db.SaveChangesAsync();
        });
    }

    private async Task<Guid> RevisionAsync(string title)
    {
        var training = await Company.TrainingAsync(title, 1);
        await Company.LaunchAsync(training);
        return await QueryAsync(Company, db => db.LearningTracks.Where(track => track.SipatEventId == training).Select(track => track.CurrentRevisionId!.Value).SingleAsync());
    }

    private PlatformIdentityUser Colleague(int number)
    {
        var id = Guid.NewGuid();
        return new PlatformIdentityUser
        {
            Id = id,
            UserName = $"account-{id:N}",
            TenantId = Company.TenantId,
            EmployeeIdentifier = $"colega{number:00}",
            NormalizedEmployeeIdentifier = $"COLEGA{number:00}",
            DisplayName = $"Colega {number:00}",
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    private LearningActivityOutcomeEntity Played(Guid person, Guid revision, Guid game, int points, int stars, bool? liked = null, int daysAgo = 0) => new()
    {
        TenantId = Company.TenantId,
        ParticipantId = person,
        RevisionId = revision,
        ActivityId = game.ToString("N"),
        Outcome = "completed",
        RecordedAt = DateTimeOffset.UtcNow.AddDays(-daysAgo),
        Score = points,
        Stars = stars,
        GameModuleId = game,
        Liked = liked
    };

    /// <summary>The one question of the game has two alternatives, and the first is right.</summary>
    private GameQuestionAnswerEntity Answered(Guid person, int chosen) => new()
    {
        TenantId = Company.TenantId,
        ParticipantId = person,
        GameModuleId = Game,
        QuestionIndex = 0,
        Chosen = chosen,
        Correct = chosen == 0,
        AnsweredAt = DateTimeOffset.UtcNow
    };
}
