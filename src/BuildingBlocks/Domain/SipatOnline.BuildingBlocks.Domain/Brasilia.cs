namespace SipatOnline.BuildingBlocks.Domain;

/// <summary>
/// The platform's local time: Brasília, three hours behind UTC, with no daylight saving time since 2019. A company's day
/// turns at Brasília's midnight.
/// </summary>
public static class Brasilia
{
    public static TimeSpan Offset { get; } = TimeSpan.FromHours(-3);

    /// <summary>The date it is now in Brasília.</summary>
    public static DateOnly Today(TimeProvider clock) => DateOnly.FromDateTime(clock.GetUtcNow().ToOffset(Offset).DateTime);
}

