using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Application.Distribution;

public sealed class TrackCreation(CourseSnapshots snapshots, ILearningStore learning, IDistributedTracks tracks,
    IDistributionPeople people, DistributionAudit audit, IApplicationUnitOfWork unitOfWork)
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
        // lessons follow the course's videos one to one, so the position finds the video (an extra's reference is no id)
        var sections = revision.Lessons.OrderBy(item => item.Position)
            .Select(item => sectionByVideo.GetValueOrDefault(course.Videos[item.Position - 1].Id)).ToArray();
        // a SIPAT delivered day by day holds one transaction for all its days: this track joins it
        await using var transaction = await unitOfWork.BeginTransactionAsync(token);
        await learning.CreateTrackAsync(track.Value, revision, token);
        await tracks.AddContentAsync(tenantId, track.Value, revision, course.Id, sections, snapshot.Value, token);
        // only the people the training is for: the units and sectors marked on it, or the whole company
        var audience = (await people.AudiencesAsync(tenantId, [sipatId], token))[sipatId];
        foreach (var person in await people.ActiveAsync(tenantId, null, token))
        {
            if (audience.Includes(person.UnitId, person.SectorId))
                await learning.AddAssignmentAsync(LearningAssignment.Create(tenant, track.Value.Id, person.Id, now).Value, token);
        }
        await audit.WriteAsync(new AuditRecord(audit.UserId!, tenant, "learning.course.distributed",
            "learning_track", track.Value.Id.ToString("D"), now), token);
        await transaction.CommitAsync(token);
        return Result<Guid>.Success(track.Value.Id);
    }
}
