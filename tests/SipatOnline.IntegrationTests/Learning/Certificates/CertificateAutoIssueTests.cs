using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Learning.Participation;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.IntegrationTests.Learning.Certificates;

/// <summary>
/// Who concludes a training gets its certificate without asking for it. The worker that does it only logs a warning when
/// it cannot read who concluded, so nothing else would tell that the reading broke.
/// </summary>
public sealed class CertificateAutoIssueTests
{
    [DockerFact]
    public async Task Who_watched_every_video_gets_one_certificate_dated_by_the_last_of_them()
    {
        await using var scenario = await BonusLessonScenario.StartAsync();
        // two videos that count and, between them, an extra nobody has to watch
        var lessons = await scenario.LessonIdsAsync();

        await scenario.CompleteAsync(lessons[0]);
        await IssuePendingAsync(scenario);
        Assert.Empty(await IssuedAsync(scenario));

        await scenario.CompleteAsync(lessons[2]);
        await IssuePendingAsync(scenario);
        await IssuePendingAsync(scenario);

        Assert.Equal(await LastWatchedAsync(scenario), Assert.Single(await IssuedAsync(scenario)));
    }

    private static async Task IssuePendingAsync(BonusLessonScenario scenario)
    {
        await using var scope = scenario.Factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<CertificateAutoIssuer>().IssuePendingAsync(CancellationToken.None);
    }

    private static async Task<DateTimeOffset[]> IssuedAsync(BonusLessonScenario scenario)
    {
        await using var scope = scenario.Factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().ParticipationCertificates.AsNoTracking()
            .Where(certificate => certificate.SipatEventId == scenario.SipatId)
            .Select(certificate => certificate.IssuedAt)
            .ToArrayAsync();
    }

    private static async Task<DateTimeOffset?> LastWatchedAsync(BonusLessonScenario scenario)
    {
        await using var scope = scenario.Factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().LearningProgress.AsNoTracking()
            .Where(progress => progress.TrackId == scenario.TrackId)
            .MaxAsync(progress => progress.CompletedAt);
    }
}
