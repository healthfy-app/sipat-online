using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>
/// Saves the days of a company's training. The training starts on its first day and ends on its last one, or on its
/// limit date when it has one further ahead (the training runs past its days).
/// </summary>
public sealed class ProgramSaving(
    ProgramAccess access,
    ProgramRules rules,
    IProgramTrainings trainings,
    IProgramContents contents,
    DayBoard board,
    ProgramChange change)
{
    /// <param name="keepLimit">A caller that does not know the limit (an older screen) leaves it as it is.</param>
    /// <param name="opensByDay">Whether the days open each on its own date; not said (an older screen), it stays as it is.</param>
    public Task<Result<IReadOnlyList<ProgramDay>>> SaveAsync(
        Guid sipatId, IReadOnlyList<ProgramDay>? days, DateOnly? endsOn, bool keepLimit, bool? opensByDay, CancellationToken cancellationToken) =>
        SaveAsync(sipatId, days, copied: [], endsOn, keepLimit, opensByDay, cancellationToken);

    /// <summary>Days that come from another training, dates aside: the games a plan without them hides there come along, hidden here too.</summary>
    public Task<Result<IReadOnlyList<ProgramDay>>> SaveCopyAsync(
        Guid sipatId, IReadOnlyList<ProgramDay> days, DateOnly? endsOn, bool keepLimit, bool opensByDay, CancellationToken cancellationToken) =>
        SaveAsync(sipatId, days, copied: days, endsOn, keepLimit, opensByDay, cancellationToken);

    private async Task<Result<IReadOnlyList<ProgramDay>>> SaveAsync(
        Guid sipatId, IReadOnlyList<ProgramDay>? days, IReadOnlyList<ProgramDay> copied, DateOnly? endsOn, bool keepLimit, bool? opensByDay,
        CancellationToken cancellationToken)
    {
        var found = await access.FindAsync(sipatId, changes: true, cancellationToken);
        if (!found.IsSuccess) return Result<IReadOnlyList<ProgramDay>>.Failure(found.Error);
        // an ended training of a company with no term can still be put in order; with a term, it stays as it was (ProgramAccess)
        var sipat = found.Value;

        // a day takes the operation's games and the company's own, never another company's: from another training such a game
        // does not come along, and one asked for by whoever builds the days is refused
        if (copied.Count > 0) days = copied = await rules.WithoutForeignGamesAsync(copied, sipat.TenantId, cancellationToken);
        var cleaned = await rules.ApplyAsync(days, cancellationToken, allowEmptyDays: true);
        if (!cleaned.IsSuccess) return cleaned;
        if (await rules.HasForeignGamesAsync(cleaned.Value, sipat.TenantId, cancellationToken))
            return Result<IReadOnlyList<ProgramDay>>.Failure(ProgramErrors.GameNotFound);

        if (await rules.RepeatedAsync(cleaned.Value, cancellationToken) is { } repeated)
            return Result<IReadOnlyList<ProgramDay>>.Failure(repeated);

        var written = await change.OnTrainingAsync(sipat,
            async token =>
            {
                // asked for once the training is held: what this save says nothing of stays as the last person left it
                var held = await access.FindAsync(sipatId, changes: true, token);
                if (!held.IsSuccess) return held.Error;
                var before = await contents.ScheduleAsync(sipat.CourseId, token);
                var schedule = new TrainingSchedule(keepLimit ? before.EndsOn : endsOn, opensByDay ?? before.OpensByDay);
                return (await WriteAsync(held.Value, cleaned.Value, copied, schedule, token)).Map(saved => saved with { Changed = saved.Changed || schedule != before });
            },
            saved => saved.Changed ? new ProgramAct("sipat.plan.saved", ProgramWords.Of(saved.Days)) : null, cancellationToken);
        if (!written.IsSuccess) return Result<IReadOnlyList<ProgramDay>>.Failure(written.Error);
        return Result<IReadOnlyList<ProgramDay>>.Success(await rules.InPlanAsync(await board.ReadAsync(sipat.CourseId, cancellationToken), cancellationToken));
    }

    /// <summary>The days as they were kept, and whether they, or the period they give the training, are others than before.</summary>
    private async Task<Result<(IReadOnlyList<ProgramDay> Days, bool Changed)>> WriteAsync(
        ProgramTraining sipat, IReadOnlyList<ProgramDay> days, IReadOnlyList<ProgramDay> copied, TrainingSchedule schedule, CancellationToken cancellationToken)
    {
        var limit = ProgramRules.Limit(days, schedule.EndsOn);
        if (!limit.IsSuccess) return limit.Error;
        // the period the days give it, weighed before anything is written: none ends after the company's last day. Only a
        // new end is weighed: the same end, after the term was shortened, is not the company's doing
        var (startsAt, endsAt) = PeriodOf(days, schedule.EndsOn) ?? (sipat.StartsAt, sipat.EndsAt);
        if (endsAt != sipat.EndsAt && await access.RefuseEndAsync(endsAt, cancellationToken) is { } late) return late;

        await contents.SetScheduleAsync(sipat.CourseId, schedule.EndsOn, schedule.OpensByDay, cancellationToken);
        var before = await board.ReadAsync(sipat.CourseId, cancellationToken);
        var kept = await rules.KeepGamesAsync(days, before.Concat(copied).DistinctBy(day => day.Id).ToDictionary(day => day.Id), cancellationToken);
        var changed = await board.WriteAsync(sipat.CourseId, kept, cancellationToken);
        if ((startsAt, endsAt) == (sipat.StartsAt, sipat.EndsAt)) return Result<(IReadOnlyList<ProgramDay>, bool)>.Success((kept, changed));
        return await trainings.SetPeriodAsync(sipat.Id, startsAt, endsAt, cancellationToken) is { } refused
            ? refused : Result<(IReadOnlyList<ProgramDay>, bool)>.Success((kept, true));
    }

    /// <summary>From its first day to the end of its last one, or of its limit date when that is further ahead; null while no day has a date.</summary>
    private static (DateTimeOffset StartsAt, DateTimeOffset EndsAt)? PeriodOf(IReadOnlyList<ProgramDay> days, DateOnly? limitDate)
    {
        var dates = days.Where(day => day.Date is not null).Select(day => day.Date!.Value).ToArray();
        if (dates.Length == 0) return null;
        var last = limitDate is { } ahead && ahead > dates.Max() ? ahead : dates.Max();
        return (StartOf(dates.Min()), StartOf(last.AddDays(1)));
    }

    private static DateTimeOffset StartOf(DateOnly date) => new(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}
