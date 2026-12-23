using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>
/// What of a training may go live today: its days as they were last left, within the plan. They go out together
/// (<see cref="ProgramRelease"/>).
/// </summary>
public sealed class ProgramLaunching(
    ProgramAccess access,
    DayBoard board,
    ProgramRules rules,
    IProgramContents contents,
    ProgramRelease release)
{
    public async Task<Result<ProgramApplication>> LaunchAsync(Guid sipatId, CancellationToken cancellationToken)
    {
        // who may not change the training does not hold it either
        var theirs = await access.FindAsync(sipatId, changes: true, cancellationToken);
        return theirs.IsSuccess ? await release.ReleaseAsync(sipatId, token => ReadAsync(sipatId, token), cancellationToken) : theirs.Error;
    }

    private async Task<Result<ProgramLaunch>> ReadAsync(Guid sipatId, CancellationToken cancellationToken)
    {
        var found = await access.FindAsync(sipatId, changes: true, cancellationToken);
        if (!found.IsSuccess) return found.Error;
        var sipat = found.Value;
        if (sipat.Cancelled) return ProgramErrors.Cancelled;
        // what goes live ends by the company's last day
        if (await access.RefuseEndAsync(sipat.EndsAt, cancellationToken) is { } late) return late;

        // what goes live is the days as the planner and the video editor last left them
        var saved = await board.ReadAsync(sipat.CourseId, cancellationToken);
        if (saved.Count == 0) return ProgramErrors.EmptyToLaunch;
        // the plan may have changed since the days were saved: what goes live is what the plan allows today
        var allowed = await rules.ApplyAsync(saved, cancellationToken);
        if (!allowed.IsSuccess) return allowed.Error;
        var days = allowed.Value;
        // a day that opens on its date needs one: without it, it would be open to everyone before its time
        if (days.FirstOrDefault(day => day.Date is null) is { } undated && (await contents.ScheduleAsync(sipat.CourseId, cancellationToken)).OpensByDay)
            return ProgramErrors.Undated(undated.Title);

        return Result<ProgramLaunch>.Success(new ProgramLaunch(sipat, days));
    }
}
