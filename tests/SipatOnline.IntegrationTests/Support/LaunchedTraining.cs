using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Learning.Videos;

namespace SipatOnline.IntegrationTests.Support;

/// <summary>A training made and put out as the administrator of a company does it: created, its days saved, and launched.</summary>
internal static class LaunchedTraining
{
    /// <summary>A training live from today, with no day yet; for the whole company, or only for the groups given.</summary>
    public static async Task<Guid> CreateAsync(HttpClient admin, string title, params object[] targets)
    {
        var start = new DateTimeOffset(DateTime.UtcNow.Date, TimeSpan.Zero);
        var made = await TrainingAudienceScenario.SendAs(admin, HttpMethod.Post, "/api/admin/sipats",
            new { title, description = (string?)null, startsAt = start, endsAt = start.AddDays(5), targets }, HttpStatusCode.Created);
        return made.GetProperty("id").GetGuid();
    }

    /// <summary>
    /// A day as the grid sends it, with its games in the order given, all after <paramref name="afterVideo"/> of its videos
    /// (not said: after the last). One that was there comes with its id.
    /// </summary>
    public static object Day(string title, Guid[] videoIds, Guid? id = null, DateOnly? date = null, string? subject = null,
        Guid[]? gameIds = null, int? afterVideo = null) => new
        {
            id,
            title,
            date,
            subject,
            videoIds,
            gameIds = gameIds ?? [],
            gamePlaces = afterVideo is { } place ? (gameIds ?? []).Select(gameId => new { gameId, afterVideo = place }) : null
        };

    /// <summary>Saves the days; they come back as they were kept, each with its id.</summary>
    public static Task<JsonElement> SaveAsync(HttpClient admin, Guid sipatId, params object[] days) =>
        TrainingAudienceScenario.SendAs(admin, HttpMethod.Put, $"/api/admin/sipats/{sipatId}/plan", new { days });

    public static Task<JsonElement> LaunchAsync(HttpClient admin, Guid sipatId, HttpStatusCode expected = HttpStatusCode.OK) =>
        TrainingAudienceScenario.SendAs(admin, HttpMethod.Post, $"/api/admin/sipats/{sipatId}/plan/launch", new { }, expected);

    /// <summary>What each delivered day became in the company, in the order of the days.</summary>
    public static async Task<Guid[]> TracksAsync(IServiceProvider services, Guid sipatId)
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().LearningTracks.AsNoTracking()
            .Where(track => track.SipatEventId == sipatId).OrderBy(track => track.DayPosition).Select(track => track.Id).ToArrayAsync();
    }

    /// <summary>A training of one day with these videos, out for the whole company; answers what the day became.</summary>
    public static async Task<Guid> OfOneDayAsync(IServiceProvider services, HttpClient admin, params Guid[] videoIds)
    {
        var sipatId = await CreateAsync(admin, "Treinamento de um dia");
        await SaveAsync(admin, sipatId, Day("Dia 1", videoIds));
        await LaunchAsync(admin, sipatId);
        return Assert.Single(await TracksAsync(services, sipatId));
    }

    /// <summary>A video of the operation's library, ready to be used; there is no file behind it.</summary>
    public static async Task<Guid> AddVideoAsync(IServiceProvider services, string title, long durationMilliseconds)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var video = new PlatformCourseVideoEntity
        {
            Id = Guid.NewGuid(),
            Title = title,
            ContentType = "video/mp4",
            SizeBytes = 1024,
            DurationMilliseconds = durationMilliseconds,
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.PlatformCourseVideos.Add(video);
        await db.SaveChangesAsync();
        return video.Id;
    }
}
