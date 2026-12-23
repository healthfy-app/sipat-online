using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>Publishes the training and delivers its days.</summary>
public sealed class ProgramLaunching(
    ProgramAccess access,
    DayBoard board,
    ProgramRules rules,
    IProgramContents contents,
    ProgramPublishing publishing,
    IProgramDelivery delivery)
{
    public async Task<Result<ProgramApplication>> LaunchAsync(Guid sipatId, CancellationToken cancellationToken)
    {
        var found = await access.FindAsync(sipatId, changes: true, cancellationToken);
        if (!found.IsSuccess) return Result<ProgramApplication>.Failure(found.Error);
        var sipat = found.Value;
        if (sipat.Cancelled) return Result<ProgramApplication>.Failure(ProgramErrors.Cancelled);
        // what goes live ends by the company's last day
        if (await access.RefuseEndAsync(sipat.EndsAt, cancellationToken) is { } late) return Result<ProgramApplication>.Failure(late);

        // what goes live is the days as the planner and the video editor last left them
        var saved = await board.ReadAsync(sipat.CourseId, cancellationToken);
        if (saved.Count == 0) return Result<ProgramApplication>.Failure(ProgramErrors.EmptyToLaunch);
        // the plan may have changed since the days were saved: what goes live is what the plan allows today
        var allowed = await rules.ApplyAsync(saved, cancellationToken);
        if (!allowed.IsSuccess) return Result<ProgramApplication>.Failure(allowed.Error);
        var days = allowed.Value;
        // a day that opens on its date needs one: without it, it would be open to everyone before its time
        if (days.FirstOrDefault(day => day.Date is null) is { } undated && (await contents.ScheduleAsync(sipat.CourseId, cancellationToken)).OpensByDay)
            return Result<ProgramApplication>.Failure(ProgramErrors.Undated(undated.Title));

        if (await publishing.PublishAsync(sipat, cancellationToken) is { } refused) return Result<ProgramApplication>.Failure(refused);
        return await delivery.ApplyDaysAsync(sipat.TenantId, sipatId, days, sipat.CourseId, cancellationToken);
    }
}
