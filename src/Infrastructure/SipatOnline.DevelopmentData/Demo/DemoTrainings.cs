using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Learning.Distribution;

namespace SipatOnline.DevelopmentData.Demo;

/// <summary>What each company of the demonstration has published: a SIPAT with its week, and a fire training at the same time.</summary>
public sealed class DemoTrainings(PlatformDbContext db, DevelopmentTrainings trainings, TimeProvider clock)
{
    public async Task EnsureAsync(Guid companyId, IReadOnlyList<Guid> participants, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        var sipatId = DemoIds.Sipat(companyId);
        var fireId = DemoIds.FireTraining(companyId);
        await trainings.OpenAsync(sipatId, companyId, "SIPAT de demonstração 2026",
            "Ambiente de demonstração com as três grades da página pública.", now, token);
        await trainings.OpenAsync(fireId, companyId, "Treinamento contra incêndios",
            "Um módulo, sem data, publicado ao mesmo tempo que a SIPAT.", now, token);

        await DeliverAsync(await TrackAsync(companyId, fireId, DemoCourses.Fire, now, token), DemoWeek.FireModule, participants, now, token);
        foreach (var course in DemoCourses.All)
        {
            var track = await TrackAsync(companyId, sipatId, course, now, token);
            if (DemoWeek.DayOf(course) is { } day) await DeliverAsync(track, day, participants, now, token);
            else await TakeBackAsync(track, now, token);
        }

        await db.SaveChangesAsync(token);
    }

    /// <summary>The track of a course. One that already plays something is left as whoever used the demonstration left it.</summary>
    private async Task<LearningTrackEntity> TrackAsync(Guid companyId, Guid trainingId, DemoCourse course, DateTimeOffset now, CancellationToken token)
    {
        var wanted = new DevelopmentTrack(DemoIds.Track(companyId, course), companyId, trainingId,
            $"Opção {course.Option} · {course.Title}", $"{course.Lessons.Length} aulas; vídeo único de demonstração reutilizado.",
            [.. course.Lessons.Select(title => new DevelopmentLesson(
                title, "Aula de demonstração; o mesmo vídeo é compartilhado por toda a apresentação.", DemoVideo.Reference))]);
        var stored = await trainings.FindTrackAsync(wanted, token);
        return stored is not null && await trainings.IsPublishedAsync(stored, token)
            ? stored
            : await trainings.PublishAsync(wanted, stored, now, token);
    }

    private async Task DeliverAsync(LearningTrackEntity track, DemoDay day, IReadOnlyList<Guid> participants, DateTimeOffset now, CancellationToken token)
    {
        track.DayTitle = day.Slogan;
        track.DayPosition = day.Position;
        track.DayDate = day.Date;
        track.CoursePosition = 1;
        foreach (var participant in participants) await trainings.AssignAsync(track.TenantId, track.Id, participant, now, token);
    }

    // not part of the week of this company: participants no longer see it
    private async Task TakeBackAsync(LearningTrackEntity track, DateTimeOffset now, CancellationToken token)
    {
        var given = await db.LearningAssignments.OfCompany(track.TenantId).Where(item => item.TrackId == track.Id && item.RevokedAt == null).ToListAsync(token);
        foreach (var assignment in given) assignment.RevokedAt = now;
    }
}
