using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Distribution;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>A day the company did not have yet: made, published and given to the people its training is for.</summary>
public sealed class TrackCreation(CourseSnapshots snapshots, IDistributedTracks tracks, IDistributionPeople people,
    AuditedChange change, AuditLines lines, TimeProvider clock)
{
    public async Task<Result<Guid>> CreateAsync(Guid tenantId, Guid sipatId, PlatformCourse course, CancellationToken token)
    {
        var snapshot = await snapshots.CreateSnapshotAsync(course, token);
        if (!snapshot.IsSuccess) return snapshot.Error;

        var now = clock.GetUtcNow();
        var company = new TenantId(tenantId);
        var track = LearningTrack.Create(company, sipatId, course.Title, course.Description, now);
        if (!track.IsSuccess) return track.Error;
        var revision = LearningTrackRevision.CreateDraft(track.Value.Id, company, 1, now).Value;
        var day = DayContent.In(revision, course, snapshot.Value);
        if (day.Refused is { } refused) return refused;
        var published = revision.Publish(now);
        if (!published.IsSuccess) return published.Error;
        var shown = track.Value.PublishRevision(revision);
        if (!shown.IsSuccess) return shown.Error;

        // only the people the training is for: the units and sectors marked on it, or the whole company
        var audience = (await people.AudiencesAsync(tenantId, [sipatId], token))[sipatId];
        LearningAssignment[] given = [.. (await people.ActiveAsync(tenantId, null, token))
            .Where(person => audience.Includes(person.UnitId, person.SectorId))
            .Select(person => LearningAssignment.Create(company, track.Value.Id, person.Id, now).Value)];

        // a training delivered day by day holds one transaction for all its days: this one joins it
        return await change.RunAsync(
            async held =>
            {
                await tracks.AddAsync(track.Value, revision, day, given, held);
                return Result<Guid>.Success(track.Value.Id);
            },
            id => lines.In(company, "learning.course.distributed", "learning_track", id),
            token);
    }
}
