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
    public async Task<Result<IReadOnlyList<ProgramDay>>> SaveAsync(
        Guid sipatId, IReadOnlyList<ProgramDay>? days, DateOnly? endsOn, bool keepLimit, bool? opensByDay, CancellationToken cancellationToken)
    {
        var found = await access.FindAsync(sipatId, changes: true, cancellationToken);
        if (!found.IsSuccess) return Result<IReadOnlyList<ProgramDay>>.Failure(found.Error);
        // an ended training of a company with no term can still be put in order; with a term, it stays as it was (ProgramAccess)
        var sipat = found.Value;

        var cleaned = await rules.ApplyAsync(days, cancellationToken, allowEmptyDays: true);
        if (!cleaned.IsSuccess) return cleaned;

        // a day takes the operation's games and the company's own, never another company's
        var gameIds = cleaned.Value.SelectMany(day => day.GameIds).Distinct().ToArray();
        if (gameIds.Length > 0 && await trainings.HasForeignGamesAsync(gameIds, sipat.TenantId, cancellationToken))
            return Result<IReadOnlyList<ProgramDay>>.Failure(ProgramErrors.GameNotFound);

        if (await rules.RepeatedAsync(cleaned.Value, cancellationToken) is { } repeated)
            return Result<IReadOnlyList<ProgramDay>>.Failure(repeated);

        var content = await contents.FindAsync(sipat.CourseId, template: false, cancellationToken)
            ?? throw new InvalidOperationException("A company's training always has its content.");
        var limitDate = keepLimit ? content.EndsOn : endsOn;
        var limit = ProgramRules.Limit(cleaned.Value, limitDate);
        if (!limit.IsSuccess) return Result<IReadOnlyList<ProgramDay>>.Failure(limit.Error);

        // the period the days give it, weighed before anything is written: none ends after the company's last day
        var dates = cleaned.Value.Where(day => day.Date is not null).Select(day => day.Date!.Value).ToArray();
        (DateTimeOffset StartsAt, DateTimeOffset EndsAt)? period = null;
        if (dates.Length > 0)
        {
            var last = limitDate is { } ahead && ahead > dates.Max() ? ahead : dates.Max();
            period = (new DateTimeOffset(dates.Min().ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
                new DateTimeOffset(last.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero));
            // only a new end is weighed: the same end, after the term was shortened, is not the company's doing
            if (period.Value.EndsAt != sipat.EndsAt && await access.RefuseEndAsync(period.Value.EndsAt, cancellationToken) is { } late)
                return Result<IReadOnlyList<ProgramDay>>.Failure(late);
        }

        var written = await change.RunAsync(
            async token =>
            {
                await contents.SetScheduleAsync(sipat.CourseId, limitDate, opensByDay ?? content.OpensByDay, token);
                var before = (await board.ReadAsync(sipat.CourseId, token)).ToDictionary(day => day.Id);
                await board.WriteAsync(sipat.CourseId, await rules.KeepGamesAsync(cleaned.Value, before, token), token);
                return period is { } dated && await trainings.SetPeriodAsync(sipat.Id, dated.StartsAt, dated.EndsAt, token) is { } refused
                    ? refused : Done.Success;
            },
            ProgramAct.OnTraining("sipat.plan.saved", sipat), cancellationToken);
        if (!written.IsSuccess) return Result<IReadOnlyList<ProgramDay>>.Failure(written.Error);
        return Result<IReadOnlyList<ProgramDay>>.Success(await rules.InPlanAsync(await board.ReadAsync(sipat.CourseId, cancellationToken), cancellationToken));
    }
}
