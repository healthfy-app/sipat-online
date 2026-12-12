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

public sealed class DayDelivery(PlatformDbContext db, DayPreparation preparation, TrackCreation creation, DayTrackRefresh refresh,
    AssignmentDelivery assignments, DistributionAudit audit)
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

        // and deliver every day in one transaction: a day that fails takes back the ones before it
        await using var transaction = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(token) : null;
        var delivered = await DeliverDaysAsync(tenantId, sipatId, days, courses, auditSubjectId, auditAction, auditSubjectType, token);
        if (transaction is null) return delivered;
        if (delivered.IsSuccess)
        {
            await transaction.CommitAsync(token);
            return delivered;
        }
        await transaction.RollbackAsync(token);
        // what was saved is gone, so nothing tracked may claim it was
        db.ChangeTracker.Clear();
        return delivered;
    }

    private async Task<Result<ProgramApplication>> DeliverDaysAsync(Guid tenantId, Guid sipatId, IReadOnlyList<ProgramDay> days,
        List<PlatformCourse> courses, Guid auditSubjectId, string auditAction, string auditSubjectType, CancellationToken token)
    {
        int created = 0, updated = 0, kept = 0;
        var now = audit.Now;
        var over = await db.SipatEvents.AnyAsync(item => item.Id == sipatId && item.TenantId == tenantId && item.EndsAt <= now, token);
        for (var index = 0; index < courses.Count; index++)
        {
            var course = courses[index];
            var day = days[index];
            var track = await db.LearningTracks.SingleOrDefaultAsync(
                item => item.TenantId == tenantId && item.SipatEventId == sipatId && item.SourceCourseId == course.Id, token);
            if (track is null)
            {
                var trackId = await creation.CreateAsync(tenantId, sipatId, course, token);
                if (!trackId.IsSuccess) return Result<ProgramApplication>.Failure(trackId.Error);
                track = await db.LearningTracks.SingleAsync(item => item.Id == trackId.Value && item.TenantId == tenantId, token);
                created++;
            }
            else if (await refresh.RefreshAsync(track, course, over, token)) updated++;
            else kept++;

            track.DayTitle = day.Title;
            track.DayPosition = index + 1;
            track.CoursePosition = 1;
            track.DayDate = day.Date;
        }

        await SetOpeningAsync(tenantId, sipatId, token);
        await db.SaveChangesAsync(token);
        // people who joined after the SIPAT was first delivered get its days now
        await assignments.EnsureAssignmentsAsync(tenantId, onlyParticipantId: null, token);
        await audit.WriteAsync(new AuditRecord(audit.UserId ?? "system", new TenantId(tenantId), auditAction,
            auditSubjectType, auditSubjectId.ToString("D"), audit.Now), token);
        await db.SaveChangesAsync(token);
        return Result<ProgramApplication>.Success(new ProgramApplication(courses.Count, created, updated, kept, over));
    }

    /// <summary>
    /// When each day of the training opens: on its own date, where the training says so (a day without one is open); all
    /// of them at once where it does not. A day taken out of the training, still with who had it, follows the same.
    /// </summary>
    private async Task SetOpeningAsync(Guid tenantId, Guid sipatId, CancellationToken token)
    {
        var byDay = await db.SipatEvents.AnyAsync(sipat => sipat.Id == sipatId && sipat.TenantId == tenantId &&
            db.PlatformCourses.Any(course => course.Id == sipat.CourseId && course.OpensByDay), token);
        foreach (var track in await db.LearningTracks.OfCompany(tenantId).Where(item => item.SipatEventId == sipatId).ToListAsync(token))
            track.OpensOn = byDay ? track.DayDate : null;
    }
}
