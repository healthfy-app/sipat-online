using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.DevelopmentData.Videos;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Learning.Distribution;
using SipatOnline.Infrastructure.Persistence.Sipats;
using SipatOnline.Learning.Contracts;
using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Tracks;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.DevelopmentData;

/// <summary>The trainings of the development data, left as the platform leaves its own: each track with a published revision and its lessons.</summary>
public sealed class DevelopmentTrainings(PlatformDbContext db, ITrainingContents contents, PublicSampleVideos samples)
{
    /// <summary>A published training, open for a year. One that is there stays as it is.</summary>
    public async Task OpenAsync(Guid trainingId, Guid companyId, string title, string description, DateTimeOffset now, CancellationToken token)
    {
        if (await db.SipatEvents.AnyAsync(item => item.Id == trainingId, token)) return;
        db.SipatEvents.Add(new SipatEventEntity
        {
            Id = trainingId,
            CourseId = contents.Open(companyId, title, now),
            TenantId = companyId,
            Title = title,
            Description = description,
            StartsAt = now,
            EndsAt = now.AddYears(1),
            CreatedAt = now,
            Status = SipatEventStatus.Published
        });
        await db.SaveChangesAsync(token);
    }

    /// <summary>The track as it is stored, or null. The same id in another training is a mistake in the data.</summary>
    public async Task<LearningTrackEntity?> FindTrackAsync(DevelopmentTrack wanted, CancellationToken token)
    {
        var stored = await db.LearningTracks.SingleOrDefaultAsync(item => item.Id == wanted.Id, token);
        if (stored is not null && (stored.SipatEventId != wanted.TrainingId || stored.TenantId != wanted.CompanyId))
            throw new InvalidOperationException($"Development track {wanted.Id:D} is already of another training.");
        return stored;
    }

    /// <summary>Whether the track has something published to play.</summary>
    public Task<bool> IsPublishedAsync(LearningTrackEntity track, CancellationToken token) =>
        db.LearningTrackRevisions.AnyAsync(
            item => item.Id == track.CurrentRevisionId && item.Status == nameof(LearningTrackRevisionStatus.Published), token);

    /// <summary>Whether what the track plays is exactly what it must, lesson by lesson.</summary>
    public async Task<bool> PlaysAsync(LearningTrackEntity track, IReadOnlyList<DevelopmentLesson> lessons, CancellationToken token)
    {
        if (!await IsPublishedAsync(track, token)) return false;
        var playing = await db.LearningLessons.AsNoTracking().Where(item => item.RevisionId == track.CurrentRevisionId).OrderBy(item => item.Position)
            .Select(item => new { item.Title, item.Description, item.ProviderAssetReference, item.DurationMilliseconds }).ToListAsync(token);
        return playing.Select(item => (item.Title, item.Description, item.ProviderAssetReference, item.DurationMilliseconds))
            .SequenceEqual(lessons.Select(item => (item.Title, item.Description, item.Video, samples.Get(item.Video).DurationMilliseconds)));
    }

    /// <summary>Publishes a new revision of the track, with these lessons, and makes the track when there is none.</summary>
    public async Task<LearningTrackEntity> PublishAsync(
        DevelopmentTrack wanted, LearningTrackEntity? stored, DateTimeOffset now, CancellationToken token)
    {
        var last = await db.LearningTrackRevisions.Where(item => item.TrackId == wanted.Id).MaxAsync(item => (int?)item.RevisionNumber, token) ?? 0;
        var revision = LearningTrackRevision.CreateDraft(wanted.Id, new TenantId(wanted.CompanyId), last + 1, now).OrThrow();
        foreach (var lesson in wanted.Lessons)
            revision.AddLesson(lesson.Title, lesson.Description, lesson.Video, samples.Get(lesson.Video).DurationMilliseconds).OrThrow();
        revision.Publish(now).OrThrow();
        db.LearningTrackRevisions.Add(new LearningTrackRevisionEntity
        {
            Id = revision.Id,
            TenantId = wanted.CompanyId,
            TrackId = wanted.Id,
            RevisionNumber = revision.RevisionNumber,
            Status = revision.Status.ToString(),
            CreatedAt = revision.CreatedAt,
            PublishedAt = revision.PublishedAt
        });
        db.LearningLessons.AddRange(revision.Lessons.Select(lesson => new LearningLessonEntity
        {
            Id = lesson.Id,
            TenantId = wanted.CompanyId,
            TrackId = wanted.Id,
            RevisionId = revision.Id,
            Title = lesson.Title,
            Description = lesson.Description,
            ProviderAssetReference = lesson.ProviderAssetReference,
            DurationMilliseconds = lesson.DurationMilliseconds,
            Position = lesson.Position
        }));
        if (stored is null)
        {
            stored = new LearningTrackEntity { Id = wanted.Id, TenantId = wanted.CompanyId, SipatEventId = wanted.TrainingId, CreatedAt = now };
            db.LearningTracks.Add(stored);
        }

        stored.Title = wanted.Title;
        stored.Description = wanted.Description;
        stored.CurrentRevisionId = revision.Id;
        await db.SaveChangesAsync(token);
        return stored;
    }

    /// <summary>Gives the track to the participant, who may already have it. Whoever asks saves.</summary>
    public async Task AssignAsync(Guid companyId, Guid trackId, Guid participantId, DateTimeOffset now, CancellationToken token)
    {
        if (await db.LearningAssignments.OfCompany(companyId)
                .AnyAsync(item => item.TrackId == trackId && item.ParticipantId == participantId && item.RevokedAt == null, token)) return;
        var assignment = LearningAssignment.Create(new TenantId(companyId), trackId, participantId, now).OrThrow();
        db.LearningAssignments.Add(new LearningAssignmentEntity
        {
            Id = assignment.Id,
            TenantId = companyId,
            TrackId = trackId,
            ParticipantId = participantId,
            AssignedAt = assignment.AssignedAt
        });
    }
}
