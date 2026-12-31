using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>The times the help keeps to. Section <c>Help</c> of the settings; the defaults are the ones the product was made with.</summary>
public sealed class HelpOptions
{
    public const string SectionName = "Help";

    /// <summary>The same words again within this time are the same message: a second tap, or a retry on a bad connection.</summary>
    public TimeSpan SameWords { get; set; } = TimeSpan.FromMinutes(2);

    /// <summary>Everyone reads the same frequent questions: they are kept in memory this long, and forgotten when one changes.</summary>
    public TimeSpan FaqKept { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>A request read by who answers is a visit: written down once in this time, for each person and request.</summary>
    public TimeSpan VisitKept { get; set; } = TimeSpan.FromHours(1);

    /// <summary>How far back the operation looks to see what is asked the most.</summary>
    public int DemandDays { get; set; } = 90;

    /// <summary>The moment the demand is counted from: the same for the count and for the requests behind it.</summary>
    public DateTimeOffset DemandSince(DateTimeOffset now) => now - TimeSpan.FromDays(DemandDays);

    /// <summary>How long a request is kept after its last message: a promise of the texts, not a setting (<see cref="HelpLimits.KeptDays"/>).</summary>
    public TimeSpan Kept { get; } = TimeSpan.FromDays(HelpLimits.KeptDays);

    /// <summary>An answered request nobody wrote in for this long is over.</summary>
    public TimeSpan Quiet { get; set; } = TimeSpan.FromDays(10);

    public bool IsValid => SameWords > TimeSpan.Zero && FaqKept > TimeSpan.Zero && VisitKept > TimeSpan.Zero && DemandDays > 0 && Quiet > TimeSpan.Zero;
}
