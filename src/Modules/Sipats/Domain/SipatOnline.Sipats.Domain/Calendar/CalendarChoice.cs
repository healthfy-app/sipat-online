namespace SipatOnline.Sipats.Domain.Calendar;

/// <summary>What the operation wants on its calendar beside the trainings that are out: drafts, and companies of demonstration.</summary>
public sealed record CalendarChoice(bool Drafts, bool Demos)
{
    public static CalendarChoice Everything { get; } = new(Drafts: true, Demos: true);

    public bool Shows(bool isOut, bool isDemo) => (Drafts || isOut) && (Demos || !isDemo);
}
