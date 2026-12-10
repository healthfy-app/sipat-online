using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Tracks;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Infrastructure.Learning;

public sealed class TrackCreation(PlatformDbContext db, ILearningStore learning, IPlatformCourseCatalogStore catalog,
    CourseSnapshots snapshots, DistributionPeople people, DistributionAudit audit)
{
    /// <summary>Creates the company's track from a course, whether it comes from the catalog or was built for a program day.</summary>
    public async Task<Result<Guid>> CreateAsync(Guid tenantId, Guid sipatId, PlatformCourse course, CancellationToken token)
    {
        var snapshot = await snapshots.CreateSnapshotAsync(course, token);
        if (!snapshot.IsSuccess) return Result<Guid>.Failure(snapshot.Error);
        var now = audit.Now;
        var tenant = new TenantId(tenantId);
        var track = LearningTrack.Create(tenant, sipatId, course.Title, course.Description, now);
        if (!track.IsSuccess) return Result<Guid>.Failure(track.Error);
        var revision = LearningTrackRevision.CreateDraft(track.Value.Id, tenant, 1, now).Value;
        var sectionByVideo = CourseSnapshots.SectionTitles(course);
        foreach (var video in course.Videos)
        {
            var lesson = revision.AddLesson(video.Title, null, LessonReference.For(video), video.DurationMilliseconds, CourseSnapshots.IsBonus(video));
            if (!lesson.IsSuccess) return Result<Guid>.Failure(lesson.Error);
        }
        var published = revision.Publish(now);
        if (!published.IsSuccess) return Result<Guid>.Failure(published.Error);
        var trackPublished = track.Value.PublishRevision(revision);
        if (!trackPublished.IsSuccess) return Result<Guid>.Failure(trackPublished.Error);
        // a SIPAT delivered day by day holds one transaction for all its days: this track joins it
        await using var transaction = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(token) : null;
        await learning.CreateTrackAsync(track.Value, revision, token);
        db.LearningTracks.Local.Single(item => item.Id == track.Value.Id).SourceCourseId = course.Id;
        db.LearningLessons.AddRange(revision.Lessons.Select(item => new LearningLessonEntity
        {
            Id = item.Id,
            TenantId = tenantId,
            TrackId = track.Value.Id,
            RevisionId = revision.Id,
            Title = item.Title,
            Description = item.Description,
            Position = item.Position,
            ProviderAssetReference = item.ProviderAssetReference,
            DurationMilliseconds = item.DurationMilliseconds,
            IsBonus = item.IsBonus,
            // lessons follow the course's videos one to one, so the position finds the video (an extra's reference is no id)
            SectionTitle = sectionByVideo.GetValueOrDefault(course.Videos[item.Position - 1].Id)
        }));
        var cover = await catalog.GetCoverAsync(course.Id, token);
        db.LearningContentSnapshots.Add(new LearningContentSnapshotEntity
        {
            RevisionId = revision.Id,
            TenantId = tenantId,
            SourceCourseId = course.Id,
            ContentJson = JsonSerializer.Serialize(snapshot.Value, EfLearningEngagementStore.JsonOptions),
            CoverData = cover?.Data,
            CoverContentType = cover?.ContentType
        });
        // only the people the training is for: the units and sectors marked on it, or the whole company
        var audience = (await TrainingAudienceService.OfAsync(db, tenantId, [sipatId], token))[sipatId];
        foreach (var person in await people.ActiveAsync(tenantId, null, token))
        {
            if (audience.Includes(person.UnitId, person.SectorId))
                await learning.AddAssignmentAsync(LearningAssignment.Create(tenant, track.Value.Id, person.Id, now).Value, token);
        }
        await audit.WriteAsync(new AuditRecord(audit.UserId!, tenant, "learning.course.distributed",
            "learning_track", track.Value.Id.ToString("D"), now), token);
        await db.SaveChangesAsync(token);
        if (transaction is not null) await transaction.CommitAsync(token);
        return Result<Guid>.Success(track.Value.Id);
    }
}
