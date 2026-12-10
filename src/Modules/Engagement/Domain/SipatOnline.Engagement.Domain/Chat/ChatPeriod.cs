using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Domain.Chat;

/// <summary>Days of the chat, as people see them: whole days at the company's time, from the first to the last one.</summary>
public sealed record ChatPeriod(DateOnly From, DateOnly To)
{
    /// <summary>A period the operation may export: forward, and a year at most.</summary>
    public DomainError? ToExport() => To < From ? ChatErrors.PeriodBackwards : To.DayNumber - From.DayNumber > ChatLimits.ExportDays ? ChatErrors.PeriodTooLong : null;

    /// <summary>A period the operation may release: forward.</summary>
    public DomainError? ToRelease() => To < From ? ChatErrors.PeriodBackwards : null;

    /// <summary>The first moment of the first day.</summary>
    public DateTimeOffset Since(TimeSpan offset) => new DateTimeOffset(From.ToDateTime(TimeOnly.MinValue), offset).ToUniversalTime();

    /// <summary>The first moment after the last day.</summary>
    public DateTimeOffset Until(TimeSpan offset) => new DateTimeOffset(To.AddDays(1).ToDateTime(TimeOnly.MinValue), offset).ToUniversalTime();
}
