using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Distribution;

public sealed class DayDelivery(DayPreparation preparation, DayPublishing publishing, IDayTracks tracks, IDayAssignments assignments,
    DistributionAudit audit, IApplicationUnitOfWork unitOfWork)
{
    /// <summary>
    /// Delivers the days of a SIPAT (the company's own plan, or a program applied to it): each day becomes a track with
    /// its videos, and each game of the day opens after the video the editor put it after (a program, with no training
    /// behind it, has no such place: after the day's last video). Safe to repeat: each day is brought to what it has now.
    /// </summary>
    public async Task<Result<ProgramApplication>> ApplyDaysAsync(Guid tenantId, Guid sipatId, IReadOnlyList<ProgramDay> days,
        Guid auditSubjectId, string auditAction, string auditSubjectType, CancellationToken token, Guid? contentCourseId = null)
    {
        var prepared = await preparation.PrepareAsync(days, contentCourseId, token);
        if (!prepared.IsSuccess) return Result<ProgramApplication>.Failure(prepared.Error);
        var courses = prepared.Value;

        // and deliver every day in one transaction: a day that fails takes back the ones before it. Inside a transaction
        // already open, it joins it and the one who opened it decides
        await using var transaction = await unitOfWork.BeginTransactionAsync(token);
        var delivered = await DeliverDaysAsync(tenantId, sipatId, days, courses, auditSubjectId, auditAction, auditSubjectType, token);
        if (delivered.IsSuccess) await transaction.CommitAsync(token);
        return delivered;
    }

    private async Task<Result<ProgramApplication>> DeliverDaysAsync(Guid tenantId, Guid sipatId, IReadOnlyList<ProgramDay> days,
        List<PlatformCourse> courses, Guid auditSubjectId, string auditAction, string auditSubjectType, CancellationToken token)
    {
        await tracks.HoldAsync(tenantId, sipatId, token);
        var outcomes = new List<DayOutcome>(courses.Count);
        var over = await tracks.IsOverAsync(tenantId, sipatId, audit.Now, token);
        for (var index = 0; index < courses.Count; index++)
        {
            var published = await publishing.PublishAsync(tenantId, sipatId, courses[index], over, token);
            if (!published.IsSuccess) return published.Error;
            outcomes.Add(published.Value.Outcome);
            await tracks.PlaceAsync(tenantId, published.Value.TrackId, days[index], index + 1, token);
        }

        await tracks.SetOpeningAsync(tenantId, sipatId, token);
        await tracks.SaveAsync(token);
        // people who joined after the SIPAT was first delivered get its days now
        await assignments.CatchUpAsync(tenantId, token);
        await audit.WriteAsync(new AuditRecord(audit.UserId ?? AuditActors.System, new TenantId(tenantId), auditAction,
            auditSubjectType, auditSubjectId.ToString("D"), audit.Now), token);
        await tracks.SaveAsync(token);
        return Result<ProgramApplication>.Success(new ProgramApplication(courses.Count,
            Count(DayOutcome.Created), Count(DayOutcome.Updated), Count(DayOutcome.Kept), over));

        int Count(DayOutcome wanted) => outcomes.Count(outcome => outcome == wanted);
    }
}
