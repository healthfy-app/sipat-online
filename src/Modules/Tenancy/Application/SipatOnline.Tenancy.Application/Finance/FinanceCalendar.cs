using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>The days of the finance screen are Brasília's.</summary>
internal static class FinanceCalendar
{
    public static DateOnly Today(TimeProvider clock) => Day(clock.GetUtcNow());

    public static DateOnly Day(DateTimeOffset at) => DateOnly.FromDateTime(at.ToOffset(Brasilia.Offset).DateTime);
}
