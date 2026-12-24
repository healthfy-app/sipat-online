using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Programs;

/// <summary>When a training is open, as its days give it: from the start of the first one to the end of the last.</summary>
public readonly record struct TrainingPeriod(DateTimeOffset StartsAt, DateTimeOffset EndsAt)
{
    /// <summary>It ends with its last day, or with its limit date when that is further ahead; null while no day has a date.</summary>
    public static TrainingPeriod? Of(IReadOnlyList<ProgramDay> days, DateOnly? limit = null) =>
        days.Min(day => day.Date) is { } first && LastOf(days) is { } last
            ? new TrainingPeriod(StartOf(first), StartOf((limit > last ? limit.Value : last).AddDays(1)))
            : null;

    /// <summary>A training runs past its days, never ends before them: why this limit date does not reach the last one, or null.</summary>
    public static DomainError? Refuse(IReadOnlyList<ProgramDay> days, DateOnly? limit) =>
        limit < LastOf(days) ? ProgramDayErrors.LimitBeforeLastDay : null;

    private static DateOnly? LastOf(IReadOnlyList<ProgramDay> days) => days.Max(day => day.Date);

    private static DateTimeOffset StartOf(DateOnly date) => new(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}
