using System.Globalization;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application;

/// <summary>
/// When a day opens to the participants, in a training whose days open each on its own date: at midnight of the date, in
/// Brasília. It does not close again, so what is behind is always there: only what has not come yet is out of reach.
/// </summary>
public static class DayOpening
{
    public const string ClosedCode = "learning.day_closed";

    private static readonly TimeSpan Brasilia = TimeSpan.FromHours(-3);

    /// <summary>The date it is now where the participants are.</summary>
    public static DateOnly Today(TimeProvider clock) => DateOnly.FromDateTime(clock.GetUtcNow().ToOffset(Brasilia).DateTime);

    /// <param name="opensOn">The date the day opens on; null when it is open since it was delivered.</param>
    public static bool IsClosed(DateOnly? opensOn, TimeProvider clock) => opensOn is { } date && date > Today(clock);

    /// <summary>The answer to whoever asks for something of a day that has not opened yet; null when it has.</summary>
    public static DomainError? Refusal(DateOnly? opensOn, TimeProvider clock) => IsClosed(opensOn, clock)
        ? new DomainError(ClosedCode,
            $"Este dia abre em {opensOn!.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}. Os dias que já abriram continuam disponíveis.", ErrorKind.Conflict)
        : null;
}
